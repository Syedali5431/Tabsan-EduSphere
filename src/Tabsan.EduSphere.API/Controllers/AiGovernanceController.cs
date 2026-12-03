using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tabsan.EduSphere.Application.AiTools;
using Tabsan.EduSphere.Application.Interfaces;
using Tabsan.EduSphere.Application.Lms.Activities;

namespace Tabsan.EduSphere.API.Controllers;

/// <summary>
/// Plan M19.8 — where students may use the AI assistant (teachers decide, per course and per assignment, quiz and activity)
/// and the log of every use of AI. Under the ai_chat licence.
/// </summary>
[ApiController]
[Route("api/v1/ai")]
[Authorize]
public sealed class AiGovernanceController(AiGovernanceService ai, IAccessScopeResolver scope) : ControllerBase
{
    /// <summary>Whether the caller may use the assistant on a page (a course, assignment, quiz, activity, module item or quiz attempt).</summary>
    [HttpGet("allowed")]
    public async Task<IActionResult> Allowed([FromQuery] string? kind, [FromQuery] Guid? id, CancellationToken ct)
    {
        var decision = await ai.DecideAsync(await ActorAsync(ct), kind, id, DateTime.UtcNow, ct);
        return Ok(new { allowed = decision.Allowed, message = decision.Message, reason = decision.Reason, title = decision.Allowed ? null : decision.Place?.Title });
    }

    [HttpGet("courses/{offeringId:guid}/rules")]
    [Authorize(Roles = "Faculty,Admin,SuperAdmin")]
    public async Task<IActionResult> Rules(Guid offeringId, CancellationToken ct) => Answer(await ai.RulesAsync(await ActorAsync(ct), offeringId, ct));

    [HttpPut("courses/{offeringId:guid}/rules")]
    [Authorize(Roles = "Faculty,Admin,SuperAdmin")]
    public async Task<IActionResult> SaveRules(Guid offeringId, [FromBody] SaveAiRulesRequest request, CancellationToken ct)
        => Answer(await ai.SaveRulesAsync(await ActorAsync(ct), offeringId, request, ct));

    /// <summary>A student's course: the rule and the items that differ from it.</summary>
    [HttpGet("courses/{offeringId:guid}/mine")]
    [Authorize(Roles = "Student")]
    public async Task<IActionResult> Mine(Guid offeringId, CancellationToken ct) => Answer(await ai.MyCourseAsync(await ActorAsync(ct), offeringId, ct));

    [HttpGet("log")]
    [Authorize(Roles = "Faculty,Admin,SuperAdmin")]
    public async Task<IActionResult> Log([FromQuery] Guid? offeringId, [FromQuery] string? feature, [FromQuery] string? outcome, [FromQuery] int days = 30,
        [FromQuery] int page = 1, CancellationToken ct = default)
        => Answer(await ai.LogAsync(await ActorAsync(ct), offeringId, feature, outcome, days, page, DateTime.UtcNow, ct));

    private IActionResult Answer<T>(ActivityResult<T> result) => result.Ok ? Ok(result.Value) : StatusCode(result.Status, new { message = result.Error });

    private Task<ActivityActor> ActorAsync(CancellationToken ct) => ai.ActorOfAsync(User, scope, ct);
}

internal static class AiActorExtensions
{
    /// <summary>The signed-in person, as the course rules see them.</summary>
    public static Task<ActivityActor> ActorOfAsync(this AiGovernanceService ai, ClaimsPrincipal user, IAccessScopeResolver scope, CancellationToken ct)
    {
        var id = Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub"), out var userId) ? userId : Guid.Empty;
        var student = Guid.TryParse(user.FindFirstValue("studentProfileId"), out var s) ? s : (Guid?)null;
        return ai.ActorAsync(id, user.FindFirstValue(ClaimTypes.Role) ?? user.FindFirstValue("role") ?? "", scope.GetTenantId(), student, ct);
    }
}
