using Microsoft.AspNetCore.Mvc;
using Tabsan.EduSphere.Application.Messaging;
using Tabsan.EduSphere.Web.Models.Portal;

namespace Tabsan.EduSphere.Web.Controllers;

/// <summary>
/// Message safeguarding: anyone reports a message from the conversation; the school's admins review reported and flagged
/// messages, hide a message, pause someone's messaging and set the school's watch words. The API decides who sees what.
/// </summary>
public partial class PortalController
{
    /// <summary>Reports someone else's message to the school.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ReportMessage(Guid id, Guid messageId, string? reason, string? note, CancellationToken ct)
    {
        var raw = await _api.MessagesSendAsync(HttpMethod.Post, $"conversations/{id}/messages/{messageId}/report", new ReportMessageRequest(reason, note), ct);
        TempData["PortalMessage"] = raw.Ok ? "Thank you. The school will look at the message." : raw.Message ?? "The message could not be reported.";
        return RedirectToAction(nameof(MessageThread), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> MessageSafeguarding(bool closed, int page, CancellationToken ct)
    {
        ViewData["Title"] = "Message safeguarding";
        var model = new MessageSafeguardingPageModel { IsConnected = _api.IsConnected(), Closed = closed, Page = Math.Max(0, page), Message = TempData["PortalMessage"]?.ToString() };
        if (!model.IsConnected) return View(model);
        try
        {
            var queue = await _api.MessagesSendAsync(HttpMethod.Get, $"safeguarding/reports?closed={(closed ? "true" : "false")}&page={model.Page}", null, ct);
            if (queue.Ok) model.Queue = ReadMessages<SafeguardingQueueDto>(queue);
            else model.Message ??= queue.Message ?? "The reports could not be loaded.";
            model.Settings = ReadMessages<MessagingSettingsDto>(await _api.MessagesSendAsync(HttpMethod.Get, "safeguarding/settings", null, ct));
        }
        catch (Exception ex) { model.Message ??= ex.Message; }
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> MessageReport(Guid id, CancellationToken ct)
    {
        ViewData["Title"] = "Message safeguarding";
        var model = new MessageReportPageModel { IsConnected = _api.IsConnected(), Message = TempData["PortalMessage"]?.ToString() };
        if (!model.IsConnected) return View(model);
        try
        {
            var raw = await _api.MessagesSendAsync(HttpMethod.Get, $"safeguarding/reports/{id}", null, ct);
            if (raw.Status == 404) { TempData["PortalMessage"] = "Report not found."; return RedirectToAction(nameof(MessageSafeguarding)); }
            if (raw.Ok) model.Report = ReadMessages<MessageReportDto>(raw);
            else model.Message ??= raw.Message ?? "The report could not be loaded.";
        }
        catch (Exception ex) { model.Message ??= ex.Message; }
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ReviewMessageReport(Guid id, string? outcome, string? note, bool hideMessage, int pauseDays, CancellationToken ct)
    {
        var raw = await _api.MessagesSendAsync(HttpMethod.Post, $"safeguarding/reports/{id}/review", new ReviewMessageReportRequest(outcome, note, hideMessage, pauseDays), ct);
        if (raw.Ok)
        {
            TempData["PortalMessage"] = "The report is closed.";
            return RedirectToAction(nameof(MessageSafeguarding));
        }
        TempData["PortalMessage"] = raw.Message ?? "The review could not be saved.";
        return RedirectToAction(nameof(MessageReport), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> LiftMessagingPause(Guid id, CancellationToken ct)
    {
        var raw = await _api.MessagesSendAsync(HttpMethod.Post, $"safeguarding/pauses/{id}/lift", null, ct);
        TempData["PortalMessage"] = raw.Ok ? "They can send messages again." : raw.Message ?? "The change could not be saved.";
        return Redirect(Url.Action(nameof(MessageSafeguarding))! + "#paused");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveMessagingSettings(string? watchWords, bool studentsMayStart, CancellationToken ct)
    {
        var raw = await _api.MessagesSendAsync(HttpMethod.Put, "safeguarding/settings", new SaveMessagingSettingsRequest(watchWords, studentsMayStart), ct);
        TempData["PortalMessage"] = raw.Ok ? "The message settings are saved." : raw.Message ?? "The settings could not be saved.";
        return Redirect(Url.Action(nameof(MessageSafeguarding))! + "#settings");
    }
}
