using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Tabsan.EduSphere.Application.Teams;
using Tabsan.EduSphere.Web.Models.Portal;
using Tabsan.EduSphere.Web.Services;

namespace Tabsan.EduSphere.Web.Controllers;

/// <summary>
/// Microsoft Teams link: the school's Teams connection, reading a Teams class's attendance (from Teams or the downloaded
/// attendance file) and matching people to students, classes held in Teams, linked channels and the saved Teams chat.
/// The API enforces licensing, roles, scope and enrolment.
/// </summary>
public partial class PortalController
{
    private static string TeamsImportSummary(ApiRaw raw)
    {
        var r = ReadLive<TeamsImportResultDto>(raw);
        if (r is null) return "Done.";
        var text = r.Attendees == 0 && r.Messages == 0
            ? "Nothing new was found in Teams."
            : $"Teams: {r.Attendees} people, {r.Matched} matched to students, {r.Messages} new chat messages saved.";
        if (r.MarksUpdated > 0) text += $" {r.MarksUpdated} attendance mark(s) corrected.";
        return r.Warning is null ? text : text + " " + r.Warning;
    }

    private IActionResult? RequireTeamsAdmin()
    {
        var identity = _api.GetSessionIdentity();
        return identity is null || !(identity.IsAdmin || identity.IsSuperAdmin) ? AccessDenied("Microsoft Teams is connected by Admin and SuperAdmin.") : null;
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Settings (Admin / SuperAdmin)
    // ═════════════════════════════════════════════════════════════════════════

    [HttpGet]
    public async Task<IActionResult> TeamsSettings(bool installationDefault, CancellationToken ct)
    {
        ViewData["Title"] = "Microsoft Teams";
        if (RequireTeamsAdmin() is { } denied) return denied;
        var identity = _api.GetSessionIdentity()!;
        var model = new TeamsSettingsPageModel
        {
            IsConnected = _api.IsConnected(), Message = TempData["PortalMessage"]?.ToString(),
            IsSuperAdmin = identity.IsSuperAdmin, InstallationDefault = installationDefault && identity.IsSuperAdmin
        };
        if (!model.IsConnected) return View(model);
        try
        {
            var raw = await _api.TeamsSendAsync(HttpMethod.Get, $"settings?installationDefault={(model.InstallationDefault ? "true" : "false")}", null, ct);
            if (IsLiveModuleOff(raw)) model.ModuleOff = true;
            else if (!raw.Ok) model.Message ??= raw.Message ?? "The settings could not be loaded.";
            else model.Settings = ReadLive<TeamsSettingsDto>(raw);
        }
        catch (Exception ex) { model.Message = ex.Message; }
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveTeamsSettings(bool isEnabled, string? directoryTenantId, string? clientId, string? secret, bool saveMeetingChats,
        bool syncChannels, bool installationDefault, CancellationToken ct)
    {
        if (RequireTeamsAdmin() is { } denied) return denied;
        Report(await _api.TeamsSendAsync(HttpMethod.Put, $"settings?installationDefault={(installationDefault ? "true" : "false")}",
            new SaveTeamsSettingsRequest(isEnabled, directoryTenantId, clientId, secret, saveMeetingChats, syncChannels), ct), "Microsoft Teams settings saved.");
        return RedirectToAction(nameof(TeamsSettings), new { installationDefault });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> TestTeamsSettings(bool installationDefault, CancellationToken ct)
    {
        if (RequireTeamsAdmin() is { } denied) return denied;
        var raw = await _api.TeamsSendAsync(HttpMethod.Post, $"settings/test?installationDefault={(installationDefault ? "true" : "false")}", null, ct);
        TempData["PortalMessage"] = raw.Message ?? (raw.Ok ? "Connected to Microsoft Teams." : "The test failed.");
        return RedirectToAction(nameof(TeamsSettings), new { installationDefault });
    }

    // ═════════════════════════════════════════════════════════════════════════
    // A class's Teams attendance
    // ═════════════════════════════════════════════════════════════════════════

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ImportTeamsAttendance(Guid sessionId, Guid offeringId, CancellationToken ct)
    {
        if (RequireGradingStaff() is { } denied) return denied;
        var raw = await _api.TeamsSendAsync(HttpMethod.Post, $"sessions/{sessionId}/import", null, ct);
        TempData["PortalMessage"] = raw.Ok ? TeamsImportSummary(raw) : raw.Message ?? "Teams could not be read.";
        return RedirectToAction(nameof(LiveSessionAttendance), new { id = sessionId, offeringId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(6L * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 6L * 1024 * 1024)]
    public async Task<IActionResult> UploadTeamsAttendance(Guid sessionId, Guid offeringId, IFormFile? file, CancellationToken ct)
    {
        if (RequireGradingStaff() is { } denied) return denied;
        if (file is null || file.Length == 0)
        {
            TempData["PortalMessage"] = "Choose the attendance file from Teams.";
            return RedirectToAction(nameof(LiveSessionAttendance), new { id = sessionId, offeringId });
        }
        using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer, ct);
        var raw = await _api.TeamsAttendanceFileAsync(sessionId, new UploadPart(Path.GetFileName(file.FileName), file.ContentType, buffer.ToArray()), ct);
        TempData["PortalMessage"] = raw.Ok ? TeamsImportSummary(raw) : raw.Message ?? "The file could not be read.";
        return RedirectToAction(nameof(LiveSessionAttendance), new { id = sessionId, offeringId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> MatchTeamsAttendee(Guid sessionId, Guid offeringId, string? key, Guid studentProfileId, CancellationToken ct)
    {
        if (RequireGradingStaff() is { } denied) return denied;
        if (string.IsNullOrWhiteSpace(key) || studentProfileId == Guid.Empty) TempData["PortalMessage"] = "Choose the student.";
        else
        {
            var raw = await _api.TeamsSendAsync(HttpMethod.Post, $"sessions/{sessionId}/match", new MatchTeamsAttendeeRequest(key, studentProfileId), ct);
            Report(raw, "Matched. This Teams account is remembered for later classes.");
        }
        return RedirectToAction(nameof(LiveSessionAttendance), new { id = sessionId, offeringId });
    }

    /// <summary>Adds a class that was held in Teams so its attendance and chat can be read.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddTeamsMeeting(Guid offeringId, string? url, string? title, string? startsAt, int durationMinutes, bool markAttendance,
        int minimumMinutes, CancellationToken ct)
    {
        if (RequireGradingStaff() is { } denied) return denied;
        if (UtcInput(startsAt) is not { } start) { TempData["PortalMessage"] = "Choose the start date and time."; return RedirectToAction(nameof(LiveClasses), new { offeringId }); }
        var raw = await _api.TeamsSendAsync(HttpMethod.Post, $"offerings/{offeringId}/meetings",
            new AddTeamsMeetingRequest(url ?? string.Empty, title ?? string.Empty, start, durationMinutes, markAttendance, minimumMinutes), ct);
        if (!raw.Ok) { TempData["PortalMessage"] = raw.Message ?? "The Teams class could not be added."; return RedirectToAction(nameof(LiveClasses), new { offeringId }); }
        using var doc = JsonDocument.Parse(raw.Body);
        var sessionId = doc.RootElement.GetProperty("sessionId").GetGuid();
        var message = doc.RootElement.TryGetProperty("message", out var m) && m.ValueKind == JsonValueKind.String ? m.GetString() : null;
        var import = doc.RootElement.TryGetProperty("import", out var i) && i.ValueKind == JsonValueKind.Object ? i.Deserialize<TeamsImportResultDto>(LiveJson) : null;
        TempData["PortalMessage"] = "Teams class added. " + (import is not null
            ? TeamsImportSummary(new ApiRaw(200, JsonSerializer.Serialize(import, LiveJson)))
            : message ?? "");
        return RedirectToAction(nameof(LiveSessionAttendance), new { id = sessionId, offeringId });
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Saved Teams chat
    // ═════════════════════════════════════════════════════════════════════════

    [HttpGet]
    public async Task<IActionResult> TeamsChat(Guid? offeringId, Guid? sessionId, Guid? channelId, string? search, int page, CancellationToken ct)
    {
        ViewData["Title"] = "Teams chat";
        var model = new TeamsChatPageModel
        {
            IsConnected = _api.IsConnected(), Message = TempData["PortalMessage"]?.ToString(), IsStaff = IsStaffUser(),
            SessionId = sessionId, ChannelId = channelId, Search = string.IsNullOrWhiteSpace(search) ? null : search.Trim()
        };
        if (!model.IsConnected) return View(model);
        try
        {
            var offerings = model.IsStaff ? await OutcomeOfferingsAsync(ct) : await _api.GetMyOfferingsAsync(ct);
            model.Offerings = offerings.Select(o => (o.Id, o.Name)).ToList();
            model.OfferingId = offeringId ?? model.Offerings.FirstOrDefault().Id;
            if (model.OfferingId != Guid.Empty)
            {
                if (!model.Offerings.Any(o => o.Id == model.OfferingId)) model.Offerings.Insert(0, (model.OfferingId, "Selected course"));
                var query = $"offerings/{model.OfferingId}/messages?page={Math.Max(1, page)}"
                    + (sessionId is { } s ? $"&sessionId={s}" : "") + (channelId is { } c ? $"&channelId={c}" : "")
                    + (model.Search is { } q ? "&search=" + Uri.EscapeDataString(q) : "");
                var raw = await _api.TeamsSendAsync(HttpMethod.Get, query, null, ct);
                if (IsLiveModuleOff(raw)) model.ModuleOff = true;
                else if (!raw.Ok) model.Message ??= raw.Message ?? "The saved Teams chat could not be loaded.";
                else model.Archive = ReadLive<TeamsArchiveDto>(raw);
            }
        }
        catch (Exception ex) { model.Message = ex.Message; }
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddTeamsChannel(Guid offeringId, string? url, CancellationToken ct)
    {
        if (RequireGradingStaff() is { } denied) return denied;
        var raw = await _api.TeamsSendAsync(HttpMethod.Post, $"offerings/{offeringId}/channels", new AddTeamsChannelRequest(url ?? string.Empty), ct);
        var dto = ReadLive<TeamsChannelDto>(raw);
        Report(raw, dto?.LastError is { } error ? "Channel linked, but it could not be read yet: " + error
            : dto?.LastSyncedAt is null ? "Channel linked. Its messages are copied once Microsoft Teams is connected." : $"Channel linked; {dto.Messages} message(s) saved.");
        return RedirectToAction(nameof(TeamsChat), new { offeringId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SyncTeamsChannel(Guid linkId, Guid offeringId, CancellationToken ct)
    {
        if (RequireGradingStaff() is { } denied) return denied;
        var raw = await _api.TeamsSendAsync(HttpMethod.Post, $"channels/{linkId}/sync", null, ct);
        var added = 0;
        if (raw.Ok) { using var doc = JsonDocument.Parse(raw.Body); added = doc.RootElement.GetProperty("added").GetInt32(); }
        Report(raw, $"Channel read; {added} new message(s) saved.");
        return RedirectToAction(nameof(TeamsChat), new { offeringId, channelId = linkId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveTeamsChannel(Guid linkId, Guid offeringId, CancellationToken ct)
    {
        if (RequireGradingStaff() is { } denied) return denied;
        Report(await _api.TeamsSendAsync(HttpMethod.Delete, $"channels/{linkId}", null, ct), "Channel unlinked. Messages already saved are kept.");
        return RedirectToAction(nameof(TeamsChat), new { offeringId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> HideTeamsMessage(Guid messageId, Guid offeringId, bool hidden, string? returnUrl, CancellationToken ct)
    {
        if (RequireGradingStaff() is { } denied) return denied;
        Report(await _api.TeamsSendAsync(HttpMethod.Post, $"messages/{messageId}/hide?hidden={(hidden ? "true" : "false")}", null, ct),
            hidden ? "Message hidden from students." : "Message shown again.");
        return Url.IsLocalUrl(returnUrl) ? Redirect(returnUrl!) : RedirectToAction(nameof(TeamsChat), new { offeringId });
    }
}
