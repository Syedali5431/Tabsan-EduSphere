using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Tabsan.EduSphere.Application.Lms.Activities;
using Tabsan.EduSphere.Web.Models.Portal;
using Tabsan.EduSphere.Web.Services;

namespace Tabsan.EduSphere.Web.Controllers;

/// <summary>
/// Course activities: wikis, glossaries, databases and branching lessons. Teachers make and run them from the course's
/// content page; students reach them from the course's modules. The API decides who may see and change what.
/// </summary>
public partial class PortalController
{
    private static readonly JsonSerializerOptions ActivityJson = new(JsonSerializerDefaults.Web);

    private static T? ReadActivity<T>(ApiRaw raw) => raw.Ok && !string.IsNullOrWhiteSpace(raw.Body) ? JsonSerializer.Deserialize<T>(raw.Body, ActivityJson) : default;

    private IActionResult BackToActivity(Guid id, ApiRaw raw, string done, string failed, string? anchor = null)
    {
        TempData["PortalMessage"] = raw.Ok ? done : raw.Message ?? failed;
        return Redirect(Url.Action(nameof(Activity), new { id })! + (anchor is null ? "" : "#" + anchor));
    }

    [HttpGet]
    public async Task<IActionResult> Activities(Guid offeringId, CancellationToken ct)
    {
        ViewData["Title"] = "Activities";
        var identity = _api.GetSessionIdentity();
        var model = new ActivitiesPageModel { IsConnected = _api.IsConnected(), OfferingId = offeringId, IsStaff = CanManageQuizzes(identity), Message = TempData["PortalMessage"]?.ToString() };
        if (!model.IsConnected) return View(model);
        var raw = await _api.ActivitiesSendAsync(HttpMethod.Get, $"offerings/{offeringId}", null, ct);
        if (raw.Ok) model.Activities = ReadActivity<List<ActivitySummaryDto>>(raw) ?? [];
        else model.Message ??= raw.Message ?? "The activities could not be loaded.";
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateActivity(Guid offeringId, string? kind, string? title, CancellationToken ct)
    {
        var raw = await _api.ActivitiesSendAsync(HttpMethod.Post, $"offerings/{offeringId}", new SaveActivityRequest(kind, title, null, true, false, false), ct);
        if (raw.Ok && ReadActivity<ActivityDto>(raw) is { } made) return RedirectToAction(nameof(Activity), new { id = made.Id });
        TempData["PortalMessage"] = raw.Message ?? "The activity could not be made.";
        return RedirectToAction(nameof(Activities), new { offeringId });
    }

    [HttpGet]
    public async Task<IActionResult> Activity(Guid id, Guid? moduleItem, CancellationToken ct)
    {
        ViewData["Title"] = "Activity";
        var model = new ActivityPageModel { IsConnected = _api.IsConnected(), ModuleItem = moduleItem, Message = TempData["PortalMessage"]?.ToString() };
        if (!model.IsConnected) return View(model);
        var raw = await _api.ActivitiesSendAsync(HttpMethod.Get, id.ToString(), null, ct);
        if (raw.Ok) model.Detail = ReadActivity<ActivityDetailDto>(raw);
        else model.Message ??= raw.Status == 404 ? "This activity is not available." : raw.Message ?? "The activity could not be loaded.";
        if (model.Detail is { Activity.Kind: "Lesson", Activity.CanManage: false }) return RedirectToAction(nameof(Lesson), new { id });
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveActivity(Guid id, string? title, string? description, bool studentsContribute, bool needsApproval, bool isPublished, CancellationToken ct)
        => BackToActivity(id, await _api.ActivitiesSendAsync(HttpMethod.Put, id.ToString(), new SaveActivityRequest(null, title, description, studentsContribute, needsApproval, isPublished), ct),
            "The activity is saved.", "The activity could not be saved.");

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteActivity(Guid id, Guid offeringId, CancellationToken ct)
    {
        var raw = await _api.ActivitiesSendAsync(HttpMethod.Delete, id.ToString(), null, ct);
        TempData["PortalMessage"] = raw.Ok ? "The activity was deleted." : raw.Message ?? "The activity could not be deleted.";
        return RedirectToAction(nameof(Activities), new { offeringId });
    }

    // ── Wiki ──

    [HttpGet]
    public async Task<IActionResult> WikiPage(Guid id, Guid activityId, int? version, CancellationToken ct)
    {
        ViewData["Title"] = "Wiki";
        var model = new WikiPagePageModel { IsConnected = _api.IsConnected(), ActivityId = activityId, Message = TempData["PortalMessage"]?.ToString(), Draft = TempData["WikiDraft"]?.ToString() };
        if (!model.IsConnected) return View(model);
        var raw = await _api.ActivitiesSendAsync(HttpMethod.Get, $"wiki/{id}", null, ct);
        if (!raw.Ok) { TempData["PortalMessage"] = raw.Message ?? "Page not found."; return RedirectToAction(nameof(Activity), new { id = activityId }); }
        model.Page = ReadActivity<WikiPageDto>(raw);
        if (ReadActivity<ActivityDetailDto>(await _api.ActivitiesSendAsync(HttpMethod.Get, activityId.ToString(), null, ct)) is { } detail)
        {
            model.Pages = detail.WikiPages.ToList();
            model.CanEdit = detail.Activity.CanContribute;
        }
        if (version is { } v && ReadActivity<JsonElement>(await _api.ActivitiesSendAsync(HttpMethod.Get, $"wiki/{id}/versions/{v}", null, ct)) is { ValueKind: JsonValueKind.Object } old)
        {
            model.OldVersion = v;
            model.OldBody = old.GetProperty("body").GetString();
        }
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateWikiPage(Guid activityId, string? title, string? body, CancellationToken ct)
    {
        var raw = await _api.ActivitiesSendAsync(HttpMethod.Post, $"{activityId}/wiki", new SaveWikiPageRequest(title, body, 0), ct);
        if (raw.Ok && ReadActivity<WikiPageDto>(raw) is { } page) return RedirectToAction(nameof(WikiPage), new { id = page.Id, activityId });
        TempData["PortalMessage"] = raw.Message ?? "The page could not be made.";
        return RedirectToAction(nameof(Activity), new { id = activityId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveWikiPage(Guid id, Guid activityId, string? body, int version, CancellationToken ct)
    {
        var raw = await _api.ActivitiesSendAsync(HttpMethod.Put, $"wiki/{id}", new SaveWikiPageRequest(null, body, version), ct);
        if (raw.Ok) TempData["PortalMessage"] = "The page is saved.";
        else
        {
            TempData["PortalMessage"] = raw.Message ?? "The page could not be saved.";
            TempData["WikiDraft"] = body; // shown again so nothing written is lost
        }
        return RedirectToAction(nameof(WikiPage), new { id, activityId });
    }

    // ── Glossary ──

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddGlossaryEntry(Guid activityId, string? term, string? definition, string? aliases, CancellationToken ct)
        => BackToActivity(activityId, await _api.ActivitiesSendAsync(HttpMethod.Post, $"{activityId}/glossary", new SaveGlossaryEntryRequest(term, definition, aliases), ct),
            "The term was added.", "The term could not be added.", "entries");

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ApproveGlossaryEntry(Guid entryId, Guid activityId, CancellationToken ct)
        => BackToActivity(activityId, await _api.ActivitiesSendAsync(HttpMethod.Post, $"glossary/{entryId}/approve", null, ct), "Approved.", "It could not be approved.", "entries");

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveGlossaryEntry(Guid entryId, Guid activityId, CancellationToken ct)
        => BackToActivity(activityId, await _api.ActivitiesSendAsync(HttpMethod.Delete, $"glossary/{entryId}", null, ct), "Removed.", "It could not be removed.", "entries");

    // ── Database ──

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddDatabaseField(Guid activityId, string? name, string? type, string? options, bool required, CancellationToken ct)
        => BackToActivity(activityId, await _api.ActivitiesSendAsync(HttpMethod.Post, $"{activityId}/fields", new SaveDatabaseFieldRequest(name, type, options, required), ct),
            "The field was added.", "The field could not be added.", "fields");

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveDatabaseField(Guid fieldId, Guid activityId, CancellationToken ct)
        => BackToActivity(activityId, await _api.ActivitiesSendAsync(HttpMethod.Delete, $"fields/{fieldId}", null, ct), "The field was removed.", "The field could not be removed.", "fields");

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddDatabaseRecord(Guid activityId, Dictionary<Guid, string?>? values, CancellationToken ct)
        => BackToActivity(activityId, await _api.ActivitiesSendAsync(HttpMethod.Post, $"{activityId}/records", new SaveDatabaseRecordRequest(values ?? []), ct),
            "The entry was added.", "The entry could not be added.", "entries");

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ApproveDatabaseRecord(Guid recordId, Guid activityId, CancellationToken ct)
        => BackToActivity(activityId, await _api.ActivitiesSendAsync(HttpMethod.Post, $"records/{recordId}/approve", null, ct), "Approved.", "It could not be approved.", "entries");

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveDatabaseRecord(Guid recordId, Guid activityId, CancellationToken ct)
        => BackToActivity(activityId, await _api.ActivitiesSendAsync(HttpMethod.Delete, $"records/{recordId}", null, ct), "Removed.", "It could not be removed.", "entries");

    // ── Lesson ──

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveLessonPage(Guid activityId, Guid? pageId, string? title, string? body, string? question, List<LessonChoiceForm>? choices, CancellationToken ct)
    {
        var request = new SaveLessonPageRequest(title, body, question,
            (choices ?? []).Where(c => !string.IsNullOrWhiteSpace(c.Text)).Select(c => new LessonChoiceRequest(c.Text, c.Correct, c.Next)).ToList());
        var raw = pageId is { } id
            ? await _api.ActivitiesSendAsync(HttpMethod.Put, $"lesson-pages/{id}", request, ct)
            : await _api.ActivitiesSendAsync(HttpMethod.Post, $"{activityId}/lesson-pages", request, ct);
        return BackToActivity(activityId, raw, "The page is saved.", "The page could not be saved.", "pages");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveLessonPage(Guid pageId, Guid activityId, CancellationToken ct)
        => BackToActivity(activityId, await _api.ActivitiesSendAsync(HttpMethod.Delete, $"lesson-pages/{pageId}", null, ct), "The page was removed.", "The page could not be removed.", "pages");

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> MoveLessonPage(Guid pageId, Guid activityId, bool up, CancellationToken ct)
        => BackToActivity(activityId, await _api.ActivitiesSendAsync(HttpMethod.Post, $"lesson-pages/{pageId}/move?up={(up ? "true" : "false")}", null, ct), "Moved.", "It could not be moved.", "pages");

    [HttpGet]
    public async Task<IActionResult> Lesson(Guid id, CancellationToken ct)
    {
        ViewData["Title"] = "Lesson";
        var model = new LessonPageModel { IsConnected = _api.IsConnected(), Message = TempData["PortalMessage"]?.ToString() };
        if (!model.IsConnected) return View(model);
        var raw = await _api.ActivitiesSendAsync(HttpMethod.Get, $"{id}/play", null, ct);
        if (raw.Ok) model.Play = ReadActivity<LessonPlayDto>(raw);
        else model.Message ??= raw.Status == 404 ? "This activity is not available." : raw.Message ?? "The lesson could not be loaded.";
        if (TempData["LessonFeedback"] is string feedback && model.Play is not null) model.Play = model.Play with { LastAnswerCorrect = feedback == "right" };
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> LessonStep(Guid id, int? choice, CancellationToken ct)
    {
        var raw = await _api.ActivitiesSendAsync(HttpMethod.Post, $"{id}/play", new LessonAnswerRequest(choice), ct);
        if (!raw.Ok) TempData["PortalMessage"] = raw.Message ?? "The lesson could not go on.";
        else if (ReadActivity<LessonPlayDto>(raw) is { LastAnswerCorrect: { } right }) TempData["LessonFeedback"] = right ? "right" : "wrong";
        return RedirectToAction(nameof(Lesson), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> LessonRestart(Guid id, CancellationToken ct)
    {
        var raw = await _api.ActivitiesSendAsync(HttpMethod.Post, $"{id}/play/restart", null, ct);
        if (!raw.Ok) TempData["PortalMessage"] = raw.Message ?? "The lesson could not start again.";
        return RedirectToAction(nameof(Lesson), new { id });
    }
}
