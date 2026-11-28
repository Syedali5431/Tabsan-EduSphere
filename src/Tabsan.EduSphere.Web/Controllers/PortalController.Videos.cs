using Microsoft.AspNetCore.Mvc;
using Tabsan.EduSphere.Application.Lms.Activities;
using Tabsan.EduSphere.Web.Models.Portal;
using Tabsan.EduSphere.Web.Services;

namespace Tabsan.EduSphere.Web.Controllers;

/// <summary>Videos' captions and in-video questions, on a video's module item page. The API decides who may see and change them.</summary>
public partial class PortalController
{
    private IActionResult BackToVideo(Guid itemId, ApiRaw raw, string done, string failed)
    {
        TempData["PortalMessage"] = raw.Ok ? done : raw.Message ?? failed;
        return Redirect($"/Portal/ModuleItem/{itemId}#video-extras");
    }

    /// <summary>A caption track (WebVTT) for the player.</summary>
    [HttpGet]
    public async Task<IActionResult> VideoCaption(Guid id, CancellationToken ct)
        => await _api.VideoCaptionAsync(id, ct) is { } vtt ? Content(vtt, "text/vtt; charset=utf-8") : NotFound();

    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(1024 * 1024)]
    public async Task<IActionResult> AddVideoCaption(Guid videoId, Guid itemId, IFormFile? file, string? language, string? label, bool isDefault, CancellationToken ct)
    {
        if (file is null || file.Length == 0) { TempData["PortalMessage"] = "Choose a caption file."; return Redirect($"/Portal/ModuleItem/{itemId}#video-extras"); }
        using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer, ct);
        var raw = await _api.VideoCaptionUploadAsync(videoId, new UploadPart(Path.GetFileName(file.FileName), file.ContentType, buffer.ToArray()), language, label, isDefault, ct);
        return BackToVideo(itemId, raw, "The captions were added.", "The captions could not be added.");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveVideoCaption(Guid captionId, Guid itemId, CancellationToken ct)
        => BackToVideo(itemId, await _api.VideosSendAsync(HttpMethod.Delete, $"captions/{captionId}", null, ct), "The captions were removed.", "The captions could not be removed.");

    /// <param name="at">When in the video, as seconds or minutes:seconds ("1:30").</param>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddVideoQuestion(Guid videoId, Guid itemId, string? at, string? question, List<LessonChoiceForm>? choices, string? explanation, CancellationToken ct)
    {
        var seconds = -1;
        var parts = (at ?? "").Trim().Split(':');
        if (parts.Length is 1 or 2 or 3 && parts.All(p => int.TryParse(p, out _)))
            seconds = parts.Aggregate(0, (total, p) => total * 60 + int.Parse(p));
        var request = new SaveVideoQuestionRequest(seconds, question, (choices ?? []).Select(c => new VideoChoiceRequest(c.Text, c.Correct)).ToList(), explanation);
        return BackToVideo(itemId, await _api.VideosSendAsync(HttpMethod.Post, $"{videoId}/questions", request, ct), "The question was added.", "The question could not be added.");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveVideoQuestion(Guid questionId, Guid itemId, CancellationToken ct)
        => BackToVideo(itemId, await _api.VideosSendAsync(HttpMethod.Delete, $"questions/{questionId}", null, ct), "The question was removed.", "The question could not be removed.");

    /// <summary>The player's answer to a question: JSON { correct, correctChoice, explanation } or { message }.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AnswerVideoQuestion(Guid questionId, int choice, CancellationToken ct)
    {
        var raw = await _api.VideosSendAsync(HttpMethod.Post, $"questions/{questionId}/answer", new VideoAnswerRequest(choice), ct);
        return raw.Ok ? Content(raw.Body, "application/json") : StatusCode(raw.Status, new { message = raw.Message ?? "The answer could not be saved." });
    }
}
