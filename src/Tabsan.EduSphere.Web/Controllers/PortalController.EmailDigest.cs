using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Tabsan.EduSphere.Application.Notifications;

namespace Tabsan.EduSphere.Web.Controllers;

/// <summary>Plan M19.6 — the email summary card on the Notifications page and its preview.</summary>
public partial class PortalController
{
    private static readonly JsonSerializerOptions DigestJson = new(JsonSerializerDefaults.Web);

    private async Task<EmailDigestDto?> LoadEmailDigestAsync(CancellationToken ct)
    {
        try
        {
            var raw = await _api.SendV1Async(HttpMethod.Get, "email-digest", null, ct);
            return raw.Ok && !string.IsNullOrWhiteSpace(raw.Body) ? JsonSerializer.Deserialize<EmailDigestDto>(raw.Body, DigestJson) : null;
        }
        catch { return null; }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveEmailSummary(string? frequency, int weeklyDay, int localHour, string? timeZone, bool alsoSingleEmails, CancellationToken ct)
    {
        if (!_api.IsConnected()) return RedirectToAction(nameof(Notifications));
        var raw = await _api.SendV1Async(HttpMethod.Put, "email-digest",
            new EmailDigestSaveRequest(frequency ?? "Off", weeklyDay, localHour, timeZone, alsoSingleEmails), ct);
        TempData["PortalMessage"] = raw.Ok
            ? (string.Equals(frequency, "Off", StringComparison.OrdinalIgnoreCase) ? "The email summary is off." : "Email summary saved.")
            : raw.Message ?? "The email summary could not be saved.";
        return Redirect(Url.Action(nameof(Notifications)) + "#email-summary");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SendEmailSummaryNow(CancellationToken ct)
    {
        if (!_api.IsConnected()) return RedirectToAction(nameof(Notifications));
        var raw = await _api.SendV1Async(HttpMethod.Post, "email-digest/send-now", null, ct);
        TempData["PortalMessage"] = raw.Ok ? "The summary was sent to your email." : raw.Message ?? "The summary could not be sent.";
        return Redirect(Url.Action(nameof(Notifications)) + "#email-summary");
    }

    [HttpGet]
    public async Task<IActionResult> EmailSummaryPreview(CancellationToken ct)
    {
        ViewData["Title"] = "Email summary preview";
        if (!_api.IsConnected()) return RedirectToAction(nameof(Notifications));
        EmailDigestPreview? preview = null;
        string? message = null;
        try
        {
            var raw = await _api.SendV1Async(HttpMethod.Get, "email-digest/preview", null, ct);
            if (raw.Ok && !string.IsNullOrWhiteSpace(raw.Body)) preview = JsonSerializer.Deserialize<EmailDigestPreview>(raw.Body, DigestJson);
            else message = raw.Message ?? "The preview could not be loaded.";
        }
        catch (Exception ex) { message = ex.Message; }
        ViewData["Message"] = message;
        return View(preview);
    }
}
