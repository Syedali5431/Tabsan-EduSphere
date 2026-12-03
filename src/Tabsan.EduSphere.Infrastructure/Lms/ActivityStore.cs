using Microsoft.EntityFrameworkCore;
using Tabsan.EduSphere.Application.Lms.Activities;
using Tabsan.EduSphere.Domain.Academic;
using Tabsan.EduSphere.Domain.Lms;
using Tabsan.EduSphere.Infrastructure.Persistence;

namespace Tabsan.EduSphere.Infrastructure.Lms;

/// <summary>Course activities in the database (see <see cref="CourseActivityService"/>).</summary>
public sealed class ActivityStore(ApplicationDbContext db) : IActivityStore
{
    public Task<ActivityOffering?> OfferingAsync(Guid offeringId, CancellationToken ct = default)
        => db.CourseOfferings.AsNoTracking().Where(o => o.Id == offeringId)
            .Select(o => new ActivityOffering(o.Id, o.Course.Code + " — " + o.Course.Title, o.TenantId, o.Course.DepartmentId, o.FacultyUserId))
            .FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<Guid>> DepartmentsOfAsync(Guid userId, string role, CancellationToken ct = default)
    {
        if (role == "Admin")
            return await db.AdminDepartmentAssignments.AsNoTracking().Where(a => a.AdminUserId == userId && a.RemovedAt == null).Select(a => a.DepartmentId).ToListAsync(ct);
        if (role == "Faculty")
            return await db.FacultyDepartmentAssignments.AsNoTracking().Where(a => a.FacultyUserId == userId && a.RemovedAt == null).Select(a => a.DepartmentId).ToListAsync(ct);
        return [];
    }

    public Task<bool> IsEnrolledAsync(Guid offeringId, Guid studentProfileId, CancellationToken ct = default)
        => db.Enrollments.AnyAsync(e => e.CourseOfferingId == offeringId && e.StudentProfileId == studentProfileId && e.Status == EnrollmentStatus.Active, ct);

    public Task<Guid?> StudentOfUserAsync(Guid userId, CancellationToken ct = default)
        => db.StudentProfiles.AsNoTracking().Where(p => p.UserId == userId).Select(p => (Guid?)p.Id).FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyDictionary<Guid, string>> NamesAsync(IReadOnlyCollection<Guid> userIds, CancellationToken ct = default)
    {
        var ids = userIds.ToList();
        return ids.Count == 0 ? new Dictionary<Guid, string>()
            : await db.Users.IgnoreQueryFilters().AsNoTracking().Where(u => ids.Contains(u.Id)).Select(u => new { u.Id, Name = u.FullName ?? u.Username })
                .ToDictionaryAsync(u => u.Id, u => u.Name, ct);
    }

    public async Task<IReadOnlyDictionary<Guid, string>> StudentNamesAsync(IReadOnlyCollection<Guid> studentProfileIds, CancellationToken ct = default)
    {
        var ids = studentProfileIds.ToList();
        return ids.Count == 0 ? new Dictionary<Guid, string>()
            : await (from p in db.StudentProfiles.AsNoTracking()
                     join u in db.Users.IgnoreQueryFilters().AsNoTracking() on p.UserId equals u.Id
                     where ids.Contains(p.Id)
                     select new { p.Id, Name = u.FullName ?? u.Username }).ToDictionaryAsync(x => x.Id, x => x.Name, ct);
    }

    public async Task<IReadOnlyList<CourseActivity>> ActivitiesAsync(Guid offeringId, CancellationToken ct = default)
        => await db.CourseActivities.AsNoTracking().Where(a => a.OfferingId == offeringId).ToListAsync(ct);

    public async Task<IReadOnlyDictionary<Guid, int>> CountsAsync(IReadOnlyCollection<CourseActivity> activities, CancellationToken ct = default)
    {
        var ids = activities.Select(a => a.Id).ToList();
        var counts = new Dictionary<Guid, int>();
        if (ids.Count == 0) return counts;
        foreach (var x in await db.WikiPages.AsNoTracking().Where(p => ids.Contains(p.ActivityId)).GroupBy(p => p.ActivityId).Select(g => new { g.Key, N = g.Count() }).ToListAsync(ct)) counts[x.Key] = x.N;
        foreach (var x in await db.GlossaryEntries.AsNoTracking().Where(p => ids.Contains(p.ActivityId)).GroupBy(p => p.ActivityId).Select(g => new { g.Key, N = g.Count() }).ToListAsync(ct)) counts[x.Key] = x.N;
        foreach (var x in await db.DatabaseRecords.AsNoTracking().Where(p => ids.Contains(p.ActivityId)).GroupBy(p => p.ActivityId).Select(g => new { g.Key, N = g.Count() }).ToListAsync(ct)) counts[x.Key] = x.N;
        foreach (var x in await db.LessonPages.AsNoTracking().Where(p => ids.Contains(p.ActivityId)).GroupBy(p => p.ActivityId).Select(g => new { g.Key, N = g.Count() }).ToListAsync(ct)) counts[x.Key] = x.N;
        return counts;
    }

    public Task<CourseActivity?> ActivityAsync(Guid activityId, CancellationToken ct = default) => db.CourseActivities.FirstOrDefaultAsync(a => a.Id == activityId, ct);

    public Task<List<WikiPage>> WikiPagesAsync(Guid activityId, CancellationToken ct = default) => db.WikiPages.Where(p => p.ActivityId == activityId).ToListAsync(ct);
    public Task<WikiPage?> WikiPageAsync(Guid pageId, CancellationToken ct = default) => db.WikiPages.FirstOrDefaultAsync(p => p.Id == pageId, ct);
    public async Task<IReadOnlyList<WikiRevision>> RevisionsAsync(Guid pageId, CancellationToken ct = default)
        => await db.WikiRevisions.AsNoTracking().Where(r => r.PageId == pageId).ToListAsync(ct);

    public Task<List<GlossaryEntry>> GlossaryAsync(Guid activityId, CancellationToken ct = default) => db.GlossaryEntries.Where(e => e.ActivityId == activityId).ToListAsync(ct);
    public Task<GlossaryEntry?> GlossaryEntryAsync(Guid entryId, CancellationToken ct = default) => db.GlossaryEntries.FirstOrDefaultAsync(e => e.Id == entryId, ct);

    public Task<List<DatabaseField>> FieldsAsync(Guid activityId, CancellationToken ct = default) => db.DatabaseFields.Where(f => f.ActivityId == activityId).ToListAsync(ct);
    public Task<DatabaseField?> FieldAsync(Guid fieldId, CancellationToken ct = default) => db.DatabaseFields.FirstOrDefaultAsync(f => f.Id == fieldId, ct);
    public Task<List<DatabaseRecord>> RecordsAsync(Guid activityId, CancellationToken ct = default) => db.DatabaseRecords.Where(r => r.ActivityId == activityId).ToListAsync(ct);
    public Task<DatabaseRecord?> RecordAsync(Guid recordId, CancellationToken ct = default) => db.DatabaseRecords.FirstOrDefaultAsync(r => r.Id == recordId, ct);

    public Task<List<LessonPage>> LessonPagesAsync(Guid activityId, CancellationToken ct = default) => db.LessonPages.Where(p => p.ActivityId == activityId).ToListAsync(ct);
    public Task<LessonPage?> LessonPageAsync(Guid pageId, CancellationToken ct = default) => db.LessonPages.FirstOrDefaultAsync(p => p.Id == pageId, ct);
    public Task<LessonAttempt?> AttemptAsync(Guid activityId, Guid studentProfileId, CancellationToken ct = default)
        => db.LessonAttempts.Where(a => a.ActivityId == activityId && a.StudentProfileId == studentProfileId).OrderByDescending(a => a.CreatedAt).FirstOrDefaultAsync(ct);
    public async Task<IReadOnlyList<LessonAttempt>> AttemptsAsync(Guid activityId, CancellationToken ct = default)
        => await db.LessonAttempts.AsNoTracking().Where(a => a.ActivityId == activityId).ToListAsync(ct);

    public void Add(object entity) => db.Add(entity);
    public void Remove(object entity) => db.Remove(entity);
    public Task SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}
