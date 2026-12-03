using Microsoft.EntityFrameworkCore;
using Tabsan.EduSphere.Application.Insights;
using Tabsan.EduSphere.Domain.Academic;
using Tabsan.EduSphere.Domain.Attendance;
using Tabsan.EduSphere.Domain.Insights;
using Tabsan.EduSphere.Domain.Quizzes;
using Tabsan.EduSphere.Infrastructure.Persistence;

namespace Tabsan.EduSphere.Infrastructure.Insights;

/// <summary>What the students-at-risk model reads, and its kept checks (see <see cref="AtRiskService"/>).</summary>
public sealed class RiskStore(ApplicationDbContext db) : IRiskStore
{
    private IQueryable<RiskOffering> Project(IQueryable<CourseOffering> offerings)
        => offerings.Select(o => new RiskOffering(o.Id, o.Course.Code + " — " + o.Course.Title, o.TenantId, o.Course.DepartmentId,
            o.FacultyUserId, o.Semester.StartDate, o.Semester.EndDate, db.Tenants.Where(t => t.Id == o.TenantId).Select(t => t.Name).FirstOrDefault()));

    public Task<RiskOffering?> OfferingAsync(Guid offeringId, CancellationToken ct = default)
        => Project(db.CourseOfferings.AsNoTracking().Where(o => o.Id == offeringId)).FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<Guid>> DepartmentsOfAsync(Guid userId, string role, CancellationToken ct = default)
    {
        if (role == "Admin")
            return await db.AdminDepartmentAssignments.AsNoTracking().Where(a => a.AdminUserId == userId && a.RemovedAt == null).Select(a => a.DepartmentId).ToListAsync(ct);
        if (role == "Faculty")
            return await db.FacultyDepartmentAssignments.AsNoTracking().Where(a => a.FacultyUserId == userId && a.RemovedAt == null).Select(a => a.DepartmentId).ToListAsync(ct);
        return [];
    }

    public async Task<IReadOnlyList<RiskOffering>> CurrentOfferingsAsync(InsightActor? actor, DateTime now, CancellationToken ct = default)
    {
        var graceEnd = now.AddDays(-14);
        var query = db.CourseOfferings.AsNoTracking().Where(o => o.Semester.StartDate <= now && o.Semester.EndDate >= graceEnd);
        if (actor is not null)
        {
            // Super admins look after every school.
            if (actor.Role != "SuperAdmin")
            {
                if (actor.TenantId is { } tenant) query = query.Where(o => o.TenantId == null || o.TenantId == tenant);
                var departments = (await DepartmentsOfAsync(actor.UserId, actor.Role, ct)).ToList();
                var userId = actor.UserId;
                query = actor.Role == "Faculty"
                    ? query.Where(o => o.FacultyUserId == userId || departments.Contains(o.Course.DepartmentId))
                    : actor.Role == "Admin" ? query.Where(o => departments.Contains(o.Course.DepartmentId)) : query.Where(_ => false);
            }
        }
        return (await Project(query).ToListAsync(ct)).OrderBy(o => o.Course, StringComparer.OrdinalIgnoreCase).ToList();
    }

    public async Task<IReadOnlyList<RiskStudentSignals>> SignalsAsync(Guid offeringId, DateTime now, CancellationToken ct = default)
    {
        var termStart = await db.CourseOfferings.AsNoTracking().Where(o => o.Id == offeringId).Select(o => o.Semester.StartDate).FirstOrDefaultAsync(ct);
        var students = await (from e in db.Enrollments.AsNoTracking()
                              where e.CourseOfferingId == offeringId && e.Status == EnrollmentStatus.Active
                              join p in db.StudentProfiles.AsNoTracking() on e.StudentProfileId equals p.Id
                              join u in db.Users.AsNoTracking() on p.UserId equals u.Id
                              select new { p.Id, p.UserId, Name = u.FullName ?? u.Username, p.RegistrationNumber, u.LastLoginAt, e.EnrolledAt }).ToListAsync(ct);
        if (students.Count == 0) return [];

        var attendance = (await db.AttendanceRecords.AsNoTracking().Where(a => a.CourseOfferingId == offeringId)
                .GroupBy(a => a.StudentProfileId)
                .Select(g => new
                {
                    g.Key,
                    Taken = g.Count(a => a.Status != AttendanceStatus.Excused),
                    Attended = g.Count(a => a.Status == AttendanceStatus.Present || a.Status == AttendanceStatus.Late)
                }).ToListAsync(ct))
            .ToDictionary(a => a.Key);

        // Assignments: what is due (a student's own extension counts), handed in, late, missing and marked.
        var assignments = await db.Assignments.AsNoTracking().Where(a => a.CourseOfferingId == offeringId && a.IsPublished)
            .Select(a => new { a.Id, a.DueDate, a.MaxMarks }).ToListAsync(ct);
        var assignmentIds = assignments.Select(a => a.Id).ToList();
        var submissions = await db.AssignmentSubmissions.AsNoTracking().Where(s => assignmentIds.Contains(s.AssignmentId))
                .Select(s => new { s.AssignmentId, s.StudentProfileId, s.SubmittedAt, s.IsLate, s.IsMissing, s.MarksAwarded, s.GradedAt }).ToListAsync(ct);
        var extensions = await db.AssignmentOverrides.AsNoTracking().Where(o => assignmentIds.Contains(o.AssignmentId) && o.StudentProfileId != null)
                .Select(o => new { o.AssignmentId, StudentProfileId = o.StudentProfileId!.Value, o.DueDate }).ToListAsync(ct);
        var extensionOf = extensions.GroupBy(x => (x.AssignmentId, x.StudentProfileId)).ToDictionary(g => g.Key, g => g.Max(x => x.DueDate));
        var submissionsOf = submissions.ToLookup(s => s.StudentProfileId);
        var maxMarks = assignments.ToDictionary(a => a.Id, a => a.MaxMarks);

        // Quizzes: the best finished attempt of each quiz, as a percentage of the attempt's (or the quiz's) marks.
        var quizIds = await db.Quizzes.AsNoTracking().Where(q => q.CourseOfferingId == offeringId && q.IsActive).Select(q => q.Id).ToListAsync(ct);
        var attempts = await db.QuizAttempts.AsNoTracking().Where(a => quizIds.Contains(a.QuizId))
                .Select(a => new
                {
                    a.QuizId, a.StudentProfileId, a.Status, a.TotalScore, a.StartedAt, a.FinishedAt,
                    Max = a.Items.Sum(i => (decimal?)i.Marks) ?? 0m
                }).ToListAsync(ct);
        var quizMax = (await db.QuizQuestions.AsNoTracking().Where(q => q.QuizId != null && quizIds.Contains(q.QuizId.Value))
                .GroupBy(q => q.QuizId!.Value).Select(g => new { g.Key, Max = g.Sum(q => q.Marks) }).ToListAsync(ct)).ToDictionary(x => x.Key, x => x.Max);
        var attemptsOf = attempts.ToLookup(a => a.StudentProfileId);

        // Course activity: items opened or done.
        var progress = (await db.ModuleItemProgress.AsNoTracking().Where(p => p.OfferingId == offeringId)
                .GroupBy(p => p.StudentProfileId)
                .Select(g => new { g.Key, Viewed = g.Max(p => p.ViewedAt), Done = g.Max(p => p.MarkedDoneAt), Completed = g.Max(p => p.CompletedAt) })
                .ToListAsync(ct))
            .ToDictionary(p => p.Key, p => new[] { p.Viewed, p.Done, p.Completed }.Max());

        var result = new List<RiskStudentSignals>(students.Count);
        foreach (var s in students)
        {
            var mine = submissionsOf[s.Id].ToList();
            var handedIn = mine.Where(x => !x.IsMissing).Select(x => x.AssignmentId).ToHashSet();
            var due = assignments.Where(a => (extensionOf.TryGetValue((a.Id, s.Id), out var ext) ? ext : a.DueDate) < now).ToList();
            var missing = due.Count(a => !handedIn.Contains(a.Id));
            var grades = new List<GradedWork>();
            foreach (var sub in mine.Where(x => x.MarksAwarded is not null && maxMarks.GetValueOrDefault(x.AssignmentId) > 0))
                grades.Add(new GradedWork(sub.GradedAt ?? sub.SubmittedAt, Math.Clamp(100m * sub.MarksAwarded!.Value / maxMarks[sub.AssignmentId], 0m, 100m)));
            var myAttempts = attemptsOf[s.Id].ToList();
            foreach (var quiz in myAttempts.Where(a => a.Status is AttemptStatus.Submitted or AttemptStatus.TimedOut && a.TotalScore is not null).GroupBy(a => a.QuizId))
            {
                var best = quiz.Select(a => (a, Max: a.Max > 0 ? a.Max : quizMax.GetValueOrDefault(a.QuizId)))
                    .Where(x => x.Max > 0)
                    .Select(x => new GradedWork(x.a.FinishedAt ?? x.a.StartedAt, Math.Clamp(100m * x.a.TotalScore!.Value / x.Max, 0m, 100m)))
                    .OrderByDescending(g => g.Percent).FirstOrDefault();
                if (best is not null) grades.Add(best);
            }
            DateTime? lastActive = new[]
            {
                s.LastLoginAt,
                mine.Count == 0 ? null : mine.Max(x => (DateTime?)x.SubmittedAt),
                myAttempts.Count == 0 ? null : myAttempts.Max(x => (DateTime?)x.StartedAt),
                progress.GetValueOrDefault(s.Id)
            }.Max();
            var att = attendance.GetValueOrDefault(s.Id);
            // A student who joined late is measured from when they joined.
            var started = s.EnrolledAt > termStart ? s.EnrolledAt : termStart;
            result.Add(new RiskStudentSignals(s.Id, s.UserId, s.Name, s.RegistrationNumber, new RiskSignals(
                att?.Taken ?? 0, att?.Attended ?? 0, due.Count, missing, handedIn.Count, mine.Count(x => !x.IsMissing && x.IsLate), grades, lastActive, started)));
        }
        return result;
    }

    public Task<List<StudentRiskFlag>> FlagsAsync(Guid offeringId, CancellationToken ct = default)
        => db.StudentRiskFlags.Where(f => f.OfferingId == offeringId).ToListAsync(ct);

    public async Task<IReadOnlyList<StudentRiskFlag>> FlagsAsync(IReadOnlyCollection<Guid> offeringIds, CancellationToken ct = default)
    {
        var ids = offeringIds.ToList();
        if (ids.Count == 0) return [];
        // Only students still actively enrolled count.
        return await (from f in db.StudentRiskFlags.AsNoTracking()
                      where ids.Contains(f.OfferingId)
                      join e in db.Enrollments.AsNoTracking() on new { f.OfferingId, f.StudentProfileId } equals new { OfferingId = e.CourseOfferingId, e.StudentProfileId }
                      where e.Status == EnrollmentStatus.Active
                      select f).ToListAsync(ct);
    }

    public async Task<IReadOnlyDictionary<Guid, int>> EnrolledCountsAsync(IReadOnlyCollection<Guid> offeringIds, CancellationToken ct = default)
    {
        var ids = offeringIds.ToList();
        if (ids.Count == 0) return new Dictionary<Guid, int>();
        return await db.Enrollments.AsNoTracking().Where(e => ids.Contains(e.CourseOfferingId) && e.Status == EnrollmentStatus.Active)
            .GroupBy(e => e.CourseOfferingId).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count, ct);
    }

    public async Task<IReadOnlyDictionary<Guid, (string Name, string RegistrationNumber)>> StudentsAsync(IReadOnlyCollection<Guid> studentProfileIds, CancellationToken ct = default)
    {
        var ids = studentProfileIds.ToList();
        if (ids.Count == 0) return new Dictionary<Guid, (string, string)>();
        var rows = await (from p in db.StudentProfiles.AsNoTracking()
                          where ids.Contains(p.Id)
                          join u in db.Users.AsNoTracking() on p.UserId equals u.Id
                          select new { p.Id, Name = u.FullName ?? u.Username, p.RegistrationNumber }).ToListAsync(ct);
        return rows.ToDictionary(r => r.Id, r => (r.Name, r.RegistrationNumber));
    }

    public async Task<IReadOnlyDictionary<Guid, string>> NamesAsync(IReadOnlyCollection<Guid> userIds, CancellationToken ct = default)
    {
        var ids = userIds.ToList();
        if (ids.Count == 0) return new Dictionary<Guid, string>();
        var rows = await db.Users.AsNoTracking().Where(u => ids.Contains(u.Id)).Select(u => new { u.Id, Name = u.FullName ?? u.Username }).ToListAsync(ct);
        return rows.ToDictionary(r => r.Id, r => r.Name);
    }

    public void Add(StudentRiskFlag flag) => db.StudentRiskFlags.Add(flag);
    public Task SaveAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}
