using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tabsan.EduSphere.Application.AiTools;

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

    public TeacherAiController(TeacherAiService ai) => _ai = ai;

    /// <summary>Whether AI is set up, and with which provider.</summary>
    [HttpGet("status")]
    public IActionResult Status() => Ok(_ai.Status());

    [HttpPost("questions")]
    public async Task<IActionResult> Questions([FromBody] DraftQuestionsRequest request, CancellationToken ct)
        => Answer(await _ai.DraftQuestionsAsync(UserId(), request, DateTime.UtcNow, ct));

    [HttpPost("rubric")]
    public async Task<IActionResult> Rubric([FromBody] DraftRubricRequest request, CancellationToken ct)
        => Answer(await _ai.DraftRubricAsync(UserId(), request, DateTime.UtcNow, ct));

    /// <summary>A lesson plan for a topic, class and length (and the teacher's notes); nothing is saved.</summary>
    [HttpPost("lesson-plan")]
    public async Task<IActionResult> LessonPlan([FromBody] LessonPlanRequest request, CancellationToken ct)
        => Answer(await _ai.DraftLessonPlanAsync(UserId(), request, DateTime.UtcNow, ct));

    [HttpPost("rewrite")]
    public async Task<IActionResult> Rewrite([FromBody] RewriteRequest request, CancellationToken ct)
        => Answer(await _ai.RewriteAsync(UserId(), request, DateTime.UtcNow, ct));

    private Guid UserId() => Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var id) ? id : Guid.Empty;

    private IActionResult Answer<T>(AiResult<T> result) => result.Ok ? Ok(result.Value) : StatusCode(result.Status, new { message = result.Error });
}
