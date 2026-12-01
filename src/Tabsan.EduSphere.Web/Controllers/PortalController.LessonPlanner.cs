using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Tabsan.EduSphere.Application.AiTools;
using Tabsan.EduSphere.Application.Lms;
using Tabsan.EduSphere.Web.Models.Portal;

namespace Tabsan.EduSphere.Web.Controllers;

/// <summary>AI lesson planner: a timed lesson plan from a topic, kept for the session, saved as a page in a course module.</summary>
public partial class PortalController
{
    private const string LessonPlanKey = "ai-lesson-plan";
    private const string LessonPlanRequestKey = "ai-lesson-plan-request";

    [HttpGet]
    public async Task<IActionResult> LessonPlanner(Guid? offeringId, CancellationToken ct)
    {
        ViewData["Title"] = "Lesson planner";
        var model = new LessonPlannerPageModel { IsConnected = _api.IsConnected(), OfferingId = offeringId, Message = TempData["PortalMessage"]?.ToString() };
        if (!model.IsConnected) return View(model);
        if (!IsTeachingStaff(_api.GetSessionIdentity())) return RedirectToAction(nameof(Dashboard));
        model.AiAvailable = await AiAvailableAsync(ct);
        model.Plan = ReadJson<LessonPlanDto>(HttpContext.Session.GetString(LessonPlanKey));
        model.Request = ReadJson<LessonPlanRequest>(HttpContext.Session.GetString(LessonPlanRequestKey));
        if (model.Plan is not null)
        {
            try
            {
                model.Offerings = await _api.GetMyOfferingsAsync(ct);
                if (offeringId is { } o)
                {
                    var raw = await _api.ModuleSendAsync(HttpMethod.Get, $"offerings/{o}/structure", null, ct);
                    if (raw.Ok) model.Modules = JsonSerializer.Deserialize<ModuleStructureResponse>(raw.Body, ModuleJson)?.Modules.ToList() ?? [];
                }
            }
            catch (Exception ex) { model.Message ??= ex.Message; }
        }
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DraftLessonPlan(string? topic, string? level, int minutes, string? notes, string? language, CancellationToken ct)
    {
        var request = new LessonPlanRequest(topic, level, minutes, notes, language);
        HttpContext.Session.SetString(LessonPlanRequestKey, JsonSerializer.Serialize(request, AiJson));
        var raw = await _api.TeacherAiSendAsync(HttpMethod.Post, "lesson-plan", request, ct);
        if (raw.Ok && ReadJson<LessonPlanDto>(raw.Body) is { } plan)
        {
            HttpContext.Session.SetString(LessonPlanKey, JsonSerializer.Serialize(plan, AiJson));
            TempData["PortalMessage"] = "The lesson plan is ready. Check it, then save it to a course.";
        }
        else TempData["PortalMessage"] = raw.Message ?? "The AI did not give an answer that could be used. Try again.";
        return RedirectToAction(nameof(LessonPlanner));
    }

    /// <summary>Saves the plan as a page (hidden from students until published) in a module of a course.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveLessonPlan(Guid offeringId, Guid moduleId, CancellationToken ct)
    {
        var plan = ReadJson<LessonPlanDto>(HttpContext.Session.GetString(LessonPlanKey));
        if (plan is null)
        {
            TempData["PortalMessage"] = "Write a lesson plan first.";
            return RedirectToAction(nameof(LessonPlanner));
        }
        var request = new AddModuleItemRequest("Page", null, plan.Title, null, plan.Html, 0, null, null);
        var raw = await _api.ModuleSendAsync(HttpMethod.Post, $"modules/{moduleId}/items", JsonSerializer.Serialize(request, ModuleJson), ct);
        if (!raw.Ok)
        {
            TempData["PortalMessage"] = raw.Message ?? "The plan could not be saved.";
            return RedirectToAction(nameof(LessonPlanner), new { offeringId });
        }
        // New items are published; a lesson plan is for the teacher, so it is hidden until the teacher publishes it.
        if (ReadJson<ModuleItemIdOnly>(raw.Body)?.Id is { } itemId && itemId != Guid.Empty)
        {
            var hide = new UpdateModuleItemRequest(plan.Title, null, plan.Html, 0, null, null, IsPublished: false);
            await _api.ModuleSendAsync(HttpMethod.Put, $"module-items/{itemId}", JsonSerializer.Serialize(hide, ModuleJson), ct);
        }
        HttpContext.Session.Remove(LessonPlanKey);
        TempData["PortalMessage"] = "The lesson plan is saved as a page in the module. Students see it once you publish it.";
        return RedirectToAction(nameof(LmsManage), new { offeringId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult DiscardLessonPlan()
    {
        HttpContext.Session.Remove(LessonPlanKey);
        return RedirectToAction(nameof(LessonPlanner));
    }
}

/// <summary>The id of an item the API just created.</summary>
internal sealed record ModuleItemIdOnly(Guid Id);
