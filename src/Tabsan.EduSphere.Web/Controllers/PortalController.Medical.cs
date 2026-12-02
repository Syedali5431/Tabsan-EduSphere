using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Tabsan.EduSphere.Application.Medical;
using Tabsan.EduSphere.Web.Models.Portal;

namespace Tabsan.EduSphere.Web.Controllers;

/// <summary>Medical records (admins) and medical alerts (teachers and admins).</summary>
public partial class PortalController
{
    private static readonly JsonSerializerOptions MedicalJson = new(JsonSerializerDefaults.Web);

    [HttpGet]
    public async Task<IActionResult> MedicalRecords(string? q, Guid? student, CancellationToken ct)
    {
        ViewData["Title"] = "Medical records";
        var model = new MedicalRecordsPageModel { IsConnected = _api.IsConnected(), Query = q, Message = TempData["PortalMessage"]?.ToString() };
        if (!model.IsConnected) return View(model);
        try
        {
            var raw = await _api.SendV1Async(HttpMethod.Get, "medical" + (string.IsNullOrWhiteSpace(q) ? "" : "?q=" + Uri.EscapeDataString(q.Trim())), null, ct);
            if (raw.Ok && !string.IsNullOrWhiteSpace(raw.Body)) model.Overview = JsonSerializer.Deserialize<MedicalOverviewDto>(raw.Body, MedicalJson);
            else model.Message ??= raw.Message ?? "Medical records could not be loaded.";
            if (student is { } id)
            {
                var rec = await _api.SendV1Async(HttpMethod.Get, $"medical/students/{id}", null, ct);
                if (rec.Ok && !string.IsNullOrWhiteSpace(rec.Body)) model.Record = JsonSerializer.Deserialize<MedicalRecordDto>(rec.Body, MedicalJson);
                else model.Message ??= rec.Message ?? "The record could not be loaded.";
            }
        }
        catch (Exception ex) { model.Message ??= ex.Message; }
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> MedicalAlerts(CancellationToken ct)
    {
        ViewData["Title"] = "Medical alerts";
        var model = new MedicalAlertsPageModel { IsConnected = _api.IsConnected() };
        if (!model.IsConnected) return View(model);
        try
        {
            var raw = await _api.SendV1Async(HttpMethod.Get, "medical/alerts", null, ct);
            if (raw.Ok && !string.IsNullOrWhiteSpace(raw.Body)) model.Alerts = JsonSerializer.Deserialize<List<MedicalAlertDto>>(raw.Body, MedicalJson) ?? [];
            else model.Message = raw.Message ?? "Medical alerts could not be loaded.";
        }
        catch (Exception ex) { model.Message = ex.Message; }
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveMedicalProfile(Guid student, string? doctorName, string? doctorPhone, string? notes, CancellationToken ct)
        => await MedicalDone(await _api.SendV1Async(HttpMethod.Put, $"medical/students/{student}/profile", new SaveMedicalProfileRequest(doctorName, doctorPhone, notes), ct),
            student, "Doctor and notes saved.");

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveMedicalCondition(Guid student, Guid? id, string? kind, string? name, string? severity, string? symptoms, string? carePlan, string? notes, CancellationToken ct)
    {
        var body = new SaveConditionRequest(kind, name, severity, symptoms, carePlan, notes);
        var raw = id is { } existing
            ? await _api.SendV1Async(HttpMethod.Put, $"medical/students/{student}/conditions/{existing}", body, ct)
            : await _api.SendV1Async(HttpMethod.Post, $"medical/students/{student}/conditions", body, ct);
        return await MedicalDone(raw, student, id is null ? "Added to the record." : "Saved.");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveMedicalCondition(Guid student, Guid id, CancellationToken ct)
        => await MedicalDone(await _api.SendV1Async(HttpMethod.Delete, $"medical/students/{student}/conditions/{id}", null, ct), student, "Removed from the record.");

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveMedication(Guid student, Guid? id, string? name, string? dosage, string? instructions, bool heldAtSchool, DateTime? expiresOn, CancellationToken ct)
    {
        var body = new SaveMedicationRequest(name, dosage, instructions, heldAtSchool, expiresOn);
        var raw = id is { } existing
            ? await _api.SendV1Async(HttpMethod.Put, $"medical/students/{student}/medications/{existing}", body, ct)
            : await _api.SendV1Async(HttpMethod.Post, $"medical/students/{student}/medications", body, ct);
        return await MedicalDone(raw, student, id is null ? "Medicine added." : "Saved.");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveMedication(Guid student, Guid id, CancellationToken ct)
        => await MedicalDone(await _api.SendV1Async(HttpMethod.Delete, $"medical/students/{student}/medications/{id}", null, ct), student, "Medicine removed.");

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CheckMedicalEntry(Guid student, Guid id, CancellationToken ct)
        => await MedicalDone(await _api.SendV1Async(HttpMethod.Post, $"medical/students/{student}/check/{id}", null, ct), student, "Marked as checked.");

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RecordSickBayVisit(Guid student, string? visitedAt, string? complaint, string? treatment, string? outcome, CancellationToken ct)
    {
        // The page turns the picker's local time into UTC (community.js); the API keeps UTC.
        var raw = await _api.SendV1Async(HttpMethod.Post, $"medical/students/{student}/visits",
            new RecordSickBayRequest(CommunityFormat.Parse(visitedAt), complaint, treatment, outcome), ct);
        return await MedicalDone(raw, student, "Visit recorded. The family has been told.");
    }

    private Task<IActionResult> MedicalDone(Tabsan.EduSphere.Web.Services.ApiRaw raw, Guid student, string ok)
    {
        TempData["PortalMessage"] = raw.Ok ? ok : raw.Message ?? "That could not be saved.";
        return Task.FromResult<IActionResult>(RedirectToAction(nameof(MedicalRecords), new { student }));
    }
}
