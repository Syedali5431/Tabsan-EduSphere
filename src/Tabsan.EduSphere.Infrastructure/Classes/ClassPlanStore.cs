using Microsoft.EntityFrameworkCore;
using Tabsan.EduSphere.Application.Classes;
using Tabsan.EduSphere.Domain.Academic;
using Tabsan.EduSphere.Domain.Classes;
using Tabsan.EduSphere.Domain.Enums;
using Tabsan.EduSphere.Domain.Pastoral;
using Tabsan.EduSphere.Infrastructure.Persistence;

namespace Tabsan.EduSphere.Infrastructure.Classes;

/// <summary>Plan M19.9: the class builder in the database (see <see cref="ClassPlanService"/>).</summary>
public sealed class ClassPlanStore(ApplicationDbContext db) : IClassPlanStore
{
    public async Task<IReadOnlyList<ClassProgram>> ProgramsAsync(Guid? tenantId, IReadOnlyCollection<Guid>? departmentIds, CancellationToken ct = default)
    {
        var q = db.AcademicPrograms.AsNoTracking().Where(p => p.IsActive && p.Department.IsActive);
        if (tenantId is { } t) q = q.Where(p => p.Department.TenantId == null || p.Department.TenantId == t);
        if (departmentIds is not null)
        {
            var ids = departmentIds.ToList();
            q = q.Where(p => ids.Contains(p.DepartmentId));
        }
        return await Programs(q).ToListAsync(ct);
    }

    // Plans of a programme that was closed since are still shown.
    public Task<ClassProgram?> ProgramAsync(Guid programId, CancellationToken ct = default)
        => Programs(db.AcademicPrograms.IgnoreQueryFilters().AsNoTracking().Where(p => p.Id == programId)).FirstOrDefaultAsync(ct);

    private static IQueryable<ClassProgram> Programs(IQueryable<AcademicProgram> q)
        => q.OrderBy(p => p.Department.Name).ThenBy(p => p.Name)
            .Select(p => new ClassProgram(p.Id, p.Name, p.DepartmentId, p.Department.Name, p.Department.TenantId, (int)p.Department.InstitutionType, p.TotalSemesters));

    public async Task<IReadOnlyList<ClassLevelCount>> LevelCountsAsync(IReadOnlyCollection<Guid> programIds, CancellationToken ct = default)
    {
        var ids = programIds.ToList();
        return await db.StudentProfiles.AsNoTracking().Where(s => ids.Contains(s.ProgramId) && s.Status == StudentStatus.Active)
            .GroupBy(s => new { s.ProgramId, s.CurrentSemesterNumber }).Select(g => new ClassLevelCount(g.Key.ProgramId, g.Key.CurrentSemesterNumber, g.Count())).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Guid>> StudentsInAsync(Guid programId, int level, CancellationToken ct = default)
        => await db.StudentProfiles.AsNoTracking().Where(s => s.ProgramId == programId && s.CurrentSemesterNumber == level && s.Status == StudentStatus.Active)
            .Select(s => s.Id).ToListAsync(ct);

    public async Task<IReadOnlyDictionary<Guid, ClassPerson>> PeopleAsync(IReadOnlyCollection<Guid> studentProfileIds, CancellationToken ct = default)
    {
        var ids = studentProfileIds.Distinct().ToList();
        if (ids.Count == 0) return new Dictionary<Guid, ClassPerson>();
        return await (from p in db.StudentProfiles.IgnoreQueryFilters().AsNoTracking()
                      join u in db.Users.IgnoreQueryFilters().AsNoTracking() on p.UserId equals u.Id
                      where ids.Contains(p.Id)
                      select new ClassPerson(p.Id, u.Id, u.FullName ?? u.Username, p.RegistrationNumber, p.Cgpa)).ToDictionaryAsync(p => p.StudentProfileId, ct);
    }

    public async Task<IReadOnlySet<Guid>> WithSupportPlanAsync(IReadOnlyCollection<Guid> studentProfileIds, CancellationToken ct = default)
    {
        var ids = studentProfileIds.Distinct().ToList();
        return (await db.SupportPlans.AsNoTracking()
            .Where(p => ids.Contains(p.StudentProfileId) && p.Status == SupportPlanStatus.Active && p.Visibility == PastoralVisibility.Staff)
            .Select(p => p.StudentProfileId).Distinct().ToListAsync(ct)).ToHashSet();
    }

    public async Task<IReadOnlyList<ClassTeacherDto>> TeachersAsync(Guid departmentId, CancellationToken ct = default)
        => await db.Users.IgnoreQueryFilters().AsNoTracking()
            .Where(u => u.IsActive && !u.IsDeleted && u.Role.Name == "Faculty"
                        && (u.DepartmentId == departmentId || db.FacultyDepartmentAssignments.Any(a => a.FacultyUserId == u.Id && a.DepartmentId == departmentId && a.RemovedAt == null)))
            .OrderBy(u => u.FullName ?? u.Username).Select(u => new ClassTeacherDto(u.Id, u.FullName ?? u.Username)).ToListAsync(ct);

    public async Task<IReadOnlyDictionary<Guid, string>> NamesAsync(IReadOnlyCollection<Guid> userIds, CancellationToken ct = default)
    {
        var ids = userIds.Distinct().ToList();
        if (ids.Count == 0) return new Dictionary<Guid, string>();
        return await db.Users.IgnoreQueryFilters().AsNoTracking().Where(u => ids.Contains(u.Id)).Select(u => new { u.Id, Name = u.FullName ?? u.Username })
            .ToDictionaryAsync(u => u.Id, u => u.Name, ct);
    }

    public async Task<IReadOnlyList<Guid>> ChildrenOfAsync(Guid parentUserId, CancellationToken ct = default)
        => await db.ParentStudentLinks.IgnoreQueryFilters().AsNoTracking().Where(l => l.ParentUserId == parentUserId && l.IsActive && !l.IsDeleted)
            .Select(l => l.StudentProfileId).Distinct().ToListAsync(ct);

    public async Task<IReadOnlyList<(Guid ParentUserId, Guid StudentProfileId)>> ParentsOfAsync(IReadOnlyCollection<Guid> studentProfileIds, CancellationToken ct = default)
    {
        var ids = studentProfileIds.Distinct().ToList();
        var rows = await (from l in db.ParentStudentLinks.IgnoreQueryFilters().AsNoTracking()
                          join u in db.Users.IgnoreQueryFilters().AsNoTracking() on l.ParentUserId equals u.Id
                          where l.IsActive && !l.IsDeleted && u.IsActive && ids.Contains(l.StudentProfileId)
                          select new { u.Id, l.StudentProfileId }).Distinct().ToListAsync(ct);
        return rows.Select(r => (r.Id, r.StudentProfileId)).ToList();
    }

    public async Task<IReadOnlyList<Guid>> StudentsTaughtByAsync(Guid facultyUserId, CancellationToken ct = default)
        => await (from e in db.Enrollments.AsNoTracking()
                  join o in db.CourseOfferings.AsNoTracking() on e.CourseOfferingId equals o.Id
                  where o.FacultyUserId == facultyUserId && e.Status == EnrollmentStatus.Active
                  select e.StudentProfileId).Distinct().ToListAsync(ct);

    public Task<List<ClassPlan>> PlansAsync(IReadOnlyCollection<Guid> programIds, CancellationToken ct = default)
    {
        var ids = programIds.ToList();
        return db.ClassPlans.Where(p => ids.Contains(p.ProgramId)).OrderByDescending(p => p.CreatedAt).Take(500).ToListAsync(ct);
    }

    public Task<List<ClassPlan>> PlansWithAsync(IReadOnlyCollection<Guid> studentProfileIds, CancellationToken ct = default)
    {
        var ids = studentProfileIds.ToList();
        return db.ClassPlans.Where(p => db.ClassPlanStudents.Any(m => m.PlanId == p.Id && ids.Contains(m.StudentProfileId))).OrderByDescending(p => p.CreatedAt).ToListAsync(ct);
    }

    public Task<ClassPlan?> PlanAsync(Guid id, CancellationToken ct = default) => db.ClassPlans.FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<List<PlannedClass>> ClassesAsync(IReadOnlyCollection<Guid> planIds, CancellationToken ct = default)
    {
        var ids = planIds.ToList();
        return await db.PlannedClasses.Where(c => ids.Contains(c.PlanId)).OrderBy(c => c.Position).ToListAsync(ct);
    }

    public async Task<List<ClassPlanStudent>> MembersAsync(IReadOnlyCollection<Guid> planIds, CancellationToken ct = default)
    {
        var ids = planIds.ToList();
        return await db.ClassPlanStudents.Where(m => ids.Contains(m.PlanId)).ToListAsync(ct);
    }

    public async Task<List<ClassRequest>> RequestsAsync(IReadOnlyCollection<Guid> planIds, CancellationToken ct = default)
    {
        var ids = planIds.ToList();
        return await db.ClassRequests.Where(r => ids.Contains(r.PlanId)).OrderBy(r => r.CreatedAt).ToListAsync(ct);
    }

    public void Add(object entity) => db.Add(entity);
    public void Remove(object entity) => db.Remove(entity);
    public Task SaveAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}
