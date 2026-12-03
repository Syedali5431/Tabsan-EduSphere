using System.Threading.Channels;
using Microsoft.EntityFrameworkCore;
using Tabsan.EduSphere.Application.Interfaces;
using Tabsan.EduSphere.Application.Messaging;
using Tabsan.EduSphere.Application.Notifications;
using Tabsan.EduSphere.Domain.Notifications;
using Tabsan.EduSphere.Infrastructure.Persistence;

namespace Tabsan.EduSphere.API.Services;

/// <summary>
/// Plan M19.11 — messages staff also send by email or SMS: queued, and sent one address after the other in the background.
/// Email needs the server's mail settings (Email:*), SMS the Twilio account (TWILIO_* environment variables).
/// </summary>
public sealed class DirectMessageSender(IServiceScopeFactory scopes, IConfiguration config, ILogger<DirectMessageSender> logger) : BackgroundService, IDirectMessageSender
{
    /// <summary>Three text messages' worth.</summary>
    public const int MaxSmsLength = 459;

    private readonly Channel<DirectDelivery> _queue = Channel.CreateUnbounded<DirectDelivery>();

    /// <summary>A mail server that needs no sign-in, or one whose sign-in is set.</summary>
    public bool EmailReady => !string.IsNullOrWhiteSpace(config["Email:SmtpHost"])
                              && (!string.IsNullOrWhiteSpace(config["Email:Username"]) || !config.GetValue("Email:EnableSsl", true));

    public bool SmsReady => new[] { "TWILIO_ACCOUNT_SID", "TWILIO_AUTH_TOKEN", "TWILIO_PHONE_NUMBER" }.All(v => !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(v)));

    public async Task<(int Emails, int Phones)> ReachAsync(IReadOnlyCollection<Guid> userIds, CancellationToken ct = default)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var ids = userIds.ToList();
        var people = await db.Users.AsNoTracking().Where(u => ids.Contains(u.Id) && u.IsActive).Select(u => new { u.Email, u.PhoneNumber }).ToListAsync(ct);
        return (people.Count(p => !string.IsNullOrWhiteSpace(p.Email)), people.Count(p => !string.IsNullOrWhiteSpace(p.PhoneNumber)));
    }

    public void Enqueue(DirectDelivery delivery) => _queue.Writer.TryWrite(delivery);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var delivery in _queue.Reader.ReadAllAsync(stoppingToken))
        {
            try { await SendAsync(delivery, stoppingToken); }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested) { logger.LogWarning(ex, "A message could not be sent by email or SMS."); }
        }
    }

    private async Task SendAsync(DirectDelivery d, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var ids = d.UserIds.ToList();
        var people = await db.Users.AsNoTracking().Where(u => ids.Contains(u.Id) && u.IsActive).Select(u => new { u.Email, u.PhoneNumber, u.PreferredLanguage }).ToListAsync(ct);
        if (d.Email && EmailReady)
        {
            var mail = scope.ServiceProvider.GetRequiredService<IEmailDeliveryProvider>();
            foreach (var p in people.Where(p => !string.IsNullOrWhiteSpace(p.Email)).DistinctBy(p => p.Email!.Trim().ToLowerInvariant()))
                await TryAsync("email", () => mail.SendTemplateAsync(p.Email!, d.Subject, "notification-alert", new Dictionary<string, string>
                {
                    ["TITLE"] = $"{d.Subject} — {d.SenderName}",
                    ["BODY"] = d.Body,
                    ["TYPE"] = nameof(NotificationType.Message),
                    ["CREATED_AT_UTC"] = DateTime.UtcNow.ToString("u"),
                    ["PORTAL_URL"] = config[$"{NotificationEmailOptions.SectionName}:PortalUrl"] ?? "",
                    ["LANGUAGE"] = p.PreferredLanguage ?? "en"
                }, ct));
        }
        if (d.Sms && SmsReady)
        {
            var sms = scope.ServiceProvider.GetRequiredService<ISmsDeliveryProvider>();
            var text = SmsText(d);
            foreach (var number in people.Where(p => !string.IsNullOrWhiteSpace(p.PhoneNumber)).Select(p => new string(p.PhoneNumber!.Where(c => c == '+' || char.IsAsciiDigit(c)).ToArray())).Distinct())
                await TryAsync("SMS", () => sms.SendAsync(number, text, ct));
        }
    }

    public static string SmsText(DirectDelivery d)
    {
        var text = $"{d.SenderName}: {d.Subject}\n{d.Body}";
        return text.Length <= MaxSmsLength ? text : text[..(MaxSmsLength - 1)].TrimEnd() + "…";
    }

    /// <summary>One address that fails does not stop the others.</summary>
    private async Task TryAsync(string what, Func<Task> send)
    {
        try { await send(); }
        catch (Exception ex) when (ex is not OperationCanceledException) { logger.LogWarning(ex, "A message could not be sent by {Channel} to one person.", what); }
    }
}
