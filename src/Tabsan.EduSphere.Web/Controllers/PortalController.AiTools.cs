using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Tabsan.EduSphere.Application.AiTools;
using Tabsan.EduSphere.Application.DTOs.Quizzes;
using Tabsan.EduSphere.Application.Quizzes.Grading;

namespace Tabsan.EduSphere.Web.Controllers;

/// <summary>
/// AI help for teachers: quiz questions drafted from a topic or a passage, a rubric drafted from an assignment, and lesson
/// text rewritten in the content editor. Drafts are kept in the person's session until they choose what to keep; nothing
/// reaches a course until it goes through the usual quiz and rubric saving, where the API checks it like anything else.
/// </summary>
public partial class PortalController
{
    private const string AiStatusKey = "ai-teacher-status";
    private const string AiQuizDraftsKey = "ai-quiz-drafts:";
    private const string AiRubricDraftKey = "ai-rubric-draft:";
    private static readonly JsonSerializerOptions AiJson = new(JsonSerializerDefaults.Web);

    private static bool IsTeachingStaff(Models.Portal.SessionIdentity? identity)
        => identity is not null && (identity.IsFaculty || identity.IsAdmin || identity.IsSuperAdmin);

    /// <summary>Whether AI is set up (and licensed) for this person; remembered for a few minutes.</summary>
    private async Task<bool> AiAvailableAsync(CancellationToken ct)
    {
        if (!_api.IsConnected() || !IsTeachingStaff(_api.GetSessionIdentity())) return false;
        var session = HttpContext.Session;
        if (session.GetString(AiStatusKey) is { } cached && cached.Split('|') is [var flag, var ticks]
            && long.TryParse(ticks, out var at) && DateTime.UtcNow.Ticks - at < TimeSpan.FromMinutes(5).Ticks)
            return flag == "1";
        var available = false;
        try
        {
            var raw = await _api.TeacherAiSendAsync(HttpMethod.Get, "status", null, ct);
            if (raw.Ok) available = JsonSerializer.Deserialize<AiStatusDto>(raw.Body, AiJson)?.Available == true;
        }
        catch (Exception ex) when (ex is not OperationCanceledException) { available = false; }
        session.SetString(AiStatusKey, (available ? "1" : "0") + "|" + DateTime.UtcNow.Ticks);
        return available;
    }

    private static T? ReadJson<T>(string? json) where T : class
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try { return JsonSerializer.Deserialize<T>(json, AiJson); }
        catch (JsonException) { return null; }
    }

    /// <summary>For the content editor's AI button.</summary>
    [HttpGet]
    public async Task<IActionResult> AiStatus(CancellationToken ct) => Json(new { available = await AiAvailableAsync(ct) });

    // ═════════════════════════════════════════════════════════════════════════
    // Quiz questions
    // ═════════════════════════════════════════════════════════════════════════

    internal List<DraftQuestionDto>? AiQuizDrafts(Guid quizId) => ReadJson<List<DraftQuestionDto>>(HttpContext.Session.GetString(AiQuizDraftsKey + quizId));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DraftQuizQuestions(Guid quizId, string? topic, string? source, int count, List<string>? types, string? level, string? language, CancellationToken ct)
    {
        if (RequireQuizStaff() is { } denied) return denied;
        try
        {
            var raw = await _api.TeacherAiSendAsync(HttpMethod.Post, $"questions?kind=Quiz&id={quizId}",
                new DraftQuestionsRequest(topic, source, count <= 0 ? 5 : count, types, level, language), ct);
            if (!raw.Ok) return BackToBuilder(quizId, raw.Message ?? "The AI did not give an answer that could be used. Try again.", anchor: "ai-questions");
            var drafts = ReadJson<List<DraftQuestionDto>>(raw.Body) ?? [];
            HttpContext.Session.SetString(AiQuizDraftsKey + quizId, JsonSerializer.Serialize(drafts, AiJson));
            return BackToBuilder(quizId, "Draft questions are ready. Check them, then add the ones you want.", anchor: "ai-questions");
        }
        catch (Exception ex) when (ex is not OperationCanceledException) { return BackToBuilder(quizId, ex.Message, anchor: "ai-questions"); }
    }

    /// <summary>The question to save for a draft: short answers become one marked blank with the accepted answers.</summary>
    [NonAction]
    public static AddQuestionRequest DraftToQuestion(Guid quizId, DraftQuestionDto d, int order) => d.Type switch
    {
        "ShortAnswer" when d.Accepted.Count > 0 => new AddQuestionRequest(quizId, d.Text + " [[b1]]", "FillInBlank", d.Marks, order, [],
            QuizJson.Write(new FillInBlankConfig([new BlankDefinition("b1", d.Accepted)]))),
        "MultipleChoice" or "TrueFalse" => new AddQuestionRequest(quizId, d.Text, d.Type, d.Marks, order,
            d.Options.Select((o, i) => new AddOptionRequest(o.Text, o.IsCorrect, i + 1)).ToList()),
        "ShortAnswer" => new AddQuestionRequest(quizId, d.Text, "ShortAnswer", d.Marks, order, []),
        _ => new AddQuestionRequest(quizId, d.Text, "Essay", d.Marks, order, [])
    };

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddDraftQuestions(Guid quizId, List<int>? chosen, CancellationToken ct)
    {
        if (RequireQuizStaff() is { } denied) return denied;
        var drafts = AiQuizDrafts(quizId);
        if (drafts is null || drafts.Count == 0) return BackToBuilder(quizId, "There are no draft questions to add.", anchor: "ai-questions");
        var picked = (chosen ?? []).Where(i => i >= 0 && i < drafts.Count).Distinct().Order().ToList();
        if (picked.Count == 0) return BackToBuilder(quizId, "Tick the questions to add.", anchor: "ai-questions");
        var added = 0;
        try
        {
            var quiz = await _api.GetQuizBuilderAsync(quizId, ct);
            if (quiz is null) return RedirectToAction(nameof(Quizzes));
            var order = quiz.Questions.Select(q => q.OrderIndex).Concat((quiz.Groups ?? []).Select(g => g.OrderIndex)).DefaultIfEmpty(0).Max();
            foreach (var i in picked)
            {
                await _api.AddQuizQuestionAsync(DraftToQuestion(quizId, drafts[i], ++order), ct);
                added++;
            }
            HttpContext.Session.Remove(AiQuizDraftsKey + quizId);
            return BackToBuilder(quizId, $"{added} question(s) added.", anchor: "questions");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Keep the drafts not yet added, so the teacher can try them again.
            var left = drafts.Where((_, i) => !picked.Take(added).Contains(i)).ToList();
            HttpContext.Session.SetString(AiQuizDraftsKey + quizId, JsonSerializer.Serialize(left, AiJson));
            return BackToBuilder(quizId, ex.Message, anchor: "ai-questions");
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult DiscardDraftQuestions(Guid quizId)
    {
        if (RequireQuizStaff() is { } denied) return denied;
        HttpContext.Session.Remove(AiQuizDraftsKey + quizId);
        return BackToBuilder(quizId, "Draft questions removed.", anchor: "ai-questions");
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Rubrics
    // ═════════════════════════════════════════════════════════════════════════

    internal DraftRubricDto? AiRubricDraft(Guid assignmentId) => ReadJson<DraftRubricDto>(HttpContext.Session.GetString(AiRubricDraftKey + assignmentId));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DraftRubric(Guid offeringId, Guid assignmentId, int criteria, string? level, string? language, CancellationToken ct)
    {
        if (!_api.IsConnected()) return RedirectToAction(nameof(Dashboard));
        try
        {
            var assignment = (await _api.GetAssignmentsByOfferingAsync(offeringId, ct)).FirstOrDefault(a => a.Id == assignmentId);
            if (assignment is null)
            {
                TempData["Message"] = "Choose an assignment first.";
                return RedirectToAction(nameof(RubricManage), new { offeringId });
            }
            var raw = await _api.TeacherAiSendAsync(HttpMethod.Post, $"rubric?kind=Assignment&id={assignmentId}",
                new DraftRubricRequest(assignment.Title, assignment.Description, assignment.TotalMarks, criteria <= 0 ? 4 : criteria, level, language), ct);
            if (raw.Ok && ReadJson<DraftRubricDto>(raw.Body) is { } draft)
            {
                HttpContext.Session.SetString(AiRubricDraftKey + assignmentId, JsonSerializer.Serialize(draft, AiJson));
                TempData["Message"] = "A draft rubric is in the form below. Check it, change anything you need, then save it.";
            }
            else TempData["Message"] = raw.Message ?? "The AI did not give an answer that could be used. Try again.";
        }
        catch (Exception ex) when (ex is not OperationCanceledException) { TempData["Message"] = "Error: " + ex.Message; }
        return RedirectToAction(nameof(RubricManage), new { offeringId, assignmentId });
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Content editor
    // ═════════════════════════════════════════════════════════════════════════

    public sealed record AiRewriteForm(string? Html, string? Action);

    /// <summary>The editor's AI button: the API's answer (cleaned HTML, or a message) as JSON.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AiRewrite([FromForm] AiRewriteForm form, CancellationToken ct)
    {
        if (!_api.IsConnected() || !IsTeachingStaff(_api.GetSessionIdentity()))
            return StatusCode(403, new { message = "AI help is available to teaching staff." });
        try
        {
            var raw = await _api.TeacherAiSendAsync(HttpMethod.Post, "rewrite", new RewriteRequest(form.Html, form.Action), ct);
            if (raw.Ok && ReadJson<RewriteDto>(raw.Body) is { } done) return Json(new { html = done.Html });
            return StatusCode(raw.Ok ? 502 : raw.Status, new { message = raw.Message ?? "The AI did not give an answer that could be used. Try again." });
        }
        catch (Exception ex) when (ex is not OperationCanceledException) { return StatusCode(502, new { message = ex.Message }); }
    }
}
