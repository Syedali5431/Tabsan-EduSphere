using System.Globalization;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Tabsan.EduSphere.Application.Community;
using Tabsan.EduSphere.Web.Models.Portal;

namespace Tabsan.EduSphere.Web.Controllers;

/// <summary>Excursions: planning, approval steps, families' consent and payments, and the roll on the day.</summary>
public partial class PortalController
{
    private static readonly JsonSerializerOptions ExcursionJson = new(JsonSerializerDefaults.Web);

    [HttpGet]
    public async Task<IActionResult> Excursions(Guid? id, bool plan, CancellationToken ct)
    {
        ViewData["Title"] = "Excursions";
        var model = new ExcursionsPageModel { IsConnected = _api.IsConnected(), Planning = plan, Message = TempData["PortalMessage"]?.ToString() };
        if (!model.IsConnected) return View(model);
        try
        {
            var steps = await _api.SendV1Async(HttpMethod.Get, "excursions/steps", null, ct);
            if (steps.Ok) model.Steps = JsonSerializer.Deserialize<List<string>>(steps.Body, ExcursionJson) ?? [];
            if (id is { } one)
            {
                var raw = await _api.SendV1Async(HttpMethod.Get, $"excursions/{one}", null, ct);
                if (raw.Ok) model.Excursion = JsonSerializer.Deserialize<ExcursionTrackingDto>(raw.Body, ExcursionJson);
                else model.Message ??= raw.Message ?? "The excursion could not be loaded.";
            }
            else
            {
                var raw = await _api.SendV1Async(HttpMethod.Get, "excursions", null, ct);
                if (raw.Ok) model.Excursions = JsonSerializer.Deserialize<List<ExcursionDto>>(raw.Body, ExcursionJson) ?? [];
                else model.Message ??= raw.Message ?? "Excursions could not be loaded.";
                if (plan)
                {
                    var options = await _api.SendV1Async(HttpMethod.Get, "excursions/event-options", null, ct);
                    if (options.Ok) model.EventOptions = JsonSerializer.Deserialize<List<ExcursionEventOptionDto>>(options.Body, ExcursionJson) ?? [];
                }
            }
        }
        catch (Exception ex) { model.Message ??= ex.Message; }
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveExcursion(Guid? id, Guid eventId, string? purpose, string? riskAssessment, string? transport, string? supervision,
        decimal cost, DateTime? paymentDueAt, string? consentText, CancellationToken ct)
    {
        var body = new SaveExcursionRequest(eventId, purpose, riskAssessment, transport, supervision, cost, paymentDueAt?.Date.AddHours(23).AddMinutes(59), consentText);
        var raw = id is { } existing
            ? await _api.SendV1Async(HttpMethod.Put, $"excursions/{existing}", body, ct)
            : await _api.SendV1Async(HttpMethod.Post, "excursions", body, ct);
        if (!raw.Ok)
        {
            TempData["PortalMessage"] = raw.Message ?? "The excursion could not be saved.";
            return id is null ? RedirectToAction(nameof(Excursions), new { plan = true }) : RedirectToAction(nameof(Excursions), new { id });
        }
        var saved = JsonSerializer.Deserialize<ExcursionTrackingDto>(raw.Body, ExcursionJson);
        TempData["PortalMessage"] = "Excursion saved. Send it for approval when the plan and risk assessment are ready.";
        return RedirectToAction(nameof(Excursions), new { id = saved?.Excursion.Id ?? id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitExcursion(Guid id, CancellationToken ct)
        => ExcursionDone(await _api.SendV1Async(HttpMethod.Post, $"excursions/{id}/submit", null, ct), id, "Sent for approval. The approvers have been told.");

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DecideExcursion(Guid id, bool approve, string? note, CancellationToken ct)
        => ExcursionDone(await _api.SendV1Async(HttpMethod.Post, $"excursions/{id}/decide", new DecideExcursionRequest(approve, note), ct), id,
            approve ? "Step approved." : "Not approved. The teacher has been told why.");

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelExcursion(Guid id, string? reason, CancellationToken ct)
        => ExcursionDone(await _api.SendV1Async(HttpMethod.Post, $"excursions/{id}/cancel", new CancelExcursionRequest(reason), ct), id, "Excursion cancelled.");

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RemindExcursion(Guid id, CancellationToken ct)
    {
        var raw = await _api.SendV1Async(HttpMethod.Post, $"excursions/{id}/remind", null, ct);
        return ExcursionDone(raw, id, raw.Ok ? $"Reminder sent to {raw.Body.Trim()} parent(s)." : "");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RecordExcursionPayment(Guid id, Guid placeId, string? status, decimal? amount, string? reference, CancellationToken ct)
        => ExcursionDone(await _api.SendV1Async(HttpMethod.Post, $"excursions/places/{placeId}/payment", new RecordExcursionPaymentRequest(status, amount, reference), ct), id,
            "Payment saved.", "families");

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkExcursionAttendance(Guid id, Guid placeId, string? attended, CancellationToken ct)
    {
        bool? value = attended switch { "true" => true, "false" => false, _ => null };
        return ExcursionDone(await _api.SendV1Async(HttpMethod.Post, $"excursions/places/{placeId}/attendance", new MarkExcursionAttendanceRequest(value), ct), id,
            "Roll updated.", "roll");
    }

    /// <summary>The families' answers and the roll as a CSV file (spreadsheet formulas neutralised).</summary>
    [HttpGet]
    public async Task<IActionResult> ExportExcursion(Guid id, CancellationToken ct)
    {
        var raw = await _api.SendV1Async(HttpMethod.Get, $"excursions/{id}", null, ct);
        if (!raw.Ok) { TempData["PortalMessage"] = raw.Message ?? "The excursion could not be loaded."; return RedirectToAction(nameof(Excursions), new { id }); }
        var x = JsonSerializer.Deserialize<ExcursionTrackingDto>(raw.Body, ExcursionJson)!;
        var csv = new StringBuilder();
        csv.AppendLine("Student,Class,Parents,Consent,Signed by,Answered at (UTC),Payment,Method,Reference,Amount paid,Cleared,Attended,Medical alerts,Medicines at school,Parent note");
        foreach (var r in x.Rows)
        {
            var alerts = r.Medical is null ? "" : string.Join("; ", r.Medical.Alerts.Select(a => $"{a.Name} ({a.Severity})" + (a.CarePlan is null ? "" : ": " + a.CarePlan)));
            var meds = r.Medical is null ? "" : string.Join("; ", r.Medical.MedicinesAtSchool);
            csv.AppendLine(string.Join(",", new[]
            {
                r.Student, r.ClassName, r.Parents, r.Consent, r.SignedName, r.AnsweredAt?.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture), r.Payment, r.PayMethod,
                r.PaymentReference, r.AmountPaid?.ToString("0.00", CultureInfo.InvariantCulture), r.Cleared ? "Yes" : "No",
                r.Attended switch { true => "Yes", false => "No", _ => "" }, alerts, meds, r.ParentNote
            }.Select(CsvCell)));
        }
        var name = new string(x.Excursion.Title.Select(c => char.IsLetterOrDigit(c) ? c : '-').ToArray()).Trim('-');
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray(), "text/csv; charset=utf-8", $"excursion-{name}.csv");
    }

    private static string CsvCell(string? value)
    {
        var v = value ?? "";
        if (v.Length > 0 && "=+-@\t\r".Contains(v[0])) v = "'" + v;
        return v.IndexOfAny([',', '"', '\n', '\r']) >= 0 ? "\"" + v.Replace("\"", "\"\"") + "\"" : v;
    }

    private IActionResult ExcursionDone(Tabsan.EduSphere.Web.Services.ApiRaw raw, Guid id, string ok, string? fragment = null)
    {
        TempData["PortalMessage"] = raw.Ok ? ok : raw.Message ?? "That could not be saved.";
        return fragment is null ? RedirectToAction(nameof(Excursions), new { id }) : Redirect(Url.Action(nameof(Excursions), new { id }) + "#" + fragment);
    }
}
