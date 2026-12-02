using Microsoft.AspNetCore.Mvc;
using Tabsan.EduSphere.Application.SchoolReports;
using Tabsan.EduSphere.Web.Models.Portal;

namespace Tabsan.EduSphere.Web.Controllers;

/// <summary>
/// Plan M20.1 — School Reports. Admins: the sets of reports, who writes what, approving, publishing and correcting. Teachers: their
/// courses and the general comments of their class. Students: their reports. Parents use the app.
/// </summary>
public partial class PortalController
{
    [HttpGet]
    public async Task<IActionResult> SchoolReports(CancellationToken ct)
    {
        ViewData["Title"] = "School Reports";
        var model = new SchoolReportsPageModel { IsConnected = _api.IsConnected(), Message = TempData["PortalMessage"]?.ToString() };
        if (!model.IsConnected) return View(model);
        try
        {
            if (_api.GetSessionIdentity() is { IsStudent: true })
            {
                var mine = await _api.SendV1Async(HttpMethod.Get, "school-reports/mine", null, ct);
                model.Mine = ReadJson<List<MyReportDto>>(mine.Body) ?? [];
                if (!mine.Ok) model.Message ??= mine.Message ?? "The reports could not be loaded.";
                return View(model);
            }
            var raw = await _api.SendV1Async(HttpMethod.Get, "school-reports", null, ct);
            if (raw.Ok) model.Rounds = ReadJson<ReportRoundsDto>(raw.Body);
            else model.Message ??= raw.Message ?? "The reports could not be loaded.";
        }
        catch (Exception ex) when (ex is not OperationCanceledException) { model.Message ??= ex.Message; }
        return View(model);
    }

    private IActionResult ReportsDone(string message)
    {
        TempData["PortalMessage"] = message;
        return RedirectToAction(nameof(SchoolReports));
    }

    private IActionResult RoundDone(Guid id, string message, string? show = null, string? @class = null)
    {
        TempData["PortalMessage"] = message;
        return RedirectToAction(nameof(ReportRound), new { id, show, @class });
    }

    private static (Guid Department, int Level)? ClassOf(string? text)
        => text?.Split('|') is [var d, var l] && Guid.TryParse(d, out var department) && int.TryParse(l, out var level) ? (department, level) : null;

    /// <param name="show">Which courses: HandedIn, Open or Approved.</param>
    /// <param name="class">Whose students: department|level.</param>
    [HttpGet]
    public async Task<IActionResult> ReportRound(Guid id, string? show, string? @class, CancellationToken ct)
    {
        ViewData["Title"] = "School Reports";
        var raw = await _api.SendV1Async(HttpMethod.Get, $"school-reports/{id}", null, ct);
        if (!raw.Ok || ReadJson<ReportBoardDto>(raw.Body) is not { } board) return ReportsDone(raw.Message ?? "Reports not found.");
        if (show is not ("HandedIn" or "Open" or "Approved"))
            show = !board.CanManage ? "Open" : new[] { "HandedIn", "Open", "Approved" }.FirstOrDefault(s => board.Courses.Any(c => ReportRoundPageModel.ShowOf(c) == s)) ?? "Open";
        var chosen = ClassOf(@class) is { } c ? board.Classes.FirstOrDefault(x => x.DepartmentId == c.Department && x.Level == c.Level) : board.Classes.Count == 1 ? board.Classes[0] : null;
        return View(new ReportRoundPageModel { Board = board, Show = show, Class = chosen, Message = TempData["PortalMessage"]?.ToString() });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveReportRound(Guid? id, Guid? campusId, int institutionType, int levelFrom, int levelTo, string? name, DateOnly periodFrom, DateOnly periodTo, DateTime? dueAt,
        List<string>? resultTypes, bool showsAttendance, bool showsOutcomes, bool asksRatings, string? message, CancellationToken ct)
    {
        var raw = await _api.SendV1Async(id is null ? HttpMethod.Post : HttpMethod.Put, "school-reports" + (id is { } own ? $"/{own}" : ""),
            new SaveReportRoundRequest(campusId, institutionType, levelFrom, levelTo, name, periodFrom, periodTo, dueAt?.ToUniversalTime() ?? DateTime.UtcNow.AddDays(14), resultTypes, showsAttendance, showsOutcomes,
                asksRatings, message), ct);
        if (!raw.Ok) return id is { } r ? RoundDone(r, raw.Message ?? "That could not be saved.") : ReportsDone(raw.Message ?? "That could not be saved.");
        return RoundDone(ReadJson<ReportBoardDto>(raw.Body)!.Round.Id, id is null ? "The reports are set up. Choose the class teachers, then let the teachers write." : "Saved.");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteReportRound(Guid id, CancellationToken ct)
    {
        var raw = await _api.SendV1Async(HttpMethod.Delete, $"school-reports/{id}", null, ct);
        return raw.Ok ? ReportsDone("Deleted.") : RoundDone(id, raw.Message ?? "That could not be deleted.");
    }

    private async Task<IActionResult> RoundSendAsync(HttpMethod method, Guid id, string path, object? body, string done, CancellationToken ct, string? show = null, string? @class = null)
    {
        var raw = await _api.SendV1Async(method, $"school-reports/{id}/{path}", body, ct);
        return RoundDone(id, raw.Ok ? done : raw.Message ?? "That could not be saved.", show, @class);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> OpenReportRound(Guid id, bool tell, CancellationToken ct) => RoundSendAsync(HttpMethod.Post, id, "open", new ReportTellRequest(tell), "The teachers can write now.", ct);

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> RemindReportTeachers(Guid id, CancellationToken ct) => RoundSendAsync(HttpMethod.Post, id, "remind", null, "The teachers who have not finished were reminded.", ct);

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> ApproveReports(Guid id, CancellationToken ct) => RoundSendAsync(HttpMethod.Post, id, "approve-all", null, "Every course that was handed in is approved.", ct);

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> PublishReports(Guid id, bool tell, bool acceptMissing, CancellationToken ct)
        => RoundSendAsync(HttpMethod.Post, id, "publish", new PublishReportsRequest(tell, acceptMissing), "The reports are published. Families can read them now.", ct);

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> SetReportClassTeacher(Guid id, string? @class, Guid? teacherUserId, CancellationToken ct)
        => ClassOf(@class) is { } c ? RoundSendAsync(HttpMethod.Put, id, "class-teacher", new SetClassTeacherRequest(c.Department, c.Level, teacherUserId), "Saved.", ct)
            : Task.FromResult(RoundDone(id, "Class not found."));

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> HoldReport(Guid id, Guid studentProfileId, bool held, string? reason, string? @class, CancellationToken ct)
        => RoundSendAsync(HttpMethod.Put, id, $"students/{studentProfileId}/held", new HoldReportRequest(held, reason), held ? "This report is held back." : "This report is no longer held back.", ct, null, @class);

    // ── Writing ──────────────────────────────────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> ReportCourse(Guid id, Guid offeringId, CancellationToken ct)
    {
        ViewData["Title"] = "School Reports";
        var raw = await _api.SendV1Async(HttpMethod.Get, $"school-reports/{id}/courses/{offeringId}", null, ct);
        return !raw.Ok || ReadJson<SubjectReportsDto>(raw.Body) is not { } reports ? ReportsDone(raw.Message ?? "Course not found.")
            : View(new ReportCoursePageModel { Reports = reports, AiAvailable = reports.CanWrite && await AiAvailableAsync(ct), Message = TempData["PortalMessage"]?.ToString() });
    }

    private static List<T> Rows<T>(List<Guid>? ids, Func<Guid, int, T> row) => (ids ?? []).Select(row).ToList();

    [HttpPost, ValidateAntiForgeryToken, RequestFormLimits(ValueCountLimit = 10000)]
    public async Task<IActionResult> WriteReportCourse(Guid id, Guid offeringId, List<Guid>? studentIds, List<string?>? comments, List<string?>? efforts, List<string?>? behaviours, bool handIn, CancellationToken ct)
    {
        var raw = await _api.SendV1Async(HttpMethod.Put, $"school-reports/{id}/courses/{offeringId}", new WriteSubjectReportsRequest(
            Rows(studentIds, (s, i) => new WriteSubjectReport(s, comments?.ElementAtOrDefault(i), efforts?.ElementAtOrDefault(i), behaviours?.ElementAtOrDefault(i))), handIn), ct);
        TempData["PortalMessage"] = raw.Ok ? handIn ? "Handed in. The school checks it now." : "Saved." : raw.Message ?? "That could not be saved.";
        return RedirectToAction(nameof(ReportCourse), new { id, offeringId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DecideReportCourse(Guid id, Guid offeringId, bool approve, string? note, CancellationToken ct)
    {
        var raw = await _api.SendV1Async(HttpMethod.Post, $"school-reports/{id}/courses/{offeringId}/decide", new DecideReportCourseRequest(approve, note), ct);
        if (raw.Ok) return RoundDone(id, approve ? "The course is approved." : "Sent back to the teacher.");
        TempData["PortalMessage"] = raw.Message ?? "That could not be saved.";
        return RedirectToAction(nameof(ReportCourse), new { id, offeringId });
    }

    [HttpGet]
    public async Task<IActionResult> ReportClass(Guid id, Guid departmentId, int level, CancellationToken ct)
    {
        ViewData["Title"] = "School Reports";
        var raw = await _api.SendV1Async(HttpMethod.Get, $"school-reports/{id}/general?departmentId={departmentId}&level={level}", null, ct);
        return !raw.Ok || ReadJson<GeneralCommentsDto>(raw.Body) is not { } reports ? ReportsDone(raw.Message ?? "Class not found.")
            : View(new ReportClassPageModel { Reports = reports, AiAvailable = reports.CanWrite && await AiAvailableAsync(ct), Message = TempData["PortalMessage"]?.ToString() });
    }

    [HttpPost, ValidateAntiForgeryToken, RequestFormLimits(ValueCountLimit = 10000)]
    public async Task<IActionResult> WriteReportClass(Guid id, Guid departmentId, int level, List<Guid>? studentIds, List<string?>? comments, CancellationToken ct)
    {
        var raw = await _api.SendV1Async(HttpMethod.Put, $"school-reports/{id}/general",
            new WriteGeneralCommentsRequest(departmentId, level, Rows(studentIds, (s, i) => new WriteGeneralComment(s, comments?.ElementAtOrDefault(i)))), ct);
        TempData["PortalMessage"] = raw.Ok ? "Saved." : raw.Message ?? "That could not be saved.";
        return RedirectToAction(nameof(ReportClass), new { id, departmentId, level });
    }

    /// <summary>Keeps or removes a sentence to use again; the page's script shows the new list.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveReportPhrase(Guid? removeId, string? text, CancellationToken ct)
    {
        var raw = removeId is { } gone ? await _api.SendV1Async(HttpMethod.Delete, $"school-reports/phrases/{gone}", null, ct)
            : await _api.SendV1Async(HttpMethod.Post, "school-reports/phrases", new SaveReportPhraseRequest(text), ct);
        return raw.Ok ? Json(ReadJson<List<ReportPhraseDto>>(raw.Body) ?? []) : StatusCode(raw.Status, new { message = raw.Message ?? "That could not be saved." });
    }

    // ── One student's report ─────────────────────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> StudentReport(Guid id, Guid studentProfileId, CancellationToken ct)
    {
        ViewData["Title"] = "School Reports";
        var raw = await _api.SendV1Async(HttpMethod.Get, $"school-reports/{id}/students/{studentProfileId}", null, ct);
        return !raw.Ok || ReadJson<StudentReportDto>(raw.Body) is not { } report ? ReportsDone(raw.Message ?? "Report not found.")
            : View(new StudentReportPageModel
            {
                Report = report, IsFamily = _api.GetSessionIdentity() is { IsStudent: true }, AiAvailable = report.CanCorrect && await AiAvailableAsync(ct), Message = TempData["PortalMessage"]?.ToString()
            });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CorrectReport(Guid id, Guid studentProfileId, List<Guid>? offeringIds, List<string?>? comments, List<string?>? efforts, List<string?>? behaviours, string? generalComment, bool tell,
        CancellationToken ct)
    {
        var raw = await _api.SendV1Async(HttpMethod.Put, $"school-reports/{id}/students/{studentProfileId}", new CorrectReportRequest(generalComment,
            Rows(offeringIds, (o, i) => new CorrectSubjectReport(o, comments?.ElementAtOrDefault(i), efforts?.ElementAtOrDefault(i), behaviours?.ElementAtOrDefault(i))), tell), ct);
        TempData["PortalMessage"] = raw.Ok ? "Saved." : raw.Message ?? "That could not be saved.";
        return RedirectToAction(nameof(StudentReport), new { id, studentProfileId });
    }

    [HttpGet]
    public Task<IActionResult> DownloadReport(Guid id, Guid studentProfileId, CancellationToken ct) => ReportFileAsync($"{id}/students/{studentProfileId}/pdf", id, ct);

    [HttpGet]
    public Task<IActionResult> DownloadClassReports(Guid id, string? @class, CancellationToken ct)
        => ReportFileAsync(ClassOf(@class) is { } c ? $"{id}/pdf?departmentId={c.Department}&level={c.Level}" : $"{id}/pdf", id, ct);

    private async Task<IActionResult> ReportFileAsync(string path, Guid id, CancellationToken ct)
    {
        var (file, message) = await _api.SchoolReportFileAsync(path, ct);
        if (file is not null) return File(file.Content, file.ContentType, file.FileName);
        return _api.GetSessionIdentity() is { IsStudent: true } ? ReportsDone(message!) : RoundDone(id, message!);
    }
}
