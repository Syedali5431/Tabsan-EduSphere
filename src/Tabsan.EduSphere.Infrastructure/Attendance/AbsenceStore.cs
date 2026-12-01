using Microsoft.EntityFrameworkCore;
using Tabsan.EduSphere.Application.Attendance;
using Tabsan.EduSphere.Domain.Attendance;
using Tabsan.EduSphere.Infrastructure.Persistence;

namespace Tabsan.EduSphere.Infrastructure.Attendance;

/// <summary>Absence notices in the database (see <see cref="AbsenceAlertService"/>).</summary>
public sealed class AbsenceStore(ApplicationDbContext db) : IAbsenceStore
{
    public async Task<IReadOnlyList<PendingAbsence>> PendingAsync(DateTime since, DateTime until, DateTime fromDate, CancellationToken ct = default)
    {
        var rows = await (from r in db.AttendanceRecords.IgnoreQueryFilters().AsNoTracking()
                          where (r.Status == AttendanceStatus.Absent || r.Status == AttendanceStatus.Late)
                                && r.CreatedAt >= since && r.CreatedAt <= until && r.Date >= fromDate
                                && !db.AbsenceNotices.Any(n => n.StudentProfileId == r.StudentProfileId && n.Date == r.Date)
                          select new { r.StudentProfileId, r.Date, r.Status, r.CourseOfferingId }).ToListAsync(ct);
        return rows.GroupBy(r => (r.StudentProfileId, r.Date.Date))
            .Select(g => new PendingAbsence(g.Key.StudentProfileId, g.Key.Item2, g.Count(r => r.Status == AttendanceStatus.Absent),
                g.Count(r => r.Status == AttendanceStatus.Late), g.Select(r => r.CourseOfferingId).Distinct().ToList()))
            .ToList();
    }

    public async Task<IReadOnlyDictionary<Guid, string>> CourseTitlesAsync(IReadOnlyCollection<Guid> offeringIds, CancellationToken ct = default)
    {
        var ids = offeringIds.ToList();
        if (ids.Count == 0) return new Dictionary<Guid, string>();
        var rows = await (from o in db.CourseOfferings.IgnoreQueryFilters().AsNoTracking()
                          join c in db.Courses.IgnoreQueryFilters().AsNoTracking() on o.CourseId equals c.Id
                          where ids.Contains(o.Id)
                          select new { o.Id, c.Title }).ToListAsync(ct);
        return rows.ToDictionary(r => r.Id, r => r.Title);
    }

    public async Task<IReadOnlyDictionary<Guid, AbsenceStudent>> StudentsAsync(IReadOnlyCollection<Guid> studentProfileIds, CancellationToken ct = default)
    {
        var ids = studentProfileIds.ToList();
        if (ids.Count == 0) return new Dictionary<Guid, AbsenceStudent>();
        var rows = await (from p in db.StudentProfiles.IgnoreQueryFilters().AsNoTracking()
                          join u in db.Users.IgnoreQueryFilters().AsNoTracking() on p.UserId equals u.Id
                          where ids.Contains(p.Id)
                          select new AbsenceStudent(p.Id, u.FullName ?? u.Username, p.RegistrationNumber, p.Department.TenantId ?? u.TenantId)).ToListAsync(ct);
        return rows.ToDictionary(r => r.StudentProfileId);
    }

    public async Task<IReadOnlyList<Guid>> ParentUserIdsAsync(Guid studentProfileId, CancellationToken ct = default)
        => await db.ParentStudentLinks.IgnoreQueryFilters().AsNoTracking()
            .Where(l => l.StudentProfileId == studentProfileId && l.IsActive).Select(l => l.ParentUserId).Distinct().ToListAsync(ct);

    public async Task<IReadOnlyList<Guid>> StudentsForAsync(Guid userId, string role, CancellationToken ct = default)
        => role switch
        {
            "Student" => await db.StudentProfiles.AsNoTracking().Where(p => p.UserId == userId).Select(p => p.Id).ToListAsync(ct),
            "Parent" => await db.ParentStudentLinks.AsNoTracking().Where(l => l.ParentUserId == userId && l.IsActive).Select(l => l.StudentProfileId).Distinct().ToListAsync(ct),
            _ => []
        };

    public async Task<IReadOnlyList<Guid>> StudentsTaughtByAsync(Guid facultyUserId, CancellationToken ct = default)
        => await (from e in db.Enrollments.AsNoTracking()
                  join o in db.CourseOfferings.AsNoTracking() on e.CourseOfferingId equals o.Id
                  where o.FacultyUserId == facultyUserId
                  select e.StudentProfileId).Distinct().ToListAsync(ct);

    public async Task<List<AbsenceNotice>> NoticesAsync(IReadOnlyCollection<Guid>? studentProfileIds, Guid? tenantId, DateTime fromDate, CancellationToken ct = default)
    {
        var q = db.AbsenceNotices.Where(n => n.Date >= fromDate);
        if (studentProfileIds is not null)
        {
            var ids = studentProfileIds.ToList();
            q = q.Where(n => ids.Contains(n.StudentProfileId));
        }
        if (tenantId is not null)
            q = from n in q
                join p in db.StudentProfiles.IgnoreQueryFilters() on n.StudentProfileId equals p.Id
                join u in db.Users.IgnoreQueryFilters() on p.UserId equals u.Id
                where (p.Department.TenantId ?? u.TenantId) == tenantId
                select n;
        return await q.OrderByDescending(n => n.Date).Take(2000).ToListAsync(ct);
    }

    public Task<AbsenceNotice?> NoticeAsync(Guid id, CancellationToken ct = default) => db.AbsenceNotices.FirstOrDefaultAsync(n => n.Id == id, ct);

    public async Task<int> ExcuseAsync(Guid studentProfileId, DateTime date, Guid byUserId, string remark, CancellationToken ct = default)
    {
        var day = date.Date;
        var records = await db.AttendanceRecords.IgnoreQueryFilters()
            .Where(r => r.StudentProfileId == studentProfileId && r.Date == day && r.Status == AttendanceStatus.Absent).ToListAsync(ct);
        foreach (var r in records) r.Correct(AttendanceStatus.Excused, byUserId, remark.Length > 500 ? remark[..500] : remark);
        if (records.Count > 0) await db.SaveChangesAsync(ct);
        return records.Count;
    }

    public async Task<IReadOnlyDictionary<Guid, string>> NamesAsync(IReadOnlyCollection<Guid> userIds, CancellationToken ct = default)
    {
        var ids = userIds.ToList();
        if (ids.Count == 0) return new Dictionary<Guid, string>();
        var rows = await db.Users.IgnoreQueryFilters().AsNoTracking().Where(u => ids.Contains(u.Id)).Select(u => new { u.Id, Name = u.FullName ?? u.Username }).ToListAsync(ct);
        return rows.ToDictionary(r => r.Id, r => r.Name);
    }

    public void Add(object entity) => db.Add(entity);
    public Task SaveAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}
