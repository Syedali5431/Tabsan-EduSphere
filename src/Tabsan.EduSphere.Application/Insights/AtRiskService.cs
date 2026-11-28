using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Tabsan.EduSphere.Application.Interfaces;
using Tabsan.EduSphere.Application.Lms.Activities;
using Tabsan.EduSphere.Domain.Insights;
using Tabsan.EduSphere.Domain.Notifications;

namespace Tabsan.EduSphere.Application.Insights;

/// <summary>
/// Students at risk: checks every student of a course with the <see cref="RiskModel"/>, keeps the checks, tells the teacher
/// once when a student becomes high risk, and lets staff record that they followed a student up.
/// </summary>
public sealed class AtRiskService
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly IRiskStore _store;
    private readonly INotificationService? _notifications;
    private readonly RiskModelOptions _options;
    private readonly ILogger<AtRiskService> _logger;

    public AtRiskService(IRiskStore store, INotificationService? notifications = null, IOptions<RiskModelOptions>? options = null, ILogger<AtRiskService>? logger = null)
    {
        _store = store;
        _notifications = notifications;
        _options = options?.Value ?? new RiskModelOptions();
        _logger = logger ?? NullLogger<AtRiskService>.Instance;
    }

    private async Task<bool> CanSeeAsync(InsightActor actor, RiskOffering o, CancellationToken ct)
    {
        if (actor.Role == "SuperAdmin") return true; // super admins look after every school
        if (actor.TenantId is { } t && o.TenantId is { } ot && t != ot) return false;
        if (actor.Role == "Faculty" && o.TeacherUserId == actor.UserId) return true;
        return actor.Role is "Admin" or "Faculty" && (await _store.DepartmentsOfAsync(actor.UserId, actor.Role, ct)).Contains(o.DepartmentId);
    }

    /// <summary>Checks the course now and lists its students, most at risk first.</summary>
    public async Task<ActivityResult<CourseRiskDto>> CourseAsync(InsightActor actor, Guid offeringId, DateTime now, CancellationToken ct = default)
    {
        if (!actor.IsStaff) return ActivityResult<CourseRiskDto>.Forbidden("Only staff can see students at risk.");
        var offering = await _store.OfferingAsync(offeringId, ct);
        if (offering is null) return ActivityResult<CourseRiskDto>.NotFound("Course not found.");
        if (!await CanSeeAsync(actor, offering, ct)) return ActivityResult<CourseRiskDto>.Forbidden("You cannot see this course.");

        // The teacher looking at the list has seen who is at risk: they are not told again.
        var (students, flags, _) = await EvaluateAsync(offering, now, notify: false, seenBy: offering.TeacherUserId == actor.UserId, ct);
        return ActivityResult<CourseRiskDto>.Success(await ToCourseDtoAsync(offering, students, flags, now, ct));
    }

    /// <summary>Records that someone followed the student up; it stands until the student's risk rises.</summary>
    public async Task<ActivityResult<StudentRiskDto>> AcknowledgeAsync(InsightActor actor, Guid offeringId, Guid studentProfileId, string? note, DateTime now,
        CancellationToken ct = default)
    {
        if (!actor.IsStaff) return ActivityResult<StudentRiskDto>.Forbidden("Only staff can see students at risk.");
        var offering = await _store.OfferingAsync(offeringId, ct);
        if (offering is null) return ActivityResult<StudentRiskDto>.NotFound("Course not found.");
        if (!await CanSeeAsync(actor, offering, ct)) return ActivityResult<StudentRiskDto>.Forbidden("You cannot see this course.");
        var (students, flags, _) = await EvaluateAsync(offering, now, notify: false, seenBy: offering.TeacherUserId == actor.UserId, ct);
        var flag = flags.FirstOrDefault(f => f.StudentProfileId == studentProfileId);
        var student = students.FirstOrDefault(s => s.StudentProfileId == studentProfileId);
        if (flag is null || student is null) return ActivityResult<StudentRiskDto>.NotFound("This student is not in this course.");
        try { flag.Acknowledge(actor.UserId, note, now); }
        catch (InvalidOperationException ex) { return ActivityResult<StudentRiskDto>.Invalid(ex.Message); }
        catch (ArgumentException ex) { return ActivityResult<StudentRiskDto>.Invalid(ex.Message); }
        await _store.SaveAsync(ct);
        var names = await _store.NamesAsync([actor.UserId], ct);
        return ActivityResult<StudentRiskDto>.Success(ToStudentDto(student, flag, RiskModel.Assess(student.Signals, now, _options), names));
    }

    /// <summary>The courses running now that the actor sees, with how many students are at risk, and the students at risk in several.</summary>
    public async Task<ActivityResult<RiskOverviewDto>> OverviewAsync(InsightActor actor, DateTime now, CancellationToken ct = default)
    {
        if (!actor.IsStaff) return ActivityResult<RiskOverviewDto>.Forbidden("Only staff can see students at risk.");
        var offerings = await _store.CurrentOfferingsAsync(actor, now, ct);
        var ids = offerings.Select(o => o.OfferingId).ToList();
        var flags = await _store.FlagsAsync(ids, ct);
        var enrolled = await _store.EnrolledCountsAsync(ids, ct);
        var teachers = await _store.NamesAsync(offerings.Where(o => o.TeacherUserId is not null).Select(o => o.TeacherUserId!.Value).Distinct().ToList(), ct);
        var byOffering = flags.ToLookup(f => f.OfferingId);
        var courses = offerings.Select(o =>
        {
            var f = byOffering[o.OfferingId].ToList();
            return new CourseRiskSummaryDto(o.OfferingId, o.Course, o.TeacherUserId is { } t && teachers.TryGetValue(t, out var n) ? n : null,
                enrolled.TryGetValue(o.OfferingId, out var e) ? e : 0, f.Count(x => x.Level == RiskLevel.High), f.Count(x => x.Level == RiskLevel.Medium),
                f.Count == 0 ? null : f.Max(x => x.EvaluatedAt), o.School);
        }).OrderByDescending(c => c.High).ThenByDescending(c => c.Medium).ThenBy(c => c.Course).ToList();

        var courseNames = offerings.ToDictionary(o => o.OfferingId, o => o.Course);
        var atRisk = flags.Where(f => f.Level >= RiskLevel.Medium).GroupBy(f => f.StudentProfileId)
            .Select(g => (Id: g.Key, High: g.Count(f => f.Level == RiskLevel.High), Medium: g.Count(f => f.Level == RiskLevel.Medium),
                Courses: g.OrderByDescending(f => f.Level).Select(f => courseNames[f.OfferingId]).ToList()))
            .Where(x => x.High >= 2 || x.High + x.Medium >= 2)
            .OrderByDescending(x => x.High).ThenByDescending(x => x.Medium).Take(50).ToList();
        var people = await _store.StudentsAsync(atRisk.Select(x => x.Id).ToList(), ct);
        var students = atRisk.Where(x => people.ContainsKey(x.Id))
            .Select(x => new StudentRiskSummaryDto(x.Id, people[x.Id].Name, people[x.Id].RegistrationNumber, x.High, x.Medium, x.Courses)).ToList();
        return ActivityResult<RiskOverviewDto>.Success(new RiskOverviewDto(courses, students));
    }

    /// <summary>Checks every course the actor sees now (admins, so the overview is up to date).</summary>
    public async Task<ActivityResult<int>> RefreshAsync(InsightActor actor, DateTime now, CancellationToken ct = default)
    {
        if (actor.Role is not ("SuperAdmin" or "Admin" or "Faculty")) return ActivityResult<int>.Forbidden("Only staff can see students at risk.");
        var offerings = await _store.CurrentOfferingsAsync(actor, now, ct);
        foreach (var o in offerings) await EvaluateAsync(o, now, notify: true, seenBy: o.TeacherUserId == actor.UserId, ct);
        return ActivityResult<int>.Success(offerings.Count);
    }

    /// <summary>The scheduled check of every course running now; teachers are told about newly high-risk students. Returns how many were told about.</summary>
    public async Task<int> CheckAllAsync(DateTime now, CancellationToken ct = default)
    {
        var told = 0;
        foreach (var o in await _store.CurrentOfferingsAsync(null, now, ct))
        {
            try { told += (await EvaluateAsync(o, now, notify: true, seenBy: false, ct)).Told; }
            catch (Exception ex) when (ex is not OperationCanceledException) { _logger.LogWarning(ex, "Students-at-risk check of course {Offering} failed.", o.OfferingId); }
        }
        return told;
    }

    /// <summary>Checks every student of the course and keeps the checks. Teachers are told (when <paramref name="notify"/>) about newly high-risk students,
    /// unless they are the one looking (<paramref name="seenBy"/>).</summary>
    private async Task<(IReadOnlyList<RiskStudentSignals> Students, List<StudentRiskFlag> Flags, int Told)> EvaluateAsync(RiskOffering o, DateTime now, bool notify,
        bool seenBy, CancellationToken ct)
    {
        var students = await _store.SignalsAsync(o.OfferingId, now, ct);
        var flags = await _store.FlagsAsync(o.OfferingId, ct);
        var byStudent = flags.ToDictionary(f => f.StudentProfileId);
        var toTell = new List<RiskStudentSignals>();
        foreach (var s in students)
        {
            var assessment = RiskModel.Assess(s.Signals, now, _options);
            if (!byStudent.TryGetValue(s.StudentProfileId, out var flag))
            {
                flag = new StudentRiskFlag(o.OfferingId, s.StudentProfileId);
                _store.Add(flag);
                flags.Add(flag);
                byStudent[s.StudentProfileId] = flag;
            }
            var reasons = JsonSerializer.Serialize(assessment.Reasons.Select(r => new RiskReasonDto(r.Key, r.Points, r.Text, r.Args)), Json);
            if (flag.Record(assessment.Level, assessment.Score, reasons, now))
            {
                if (seenBy) flag.MarkNotified();
                else if (notify) { toTell.Add(s); flag.MarkNotified(); }
            }
        }
        await _store.SaveAsync(ct);
        if (toTell.Count > 0 && o.TeacherUserId is { } teacher && _notifications is not null)
        {
            var names = string.Join(", ", toTell.Take(5).Select(s => s.Name)) + (toTell.Count > 5 ? $" and {toTell.Count - 5} more" : "");
            try
            {
                await _notifications.SendSystemAsync("Students at risk",
                    $"{toTell.Count} student(s) in {o.Course} now need attention: {names}. Open Students at risk to see why.",
                    NotificationType.StudentsAtRisk, [teacher], ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException) { _logger.LogWarning(ex, "Students-at-risk notification failed."); }
        }
        // Only students still enrolled are listed.
        var enrolled = students.Select(s => s.StudentProfileId).ToHashSet();
        return (students, flags.Where(f => enrolled.Contains(f.StudentProfileId)).ToList(), toTell.Count);
    }

    private async Task<CourseRiskDto> ToCourseDtoAsync(RiskOffering o, IReadOnlyList<RiskStudentSignals> students, List<StudentRiskFlag> flags, DateTime now,
        CancellationToken ct)
    {
        var byStudent = flags.ToDictionary(f => f.StudentProfileId);
        var names = await _store.NamesAsync(flags.Where(f => f.AcknowledgedByUserId is not null).Select(f => f.AcknowledgedByUserId!.Value).Distinct().ToList(), ct);
        var rows = students.Select(s => ToStudentDto(s, byStudent[s.StudentProfileId], RiskModel.Assess(s.Signals, now, _options), names))
            .OrderByDescending(r => r.Score).ThenBy(r => r.Name, StringComparer.OrdinalIgnoreCase).ToList();
        return new CourseRiskDto(o.OfferingId, o.Course, now, rows.Count(r => r.Level == nameof(RiskLevel.High)), rows.Count(r => r.Level == nameof(RiskLevel.Medium)),
            rows.Count(r => r.Level == nameof(RiskLevel.Low)), rows);
    }

    private static StudentRiskDto ToStudentDto(RiskStudentSignals s, StudentRiskFlag flag, RiskAssessment a, IReadOnlyDictionary<Guid, string> names)
        => new(s.StudentProfileId, s.UserId, s.Name, s.RegistrationNumber, a.Score, a.Level.ToString(),
            a.Reasons.Select(r => new RiskReasonDto(r.Key, r.Points, r.Text, r.Args)).ToList(), a.AttendancePercent, a.AverageGrade, s.Signals.AssignmentsMissing,
            a.DaysInactive, flag.FlaggedAt, flag.AcknowledgedAt,
            flag.AcknowledgedByUserId is { } by && names.TryGetValue(by, out var n) ? n : null, flag.AcknowledgedNote);
}
