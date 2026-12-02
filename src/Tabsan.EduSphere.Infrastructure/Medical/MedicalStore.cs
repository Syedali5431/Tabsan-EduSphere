using Microsoft.EntityFrameworkCore;
using Tabsan.EduSphere.Application.Medical;
using Tabsan.EduSphere.Domain.Academic;
using Tabsan.EduSphere.Domain.Medical;
using Tabsan.EduSphere.Infrastructure.Persistence;

namespace Tabsan.EduSphere.Infrastructure.Medical;

/// <summary>Medical records in the database (see <see cref="MedicalRecordService"/>).</summary>
public sealed class MedicalStore(ApplicationDbContext db) : IMedicalStore
{
    public async Task<IReadOnlyDictionary<Guid, MedicalStudent>> StudentsAsync(IReadOnlyCollection<Guid> studentProfileIds, CancellationToken ct = default)
    {
        var ids = studentProfileIds.Distinct().ToList();
        if (ids.Count == 0) return new Dictionary<Guid, MedicalStudent>();
        var rows = await (from p in db.StudentProfiles.IgnoreQueryFilters().AsNoTracking()
                          join u in db.Users.IgnoreQueryFilters().AsNoTracking() on p.UserId equals u.Id
                          where ids.Contains(p.Id)
                          select new MedicalStudent(p.Id, u.Id, u.FullName ?? u.Username, p.RegistrationNumber, p.Department.TenantId ?? u.TenantId)).ToListAsync(ct);
        return rows.ToDictionary(r => r.StudentProfileId);
    }

    public async Task<IReadOnlyList<MedicalStudent>> SearchStudentsAsync(Guid? tenantId, string query, int take, CancellationToken ct = default)
    {
        var q = query.Trim();
        return await (from p in db.StudentProfiles.IgnoreQueryFilters().AsNoTracking()
                      join u in db.Users.IgnoreQueryFilters().AsNoTracking() on p.UserId equals u.Id
                      where u.IsActive && (tenantId == null || (p.Department.TenantId ?? u.TenantId) == tenantId)
                            && ((u.FullName ?? u.Username).Contains(q) || p.RegistrationNumber.Contains(q))
                      orderby u.FullName ?? u.Username
                      select new MedicalStudent(p.Id, u.Id, u.FullName ?? u.Username, p.RegistrationNumber, p.Department.TenantId ?? u.TenantId))
            .Take(take).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Guid>> StudentsWithRecordsAsync(Guid? tenantId, CancellationToken ct = default)
    {
        var ids = db.MedicalConditions.Select(c => c.StudentProfileId).Union(db.StudentMedications.Select(m => m.StudentProfileId));
        if (tenantId is null) return await ids.Distinct().ToListAsync(ct);
        return await (from id in ids
                      join p in db.StudentProfiles.IgnoreQueryFilters() on id equals p.Id
                      join u in db.Users.IgnoreQueryFilters() on p.UserId equals u.Id
                      where (p.Department.TenantId ?? u.TenantId) == tenantId
                      select id).Distinct().ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Guid>> ChildrenOfAsync(Guid parentUserId, CancellationToken ct = default)
        => await db.ParentStudentLinks.IgnoreQueryFilters().AsNoTracking()
            .Where(l => l.ParentUserId == parentUserId && l.IsActive).Select(l => l.StudentProfileId).Distinct().ToListAsync(ct);

    public async Task<IReadOnlyList<Guid>> StudentsTaughtByAsync(Guid facultyUserId, CancellationToken ct = default)
        => await (from e in db.Enrollments.IgnoreQueryFilters().AsNoTracking()
                  join o in db.CourseOfferings.IgnoreQueryFilters().AsNoTracking() on e.CourseOfferingId equals o.Id
                  where o.FacultyUserId == facultyUserId && e.Status == EnrollmentStatus.Active
                  select e.StudentProfileId).Distinct().ToListAsync(ct);

    public async Task<IReadOnlyList<Guid>> ParentUserIdsAsync(Guid studentProfileId, CancellationToken ct = default)
        => await db.ParentStudentLinks.IgnoreQueryFilters().AsNoTracking()
            .Where(l => l.StudentProfileId == studentProfileId && l.IsActive).Select(l => l.ParentUserId).Distinct().ToListAsync(ct);

    public async Task<List<MedicalCondition>> ConditionsAsync(IReadOnlyCollection<Guid> studentProfileIds, CancellationToken ct = default)
    {
        var ids = studentProfileIds.Distinct().ToList();
        return ids.Count == 0 ? [] : await db.MedicalConditions.AsNoTracking().Where(c => ids.Contains(c.StudentProfileId)).ToListAsync(ct);
    }

    public async Task<List<StudentMedication>> MedicationsAsync(IReadOnlyCollection<Guid> studentProfileIds, CancellationToken ct = default)
    {
        var ids = studentProfileIds.Distinct().ToList();
        return ids.Count == 0 ? [] : await db.StudentMedications.AsNoTracking().Where(m => ids.Contains(m.StudentProfileId)).ToListAsync(ct);
    }

    public Task<MedicalProfile?> ProfileAsync(Guid studentProfileId, CancellationToken ct = default)
        => db.MedicalProfiles.FirstOrDefaultAsync(p => p.StudentProfileId == studentProfileId, ct);

    public Task<List<SickBayVisit>> VisitsAsync(Guid studentProfileId, int take, CancellationToken ct = default)
        => db.SickBayVisits.AsNoTracking().Where(v => v.StudentProfileId == studentProfileId).OrderByDescending(v => v.VisitedAt).Take(take).ToListAsync(ct);

    public Task<MedicalCondition?> ConditionAsync(Guid id, CancellationToken ct = default) => db.MedicalConditions.FirstOrDefaultAsync(c => c.Id == id, ct);

    public Task<StudentMedication?> MedicationAsync(Guid id, CancellationToken ct = default) => db.StudentMedications.FirstOrDefaultAsync(m => m.Id == id, ct);

    public Task<List<StudentMedication>> ExpiringToTellAsync(DateTime until, CancellationToken ct = default)
        => db.StudentMedications.Where(m => m.HeldAtSchool && m.ExpiresOn != null && m.ExpiresOn <= until && m.ExpiryNotifiedAt == null).Take(500).ToListAsync(ct);

    public async Task<IReadOnlyDictionary<Guid, string>> NamesAsync(IReadOnlyCollection<Guid> userIds, CancellationToken ct = default)
    {
        var ids = userIds.Distinct().ToList();
        if (ids.Count == 0) return new Dictionary<Guid, string>();
        var rows = await db.Users.IgnoreQueryFilters().AsNoTracking().Where(u => ids.Contains(u.Id)).Select(u => new { u.Id, Name = u.FullName ?? u.Username }).ToListAsync(ct);
        return rows.ToDictionary(r => r.Id, r => r.Name);
    }

    public void Add(object entity) => db.Add(entity);
    public void Remove(object entity) => db.Remove(entity);
    public Task SaveAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}
