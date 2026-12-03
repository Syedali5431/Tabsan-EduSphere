using Microsoft.AspNetCore.Mvc;
using Tabsan.EduSphere.Application.AiTools;
using Tabsan.EduSphere.Web.Models.Portal;

namespace Tabsan.EduSphere.Web.Controllers;

/// <summary>
/// Plan M19.8 — AI Use: where students may use the AI assistant in a course (and for each assignment, quiz and activity), and
/// the log of every use of AI: a teacher's courses, an admin's departments, the whole school for super admins.
/// </summary>
public partial class PortalController
{
    [HttpGet]
    public async Task<IActionResult> AiUse(Guid? offeringId, string? feature, string? outcome, int days = 30, int page = 1, CancellationToken ct = default)
    {
        ViewData["Title"] = "AI use";
        var model = new AiUsePageModel
        {
            IsConnected = _api.IsConnected(), OfferingId = offeringId, Feature = feature, Outcome = outcome, Days = days, Message = TempData["PortalMessage"]?.ToString()
        };
        if (!model.IsConnected) return View(model);
        var identity = _api.GetSessionIdentity();
        if (!IsTeachingStaff(identity)) return RedirectToAction(nameof(Dashboard));
        model.NeedsCourse = identity is { IsFaculty: true, IsAdmin: false, IsSuperAdmin: false };
        try
        {
            model.Offerings = await _api.GetMyOfferingsAsync(ct);
            if (offeringId is { } course)
            {
                var rules = await _api.SendV1Async(HttpMethod.Get, $"ai/courses/{course}/rules", null, ct);
                if (rules.Ok) model.Rules = ReadJson<AiCourseRulesDto>(rules.Body);
                else model.Message ??= rules.Message ?? "The AI settings could not be loaded.";
            }
            if (offeringId is not null || !model.NeedsCourse)
            {
                var query = $"ai/log?days={days}&page={page}" + (offeringId is { } o ? $"&offeringId={o}" : "")
                    + (string.IsNullOrWhiteSpace(feature) ? "" : "&feature=" + Uri.EscapeDataString(feature))
                    + (string.IsNullOrWhiteSpace(outcome) ? "" : "&outcome=" + Uri.EscapeDataString(outcome));
                var log = await _api.SendV1Async(HttpMethod.Get, query, null, ct);
                if (log.Ok) model.Log = ReadJson<AiUseLogDto>(log.Body);
                else model.Message ??= log.Message ?? "The AI use log could not be loaded.";
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException) { model.Message ??= ex.Message; }
        return View(model);
    }

    /// <param name="rules">"Quiz:{id}" → "Course", "On" or "Off".</param>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveAiRules(Guid offeringId, bool courseAllowed, Dictionary<string, string>? rules, CancellationToken ct)
    {
        var items = new List<AiItemRuleRequest>();
        foreach (var (key, rule) in rules ?? [])
            if (key.Split(':') is [var kind, var id] && Guid.TryParse(id, out var target)) items.Add(new AiItemRuleRequest(kind, target, rule));
        var raw = await _api.SendV1Async(HttpMethod.Put, $"ai/courses/{offeringId}/rules", new SaveAiRulesRequest(courseAllowed, items), ct);
        TempData["PortalMessage"] = raw.Ok ? "AI settings saved." : raw.Message ?? "The AI settings could not be saved.";
        return RedirectToAction(nameof(AiUse), new { offeringId });
    }
}
