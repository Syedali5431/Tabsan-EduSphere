using Microsoft.EntityFrameworkCore;
using Tabsan.EduSphere.Application.Insights;
using Tabsan.EduSphere.Domain.Academic;
using Tabsan.EduSphere.Domain.Assignments;
using Tabsan.EduSphere.Domain.Attendance;
using Tabsan.EduSphere.Domain.Enums;
using Tabsan.EduSphere.Domain.Insights;
using Tabsan.EduSphere.Domain.Quizzes;
using Tabsan.EduSphere.Infrastructure.Persistence;

namespace Tabsan.EduSphere.Infrastructure.Insights;

/// <summary>
/// Custom report rows and saved reports (see <see cref="ReportBuilderService"/>). Every source is limited to what the actor may see
/// first: super admins every school, admins their departments' courses and students, teachers the courses they teach or whose
/// department they belong to (and those courses' students). Filters and sorting then run in the database.
/// </summary>
public sealed class ReportBuilderStore(ApplicationDbContext db) : IReportBuilderStore
{
    private async Task<IReadOnlyList<Guid>> DepartmentsOfAsync(Guid userId, string role, CancellationToken ct)
    {
        if (role == "Admin")
            return await db.AdminDepartmentAssignments.AsNoTracking().Where(a => a.AdminUserId == userId && a.RemovedAt == null).Select(a => a.DepartmentId).ToListAsync(ct);
        if (role == "Faculty")
            return await db.FacultyDepartmentAssignments.AsNoTracking().Where(a => a.FacultyUserId == userId && a.RemovedAt == null).Select(a => a.DepartmentId).ToListAsync(ct);
        return [];
    }

    private async Task<IQueryable<CourseOffering>> OfferingsAsync(InsightActor actor, CancellationToken ct)
    {
        var q = db.CourseOfferings.AsNoTracking();
        if (actor.Role == "SuperAdmin") return q; // super admins look after every school
        if (actor.TenantId is { } t) q = q.Where(o => o.TenantId == null || o.TenantId == t);
        var departments = (await DepartmentsOfAsync(actor.UserId, actor.Role, ct)).ToList();
        var userId = actor.UserId;
        return actor.Role switch
        {
            "Faculty" => q.Where(o => o.FacultyUserId == userId || departments.Contains(o.Course.DepartmentId)),
            "Admin" => q.Where(o => departments.Contains(o.Course.DepartmentId)),
            _ => q.Where(_ => false)
        };
    }

    private async Task<IQueryable<StudentProfile>> StudentsAsync(InsightActor actor, IQueryable<CourseOffering> offerings, CancellationToken ct)
    {
        var q = db.StudentProfiles.AsNoTracking();
        if (actor.Role == "SuperAdmin") return q;
        if (actor.Role == "Admin")
        {
            var departments = (await DepartmentsOfAsync(actor.UserId, actor.Role, ct)).ToList();
            return q.Where(p => departments.Contains(p.DepartmentId));
        }
        var ids = offerings.Select(o => o.Id);
        return q.Where(p => db.Enrollments.Any(e => e.StudentProfileId == p.Id && e.Status == EnrollmentStatus.Active && ids.Contains(e.CourseOfferingId)));
    }

    public async Task<ReportRows> RowsAsync(InsightActor actor, ReportSourceDef source, ReportQuery query, int limit, DateTime now, CancellationToken ct = default)
    {
        var offerings = await OfferingsAsync(actor, ct);
        var ids = offerings.Select(o => o.Id);
        switch (source.Key)
        {
            case "students":
            {
                var students = await StudentsAsync(actor, offerings, ct);
                return await RunAsync(
                    from p in students
                    join u in db.Users.AsNoTracking() on p.UserId equals u.Id
                    select new StudentReportRow
                    {
                        Name = u.FullName ?? u.Username,
                        RegistrationNumber = p.RegistrationNumber,
                        Email = u.Email,
                        Program = p.Program.Name,
                        Department = p.Department.Name,
                        School = db.Tenants.Where(t => t.Id == p.Department.TenantId).Select(t => t.Name).FirstOrDefault(),
                        Status = p.Status == StudentStatus.Active ? "Active" : p.Status == StudentStatus.Inactive ? "Inactive" : "Graduated",
                        SemesterNumber = p.CurrentSemesterNumber,
                        Cgpa = p.Cgpa,
                        AdmissionDate = p.AdmissionDate,
                        LastSignIn = u.LastLoginAt,
                        ActiveCourses = db.Enrollments.Count(e => e.StudentProfileId == p.Id && e.Status == EnrollmentStatus.Active)
                    }, source, query, limit, now, ct);
            }
            case "enrolments":
                return await RunAsync(
                    from e in db.Enrollments.AsNoTracking()
                    where ids.Contains(e.CourseOfferingId)
                    join p in db.StudentProfiles.AsNoTracking() on e.StudentProfileId equals p.Id
                    join u in db.Users.AsNoTracking() on p.UserId equals u.Id
                    join o in db.CourseOfferings.AsNoTracking() on e.CourseOfferingId equals o.Id
                    select new EnrolmentReportRow
                    {
                        Student = u.FullName ?? u.Username,
                        RegistrationNumber = p.RegistrationNumber,
                        CourseCode = o.Course.Code,
                        CourseTitle = o.Course.Title,
                        Department = o.Course.Department.Name,
                        School = db.Tenants.Where(t => t.Id == o.TenantId).Select(t => t.Name).FirstOrDefault(),
                        Term = o.Semester.Name,
                        Teacher = db.Users.Where(t => t.Id == o.FacultyUserId).Select(t => t.FullName ?? t.Username).FirstOrDefault(),
                        Status = e.Status == EnrollmentStatus.Active ? "Active" : e.Status == EnrollmentStatus.Waitlisted ? "Waitlisted"
                            : e.Status == EnrollmentStatus.Dropped ? "Dropped" : "Cancelled",
                        EnrolledOn = e.EnrolledAt,
                        AttendancePercent = db.AttendanceRecords.Count(a => a.StudentProfileId == e.StudentProfileId && a.CourseOfferingId == e.CourseOfferingId && a.Status != AttendanceStatus.Excused) == 0
                            ? null
                            : (decimal?)(100m * db.AttendanceRecords.Count(a => a.StudentProfileId == e.StudentProfileId && a.CourseOfferingId == e.CourseOfferingId
                                                                               && (a.Status == AttendanceStatus.Present || a.Status == AttendanceStatus.Late))
                                         / db.AttendanceRecords.Count(a => a.StudentProfileId == e.StudentProfileId && a.CourseOfferingId == e.CourseOfferingId && a.Status != AttendanceStatus.Excused)),
                        HandedIn = db.AssignmentSubmissions.Count(s => s.StudentProfileId == e.StudentProfileId && s.Assignment.CourseOfferingId == e.CourseOfferingId && !s.IsMissing),
                        AverageMark = db.AssignmentSubmissions
                            .Where(s => s.StudentProfileId == e.StudentProfileId && s.Assignment.CourseOfferingId == e.CourseOfferingId && s.MarksAwarded != null && s.Assignment.MaxMarks > 0)
                            .Average(s => (decimal?)(100m * s.MarksAwarded!.Value / s.Assignment.MaxMarks))
                    }, source, query, limit, now, ct);
            case "attendance":
                return await RunAsync(
                    from a in db.AttendanceRecords.AsNoTracking()
                    where ids.Contains(a.CourseOfferingId)
                    join p in db.StudentProfiles.AsNoTracking() on a.StudentProfileId equals p.Id
                    join u in db.Users.AsNoTracking() on p.UserId equals u.Id
                    join o in db.CourseOfferings.AsNoTracking() on a.CourseOfferingId equals o.Id
                    select new AttendanceReportRow
                    {
                        Student = u.FullName ?? u.Username,
                        RegistrationNumber = p.RegistrationNumber,
                        CourseCode = o.Course.Code,
                        CourseTitle = o.Course.Title,
                        Term = o.Semester.Name,
                        School = db.Tenants.Where(t => t.Id == o.TenantId).Select(t => t.Name).FirstOrDefault(),
                        Date = a.Date,
                        Status = a.Status == AttendanceStatus.Present ? "Present" : a.Status == AttendanceStatus.Absent ? "Absent"
                            : a.Status == AttendanceStatus.Late ? "Late" : "Excused",
                        Remarks = a.Remarks
                    }, source, query, limit, now, ct);
            case "submissions":
                return await RunAsync(
                    from s in db.AssignmentSubmissions.AsNoTracking()
                    join asg in db.Assignments.AsNoTracking() on s.AssignmentId equals asg.Id
                    where ids.Contains(asg.CourseOfferingId)
                    join p in db.StudentProfiles.AsNoTracking() on s.StudentProfileId equals p.Id
                    join u in db.Users.AsNoTracking() on p.UserId equals u.Id
                    join o in db.CourseOfferings.AsNoTracking() on asg.CourseOfferingId equals o.Id
                    select new SubmissionReportRow
                    {
                        Student = u.FullName ?? u.Username,
                        RegistrationNumber = p.RegistrationNumber,
                        CourseCode = o.Course.Code,
                        School = db.Tenants.Where(t => t.Id == o.TenantId).Select(t => t.Name).FirstOrDefault(),
                        Assignment = asg.Title,
                        DueDate = asg.DueDate,
                        HandedInAt = s.SubmittedAt,
                        Late = s.IsLate,
                        Missing = s.IsMissing,
                        Status = s.Status == SubmissionStatus.Graded ? "Marked" : s.Status == SubmissionStatus.Rejected ? "Rejected" : "Handed in",
                        Marks = s.MarksAwarded,
                        MaxMarks = asg.MaxMarks,
                        Percent = s.MarksAwarded == null || asg.MaxMarks == 0 ? null : (decimal?)(100m * s.MarksAwarded.Value / asg.MaxMarks)
                    }, source, query, limit, now, ct);
            case "quiz_attempts":
                return await RunAsync(
                    from a in db.QuizAttempts.AsNoTracking()
                    join q in db.Quizzes.AsNoTracking() on a.QuizId equals q.Id
                    where ids.Contains(q.CourseOfferingId)
                    join p in db.StudentProfiles.AsNoTracking() on a.StudentProfileId equals p.Id
                    join u in db.Users.AsNoTracking() on p.UserId equals u.Id
                    join o in db.CourseOfferings.AsNoTracking() on q.CourseOfferingId equals o.Id
                    select new QuizAttemptReportRow
                    {
                        Student = u.FullName ?? u.Username,
                        RegistrationNumber = p.RegistrationNumber,
                        CourseCode = o.Course.Code,
                        School = db.Tenants.Where(t => t.Id == o.TenantId).Select(t => t.Name).FirstOrDefault(),
                        Quiz = q.Title,
                        StartedAt = a.StartedAt,
                        FinishedAt = a.FinishedAt,
                        Status = a.Status == AttemptStatus.InProgress ? "In progress" : a.Status == AttemptStatus.Submitted ? "Submitted"
                            : a.Status == AttemptStatus.TimedOut ? "Timed out" : "Abandoned",
                        Score = a.TotalScore
                    }, source, query, limit, now, ct);
            case "results":
                return await RunAsync(
                    from r in db.Results.AsNoTracking()
                    where ids.Contains(r.CourseOfferingId)
                    join p in db.StudentProfiles.AsNoTracking() on r.StudentProfileId equals p.Id
                    join u in db.Users.AsNoTracking() on p.UserId equals u.Id
                    join o in db.CourseOfferings.AsNoTracking() on r.CourseOfferingId equals o.Id
                    select new ResultsReportRow
                    {
                        Student = u.FullName ?? u.Username,
                        RegistrationNumber = p.RegistrationNumber,
                        CourseCode = o.Course.Code,
                        CourseTitle = o.Course.Title,
                        Term = o.Semester.Name,
                        School = db.Tenants.Where(t => t.Id == o.TenantId).Select(t => t.Name).FirstOrDefault(),
                        ResultType = r.ResultType,
                        Marks = r.MarksObtained,
                        MaxMarks = r.MaxMarks,
                        Percent = r.MaxMarks == 0 ? null : (decimal?)(100m * r.MarksObtained / r.MaxMarks),
                        GradePoint = r.GradePoint,
                        Published = r.IsPublished
                    }, source, query, limit, now, ct);
            case "courses":
                return await RunAsync(
                    from o in offerings
                    select new CourseReportRow
                    {
                        CourseCode = o.Course.Code,
                        CourseTitle = o.Course.Title,
                        Department = o.Course.Department.Name,
                        School = db.Tenants.Where(t => t.Id == o.TenantId).Select(t => t.Name).FirstOrDefault(),
                        Term = o.Semester.Name,
                        Teacher = db.Users.Where(t => t.Id == o.FacultyUserId).Select(t => t.FullName ?? t.Username).FirstOrDefault(),
                        Enrolled = db.Enrollments.Count(e => e.CourseOfferingId == o.Id && e.Status == EnrollmentStatus.Active),
                        Capacity = o.MaxEnrollment,
                        Assignments = db.Assignments.Count(a => a.CourseOfferingId == o.Id),
                        Quizzes = db.Quizzes.Count(q => q.CourseOfferingId == o.Id),
                        Open = o.IsOpen
                    }, source, query, limit, now, ct);
            case "at_risk":
                return await RunAsync(
                    from f in db.StudentRiskFlags.AsNoTracking()
                    where ids.Contains(f.OfferingId)
                    join e in db.Enrollments.AsNoTracking() on new { f.OfferingId, f.StudentProfileId } equals new { OfferingId = e.CourseOfferingId, e.StudentProfileId }
                    where e.Status == EnrollmentStatus.Active
                    join p in db.StudentProfiles.AsNoTracking() on f.StudentProfileId equals p.Id
                    join u in db.Users.AsNoTracking() on p.UserId equals u.Id
                    join o in db.CourseOfferings.AsNoTracking() on f.OfferingId equals o.Id
                    select new RiskReportRow
                    {
                        Student = u.FullName ?? u.Username,
                        RegistrationNumber = p.RegistrationNumber,
                        CourseCode = o.Course.Code,
                        CourseTitle = o.Course.Title,
                        School = db.Tenants.Where(t => t.Id == o.TenantId).Select(t => t.Name).FirstOrDefault(),
                        Level = f.Level == RiskLevel.High ? "High" : f.Level == RiskLevel.Medium ? "Medium" : "Low",
                        Score = f.Score,
                        FlaggedSince = f.FlaggedAt,
                        CheckedAt = f.EvaluatedAt,
                        FollowedUp = f.AcknowledgedAt != null,
                        FollowUpNote = f.AcknowledgedNote
                    }, source, query, limit, now, ct);
            default:
                throw new ArgumentException($"Unknown report source {source.Key}.");
        }
    }

    private static async Task<ReportRows> RunAsync<T>(IQueryable<T> rows, ReportSourceDef source, ReportQuery query, int limit, DateTime now, CancellationToken ct)
    {
        var filtered = ReportQueryBuilder.Filter(rows, source, query.Filters, now);
        var total = await filtered.CountAsync(ct);
        // A steady order when none is chosen: the first column.
        var sorted = ReportQueryBuilder.Sort(filtered, source, query.SortColumn ?? source.Columns[0].Key, query.SortColumn is not null && query.SortDescending);
        var list = await sorted.Take(limit).ToListAsync(ct);
        var props = source.Columns.Select(c => typeof(T).GetProperty(c.Key) ?? throw new InvalidOperationException($"{typeof(T).Name} has no {c.Key}.")).ToList();
        return new ReportRows(list.Select(r => (IReadOnlyDictionary<string, object?>)props.ToDictionary(p => p.Name, p => p.GetValue(r))).ToList(), total, total > list.Count);
    }

    public async Task<IReadOnlyList<CustomReport>> ReportsForAsync(InsightActor actor, CancellationToken ct = default)
    {
        var role = actor.Role;
        var userId = actor.UserId;
        var tenant = actor.Role == "SuperAdmin" ? null : actor.TenantId;
        var reports = await db.CustomReports.AsNoTracking()
            .Where(r => r.OwnerUserId == userId || (r.SharedWithRoles.Contains(role) && (tenant == null || r.TenantId == null || r.TenantId == tenant)))
            .ToListAsync(ct);
        // "Admin" is inside "SuperAdmin": check the shared roles exactly.
        return reports.Where(r => r.OwnerUserId == userId || r.IsSharedWith(role)).ToList();
    }

    public Task<CustomReport?> ReportAsync(Guid id, CancellationToken ct = default) => db.CustomReports.FirstOrDefaultAsync(r => r.Id == id, ct);

    public async Task<IReadOnlyList<CustomReport>> DueAsync(DateTime now, int max, CancellationToken ct = default)
        => await db.CustomReports.Where(r => r.Schedule != ReportSchedule.None && r.NextSendAt != null && r.NextSendAt <= now)
            .OrderBy(r => r.NextSendAt).Take(max).ToListAsync(ct);

    public async Task<(string Role, Guid? TenantId, string? Email, bool Active)?> UserAsync(Guid userId, CancellationToken ct = default)
    {
        var row = await db.Users.AsNoTracking().Where(u => u.Id == userId).Select(u => new { Role = u.Role.Name, u.TenantId, u.Email, u.IsActive }).FirstOrDefaultAsync(ct);
        return row is null ? null : (row.Role, row.TenantId, row.Email, row.IsActive);
    }

    public async Task<IReadOnlyDictionary<Guid, string>> NamesAsync(IReadOnlyCollection<Guid> userIds, CancellationToken ct = default)
    {
        var ids = userIds.ToList();
        if (ids.Count == 0) return new Dictionary<Guid, string>();
        var rows = await db.Users.AsNoTracking().Where(u => ids.Contains(u.Id)).Select(u => new { u.Id, Name = u.FullName ?? u.Username }).ToListAsync(ct);
        return rows.ToDictionary(r => r.Id, r => r.Name);
    }

    public void Add(CustomReport report) => db.CustomReports.Add(report);
    public void Remove(CustomReport report) => db.CustomReports.Remove(report);
    public Task SaveAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}
