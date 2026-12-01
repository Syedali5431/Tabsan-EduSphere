using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tabsan.EduSphere.Application.Interfaces;
using Tabsan.EduSphere.Application.Lms.Activities;

namespace Tabsan.EduSphere.API.Controllers;

/// <summary>
/// Course activities (/api/v1/activities): wikis, glossaries, databases and branching lessons. The course's teachers make
/// and run them; enrolled students take part once they are published (and their module is open).
/// </summary>
[ApiController]
[Route("api/v1/activities")]
[Authorize]
public sealed class ActivitiesController : ControllerBase
{
    private readonly CourseActivityService _activities;
    private readonly IAccessScopeResolver _scope;

    public ActivitiesController(CourseActivityService activities, IAccessScopeResolver scope)
    {
        _activities = activities;
        _scope = scope;
    }

    [HttpGet("offerings/{offeringId:guid}")]
    public async Task<IActionResult> List(Guid offeringId, CancellationToken ct) => Answer(await _activities.ListAsync(await ActorAsync(ct), offeringId, ct));

    [HttpPost("offerings/{offeringId:guid}")]
    public async Task<IActionResult> Create(Guid offeringId, [FromBody] SaveActivityRequest request, CancellationToken ct)
        => Answer(await _activities.CreateAsync(await ActorAsync(ct), offeringId, request, DateTime.UtcNow, ct));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Detail(Guid id, CancellationToken ct) => Answer(await _activities.DetailAsync(await ActorAsync(ct), id, ct));

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] SaveActivityRequest request, CancellationToken ct) => Answer(await _activities.UpdateAsync(await ActorAsync(ct), id, request, ct));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct) => Answer(await _activities.DeleteAsync(await ActorAsync(ct), id, ct));

    // ── Wiki ──

    [HttpPost("{id:guid}/wiki")]
    public async Task<IActionResult> CreateWikiPage(Guid id, [FromBody] SaveWikiPageRequest request, CancellationToken ct)
        => Answer(await _activities.CreateWikiPageAsync(await ActorAsync(ct), id, request, DateTime.UtcNow, ct));

    [HttpGet("wiki/{pageId:guid}")]
    public async Task<IActionResult> WikiPage(Guid pageId, CancellationToken ct) => Answer(await _activities.WikiPageAsync(await ActorAsync(ct), pageId, ct));

    [HttpPut("wiki/{pageId:guid}")]
    public async Task<IActionResult> SaveWikiPage(Guid pageId, [FromBody] SaveWikiPageRequest request, CancellationToken ct)
        => Answer(await _activities.SaveWikiPageAsync(await ActorAsync(ct), pageId, request, DateTime.UtcNow, ct));

    [HttpGet("wiki/{pageId:guid}/versions/{version:int}")]
    public async Task<IActionResult> WikiRevision(Guid pageId, int version, CancellationToken ct)
    {
        var result = await _activities.WikiRevisionAsync(await ActorAsync(ct), pageId, version, ct);
        return result.Ok ? Ok(new { body = result.Value }) : StatusCode(result.Status, new { message = result.Error });
    }

    // ── Glossary ──

    [HttpPost("{id:guid}/glossary")]
    public async Task<IActionResult> AddGlossaryEntry(Guid id, [FromBody] SaveGlossaryEntryRequest request, CancellationToken ct)
        => Answer(await _activities.AddGlossaryEntryAsync(await ActorAsync(ct), id, request, DateTime.UtcNow, ct));

    [HttpPut("glossary/{entryId:guid}")]
    public async Task<IActionResult> UpdateGlossaryEntry(Guid entryId, [FromBody] SaveGlossaryEntryRequest request, CancellationToken ct)
        => Answer(await _activities.UpdateGlossaryEntryAsync(await ActorAsync(ct), entryId, request, ct));

    [HttpDelete("glossary/{entryId:guid}")]
    public async Task<IActionResult> RemoveGlossaryEntry(Guid entryId, CancellationToken ct) => Answer(await _activities.RemoveGlossaryEntryAsync(await ActorAsync(ct), entryId, ct));

    [HttpPost("glossary/{entryId:guid}/approve")]
    public async Task<IActionResult> ApproveGlossaryEntry(Guid entryId, CancellationToken ct) => Answer(await _activities.ApproveGlossaryEntryAsync(await ActorAsync(ct), entryId, ct));

    // ── Database ──

    [HttpPost("{id:guid}/fields")]
    public async Task<IActionResult> AddField(Guid id, [FromBody] SaveDatabaseFieldRequest request, CancellationToken ct) => Answer(await _activities.AddFieldAsync(await ActorAsync(ct), id, request, ct));

    [HttpDelete("fields/{fieldId:guid}")]
    public async Task<IActionResult> RemoveField(Guid fieldId, CancellationToken ct) => Answer(await _activities.RemoveFieldAsync(await ActorAsync(ct), fieldId, ct));

    [HttpPost("{id:guid}/records")]
    public async Task<IActionResult> AddRecord(Guid id, [FromBody] SaveDatabaseRecordRequest request, CancellationToken ct)
        => Answer(await _activities.AddRecordAsync(await ActorAsync(ct), id, request, DateTime.UtcNow, ct));

    [HttpPut("records/{recordId:guid}")]
    public async Task<IActionResult> UpdateRecord(Guid recordId, [FromBody] SaveDatabaseRecordRequest request, CancellationToken ct)
        => Answer(await _activities.UpdateRecordAsync(await ActorAsync(ct), recordId, request, ct));

    [HttpDelete("records/{recordId:guid}")]
    public async Task<IActionResult> RemoveRecord(Guid recordId, CancellationToken ct) => Answer(await _activities.RemoveRecordAsync(await ActorAsync(ct), recordId, ct));

    [HttpPost("records/{recordId:guid}/approve")]
    public async Task<IActionResult> ApproveRecord(Guid recordId, CancellationToken ct) => Answer(await _activities.ApproveRecordAsync(await ActorAsync(ct), recordId, ct));

    // ── Lesson ──

    [HttpPost("{id:guid}/lesson-pages")]
    public async Task<IActionResult> AddLessonPage(Guid id, [FromBody] SaveLessonPageRequest request, CancellationToken ct)
        => Answer(await _activities.AddLessonPageAsync(await ActorAsync(ct), id, request, ct));

    [HttpPut("lesson-pages/{pageId:guid}")]
    public async Task<IActionResult> UpdateLessonPage(Guid pageId, [FromBody] SaveLessonPageRequest request, CancellationToken ct)
        => Answer(await _activities.UpdateLessonPageAsync(await ActorAsync(ct), pageId, request, ct));

    [HttpDelete("lesson-pages/{pageId:guid}")]
    public async Task<IActionResult> RemoveLessonPage(Guid pageId, CancellationToken ct) => Answer(await _activities.RemoveLessonPageAsync(await ActorAsync(ct), pageId, ct));

    [HttpPost("lesson-pages/{pageId:guid}/move")]
    public async Task<IActionResult> MoveLessonPage(Guid pageId, [FromQuery] bool up, CancellationToken ct) => Answer(await _activities.MoveLessonPageAsync(await ActorAsync(ct), pageId, up, ct));

    /// <summary>The student's place in the lesson (starting it the first time).</summary>
    [HttpGet("{id:guid}/play")]
    public async Task<IActionResult> Play(Guid id, CancellationToken ct) => Answer(await _activities.PlayAsync(await ActorAsync(ct), id, DateTime.UtcNow, ct));

    /// <summary>Goes on from a content page (no body), or answers the current question ({ choice }).</summary>
    [HttpPost("{id:guid}/play")]
    public async Task<IActionResult> Step(Guid id, [FromBody] LessonAnswerRequest? request, CancellationToken ct)
        => Answer(await _activities.StepAsync(await ActorAsync(ct), id, request?.Choice, DateTime.UtcNow, ct));

    [HttpPost("{id:guid}/play/restart")]
    public async Task<IActionResult> Restart(Guid id, CancellationToken ct) => Answer(await _activities.RestartAsync(await ActorAsync(ct), id, DateTime.UtcNow, ct));

    private IActionResult Answer<T>(ActivityResult<T> result) => result.Ok ? StatusCode(result.Status, result.Value) : StatusCode(result.Status, new { message = result.Error });

    private Task<ActivityActor> ActorAsync(CancellationToken ct)
    {
        var id = Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var userId) ? userId : Guid.Empty;
        var student = Guid.TryParse(User.FindFirstValue("studentProfileId"), out var s) ? s : (Guid?)null;
        return _activities.ActorAsync(id, User.FindFirstValue(ClaimTypes.Role) ?? User.FindFirstValue("role") ?? "", _scope.GetTenantId(), student, ct);
    }
}
