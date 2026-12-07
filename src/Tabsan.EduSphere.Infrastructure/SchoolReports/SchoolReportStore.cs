using Microsoft.EntityFrameworkCore;
using Tabsan.EduSphere.Application.SchoolReports;
using Tabsan.EduSphere.Domain.Academic;
using Tabsan.EduSphere.Domain.Attendance;
using Tabsan.EduSphere.Domain.Enums;
using Tabsan.EduSphere.Domain.SchoolReports;
using Tabsan.EduSphere.Infrastructure.Persistence;

namespace Tabsan.EduSphere.Infrastructure.SchoolReports;

/// <summary>Plan M20.1: school reports in the database (see <see cref="SchoolReportService"/>).</summary>
public sealed class SchoolReportStore(ApplicationDbContext db) : ISchoolReportStore
{
    public Task<List<ReportRound>> RoundsAsync(Guid? tenantId, CancellationToken ct = default)
        => db.ReportRounds.Where(r => tenantId == null || r.TenantId == tenantId).OrderByDescending(r => r.PeriodTo).ThenByDescending(r => r.CreatedAt).Take(200).ToListAsync(ct);

    public Task<ReportRound?> RoundAsync(Guid id, CancellationToken ct = default) => db.ReportRounds.FirstOrDefaultAsync(r => r.Id == id, ct);

    public async Task<List<ReportCourse>> CoursesAsync(IReadOnlyCollection<Guid> roundIds, CancellationToken ct = default)
    {
        var ids = roundIds.ToList();
        return ids.Count == 0 ? [] : await db.ReportCourses.Where(c => ids.Contains(c.RoundId)).ToListAsync(ct);
    }

    public async Task<List<ReportClassTeacher>> ClassTeachersAsync(IReadOnlyCollection<Guid> roundIds, CancellationToken ct = default)
    {
        var ids = roundIds.ToList();
        return ids.Count == 0 ? [] : await db.ReportClassTeachers.Where(c => ids.Contains(c.RoundId)).ToListAsync(ct);
    }

    public Task<List<SubjectReport>> SubjectReportsAsync(Guid roundId, Guid? offeringId, IReadOnlyCollection<Guid>? studentProfileIds, CancellationToken ct = default)
    {
        var q = db.SubjectReports.Where(s => s.RoundId == roundId);
        if (offeringId is { } o) q = q.Where(s => s.CourseOfferingId == o);
        if (studentProfileIds is not null) { var ids = studentProfileIds.ToList(); q = q.Where(s => ids.Contains(s.StudentProfileId)); }
        return q.ToListAsync(ct);
    }

    public Task<List<StudentReport>> StudentReportsAsync(Guid roundId, IReadOnlyCollection<Guid>? studentProfileIds, CancellationToken ct = default)
    {
        var q = db.StudentReports.Where(s => s.RoundId == roundId);
        if (studentProfileIds is not null) { var ids = studentProfileIds.ToList(); q = q.Where(s => ids.Contains(s.StudentProfileId)); }
        return q.ToListAsync(ct);
    }

    public async Task<List<StudentReport>> FamilyReportsAsync(IReadOnlyCollection<Guid> studentProfileIds, CancellationToken ct = default)
    {
        var ids = studentProfileIds.ToList();
        return ids.Count == 0 ? [] : await db.StudentReports.Where(s => ids.Contains(s.StudentProfileId) && s.PublishedAt != null && !s.Held).OrderByDescending(s => s.PublishedAt).Take(200).ToListAsync(ct);
    }

    public async Task<IReadOnlyDictionary<Guid, string>> CommentsBeforeAsync(Guid roundId, Guid courseId, IReadOnlyCollection<Guid> studentProfileIds, CancellationToken ct = default)
    {
        var ids = studentProfileIds.ToList();
        var rows = await (from s in db.SubjectReports.AsNoTracking()
                          join r in db.ReportRounds.AsNoTracking() on s.RoundId equals r.Id
                          join o in db.CourseOfferings.AsNoTracking() on s.CourseOfferingId equals o.Id
                          where r.Id != roundId && r.Status == ReportRoundStatus.Published && o.CourseId == courseId && s.Comment != null && ids.Contains(s.StudentProfileId)
                          select new { s.StudentProfileId, s.Comment, r.PublishedAt }).ToListAsync(ct);
        return rows.GroupBy(x => x.StudentProfileId).ToDictionary(g => g.Key, g => g.MaxBy(x => x.PublishedAt)!.Comment!);
    }

    public Task<List<ReportPhrase>> PhrasesAsync(Guid ownerUserId, CancellationToken ct = default)
        => db.ReportPhrases.Where(p => p.OwnerUserId == ownerUserId).OrderBy(p => p.Text).ToListAsync(ct);

    // ── The school ───────────────────────────────────────────────────────────

    public async Task<IReadOnlyList<ReportPerson>> StudentsAsync(ReportRound round, CancellationToken ct = default)
    {
        var (tenant, campus, kind, first, last) = (round.TenantId, round.CampusId, (InstitutionType)round.InstitutionType, round.LevelFrom, round.LevelTo);
        return await (from p in db.StudentProfiles.AsNoTracking()
                      join u in db.Users.AsNoTracking() on p.UserId equals u.Id
                      join d in db.Departments.AsNoTracking() on p.DepartmentId equals d.Id
                      where p.Status == StudentStatus.Active && u.IsActive && d.InstitutionType == kind && p.CurrentSemesterNumber >= first && p.CurrentSemesterNumber <= last
                            && (d.TenantId ?? u.TenantId) == tenant && (campus == null || (d.CampusId ?? u.CampusId) == campus)
                      orderby u.FullName ?? u.Username
                      select new ReportPerson(p.Id, u.Id, u.FullName ?? u.Username, p.RegistrationNumber, d.Id, d.Name, p.Program.Name, p.CurrentSemesterNumber, (int)d.InstitutionType, d.CampusId ?? u.CampusId))
            .Take(SchoolReportService.MaxStudents + 1).ToListAsync(ct);
    }

    public async Task<IReadOnlyDictionary<Guid, ReportPerson>> PeopleAsync(IReadOnlyCollection<Guid> studentProfileIds, CancellationToken ct = default)
    {
        var ids = studentProfileIds.Distinct().ToList();
        if (ids.Count == 0) return new Dictionary<Guid, ReportPerson>();
        return await (from p in db.StudentProfiles.IgnoreQueryFilters().AsNoTracking()
                      join u in db.Users.IgnoreQueryFilters().AsNoTracking() on p.UserId equals u.Id
                      join d in db.Departments.IgnoreQueryFilters().AsNoTracking() on p.DepartmentId equals d.Id
                      where ids.Contains(p.Id)
                      select new ReportPerson(p.Id, u.Id, u.FullName ?? u.Username, p.RegistrationNumber, d.Id, d.Name, p.Program.Name, p.CurrentSemesterNumber, (int)d.InstitutionType, d.CampusId ?? u.CampusId))
            .ToDictionaryAsync(p => p.StudentProfileId, ct);
    }

    public async Task<(IReadOnlyList<ReportOffering> Offerings, ILookup<Guid, Guid> Students)> OfferingsAsync(ReportRound round, IReadOnlyCollection<Guid> studentProfileIds, CancellationToken ct = default)
    {
        var ids = studentProfileIds.ToList();
        var (from, to) = (round.PeriodFrom.ToDateTime(TimeOnly.MinValue), round.PeriodTo.ToDateTime(TimeOnly.MaxValue));
        var rows = ids.Count == 0 ? [] : await db.Enrollments.AsNoTracking()
            .Where(e => ids.Contains(e.StudentProfileId) && e.Status == EnrollmentStatus.Active && e.CourseOffering.Semester.StartDate <= to && e.CourseOffering.Semester.EndDate >= from)
            .Select(e => new { e.CourseOfferingId, e.StudentProfileId }).Distinct().ToListAsync(ct);
        var offerings = rows.Select(r => r.CourseOfferingId).Distinct().ToList();
        var list = offerings.Count == 0 ? [] : await db.CourseOfferings.AsNoTracking().Where(o => offerings.Contains(o.Id))
            .Select(o => new ReportOffering(o.Id, o.CourseId, o.Course.Title, o.Course.Code, o.Semester.Name, o.CampusId, o.FacultyUserId,
                db.Users.Where(u => u.Id == o.FacultyUserId).Select(u => u.FullName ?? u.Username).FirstOrDefault())).ToListAsync(ct);
        return (list, rows.ToLookup(r => r.CourseOfferingId, r => r.StudentProfileId));
    }

    public async Task<IReadOnlyList<ReportResult>> ResultsAsync(IReadOnlyCollection<Guid> studentProfileIds, IReadOnlyCollection<Guid> offeringIds, CancellationToken ct = default)
    {
        var (students, offerings) = (studentProfileIds.ToList(), offeringIds.ToList());
        return students.Count == 0 || offerings.Count == 0 ? [] : await db.Results.AsNoTracking().Where(r => r.IsPublished && students.Contains(r.StudentProfileId) && offerings.Contains(r.CourseOfferingId))
            .Select(r => new ReportResult(r.StudentProfileId, r.CourseOfferingId, r.ResultType, r.MarksObtained, r.MaxMarks)).ToListAsync(ct);
    }

    private IQueryable<AttendanceRecord> Attendance(List<Guid> students, DateOnly from, DateOnly to)
    {
        var (first, after) = (from.ToDateTime(TimeOnly.MinValue), to.AddDays(1).ToDateTime(TimeOnly.MinValue));
        return db.AttendanceRecords.AsNoTracking().Where(a => students.Contains(a.StudentProfileId) && a.Date >= first && a.Date < after);
    }

    public async Task<IReadOnlyList<ReportAttendanceCount>> AttendanceAsync(IReadOnlyCollection<Guid> studentProfileIds, DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        if (studentProfileIds.Count == 0) return [];
        var rows = await Attendance(studentProfileIds.ToList(), from, to).GroupBy(a => new { a.StudentProfileId, a.CourseOfferingId, a.Status }).Select(g => new { g.Key, Count = g.Count() }).ToListAsync(ct);
        // The status is kept as a word in the database.
        return rows.Select(r => new ReportAttendanceCount(r.Key.StudentProfileId, r.Key.CourseOfferingId, (int)r.Key.Status, r.Count)).ToList();
    }

    public async Task<IReadOnlyDictionary<Guid, int>> DaysAbsentAsync(IReadOnlyCollection<Guid> studentProfileIds, DateOnly from, DateOnly to, CancellationToken ct = default)
        => studentProfileIds.Count == 0 ? new Dictionary<Guid, int>()
            : await Attendance(studentProfileIds.ToList(), from, to).Where(a => a.Status == AttendanceStatus.Absent || a.Status == AttendanceStatus.Excused)
                .Select(a => new { a.StudentProfileId, a.Date.Date }).Distinct().GroupBy(a => a.StudentProfileId).Select(g => new { g.Key, Days = g.Count() }).ToDictionaryAsync(g => g.Key, g => g.Days, ct);

    public async Task<IReadOnlyList<ReportOutcomeResult>> OutcomeResultsAsync(IReadOnlyCollection<Guid> studentProfileIds, IReadOnlyCollection<Guid> offeringIds, CancellationToken ct = default)
    {
        var (students, offerings) = (studentProfileIds.ToList(), offeringIds.ToList());
        return students.Count == 0 || offerings.Count == 0 ? [] : await db.StudentOutcomeResults.AsNoTracking().Where(r => students.Contains(r.StudentProfileId) && offerings.Contains(r.CourseOfferingId))
            .Select(r => new ReportOutcomeResult(r.StudentProfileId, r.CourseOfferingId, r.OutcomeId, r.Percent, r.AssessedAt)).ToListAsync(ct);
    }

    public async Task<IReadOnlyDictionary<Guid, ReportOutcomeInfo>> OutcomesAsync(IReadOnlyCollection<Guid> outcomeIds, CancellationToken ct = default)
    {
        var ids = outcomeIds.ToList();
        if (ids.Count == 0) return new Dictionary<Guid, ReportOutcomeInfo>();
        return (await db.Outcomes.AsNoTracking().Include(o => o.Ratings).Where(o => ids.Contains(o.Id) && o.IsActive).ToListAsync(ct))
            .ToDictionary(o => o.Id, o => new ReportOutcomeInfo(o.Id, o.Code, o.Title, (int)o.CalculationMethod, o.CalculationParameter, o.MasteryPoints, o.Ratings.Select(r => (r.Description, r.Points)).ToList()));
    }

    public async Task<(IReadOnlyDictionary<Guid, string> Courses, string? Institution)> GradeRangesAsync(IReadOnlyCollection<Guid> courseIds, int institutionType, CancellationToken ct = default)
    {
        var (ids, kind) = (courseIds.ToList(), (InstitutionType)institutionType);
        var courses = await db.CourseGradingConfigs.AsNoTracking().Where(c => ids.Contains(c.CourseId) && c.GradeRangesJson != null).Select(c => new { c.CourseId, c.GradeRangesJson }).ToListAsync(ct);
        return (courses.DistinctBy(c => c.CourseId).ToDictionary(c => c.CourseId, c => c.GradeRangesJson!),
            await db.InstitutionGradingProfiles.AsNoTracking().Where(p => p.InstitutionType == kind && p.IsActive).Select(p => p.GradeRangesJson).FirstOrDefaultAsync(ct));
    }

    public async Task<IReadOnlyList<string>> ResultTypesAsync(Guid? tenantId, CancellationToken ct = default)
        => await db.Results.AsNoTracking().Where(r => r.IsPublished && (tenantId == null || db.CourseOfferings.Any(o => o.Id == r.CourseOfferingId && (o.TenantId == null || o.TenantId == tenantId))))
            .Select(r => r.ResultType).Distinct().OrderBy(t => t).Take(40).ToListAsync(ct);

    public async Task<string> SchoolNameAsync(Guid? tenantId, CancellationToken ct = default)
        => await db.Tenants.AsNoTracking().Where(t => t.Id == tenantId).Select(t => t.Name).FirstOrDefaultAsync(ct) ?? "";

    public async Task<IReadOnlyList<ReportCampusDto>> CampusesAsync(Guid? tenantId, CancellationToken ct = default)
        => await db.Campuses.AsNoTracking().Where(c => c.IsActive && (tenantId == null || c.TenantId == tenantId)).OrderBy(c => c.Name).Select(c => new ReportCampusDto(c.Id, c.Name, c.TenantId)).ToListAsync(ct);

    public async Task<IReadOnlyList<ReportTeacherDto>> TeachersAsync(Guid? tenantId, CancellationToken ct = default)
        => await db.Users.AsNoTracking().Where(u => u.IsActive && u.Role.Name == "Faculty" && u.TenantId == tenantId).OrderBy(u => u.FullName ?? u.Username).Take(3000)
            .Select(u => new ReportTeacherDto(u.Id, u.FullName ?? u.Username)).ToListAsync(ct);

    public async Task<IReadOnlyDictionary<Guid, string>> NamesAsync(IReadOnlyCollection<Guid> userIds, CancellationToken ct = default)
    {
        var ids = userIds.Distinct().ToList();
        return ids.Count == 0 ? new Dictionary<Guid, string>() : await db.Users.IgnoreQueryFilters().AsNoTracking().Where(u => ids.Contains(u.Id))
            .Select(u => new { u.Id, Name = u.FullName ?? u.Username }).ToDictionaryAsync(u => u.Id, u => u.Name, ct);
    }

    public Task<Guid?> StudentOfUserAsync(Guid userId, CancellationToken ct = default)
        => db.StudentProfiles.AsNoTracking().Where(p => p.UserId == userId).Select(p => (Guid?)p.Id).FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<(Guid ParentUserId, Guid StudentProfileId)>> ParentsAsync(IReadOnlyCollection<Guid> studentProfileIds, CancellationToken ct = default)
    {
        var ids = studentProfileIds.Distinct().ToList();
        if (ids.Count == 0) return [];
        var rows = await (from l in db.ParentStudentLinks.AsNoTracking()
                          join u in db.Users.AsNoTracking() on l.ParentUserId equals u.Id
                          where l.IsActive && u.IsActive && ids.Contains(l.StudentProfileId)
                          select new { u.Id, l.StudentProfileId }).Distinct().ToListAsync(ct);
        return rows.Select(r => (r.Id, r.StudentProfileId)).ToList();
    }

    public void Add(object entity) => db.Add(entity);
    public void Remove(object entity) => db.Remove(entity);
    public Task SaveAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}
