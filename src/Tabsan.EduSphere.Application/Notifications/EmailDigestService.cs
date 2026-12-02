using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Tabsan.EduSphere.Application.Interfaces;
using Tabsan.EduSphere.Domain.Notifications;

namespace Tabsan.EduSphere.Application.Notifications;

/// <summary>
/// Plan M19.6: email summaries of unread notifications.
/// <list type="bullet">
///   <item>Each person chooses Off, Daily or Weekly (day), the hour in their own time zone, and whether single notification emails still come.</item>
///   <item>A summary lists the notifications received since the last one that are still unread, grouped by kind, and is skipped when there is nothing new.</item>
///   <item>A failed send is kept: the same notifications are tried again next time.</item>
///   <item>Every email has a signed link that stops the summaries without signing in.</item>
/// </list>
/// </summary>
public sealed class EmailDigestService
{
    public const int MaxTitleChars = 160;
    public const int MaxBodyChars = 280;
    private const int BatchSize = 200;

    private readonly IEmailDigestStore _store;
    private readonly IEmailSender? _email;
    private readonly EmailDigestOptions _options;
    private readonly string _portalBase;
    private readonly byte[] _key;
    private readonly ILogger<EmailDigestService>? _logger;

    public EmailDigestService(IEmailDigestStore store, IOptions<EmailDigestOptions> options, IEmailSender? email = null,
        IOptions<NotificationEmailOptions>? notificationEmail = null, ILogger<EmailDigestService>? logger = null)
    {
        _store = store;
        _email = email;
        _options = options.Value;
        _logger = logger;
        _portalBase = PortalBase(_options.PortalBaseUrl, notificationEmail?.Value.PortalUrl);
        _key = SHA256.HashData(Encoding.UTF8.GetBytes("edusphere-digest-stop:" + (_options.SigningKey ?? string.Empty)));
    }

    public bool Available => _options.Enabled && _email is not null;

    // ── The person's own setting ─────────────────────────────────────────────

    public async Task<EmailDigestDto> GetAsync(Guid userId, DateTime now, CancellationToken ct = default)
    {
        var setting = await _store.GetAsync(userId, ct);
        var person = await _store.PersonAsync(userId, ct);
        var after = setting?.IsOn == true ? setting.CoveredUpTo : now.AddDays(-7);
        var waiting = await _store.CountUnreadAsync(userId, after, now, ct);
        return ToDto(setting, person, waiting);
    }

    public async Task<(EmailDigestDto? Value, string? Error)> SaveAsync(Guid userId, EmailDigestSaveRequest request, DateTime now, CancellationToken ct = default)
    {
        if (!Enum.TryParse<DigestFrequency>(request.Frequency ?? string.Empty, true, out var frequency) || !Enum.IsDefined(frequency))
            return (null, "Choose how often: off, daily or weekly.");
        if (request.WeeklyDay is < 0 or > 6) return (null, "Choose a day of the week.");
        if (request.LocalHour is < 0 or > 23) return (null, "Choose an hour from 0 to 23.");
        if (frequency != DigestFrequency.Off)
        {
            if (!Available) return (null, "Email summaries are not available on this server.");
            var person = await _store.PersonAsync(userId, ct);
            if (person is null || string.IsNullOrWhiteSpace(person.Email))
                return (null, "Your account has no email address. Ask the school office to add one.");
        }

        var setting = await _store.GetAsync(userId, ct);
        if (setting is null)
        {
            if (frequency == DigestFrequency.Off) return (await GetAsync(userId, now, ct), null);
            setting = new EmailDigestSetting(userId, now);
            _store.Add(setting);
        }
        setting.Change(frequency, (DayOfWeek)request.WeeklyDay, request.LocalHour, request.TimeZoneId, request.AlsoSingleEmails, now);
        await _store.SaveAsync(ct);
        return (await GetAsync(userId, now, ct), null);
    }

    /// <summary>What the next summary would say if it went out now (or, while off, the unread notifications of the last 7 days).</summary>
    public async Task<EmailDigestPreview> PreviewAsync(Guid userId, DateTime now, CancellationToken ct = default)
    {
        var setting = await _store.GetAsync(userId, ct);
        var person = await _store.PersonAsync(userId, ct) ?? new DigestPerson(userId, null, "", true);
        var after = setting?.IsOn == true ? setting.CoveredUpTo : now.AddDays(-7);
        var items = await _store.UnreadAsync(userId, after, now, Math.Max(1, _options.MaxItems), ct);
        var total = await _store.CountUnreadAsync(userId, after, now, ct);
        var zone = EmailDigestSetting.Zone(setting?.TimeZoneId);
        var weekly = setting?.Frequency == DigestFrequency.Weekly;
        return new EmailDigestPreview(Subject(total, weekly), BuildHtml(person, items, total, weekly, zone), total);
    }

    /// <summary>Sends the summary now (the summary must be on; at most once in <see cref="EmailDigestOptions.SendNowMinutes"/> minutes).</summary>
    public async Task<(int Sent, string? Error)> SendNowAsync(Guid userId, DateTime now, CancellationToken ct = default)
    {
        if (!Available) return (0, "Email summaries are not available on this server.");
        var setting = await _store.GetAsync(userId, ct);
        if (setting is null || !setting.IsOn) return (0, "Turn the email summary on first.");
        if (setting.LastSentAt is { } last && last > now.AddMinutes(-Math.Max(1, _options.SendNowMinutes)))
            return (0, "A summary was sent a few minutes ago. Try again later.");
        var (count, error) = await SendOneAsync(setting, now, ct);
        await _store.SaveAsync(ct);
        return error is null ? (count, count == 0 ? "There is nothing new since the last summary." : null) : (0, error);
    }

    /// <summary>The "stop these emails" link: turns the summary off when the signature matches. Returns false when it does not.</summary>
    public async Task<bool> StopAsync(Guid userId, string? token, DateTime now, CancellationToken ct = default)
    {
        if (userId == Guid.Empty || string.IsNullOrWhiteSpace(token)) return false;
        var expected = Encoding.ASCII.GetBytes(StopToken(userId));
        var given = Encoding.ASCII.GetBytes(token.Trim());
        if (!CryptographicOperations.FixedTimeEquals(expected, given)) return false;
        var setting = await _store.GetAsync(userId, ct);
        if (setting is { IsOn: true })
        {
            setting.Change(DigestFrequency.Off, setting.WeeklyDay, setting.LocalHour, setting.TimeZoneId, setting.AlsoSingleEmails, now);
            await _store.SaveAsync(ct);
        }
        return true;
    }

    public string StopToken(Guid userId)
        => Convert.ToBase64String(HMACSHA256.HashData(_key, userId.ToByteArray())).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    // ── The background run ───────────────────────────────────────────────────

    /// <summary>Sends every summary that is due. Returns how many emails went out.</summary>
    public async Task<int> RunAsync(DateTime now, CancellationToken ct = default)
    {
        if (!Available) return 0;
        var due = await _store.DueAsync(now, BatchSize, ct);
        var sent = 0;
        foreach (var setting in due)
        {
            ct.ThrowIfCancellationRequested();
            var (count, _) = await SendOneAsync(setting, now, ct);
            if (count > 0) sent++;
            await _store.SaveAsync(ct);
        }
        return sent;
    }

    private async Task<(int Count, string? Error)> SendOneAsync(EmailDigestSetting setting, DateTime now, CancellationToken ct)
    {
        var person = await _store.PersonAsync(setting.UserId, ct);
        if (person is null || !person.IsActive || string.IsNullOrWhiteSpace(person.Email))
        {
            setting.Sent(0, now, now);
            return (0, null);
        }
        var total = await _store.CountUnreadAsync(setting.UserId, setting.CoveredUpTo, now, ct);
        if (total == 0)
        {
            setting.Sent(0, now, now);
            return (0, null);
        }
        var items = await _store.UnreadAsync(setting.UserId, setting.CoveredUpTo, now, Math.Max(1, _options.MaxItems), ct);
        var weekly = setting.Frequency == DigestFrequency.Weekly;
        var zone = EmailDigestSetting.Zone(setting.TimeZoneId);
        try
        {
            await _email!.SendAsync(person.Email!, Subject(total, weekly), BuildHtml(person, items, total, weekly, zone), ct);
            setting.Sent(total, now, now);
            return (total, null);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger?.LogWarning(ex, "Email summary for {UserId} could not be sent.", setting.UserId);
            setting.Failed("The email could not be sent: " + ex.Message, now);
            return (0, "The email could not be sent. The school's email server may not be set up.");
        }
    }

    // ── The email ────────────────────────────────────────────────────────────

    public static string Subject(int count, bool weekly)
        => (weekly ? "Your weekly EduSphere summary: " : "Your EduSphere summary: ")
           + (count == 1 ? "1 new notification" : $"{count} new notifications");

    /// <summary>The summary's HTML. Everything from the notifications is encoded.</summary>
    public string BuildHtml(DigestPerson person, IReadOnlyList<DigestItem> items, int total, bool weekly, TimeZoneInfo zone)
    {
        static string E(string? s) => WebUtility.HtmlEncode(s ?? string.Empty);
        var sb = new StringBuilder();
        sb.Append("<!DOCTYPE html><html><body style=\"margin:0;padding:0;background:#f4f6f8;font-family:Segoe UI,Arial,sans-serif;color:#1f2937\">");
        sb.Append("<div style=\"max-width:640px;margin:0 auto;padding:24px\">");
        sb.Append("<div style=\"background:#1d4ed8;color:#fff;padding:16px 20px;border-radius:8px 8px 0 0\"><div style=\"font-size:18px;font-weight:600\">Tabsan EduSphere</div>");
        sb.Append("<div style=\"font-size:14px;opacity:.9\">").Append(weekly ? "Your weekly summary" : "Your daily summary").Append("</div></div>");
        sb.Append("<div style=\"background:#fff;padding:20px;border-radius:0 0 8px 8px\">");
        var name = string.IsNullOrWhiteSpace(person.Name) ? "" : " " + E(person.Name.Trim());
        sb.Append("<p style=\"margin:0 0 12px\">Hello").Append(name).Append(",</p>");
        sb.Append("<p style=\"margin:0 0 16px\">")
          .Append(total == 1 ? "You have 1 notification you have not read yet." : $"You have {total} notifications you have not read yet.")
          .Append("</p>");

        if (items.Count == 0)
            sb.Append("<p style=\"color:#6b7280\">Nothing new.</p>");

        foreach (var group in items.GroupBy(i => i.Type).OrderBy(g => g.Min(i => Order(i.Type))).ThenByDescending(g => g.Max(i => i.CreatedAt)))
        {
            var (label, page) = PushNotificationService.Describe(group.Key);
            var path = PagesEveryoneOpens.Contains(group.Key) ? page : "/Portal/Notifications";
            sb.Append("<h2 style=\"font-size:15px;margin:18px 0 8px;color:#1d4ed8\">").Append(E(label)).Append(" (").Append(group.Count()).Append(")</h2>");
            foreach (var item in group.OrderByDescending(i => i.CreatedAt))
            {
                var when = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(item.CreatedAt, DateTimeKind.Utc), zone);
                sb.Append("<div style=\"border-left:3px solid #c7d2fe;padding:4px 0 4px 10px;margin:0 0 10px\">");
                sb.Append("<div style=\"font-weight:600\">").Append(E(Cut(item.Title, MaxTitleChars))).Append("</div>");
                if (!string.IsNullOrWhiteSpace(item.Body))
                    sb.Append("<div style=\"font-size:14px;color:#374151\">").Append(E(Cut(item.Body, MaxBodyChars))).Append("</div>");
                sb.Append("<div style=\"font-size:12px;color:#6b7280\">").Append(E(when.ToString("ddd d MMM, HH:mm", CultureInfo.InvariantCulture)));
                if (_portalBase.Length > 0)
                    sb.Append(" · <a style=\"color:#1d4ed8\" href=\"").Append(E(_portalBase + path)).Append("\">Open</a>");
                sb.Append("</div></div>");
            }
        }
        if (total > items.Count)
            sb.Append("<p style=\"color:#6b7280\">… and ").Append(total - items.Count).Append(" more.</p>");

        if (_portalBase.Length > 0)
        {
            sb.Append("<p style=\"margin:20px 0\"><a style=\"background:#1d4ed8;color:#fff;padding:10px 16px;border-radius:6px;text-decoration:none\" href=\"")
              .Append(E(_portalBase + "/Portal/Notifications")).Append("\">Open your notifications</a></p>");
        }
        sb.Append("<hr style=\"border:none;border-top:1px solid #e5e7eb;margin:20px 0 12px\">");
        sb.Append("<p style=\"font-size:12px;color:#6b7280;margin:0\">You get this email because you turned on the email summary in EduSphere. ");
        if (_portalBase.Length > 0)
        {
            sb.Append("<a style=\"color:#6b7280\" href=\"").Append(E(_portalBase + "/Portal/Notifications")).Append("\">Change when it comes</a> or ");
            sb.Append("<a style=\"color:#6b7280\" href=\"").Append(E($"{_portalBase}/email-summary/stop?u={person.UserId:N}&t={StopToken(person.UserId)}")).Append("\">stop these emails</a>.");
        }
        sb.Append("</p></div></div></body></html>");
        return sb.ToString();
    }

    /// <summary>Kinds whose page every role can open; the others link to the inbox (Medical Records and Excursions are staff pages, for example).</summary>
    private static readonly HashSet<NotificationType> PagesEveryoneOpens =
        [NotificationType.Message, NotificationType.SchoolNews, NotificationType.DueReminder, NotificationType.Announcement];

    private static int Order(NotificationType type) => type switch
    {
        NotificationType.Health => 0,
        NotificationType.Pastoral => 1,
        NotificationType.AttendanceAlert => 2,
        NotificationType.Message => 3,
        NotificationType.Excursions => 4,
        NotificationType.DueReminder => 5,
        NotificationType.Classes or NotificationType.Sports or NotificationType.Facilities => 5,
        NotificationType.Assignment => 6,
        NotificationType.Result or NotificationType.Reports => 7,
        _ => 10
    };

    private static string Cut(string text, int max)
    {
        var t = text.Trim();
        return t.Length <= max ? t : t[..(max - 1)].TrimEnd() + "…";
    }

    private EmailDigestDto ToDto(EmailDigestSetting? s, DigestPerson? person, int waiting)
    {
        var email = person?.Email;
        return new EmailDigestDto(
            Available,
            (s?.Frequency ?? DigestFrequency.Off).ToString(),
            (int)(s?.WeeklyDay ?? DayOfWeek.Friday),
            s?.LocalHour ?? 17,
            s?.TimeZoneId ?? "UTC",
            s?.AlsoSingleEmails ?? false,
            s?.NextDueAt,
            s?.LastSentAt,
            s?.LastSentCount ?? 0,
            s?.LastError,
            !string.IsNullOrWhiteSpace(email),
            Hint(email),
            waiting);
    }

    /// <summary>"a••••@example.com": enough to recognise the address.</summary>
    public static string? Hint(string? email)
    {
        if (string.IsNullOrWhiteSpace(email)) return null;
        var at = email.IndexOf('@');
        if (at <= 0) return "••••";
        return email[0] + "••••" + email[at..];
    }

    private static string PortalBase(string? configured, string? notificationPortalUrl)
    {
        foreach (var candidate in new[] { configured, notificationPortalUrl })
        {
            if (string.IsNullOrWhiteSpace(candidate)) continue;
            if (Uri.TryCreate(candidate.Trim(), UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp))
                return uri.GetLeftPart(UriPartial.Authority) + (candidate == configured ? uri.AbsolutePath.TrimEnd('/') : string.Empty);
        }
        return string.Empty;
    }
}
