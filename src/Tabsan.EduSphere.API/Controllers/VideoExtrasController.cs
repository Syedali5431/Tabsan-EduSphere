using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tabsan.EduSphere.Application.Interfaces;
using Tabsan.EduSphere.Application.Lms.Activities;

namespace Tabsan.EduSphere.API.Controllers;

/// <summary>Videos' captions and in-video questions (/api/v1/videos). Teachers add them; enrolled students watch and answer.</summary>
[ApiController]
[Route("api/v1/videos")]
[Authorize]
public sealed class VideoExtrasController : ControllerBase
{
    private readonly VideoExtrasService _videos;
    private readonly CourseActivityService _activities;
    private readonly IAccessScopeResolver _scope;

    public VideoExtrasController(VideoExtrasService videos, CourseActivityService activities, IAccessScopeResolver scope)
    {
        _videos = videos;
        _activities = activities;
        _scope = scope;
    }

    [HttpGet("{videoId:guid}/extras")]
    public async Task<IActionResult> Extras(Guid videoId, CancellationToken ct) => Answer(await _videos.ExtrasAsync(await ActorAsync(ct), videoId, ct));

    /// <summary>A caption track (WebVTT) for the video player.</summary>
    [HttpGet("captions/{captionId:guid}.vtt")]
    public async Task<IActionResult> Caption(Guid captionId, CancellationToken ct)
    {
        var result = await _videos.CaptionTextAsync(await ActorAsync(ct), captionId, ct);
        return result.Ok ? File(Encoding.UTF8.GetBytes(result.Value!), "text/vtt; charset=utf-8") : StatusCode(result.Status, new { message = result.Error });
    }

    /// <summary>Adds a caption track from a .vtt or .srt file (form fields file, language, label, isDefault).</summary>
    [HttpPost("{videoId:guid}/captions")]
    [RequestSizeLimit(1024 * 1024)]
    public async Task<IActionResult> AddCaption(Guid videoId, IFormFile? file, [FromForm] string? language, [FromForm] string? label, [FromForm] bool isDefault, CancellationToken ct)
    {
        if (file is null || file.Length == 0) return BadRequest(new { message = "Choose a caption file." });
        using var reader = new StreamReader(file.OpenReadStream(), Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        return Answer(await _videos.AddCaptionAsync(await ActorAsync(ct), videoId, language, label, await reader.ReadToEndAsync(ct), isDefault, ct));
    }

    [HttpDelete("captions/{captionId:guid}")]
    public async Task<IActionResult> RemoveCaption(Guid captionId, CancellationToken ct) => Answer(await _videos.RemoveCaptionAsync(await ActorAsync(ct), captionId, ct));

    [HttpPost("{videoId:guid}/questions")]
    public async Task<IActionResult> AddQuestion(Guid videoId, [FromBody] SaveVideoQuestionRequest request, CancellationToken ct)
        => Answer(await _videos.SaveQuestionAsync(await ActorAsync(ct), videoId, null, request, ct));

    [HttpPut("{videoId:guid}/questions/{questionId:guid}")]
    public async Task<IActionResult> UpdateQuestion(Guid videoId, Guid questionId, [FromBody] SaveVideoQuestionRequest request, CancellationToken ct)
        => Answer(await _videos.SaveQuestionAsync(await ActorAsync(ct), videoId, questionId, request, ct));

    [HttpDelete("questions/{questionId:guid}")]
    public async Task<IActionResult> RemoveQuestion(Guid questionId, CancellationToken ct) => Answer(await _videos.RemoveQuestionAsync(await ActorAsync(ct), questionId, ct));

    [HttpPost("questions/{questionId:guid}/answer")]
    public async Task<IActionResult> AnswerQuestion(Guid questionId, [FromBody] VideoAnswerRequest request, CancellationToken ct)
        => Answer(await _videos.AnswerAsync(await ActorAsync(ct), questionId, request?.Choice ?? -1, DateTime.UtcNow, ct));

    private IActionResult Answer<T>(ActivityResult<T> result) => result.Ok ? StatusCode(result.Status, result.Value) : StatusCode(result.Status, new { message = result.Error });

    private Task<ActivityActor> ActorAsync(CancellationToken ct)
    {
        var id = Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var userId) ? userId : Guid.Empty;
        var student = Guid.TryParse(User.FindFirstValue("studentProfileId"), out var s) ? s : (Guid?)null;
        return _activities.ActorAsync(id, User.FindFirstValue(ClaimTypes.Role) ?? User.FindFirstValue("role") ?? "", _scope.GetTenantId(), student, ct);
    }
}
