using System.Globalization;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Tabsan.EduSphere.Application.Classes;
using Tabsan.EduSphere.Web.Models.Portal;

namespace Tabsan.EduSphere.Web.Controllers;

/// <summary>
/// Plan M19.9 — Class Builder (admins: plan, balance, change by drag and drop, publish, enrol each class in its courses) and
/// Class Requests (students name friends, teachers make requests; both see published classes).
/// </summary>
public partial class PortalController
{
    private const string ClassEnrolResultKey = "ClassEnrolResult";

    [HttpGet]
    public async Task<IActionResult> ClassBuilder(Guid? id, CancellationToken ct)
    {
        ViewData["Title"] = "Class Builder";
        var model = new ClassBuilderPageModel { IsConnected = _api.IsConnected(), Message = TempData["PortalMessage"]?.ToString() };
        if (!model.IsConnected) return View(model);
        if (_api.GetSessionIdentity() is not { } who || !(who.IsAdmin || who.IsSuperAdmin)) return RedirectToAction(nameof(Dashboard));
        try
        {
            if (id is { } plan)
            {
                var raw = await _api.SendV1Async(HttpMethod.Get, $"class-plans/{plan}", null, ct);
                if (raw.Ok) model.Board = ReadJson<ClassPlanBoardDto>(raw.Body);
                else model.Message ??= raw.Message ?? "The class plan could not be loaded.";
                if (model.Board is { Plan.Status: "Published" } board) await LoadClassCoursesAsync(model, board, ct);
            }
            if (model.Board is null)
            {
                var plans = await _api.SendV1Async(HttpMethod.Get, "class-plans", null, ct);
                if (plans.Ok) model.Plans = ReadJson<List<ClassPlanSummaryDto>>(plans.Body) ?? [];
                else model.Message ??= plans.Message ?? "The class plans could not be loaded.";
                var levels = await _api.SendV1Async(HttpMethod.Get, "class-plans/levels", null, ct);
                if (levels.Ok) model.Levels = ReadJson<List<ClassPlanLevelDto>>(levels.Body) ?? [];
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException) { model.Message ??= ex.Message; }
        return View(model);
    }

    private async Task LoadClassCoursesAsync(ClassBuilderPageModel model, ClassPlanBoardDto board, CancellationToken ct)
    {
        if (TempData[ClassEnrolResultKey] is string result) model.Enrolled = ReadJson<BulkEnrollmentResult>(result);
        try
        {
            var level = EnrollmentsPageModel.LevelOf(board.Plan.ToLevel);
            model.Offerings = (await _api.GetEnrollmentWorkspaceAsync(board.DepartmentId, ct)).Offerings.Where(o => o.CanEnroll)
                .OrderBy(o => EnrollmentsPageModel.LevelOf(o.SemesterName) == level ? 0 : 1).ThenBy(o => o.SemesterName).ThenBy(o => o.CourseCode).ToList();
        }
        catch (Exception ex) when (ex is not OperationCanceledException) { model.Message ??= ex.Message; }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateClassPlan(string? level, bool moveUp, string? name, string? classes, int maxSize, int friendsEach, CancellationToken ct)
    {
        if (level?.Split('|') is not [var program, var number] || !Guid.TryParse(program, out var programId) || !int.TryParse(number, out var from))
            return ClassPlanDone(null, "Choose the students' present class.");
        var raw = await _api.SendV1Async(HttpMethod.Post, "class-plans", new CreateClassPlanRequest(programId, from, moveUp, name, ClassNames(classes), maxSize, friendsEach), ct);
        return raw.Ok ? ClassPlanDone(ReadJson<ClassPlanBoardDto>(raw.Body)?.Plan.Id, "Class plan created.") : ClassPlanDone(null, raw.Message ?? "The class plan could not be created.");
    }

    private static List<string> ClassNames(string? text) => (text ?? "").Split([',', '\n', ';', '،'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();

    private IActionResult ClassPlanDone(Guid? id, string message)
    {
        TempData["PortalMessage"] = message;
        return RedirectToAction(nameof(ClassBuilder), new { id });
    }

    private async Task<IActionResult> ClassPlanSendAsync(HttpMethod method, Guid id, string path, object? body, string done, CancellationToken ct)
    {
        var raw = await _api.SendV1Async(method, $"class-plans/{id}{path}", body, ct);
        return ClassPlanDone(id, raw.Ok ? done : raw.Message ?? "That could not be saved.");
    }

    /// <param name="classIds">The existing classes, in the order of the names ("" for a new one).</param>
    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> SaveClassPlan(Guid id, string? name, int maxSize, int friendsEach, List<string?>? classIds, List<string?>? classNames, List<string?>? teacherIds, CancellationToken ct)
    {
        var classes = (classNames ?? []).Select((n, i) => new PlannedClassRequest(Guid.TryParse(classIds?.ElementAtOrDefault(i), out var c) ? c : null, n,
            Guid.TryParse(teacherIds?.ElementAtOrDefault(i), out var t) ? t : null)).ToList();
        return ClassPlanSendAsync(HttpMethod.Put, id, "", new SaveClassPlanRequest(name, maxSize, friendsEach, classes), "Saved.", ct);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteClassPlan(Guid id, CancellationToken ct)
    {
        var raw = await _api.SendV1Async(HttpMethod.Delete, $"class-plans/{id}", null, ct);
        return ClassPlanDone(raw.Ok ? null : id, raw.Ok ? "Class plan deleted." : raw.Message ?? "The class plan could not be deleted.");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> SyncClassPlan(Guid id, CancellationToken ct) => ClassPlanSendAsync(HttpMethod.Post, id, "/sync", null, "The students are up to date.", ct);

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> BalanceClassPlan(Guid id, bool keepPlaced, CancellationToken ct)
        => ClassPlanSendAsync(HttpMethod.Post, id, "/balance", new BalanceClassesRequest(keepPlaced), "The classes are balanced.", ct);

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> OpenClassRequests(Guid id, DateTime? until, bool tell, CancellationToken ct)
        => ClassPlanSendAsync(HttpMethod.Post, id, "/requests/open", new OpenClassRequestsRequest((until ?? default).Date.AddHours(23).AddMinutes(59), tell), "Families can send requests.", ct);

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> CloseClassRequests(Guid id, CancellationToken ct) => ClassPlanSendAsync(HttpMethod.Post, id, "/requests/close", null, "Requests are closed.", ct);

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> PublishClassPlan(Guid id, bool tell, bool acceptProblems, CancellationToken ct)
        => ClassPlanSendAsync(HttpMethod.Post, id, "/publish", new PublishClassPlanRequest(tell, acceptProblems), "The classes are published.", ct);

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> ReopenClassPlan(Guid id, CancellationToken ct)
        => ClassPlanSendAsync(HttpMethod.Post, id, "/reopen", null, "The plan is open for changes. Families do not see the classes until you publish them again.", ct);

    // ── The board (called by class-builder.js; each answers with the board again) ──

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> PlaceClassStudent(Guid id, Guid studentProfileId, Guid? classId, CancellationToken ct)
        => ClassBoard(await _api.SendV1Async(HttpMethod.Put, $"class-plans/{id}/students/{studentProfileId}/class", new PlaceStudentRequest(classId), ct));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveClassStudent(Guid id, Guid studentProfileId, bool locked, string? label, CancellationToken ct)
        => ClassBoard(await _api.SendV1Async(HttpMethod.Put, $"class-plans/{id}/students/{studentProfileId}", new SaveClassStudentRequest(locked, label), ct));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DecideClassRequest(Guid id, Guid requestId, bool must, bool declined, Guid? otherStudentProfileId, CancellationToken ct)
        => ClassBoard(await _api.SendV1Async(HttpMethod.Put, $"class-plans/{id}/requests/{requestId}", new DecideClassRequestRequest(must, declined, otherStudentProfileId), ct));

    private IActionResult ClassBoard(Services.ApiRaw raw)
        => raw.Ok && ReadJson<ClassPlanBoardDto>(raw.Body) is { } board ? PartialView("_ClassBoard", board)
            : StatusCode(raw.Ok ? 502 : 400, new { message = HttpContext.RequestServices.GetRequiredService<Localization.IPortalText>().Text(raw.Message ?? "That could not be saved.") });

    // ── Published classes ────────────────────────────────────────────────────

    /// <summary>
    /// Enrols a class's students in the chosen courses, with the usual checks (seats, prerequisites, clashes). While this year's
    /// courses still run, next year's clash with them: the admin may leave the timetable check out.
    /// </summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EnrolPlannedClass(Guid id, Guid classId, List<Guid>? offeringIds, bool ignoreClashes, CancellationToken ct)
    {
        var raw = await _api.SendV1Async(HttpMethod.Get, $"class-plans/{id}", null, ct);
        var board = raw.Ok ? ReadJson<ClassPlanBoardDto>(raw.Body) : null;
        if (board is not { Plan.Status: "Published" } || board.Classes.FirstOrDefault(c => c.Id == classId) is not { } c) return ClassPlanDone(id, raw.Message ?? "Publish the classes first.");
        if (offeringIds is not { Count: > 0 } || c.Students.Count == 0) return ClassPlanDone(id, "Choose at least one course.");
        try
        {
            var r = await _api.BulkEnrollAsync(offeringIds, c.Students.Select(s => s.StudentProfileId).ToList(), ignoreClashes,
                ignoreClashes ? $"Class builder: {c.Name}, {board.Plan.Name}" : null, ct);
            TempData[ClassEnrolResultKey] = JsonSerializer.Serialize(new BulkEnrollmentResult
            {
                Enrolled = r.Enrolled, Waitlisted = r.Waitlisted, AlreadyEnrolled = r.AlreadyEnrolled, Skipped = r.Skipped,
                Results = r.Results.Where(x => x.Outcome is "Skipped" or "Waitlisted").Take(40).Select(Short).ToList()
            });
            return RedirectToAction(nameof(ClassBuilder), new { id });
        }
        catch (Exception ex) when (ex is not OperationCanceledException) { return ClassPlanDone(id, ex.Message); }
    }

    /// <summary>The reason without every lesson that clashes ("Timetable clash detected. (Maths (Monday …").</summary>
    private static BulkEnrollmentOutcomeItem Short(BulkEnrollmentOutcomeItem x)
    {
        if (x.Message.StartsWith("Timetable clash detected.", StringComparison.Ordinal)) x.Message = "Timetable clash detected.";
        return x;
    }

    [HttpGet]
    public async Task<IActionResult> ExportClassPlan(Guid id, CancellationToken ct)
    {
        var raw = await _api.SendV1Async(HttpMethod.Get, $"class-plans/{id}", null, ct);
        if (!raw.Ok || ReadJson<ClassPlanBoardDto>(raw.Body) is not { } board) return ClassPlanDone(null, raw.Message ?? "The class plan could not be loaded.");
        var csv = new StringBuilder("Class,Teacher,Student,Registration number,Average,Support plan,Group\r\n");
        void Row(PlannedClassDto? c, ClassPlanStudentDto s) => csv.Append(string.Join(",", new[]
        {
            c?.Name, c?.Teacher, s.Name, s.RegistrationNumber, s.Average?.ToString("0.##", CultureInfo.InvariantCulture), s.SupportPlan ? "Yes" : "No", s.Label
        }.Select(CsvCell))).Append("\r\n");
        foreach (var c in board.Classes) foreach (var s in c.Students) Row(c, s);
        foreach (var s in board.WithoutClass) Row(null, s);
        var name = new string(board.Plan.Name.Select(c => char.IsLetterOrDigit(c) ? c : '-').ToArray()).Trim('-');
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray(), "text/csv; charset=utf-8", $"classes-{name}.csv");
    }

    // ── Requests ─────────────────────────────────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> ClassRequests(CancellationToken ct)
    {
        ViewData["Title"] = "Class Requests";
        var model = new ClassRequestsPageModel { IsConnected = _api.IsConnected(), Message = TempData["PortalMessage"]?.ToString() };
        if (!model.IsConnected) return View(model);
        var who = _api.GetSessionIdentity();
        if (who is { IsAdmin: true } or { IsSuperAdmin: true }) return RedirectToAction(nameof(ClassBuilder));
        model.IsTeacher = who is { IsFaculty: true };
        try
        {
            var raw = await _api.SendV1Async(HttpMethod.Get, model.IsTeacher ? "class-plans/teaching" : "class-plans/family", null, ct);
            if (!raw.Ok) model.Message ??= raw.Message ?? "The class requests could not be loaded.";
            else if (model.IsTeacher) model.Teaching = ReadJson<List<TeacherClassPlanDto>>(raw.Body) ?? [];
            else model.Mine = ReadJson<List<FamilyClassPlanDto>>(raw.Body) ?? [];
        }
        catch (Exception ex) when (ex is not OperationCanceledException) { model.Message ??= ex.Message; }
        return View(model);
    }

    /// <summary>From Class Requests (students, teachers) and, with <paramref name="builder"/>, from the admin's board.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddClassRequest(Guid id, Guid studentProfileId, Guid? otherStudentProfileId, string? otherName, string? kind, string? note, bool must, bool builder, CancellationToken ct)
    {
        var raw = await _api.SendV1Async(HttpMethod.Post, $"class-plans/{id}/requests", new AddClassRequestRequest(studentProfileId, otherStudentProfileId, otherName, kind ?? "Together", note, must), ct);
        return ClassRequestDone(id, builder, raw.Ok ? "Request saved." : raw.Message ?? "That could not be saved.");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveClassRequest(Guid id, Guid requestId, bool builder, CancellationToken ct)
    {
        var raw = await _api.SendV1Async(HttpMethod.Delete, $"class-plans/{id}/requests/{requestId}", null, ct);
        return ClassRequestDone(id, builder, raw.Ok ? "Request removed." : raw.Message ?? "That could not be saved.");
    }

    private IActionResult ClassRequestDone(Guid id, bool builder, string message)
    {
        if (builder) return ClassPlanDone(id, message);
        TempData["PortalMessage"] = message;
        return RedirectToAction(nameof(ClassRequests));
    }
}
