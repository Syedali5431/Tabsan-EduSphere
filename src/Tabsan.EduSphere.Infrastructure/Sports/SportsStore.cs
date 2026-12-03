using Microsoft.EntityFrameworkCore;
using Tabsan.EduSphere.Application.Sports;
using Tabsan.EduSphere.Domain.Academic;
using Tabsan.EduSphere.Domain.Enums;
using Tabsan.EduSphere.Domain.Sports;
using Tabsan.EduSphere.Infrastructure.Persistence;

namespace Tabsan.EduSphere.Infrastructure.Sports;

/// <summary>Plan M19.12: teams, fixtures and choosing a sport in the database (see <see cref="SportsService"/>).</summary>
public sealed class SportsStore(ApplicationDbContext db) : ISportsStore
{
    public Task<List<Team>> TeamsAsync(Guid? tenantId, CancellationToken ct = default)
        => db.Teams.Where(t => tenantId == null || t.TenantId == tenantId).OrderByDescending(t => t.IsActive).ThenBy(t => t.Name).Take(1000).ToListAsync(ct);

    public Task<Team?> TeamAsync(Guid id, CancellationToken ct = default) => db.Teams.FirstOrDefaultAsync(t => t.Id == id, ct);

    public async Task<List<TeamMember>> MembersAsync(IReadOnlyCollection<Guid> teamIds, CancellationToken ct = default)
    {
        var ids = teamIds.ToList();
        return ids.Count == 0 ? [] : await db.TeamMembers.Where(m => ids.Contains(m.TeamId)).ToListAsync(ct);
    }

    public async Task<List<Fixture>> FixturesAsync(IReadOnlyCollection<Guid> teamIds, CancellationToken ct = default)
    {
        var ids = teamIds.ToList();
        return ids.Count == 0 ? [] : await db.Fixtures.Where(f => ids.Contains(f.TeamId)).OrderBy(f => f.StartsAt).ToListAsync(ct);
    }

    public Task<Fixture?> FixtureAsync(Guid id, CancellationToken ct = default) => db.Fixtures.FirstOrDefaultAsync(f => f.Id == id, ct);

    public async Task<List<FixtureReply>> RepliesAsync(IReadOnlyCollection<Guid> fixtureIds, CancellationToken ct = default)
    {
        var ids = fixtureIds.ToList();
        return ids.Count == 0 ? [] : await db.FixtureReplies.Where(r => ids.Contains(r.FixtureId)).ToListAsync(ct);
    }

    public async Task<IReadOnlyDictionary<Guid, SportsPerson>> PeopleAsync(IReadOnlyCollection<Guid> studentProfileIds, CancellationToken ct = default)
    {
        var ids = studentProfileIds.Distinct().ToList();
        return ids.Count == 0 ? new Dictionary<Guid, SportsPerson>()
            : (await People(db.StudentProfiles.AsNoTracking().Where(p => ids.Contains(p.Id))).ToListAsync(ct)).ToDictionary(p => p.StudentProfileId);
    }

    private IQueryable<SportsPerson> People(IQueryable<StudentProfile> students)
        => from p in students
           join u in db.Users.AsNoTracking() on p.UserId equals u.Id
           join d in db.Departments.AsNoTracking() on p.DepartmentId equals d.Id
           where u.IsActive
           orderby u.FullName ?? u.Username
           select new SportsPerson(p.Id, u.Id, u.FullName ?? u.Username, p.RegistrationNumber, p.CurrentSemesterNumber, (int)d.InstitutionType, d.TenantId ?? u.TenantId, d.CampusId ?? u.CampusId);

    public async Task<IReadOnlyList<SportsPerson>> StudentsAsync(Guid? tenantId, Guid? campusId, int levelFrom, int levelTo, string? search, int take, CancellationToken ct = default)
    {
        var q = db.StudentProfiles.AsNoTracking().Where(p => p.Status == StudentStatus.Active && p.CurrentSemesterNumber >= levelFrom && p.CurrentSemesterNumber <= levelTo
            && db.Departments.Any(d => d.Id == p.DepartmentId && (d.TenantId ?? db.Users.Where(u => u.Id == p.UserId).Select(u => u.TenantId).FirstOrDefault()) == tenantId
                                       && (campusId == null || (d.CampusId ?? db.Users.Where(u => u.Id == p.UserId).Select(u => u.CampusId).FirstOrDefault()) == campusId)));
        if (search is not null) q = q.Where(p => p.RegistrationNumber.Contains(search) || db.Users.Any(u => u.Id == p.UserId && (u.FullName ?? u.Username).Contains(search)));
        return await People(q).Take(take).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<SportsCampusDto>> CampusesAsync(Guid? tenantId, CancellationToken ct = default)
        => await db.Campuses.AsNoTracking().Where(c => c.IsActive && (tenantId == null || c.TenantId == tenantId)).OrderBy(c => c.Name).Select(c => new SportsCampusDto(c.Id, c.Name)).ToListAsync(ct);

    public async Task<IReadOnlyList<SportsStaffDto>> StaffAsync(Guid? tenantId, CancellationToken ct = default)
        => await db.Users.AsNoTracking().Where(u => u.IsActive && u.Role.Name == "Faculty" && (tenantId == null || u.TenantId == tenantId))
            .OrderBy(u => u.FullName ?? u.Username).Take(3000).Select(u => new SportsStaffDto(u.Id, u.FullName ?? u.Username)).ToListAsync(ct);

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

    public Task<List<SportChoiceRound>> RoundsAsync(Guid? tenantId, CancellationToken ct = default)
        => db.SportChoiceRounds.Where(r => tenantId == null || r.TenantId == tenantId).OrderByDescending(r => r.CreatedAt).Take(300).ToListAsync(ct);

    public Task<SportChoiceRound?> RoundAsync(Guid id, CancellationToken ct = default) => db.SportChoiceRounds.FirstOrDefaultAsync(r => r.Id == id, ct);

    public async Task<List<SportOption>> OptionsAsync(IReadOnlyCollection<Guid> roundIds, CancellationToken ct = default)
    {
        var ids = roundIds.ToList();
        return ids.Count == 0 ? [] : await db.SportOptions.Where(o => ids.Contains(o.RoundId)).OrderBy(o => o.Position).ToListAsync(ct);
    }

    public async Task<List<SportChoice>> ChoicesAsync(IReadOnlyCollection<Guid> roundIds, CancellationToken ct = default)
    {
        var ids = roundIds.ToList();
        return ids.Count == 0 ? [] : await db.SportChoices.Where(c => ids.Contains(c.RoundId)).ToListAsync(ct);
    }

    public void Add(object entity) => db.Add(entity);
    public void Remove(object entity) => db.Remove(entity);
    public Task SaveAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}
