using System.Text.Json;
using Microsoft.Extensions.Logging;
using Tabsan.EduSphere.Application.Community;
using Tabsan.EduSphere.Application.Interfaces;
using Tabsan.EduSphere.Domain.Notifications;
using Tabsan.EduSphere.Domain.SchoolReports;

namespace Tabsan.EduSphere.Application.SchoolReports;

/// <summary>
/// Plan M20.1 — school reports. An admin starts a round for some year levels and a part of the year; each course's teacher writes
/// about every student and hands the course in; the school approves it or sends it back; class teachers add a general comment; and
/// publishing gives every family its report, kept as it was. What teachers write is in SchoolReportService.Writing.cs, publishing and
/// what families see in SchoolReportService.Families.cs.
/// </summary>
public sealed partial class SchoolReportService(ISchoolReportStore store, ICommunityStore community, INotificationService? notifications = null,
    ILogger<SchoolReportService>? logger = null)
{
    public const int MaxStudents = 3000;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public Task<CommunityMember?> MemberAsync(Guid userId, string role, CancellationToken ct = default) => community.MemberAsync(userId, role, ct);

    // ── Who may do what ──────────────────────────────────────────────────────

    private static bool InSchool(Guid? tenantId, CommunityMember m) => m.TenantId is null ? m.IsSuperAdmin : tenantId == m.TenantId;

    private static bool Manages(Guid? tenantId, Guid? campusId, CommunityMember m)
        => InSchool(tenantId, m) && (m.IsSuperAdmin || (m.IsAdmin && (m.AdminCampuses is null || (campusId is { } c && m.AdminCampuses.Contains(c)))));

    private static bool Manages(ReportRound r, CommunityMember m) => Manages(r.TenantId, r.CampusId, m);

    /// <summary>The round, for the admins who look after it.</summary>
    private async Task<(ReportRound? Round, CommunityResult<T>? Error)> ManagedAsync<T>(CommunityMember m, Guid id, CancellationToken ct)
        => await store.RoundAsync(id, ct) is { } r && Manages(r, m) ? (r, null) : (null, CommunityResult<T>.NotFound("Reports not found."));

    private static string LevelName(int institutionType, int level) => institutionType == 0 ? $"Semester {level}" : $"Class {level}";
    private static string Levels(ReportRound r)
        => r.LevelFrom == r.LevelTo ? LevelName(r.InstitutionType, r.LevelFrom) : $"{LevelName(r.InstitutionType, r.LevelFrom)}–{r.LevelTo}";

    private static DateTime Utc(DateTime d) => d.Kind == DateTimeKind.Local ? d.ToUniversalTime() : DateTime.SpecifyKind(d, DateTimeKind.Utc);

    // ── Everything of a round ────────────────────────────────────────────────

    private sealed class RoundData
    {
        public required ReportRound Round;
        public required IReadOnlyList<ReportPerson> Students;
        public required IReadOnlyList<ReportOffering> Offerings;
        public required ILookup<Guid, Guid> In;
        public required Dictionary<Guid, ReportCourse> Courses;
        public required List<ReportClassTeacher> ClassTeachers;
        public required Dictionary<(Guid Offering, Guid Student), SubjectReport> Subjects;
        public required Dictionary<Guid, StudentReport> Reports;
        public required IReadOnlyDictionary<Guid, string> Names;

        public ReportCourseStatus StatusOf(Guid offering) => Courses.GetValueOrDefault(offering)?.Status ?? ReportCourseStatus.Writing;
        public bool IsWritten(Guid offering, Guid student) => Subjects.GetValueOrDefault((offering, student)) is { Comment: not null } s && (!Round.AsksRatings || (s.Effort is not null && s.Behaviour is not null));
        public int Written(Guid offering) => In[offering].Count(s => IsWritten(offering, s));
        public Guid? ClassTeacher(Guid department, int level) => ClassTeachers.FirstOrDefault(c => c.DepartmentId == department && c.Level == level)?.TeacherUserId;
    }

    private async Task<RoundData> LoadAsync(ReportRound r, CancellationToken ct)
    {
        var reports = (await store.StudentReportsAsync(r.Id, null, ct)).ToDictionary(x => x.StudentProfileId);
        // Once published, the round is about the students who got a report, wherever they are now (promoted, or gone).
        var students = r.Status != ReportRoundStatus.Published ? await store.StudentsAsync(r, ct)
            : (await store.PeopleAsync(reports.Values.Where(x => x.PublishedAt is not null).Select(x => x.StudentProfileId).ToList(), ct)).Values.OrderBy(s => s.Name, StringComparer.CurrentCulture).ToList();
        var (offerings, inside) = await store.OfferingsAsync(r, students.Select(s => s.StudentProfileId).ToList(), ct);
        var classTeachers = await store.ClassTeachersAsync([r.Id], ct);
        return new RoundData
        {
            Round = r, Students = students, Offerings = offerings, In = inside, ClassTeachers = classTeachers, Reports = reports,
            Courses = (await store.CoursesAsync([r.Id], ct)).ToDictionary(c => c.CourseOfferingId),
            Subjects = (await store.SubjectReportsAsync(r.Id, null, null, ct)).ToDictionary(s => (s.CourseOfferingId, s.StudentProfileId)),
            Names = await store.NamesAsync(classTeachers.Select(c => c.TeacherUserId).Distinct().ToList(), ct)
        };
    }

    private static ReportCourseDto CourseDto(RoundData d, ReportOffering o, CommunityMember m, IReadOnlyList<ReportCampusDto> campuses)
    {
        var c = d.Courses.GetValueOrDefault(o.Id);
        return new ReportCourseDto(o.Id, o.Title, o.Code, o.Semester.Trim(), campuses.FirstOrDefault(x => x.Id == o.CampusId)?.Name, o.TeacherUserId, o.Teacher, d.In[o.Id].Count(), d.Written(o.Id),
            d.StatusOf(o.Id).ToString(), c?.HandedInAt, c?.Note, o.TeacherUserId == m.UserId);
    }

    private static IEnumerable<ReportClassDto> ClassDtos(RoundData d, CommunityMember m)
        => d.Students.GroupBy(s => (s.DepartmentId, s.Level)).Select(g =>
        {
            var first = g.First();
            var teacher = d.ClassTeacher(first.DepartmentId, first.Level);
            return new ReportClassDto(first.DepartmentId, first.Level, $"{LevelName(first.InstitutionType, first.Level)} · {first.Department}", teacher,
                teacher is { } t ? d.Names.GetValueOrDefault(t) : null, g.Count(), g.Count(s => d.Reports.GetValueOrDefault(s.StudentProfileId)?.GeneralComment is not null), teacher == m.UserId);
        }).OrderBy(c => c.Level).ThenBy(c => c.Name, StringComparer.CurrentCulture);

    private static ReportRoundDto RoundDto(RoundData d, CommunityMember m, IReadOnlyList<ReportCampusDto> campuses)
    {
        var r = d.Round;
        var used = d.Offerings.Where(o => d.In[o.Id].Any()).ToList();
        return new ReportRoundDto(r.Id, r.Name, r.CampusId, campuses.FirstOrDefault(c => c.Id == r.CampusId)?.Name, Levels(r), r.PeriodFrom, r.PeriodTo, r.DueAt, r.Status.ToString(), r.PublishedAt,
            used.Count, used.Count(o => d.StatusOf(o.Id) == ReportCourseStatus.HandedIn), used.Count(o => d.StatusOf(o.Id) == ReportCourseStatus.Approved), d.Students.Count,
            d.Reports.Values.Count(x => x.SeenAt is not null), r.Status != ReportRoundStatus.Writing ? 0
                : used.Count(o => o.TeacherUserId == m.UserId && d.StatusOf(o.Id) is ReportCourseStatus.Writing or ReportCourseStatus.SentBack)
                  + ClassDtos(d, m).Count(c => c.Mine && c.Written < c.Students));
    }

    // ── The rounds ───────────────────────────────────────────────────────────

    public async Task<CommunityResult<ReportRoundsDto>> ListAsync(CommunityMember m, CancellationToken ct = default)
    {
        if (!m.IsManager && !m.IsFaculty) return CommunityResult<ReportRoundsDto>.Forbidden("Teachers and admins write the reports.");
        var campuses = await store.CampusesAsync(m.TenantId, ct);
        var rounds = (await store.RoundsAsync(m.TenantId, ct)).Where(r => InSchool(r.TenantId, m) && (Manages(r, m) || (m.IsFaculty && r.Status != ReportRoundStatus.Draft))).ToList();
        var courses = (await store.CoursesAsync(rounds.Select(r => r.Id).ToList(), ct)).ToLookup(c => c.RoundId);
        var classes = (await store.ClassTeachersAsync(rounds.Select(r => r.Id).ToList(), ct)).ToLookup(c => c.RoundId);
        var list = new List<ReportRoundDto>();
        foreach (var r in rounds)
        {
            // Counting takes the whole round, so only those being written are counted; a published one from what was kept.
            if (r.Status == ReportRoundStatus.Writing)
            {
                var d = await LoadAsync(r, ct);
                if (Manages(r, m) || d.Offerings.Any(o => o.TeacherUserId == m.UserId && d.In[o.Id].Any()) || d.ClassTeachers.Any(c => c.TeacherUserId == m.UserId)) list.Add(RoundDto(d, m, campuses));
                continue;
            }
            if (!Manages(r, m) && !courses[r.Id].Any(c => m.TeachingOfferings.Contains(c.CourseOfferingId)) && classes[r.Id].All(c => c.TeacherUserId != m.UserId)) continue;
            var reports = r.Status == ReportRoundStatus.Published ? await store.StudentReportsAsync(r.Id, null, ct) : [];
            list.Add(new ReportRoundDto(r.Id, r.Name, r.CampusId, campuses.FirstOrDefault(c => c.Id == r.CampusId)?.Name, Levels(r), r.PeriodFrom, r.PeriodTo, r.DueAt, r.Status.ToString(),
                r.PublishedAt, courses[r.Id].Count(), 0, courses[r.Id].Count(c => c.Status == ReportCourseStatus.Approved), reports.Count(x => x.PublishedAt is not null), reports.Count(x => x.SeenAt is not null), 0));
        }
        return CommunityResult<ReportRoundsDto>.Success(new ReportRoundsDto(list, m.IsManager, m.IsAdmin && m.AdminCampuses is null,
            m.IsManager ? campuses.Where(c => m.AdminCampuses is null || m.AdminCampuses.Contains(c.Id)).ToList() : [], m.IsManager ? await store.ResultTypesAsync(m.TenantId, ct) : []));
    }

    public async Task<CommunityResult<ReportBoardDto>> SaveRoundAsync(CommunityMember m, Guid? id, SaveReportRoundRequest q, CancellationToken ct = default)
    {
        if (!m.IsManager) return CommunityResult<ReportBoardDto>.Forbidden("Only admins manage the reports.");
        ReportRound round;
        try
        {
            if (id is { } own)
            {
                var (found, error) = await ManagedAsync<ReportBoardDto>(m, own, ct);
                if (error is not null) return error;
                round = found!;
                round.Edit(q.Name, q.PeriodFrom, q.PeriodTo, Utc(q.DueAt), q.ResultTypes, q.ShowsAttendance, q.ShowsOutcomes, q.AsksRatings, q.Message);
            }
            else
            {
                var campus = q.CampusId is { } c ? (await store.CampusesAsync(m.TenantId, ct)).FirstOrDefault(x => x.Id == c) : null;
                if (q.CampusId is not null && campus is null) return CommunityResult<ReportBoardDto>.Invalid("Choose a campus.");
                var tenant = campus?.TenantId ?? m.TenantId;
                if (tenant is null || !Manages(tenant, q.CampusId, m)) return CommunityResult<ReportBoardDto>.Invalid("Choose a campus.");
                round = new ReportRound(tenant, q.CampusId, q.InstitutionType, q.LevelFrom, q.LevelTo, m.UserId);
                round.Edit(q.Name, q.PeriodFrom, q.PeriodTo, Utc(q.DueAt), q.ResultTypes, q.ShowsAttendance, q.ShowsOutcomes, q.AsksRatings, q.Message);
                var students = await store.StudentsAsync(round, ct);
                if (students.Count == 0) return CommunityResult<ReportBoardDto>.Invalid("There are no students in these classes.");
                if (students.Count > MaxStudents) return CommunityResult<ReportBoardDto>.Invalid($"One set of reports can have up to {MaxStudents} students: choose a campus or fewer classes.");
                store.Add(round);
            }
        }
        catch (ArgumentException ex) { return CommunityResult<ReportBoardDto>.Invalid(ex.Message); }
        await store.SaveAsync(ct);
        return CommunityResult<ReportBoardDto>.Success(await BoardAsync(round, m, ct), id is null ? 201 : 200);
    }

    public async Task<CommunityResult<bool>> DeleteAsync(CommunityMember m, Guid id, CancellationToken ct = default)
    {
        var (r, error) = await ManagedAsync<bool>(m, id, ct);
        if (error is not null) return error;
        if (r!.Status == ReportRoundStatus.Published) return CommunityResult<bool>.Conflict("Families have these reports, so they cannot be deleted.");
        store.Remove(r);
        await store.SaveAsync(ct);
        return CommunityResult<bool>.Success(true);
    }

    /// <summary>The admins see the whole round; a teacher their courses and the classes they write general comments for.</summary>
    public async Task<CommunityResult<ReportBoardDto>> GetAsync(CommunityMember m, Guid id, CancellationToken ct = default)
    {
        var r = await store.RoundAsync(id, ct);
        if (r is null || !InSchool(r.TenantId, m) || !(Manages(r, m) || (m.IsFaculty && r.Status != ReportRoundStatus.Draft))) return CommunityResult<ReportBoardDto>.NotFound("Reports not found.");
        var board = await BoardAsync(r, m, ct);
        return !board.CanManage && board.Courses.Count + board.Classes.Count == 0 ? CommunityResult<ReportBoardDto>.NotFound("Reports not found.") : CommunityResult<ReportBoardDto>.Success(board);
    }

    private async Task<ReportBoardDto> BoardAsync(ReportRound r, CommunityMember m, CancellationToken ct)
    {
        var d = await LoadAsync(r, ct);
        var campuses = await store.CampusesAsync(m.TenantId, ct);
        var manages = Manages(r, m);
        var subjects = d.Offerings.SelectMany(o => d.In[o.Id].Select(s => (Student: s, Offering: o.Id))).ToLookup(x => x.Student, x => x.Offering);
        var courses = d.Offerings.Where(o => d.In[o.Id].Any() && (manages || o.TeacherUserId == m.UserId)).Select(o => CourseDto(d, o, m, campuses))
            // What the reader has to do first: the school looks at what was handed in, a teacher finishes what is not.
            .OrderBy(c => c.Status switch { "HandedIn" => manages ? 0 : 3, "SentBack" => 1, "Writing" => 2, _ => 4 }).ThenBy(c => c.ClassName, StringComparer.CurrentCulture).ThenBy(c => c.Course, StringComparer.CurrentCulture).ToList();
        var students = !manages ? [] : d.Students.Select(s =>
        {
            var x = d.Reports.GetValueOrDefault(s.StudentProfileId);
            return new ReportStudentDto(s.StudentProfileId, s.Name, s.RegistrationNumber, s.DepartmentId, s.Level, LevelName(s.InstitutionType, s.Level), subjects[s.StudentProfileId].Count(),
                subjects[s.StudentProfileId].Count(o => !d.IsWritten(o, s.StudentProfileId)), x?.GeneralComment is not null, x?.Held == true, x?.HeldReason, x?.PublishedAt, x?.CorrectedAt, x?.SeenAt);
        }).ToList();
        return new ReportBoardDto(RoundDto(d, m, campuses), r.InstitutionType, r.LevelFrom, r.LevelTo, r.Types, r.ShowsAttendance, r.ShowsOutcomes, r.AsksRatings, r.Message, manages, courses,
            ClassDtos(d, m).Where(c => manages || c.Mine).ToList(), students, manages ? await store.TeachersAsync(r.TenantId, ct) : [], manages ? await store.ResultTypesAsync(r.TenantId, ct) : []);
    }

    /// <summary>The teachers can write; they are told, with the day their comments are due.</summary>
    public async Task<CommunityResult<ReportBoardDto>> OpenAsync(CommunityMember m, Guid id, ReportTellRequest q, DateTime now, CancellationToken ct = default)
    {
        var (r, error) = await ManagedAsync<ReportBoardDto>(m, id, ct);
        if (error is not null) return error;
        if (r!.DueAt <= now) return CommunityResult<ReportBoardDto>.Invalid("The day the comments are due has passed.");
        try { r.Open(); }
        catch (ArgumentException ex) { return CommunityResult<ReportBoardDto>.Conflict(ex.Message); }
        await store.SaveAsync(ct);
        if (q.Tell) await TellTeachersAsync(r, await LoadAsync(r, ct), m, "Reports to write", $"{r.Name}: write your comments by {r.DueAt:d MMMM yyyy}.", ct);
        return CommunityResult<ReportBoardDto>.Success(await BoardAsync(r, m, ct));
    }

    /// <summary>Reminds the teachers who have not finished. The answer is how many were told.</summary>
    public async Task<CommunityResult<int>> RemindAsync(CommunityMember m, Guid id, CancellationToken ct = default)
    {
        var (r, error) = await ManagedAsync<int>(m, id, ct);
        if (error is not null) return error;
        if (r!.Status != ReportRoundStatus.Writing) return CommunityResult<int>.Conflict("Nobody is writing these reports now.");
        return CommunityResult<int>.Success(await TellTeachersAsync(r, await LoadAsync(r, ct), m, "Reports still to finish", $"{r.Name}: some of your comments are missing. They are due by {r.DueAt:d MMMM yyyy}.", ct));
    }

    private async Task<int> TellTeachersAsync(ReportRound r, RoundData d, CommunityMember m, string title, string body, CancellationToken ct)
    {
        var ids = d.Offerings.Where(o => o.TeacherUserId is not null && d.In[o.Id].Any() && d.StatusOf(o.Id) is ReportCourseStatus.Writing or ReportCourseStatus.SentBack).Select(o => o.TeacherUserId)
            .Concat(ClassDtos(d, m).Where(c => c.Written < c.Students).Select(c => c.TeacherUserId)).Where(t => t is { } own && own != Guid.Empty).Select(t => t!.Value).Distinct().ToList();
        await TellAsync(ids, title, body, ct);
        return ids.Count;
    }

    public async Task<CommunityResult<ReportBoardDto>> SetClassTeacherAsync(CommunityMember m, Guid id, SetClassTeacherRequest q, CancellationToken ct = default)
    {
        var (r, error) = await ManagedAsync<ReportBoardDto>(m, id, ct);
        if (error is not null) return error;
        if (r!.Status == ReportRoundStatus.Published) return CommunityResult<ReportBoardDto>.Conflict("The reports are published already.");
        if (!(await store.StudentsAsync(r, ct)).Any(s => s.DepartmentId == q.DepartmentId && s.Level == q.Level)) return CommunityResult<ReportBoardDto>.NotFound("Class not found.");
        if (q.TeacherUserId is { } wanted && (await store.TeachersAsync(r.TenantId, ct)).All(t => t.UserId != wanted)) return CommunityResult<ReportBoardDto>.Invalid("Choose a teacher of this school.");
        var now = (await store.ClassTeachersAsync([id], ct)).FirstOrDefault(c => c.DepartmentId == q.DepartmentId && c.Level == q.Level);
        if (q.TeacherUserId is not { } teacher) { if (now is not null) store.Remove(now); }
        else if (now is null) store.Add(new ReportClassTeacher(id, q.DepartmentId, q.Level, teacher));
        else now.Change(teacher);
        await store.SaveAsync(ct);
        if (r.Status == ReportRoundStatus.Writing && q.TeacherUserId is { } told && now?.TeacherUserId != told)
            await TellAsync([told], "Reports to write", $"{r.Name}: you write the general comments of a class, by {r.DueAt:d MMMM yyyy}.", ct);
        return CommunityResult<ReportBoardDto>.Success(await BoardAsync(r, m, ct));
    }

    private async Task TellAsync(IReadOnlyList<Guid> userIds, string title, string body, CancellationToken ct)
    {
        if (notifications is null || userIds.Count == 0) return;
        try { await notifications.SendSystemAsync(title, body, NotificationType.Reports, userIds, ct); }
        catch (Exception ex) when (ex is not OperationCanceledException) { logger?.LogWarning(ex, "A notification about reports could not be sent."); }
    }
}
