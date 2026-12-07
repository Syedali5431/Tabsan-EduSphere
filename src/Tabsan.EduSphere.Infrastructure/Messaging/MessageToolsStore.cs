using Microsoft.EntityFrameworkCore;
using Tabsan.EduSphere.Application.Messaging;
using Tabsan.EduSphere.Domain.Academic;
using Tabsan.EduSphere.Domain.Enums;
using Tabsan.EduSphere.Domain.Messaging;
using Tabsan.EduSphere.Infrastructure.Persistence;

namespace Tabsan.EduSphere.Infrastructure.Messaging;

/// <summary>Plan M19.11: message templates and groups in the database (see <see cref="MessageToolsService"/>).</summary>
public sealed class MessageToolsStore(ApplicationDbContext db) : IMessageToolsStore
{
    public Task<Guid?> TenantOfAsync(Guid userId, CancellationToken ct = default)
        => db.Users.AsNoTracking().Where(u => u.Id == userId).Select(u => u.TenantId).FirstOrDefaultAsync(ct);

    public Task<List<MessageTemplate>> TemplatesAsync(Guid userId, Guid? tenantId, CancellationToken ct = default)
        => db.MessageTemplates.AsNoTracking().Where(t => t.OwnerUserId == userId || (t.IsShared && t.TenantId == tenantId)).OrderBy(t => t.Name).Take(1000).ToListAsync(ct);

    public Task<MessageTemplate?> TemplateAsync(Guid id, CancellationToken ct = default) => db.MessageTemplates.FirstOrDefaultAsync(t => t.Id == id, ct);

    public Task<List<MessageGroup>> GroupsAsync(Guid userId, Guid? tenantId, CancellationToken ct = default)
        => db.MessageGroups.AsNoTracking().Where(g => g.OwnerUserId == userId || (g.IsShared && g.TenantId == tenantId)).OrderBy(g => g.Name).Take(1000).ToListAsync(ct);

    public Task<MessageGroup?> GroupAsync(Guid id, CancellationToken ct = default) => db.MessageGroups.FirstOrDefaultAsync(g => g.Id == id, ct);

    public async Task<List<MessageGroupMember>> MembersAsync(IReadOnlyCollection<Guid> groupIds, CancellationToken ct = default)
    {
        var ids = groupIds.ToList();
        return ids.Count == 0 ? [] : await db.MessageGroupMembers.Where(m => ids.Contains(m.GroupId)).ToListAsync(ct);
    }

    public async Task<(IReadOnlyList<Guid> Students, IReadOnlyList<Guid> Parents)> OfCourseAsync(Guid courseOfferingId, CancellationToken ct = default)
        => await WithParentsAsync(from e in db.Enrollments.AsNoTracking()
                                  join p in db.StudentProfiles.AsNoTracking() on e.StudentProfileId equals p.Id
                                  where e.CourseOfferingId == courseOfferingId && e.Status == EnrollmentStatus.Active
                                  select p, ct);

    public async Task<(IReadOnlyList<Guid> Students, IReadOnlyList<Guid> Parents)> OfLevelAsync(Guid programId, int level, CancellationToken ct = default)
        => await WithParentsAsync(db.StudentProfiles.AsNoTracking().Where(p => p.ProgramId == programId && p.CurrentSemesterNumber == level && p.Status == StudentStatus.Active), ct);

    private async Task<(IReadOnlyList<Guid> Students, IReadOnlyList<Guid> Parents)> WithParentsAsync(IQueryable<StudentProfile> students, CancellationToken ct)
    {
        var rows = await students.Select(p => new { p.Id, p.UserId }).Distinct().ToListAsync(ct);
        var ids = rows.Select(r => r.Id).ToList();
        var parents = await (from l in db.ParentStudentLinks.AsNoTracking()
                             join u in db.Users.AsNoTracking() on l.ParentUserId equals u.Id
                             where l.IsActive && u.IsActive && ids.Contains(l.StudentProfileId)
                             select u.Id).Distinct().ToListAsync(ct);
        return (rows.Select(r => r.UserId).ToList(), parents);
    }

    public async Task<IReadOnlyList<MessageCourseDto>> CoursesAsync(Guid userId, string role, CancellationToken ct = default)
    {
        IQueryable<CourseOffering> offerings = db.CourseOfferings.AsNoTracking();
        if (role == "Faculty") offerings = offerings.Where(o => o.FacultyUserId == userId);
        else if (role != "SuperAdmin")
        {
            var departments = await DepartmentsAsync(userId, role, ct);
            offerings = offerings.Where(o => departments.Contains(o.Course.DepartmentId));
        }
        return await offerings.OrderBy(o => o.Semester.Name).ThenBy(o => o.Course.Code).Take(2000)
            .Select(o => new MessageCourseDto(o.Id, o.Course.Code + " — " + o.Course.Title + " (" + o.Semester.Name + ")")).ToListAsync(ct);
    }

    private async Task<List<Guid>> DepartmentsAsync(Guid userId, string role, CancellationToken ct)
    {
        if (role == "Admin") return await db.AdminDepartmentAssignments.AsNoTracking().Where(a => a.AdminUserId == userId && a.RemovedAt == null).Select(a => a.DepartmentId).Distinct().ToListAsync(ct);
        var me = await db.Users.AsNoTracking().Where(u => u.Id == userId).Select(u => new { u.CampusId, u.DepartmentId }).FirstOrDefaultAsync(ct);
        return me?.CampusId is { } campus ? await db.Departments.AsNoTracking().Where(d => d.CampusId == campus).Select(d => d.Id).ToListAsync(ct) : me?.DepartmentId is { } own ? [own] : [];
    }

    public async Task<IReadOnlyList<MessageLevelDto>> LevelsAsync(Guid userId, string role, CancellationToken ct = default)
    {
        var students = db.StudentProfiles.AsNoTracking().Where(p => p.Status == StudentStatus.Active);
        if (role != "SuperAdmin")
        {
            var departments = await DepartmentsAsync(userId, role, ct);
            students = students.Where(p => departments.Contains(p.DepartmentId));
        }
        var counts = await students.GroupBy(p => new { p.ProgramId, p.CurrentSemesterNumber }).Select(g => new { g.Key.ProgramId, Level = g.Key.CurrentSemesterNumber }).ToListAsync(ct);
        var ids = counts.Select(c => c.ProgramId).Distinct().ToList();
        var programs = await db.AcademicPrograms.AsNoTracking().Where(p => ids.Contains(p.Id))
            .Select(p => new { p.Id, p.Name, Type = (int)p.Department.InstitutionType, Campus = db.Campuses.Where(c => c.Id == p.Department.CampusId).Select(c => c.Name).FirstOrDefault() }).ToDictionaryAsync(p => p.Id, ct);
        return counts.Where(c => programs.ContainsKey(c.ProgramId)).Select(c =>
            {
                var p = programs[c.ProgramId];
                return (c.Level, p.Name, Dto: new MessageLevelDto(c.ProgramId, c.Level, $"{(p.Type == 0 ? "Semester" : "Class")} {c.Level} · {p.Name}{(p.Campus is null || p.Name.Contains(p.Campus) ? "" : " · " + p.Campus)}"));
            })
            .OrderBy(x => x.Name).ThenBy(x => x.Level).Select(x => x.Dto).ToList();
    }

    public async Task<IReadOnlyDictionary<Guid, string>> CourseNamesAsync(IReadOnlyCollection<Guid> offeringIds, CancellationToken ct = default)
    {
        var ids = offeringIds.ToList();
        return ids.Count == 0 ? new Dictionary<Guid, string>() : await db.CourseOfferings.IgnoreQueryFilters().AsNoTracking().Where(o => ids.Contains(o.Id))
            .Select(o => new { o.Id, Name = o.Course.Code + " — " + o.Course.Title }).ToDictionaryAsync(o => o.Id, o => o.Name, ct);
    }

    public async Task<IReadOnlyList<(Guid ParentUserId, Guid ChildUserId, string Child)>> ChildrenAsync(IReadOnlyCollection<Guid> parentUserIds, CancellationToken ct = default)
    {
        var ids = parentUserIds.ToList();
        var rows = await (from l in db.ParentStudentLinks.AsNoTracking()
                          join p in db.StudentProfiles.AsNoTracking() on l.StudentProfileId equals p.Id
                          join u in db.Users.AsNoTracking() on p.UserId equals u.Id
                          where l.IsActive && u.IsActive && ids.Contains(l.ParentUserId)
                          select new { l.ParentUserId, u.Id, Name = u.FullName ?? u.Username }).ToListAsync(ct);
        return rows.Select(r => (r.ParentUserId, r.Id, r.Name)).ToList();
    }

    public void Add(object entity) => db.Add(entity);
    public void Remove(object entity) => db.Remove(entity);
    public Task SaveAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}
