using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tabsan.EduSphere.Application.AiTools;
using Tabsan.EduSphere.Application.Interfaces;
using Tabsan.EduSphere.Domain.AiChat;

namespace Tabsan.EduSphere.API.Controllers;

/// <summary>
/// AI help for teachers (/api/v1/ai/teacher, under the ai_chat licence): quiz question drafts, rubric drafts and rewriting
/// lesson text. Answers are drafts: nothing is saved here.
/// </summary>
[ApiController]
[Route("api/v1/ai/teacher")]
[Authorize(Roles = "Faculty,Admin,SuperAdmin")]
public sealed class TeacherAiController : ControllerBase
{
    private readonly TeacherAiService _ai;
    private readonly AiGovernanceService _governance;
    private readonly IAccessScopeResolver _scope;

    public TeacherAiController(TeacherAiService ai, AiGovernanceService governance, IAccessScopeResolver scope)
    {
        _ai = ai;
        _governance = governance;
        _scope = scope;
    }

    /// <summary>Whether AI is set up, and with which provider.</summary>
    [HttpGet("status")]
    public IActionResult Status() => Ok(_ai.Status());

    [HttpPost("questions")]
    public async Task<IActionResult> Questions([FromBody] DraftQuestionsRequest request, CancellationToken ct)
        => await AnswerAsync(await _ai.DraftQuestionsAsync(UserId(), request, DateTime.UtcNow, ct), AiFeature.QuizQuestions, ct);

    [HttpPost("rubric")]
    public async Task<IActionResult> Rubric([FromBody] DraftRubricRequest request, CancellationToken ct)
        => await AnswerAsync(await _ai.DraftRubricAsync(UserId(), request, DateTime.UtcNow, ct), AiFeature.Rubric, ct);

    /// <summary>A lesson plan for a topic, class and length (and the teacher's notes); nothing is saved.</summary>
    [HttpPost("lesson-plan")]
    public async Task<IActionResult> LessonPlan([FromBody] LessonPlanRequest request, CancellationToken ct)
        => await AnswerAsync(await _ai.DraftLessonPlanAsync(UserId(), request, DateTime.UtcNow, ct), AiFeature.LessonPlan, ct);

    [HttpPost("rewrite")]
    public async Task<IActionResult> Rewrite([FromBody] RewriteRequest request, CancellationToken ct)
        => await AnswerAsync(await _ai.RewriteAsync(UserId(), request, DateTime.UtcNow, ct), AiFeature.Rewrite, ct);

    private Guid UserId() => Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var id) ? id : Guid.Empty;

    /// <summary>The answer, and a line in the AI use log when the AI was asked (Plan M19.8). The page may say which quiz or
    /// assignment it was for (?kind=Quiz&amp;id=…).</summary>
    private async Task<IActionResult> AnswerAsync<T>(AiResult<T> result, AiFeature feature, CancellationToken ct)
    {
        if (result.Ok || result.Status == 502)
        {
            var actor = await _governance.ActorOfAsync(User, _scope, ct);
            var id = Guid.TryParse(Request.Query["id"], out var given) ? given : (Guid?)null;
            var place = (await _governance.DecideAsync(actor, Request.Query["kind"], id, DateTime.UtcNow, ct)).Place;
            await _governance.RecordAsync(actor, feature, result.Ok ? AiOutcome.Answered : AiOutcome.Failed, place, _ai.TokensUsed, DateTime.UtcNow, ct);
        }
        return result.Ok ? Ok(result.Value) : StatusCode(result.Status, new { message = result.Error });
    }
}
