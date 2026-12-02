using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Tabsan.EduSphere.Web.Helpers;
using Tabsan.EduSphere.Web.Localization;
using Tabsan.EduSphere.Web.Services;

namespace Tabsan.EduSphere.Web.ViewComponents;

/// <summary>Plan M19.8 — tells a student, on a course, assignment, quiz or activity page, that the AI assistant is off there. Renders nothing otherwise.</summary>
public sealed class AiNoticeViewComponent : ViewComponent
{
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);
    private readonly IEduApiClient _api;

    private readonly IPortalText _text;

    public AiNoticeViewComponent(IEduApiClient api, IPortalText text)
    {
        _api = api;
        _text = text;
    }

    /// <summary>The API's answer to "may I use the assistant here?".</summary>
    public sealed record Answer(bool Allowed, string? Message, string? Reason, string? Title)
    {
        /// <summary>Why not, in the person's language (null when allowed).</summary>
        public string? Why(IPortalText text) => Allowed ? null : Reason switch
        {
            "OpenQuiz" => string.Format(text.Text("The AI assistant is off until you finish the quiz \"{0}\"."), Title ?? ""),
            "Item" => string.Format(text.Text("Your teacher has turned the AI assistant off for \"{0}\"."), Title ?? ""),
            "Course" => text.Text("Your teacher has turned the AI assistant off in this course."),
            _ => Message
        };
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        if (!_api.IsConnected() || _api.GetSessionIdentity()?.IsStudent != true || AiPageContext.Of(HttpContext) is not { } place) return Content(string.Empty);
        try
        {
            var raw = await _api.SendV1Async(HttpMethod.Get, $"ai/allowed?kind={place.Kind}&id={place.Id}", null, HttpContext.RequestAborted);
            var answer = raw.Ok && !string.IsNullOrWhiteSpace(raw.Body) ? JsonSerializer.Deserialize<Answer>(raw.Body, Web) : null;
            return answer?.Why(_text) is { Length: > 0 } why ? View(model: why) : Content(string.Empty);
        }
        catch (Exception) { return Content(string.Empty); }
    }
}
