using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Tabsan.EduSphere.Application.Attendance;
using Tabsan.EduSphere.Web.Models.Portal;

namespace Tabsan.EduSphere.Web.Controllers;

/// <summary>Absence explanations: staff see the absences families were told about and accept their explanations or not.</summary>
public partial class PortalController
{
    private static readonly JsonSerializerOptions AbsenceJson = new(JsonSerializerDefaults.Web);

    [HttpGet]
    public async Task<IActionResult> Absences(string? status, CancellationToken ct)
    {
        ViewData["Title"] = "Absence explanations";
        var model = new AbsencesPageModel { IsConnected = _api.IsConnected(), Status = status, Message = TempData["PortalMessage"]?.ToString() };
        if (!model.IsConnected) return View(model);
        try
        {
            var raw = await _api.SendV1Async(HttpMethod.Get, "absences" + (string.IsNullOrWhiteSpace(status) ? "" : "?status=" + Uri.EscapeDataString(status)), null, ct);
            if (raw.Ok && !string.IsNullOrWhiteSpace(raw.Body)) model.Notices = JsonSerializer.Deserialize<List<AbsenceNoticeDto>>(raw.Body, AbsenceJson) ?? [];
            else model.Message ??= raw.Message ?? "Absences could not be loaded.";
        }
        catch (Exception ex) { model.Message ??= ex.Message; }
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ReviewAbsence(Guid id, bool accept, string? note, string? status, CancellationToken ct)
    {
        var raw = await _api.SendV1Async(HttpMethod.Post, $"absences/{id}/review", new ReviewAbsenceRequest(accept, note), ct);
        TempData["PortalMessage"] = raw.Ok
            ? (accept ? "Explanation accepted: the day's absences now count as excused." : "Marked as not accepted.")
            : raw.Message ?? "The decision could not be saved.";
        return RedirectToAction(nameof(Absences), new { status });
    }
}
