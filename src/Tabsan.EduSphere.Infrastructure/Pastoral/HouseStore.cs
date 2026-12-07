using Microsoft.EntityFrameworkCore;
using Tabsan.EduSphere.Application.Pastoral;
using Tabsan.EduSphere.Domain.Enums;
using Tabsan.EduSphere.Domain.Pastoral;
using Tabsan.EduSphere.Infrastructure.Persistence;

namespace Tabsan.EduSphere.Infrastructure.Pastoral;

/// <summary>Houses, members and house points in the database (see <see cref="HousePointsService"/>).</summary>
public sealed class HouseStore(ApplicationDbContext db) : IHouseStore
{
    public Task<List<House>> HousesAsync(Guid? tenantId, CancellationToken ct = default)
        => db.Houses.Where(h => tenantId == null || h.TenantId == tenantId).OrderBy(h => h.Name).ToListAsync(ct);

    public Task<House?> HouseAsync(Guid id, CancellationToken ct = default) => db.Houses.FirstOrDefaultAsync(h => h.Id == id, ct);

    public Task<List<HouseMember>> MembersAsync(IReadOnlyCollection<Guid> houseIds, CancellationToken ct = default)
    {
        var ids = houseIds.ToList();
        return ids.Count == 0 ? Task.FromResult(new List<HouseMember>()) : db.HouseMembers.Where(m => ids.Contains(m.HouseId)).ToListAsync(ct);
    }

    public Task<HouseMember?> MemberOfAsync(Guid studentProfileId, CancellationToken ct = default)
        => db.HouseMembers.FirstOrDefaultAsync(m => m.StudentProfileId == studentProfileId, ct);

    public async Task<IReadOnlyList<HousePointAward>> AwardsAsync(IReadOnlyCollection<Guid> houseIds, DateTime? since, CancellationToken ct = default)
    {
        var ids = houseIds.ToList();
        if (ids.Count == 0) return [];
        return await db.HousePointAwards.AsNoTracking().Where(a => ids.Contains(a.HouseId) && (since == null || a.AwardedAt >= since)).ToListAsync(ct);
    }

    public Task<HousePointAward?> AwardAsync(Guid id, CancellationToken ct = default) => db.HousePointAwards.FirstOrDefaultAsync(a => a.Id == id, ct);

    private IQueryable<HouseStudent> Students(IQueryable<Domain.Academic.StudentProfile> q)
        => from p in q
           join u in db.Users.AsNoTracking() on p.UserId equals u.Id
           select new HouseStudent(p.Id, u.FullName ?? u.Username, p.RegistrationNumber, p.Department.TenantId ?? u.TenantId);

    public async Task<IReadOnlyDictionary<Guid, HouseStudent>> StudentsAsync(IReadOnlyCollection<Guid> studentProfileIds, CancellationToken ct = default)
    {
        var ids = studentProfileIds.ToList();
        if (ids.Count == 0) return new Dictionary<Guid, HouseStudent>();
        return (await Students(db.StudentProfiles.AsNoTracking().Where(p => ids.Contains(p.Id))).ToListAsync(ct)).ToDictionary(s => s.StudentProfileId);
    }

    public async Task<IReadOnlyList<HouseStudent>> StudentsByNumberAsync(Guid? tenantId, IReadOnlyCollection<string> registrationNumbers, CancellationToken ct = default)
    {
        var numbers = registrationNumbers.ToList();
        if (numbers.Count == 0) return [];
        return await Students(db.StudentProfiles.AsNoTracking().Where(p => numbers.Contains(p.RegistrationNumber)
                && (tenantId == null || p.Department.TenantId == tenantId))).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Guid>> ActiveStudentsAsync(Guid? tenantId, CancellationToken ct = default)
        => await db.StudentProfiles.AsNoTracking()
            .Where(p => p.Status == StudentStatus.Active && (tenantId == null || p.Department.TenantId == tenantId))
            .OrderBy(p => p.RegistrationNumber).Select(p => p.Id).ToListAsync(ct);

    public async Task<IReadOnlyList<Guid>> StudentsForAsync(Guid userId, string role, CancellationToken ct = default)
        => role switch
        {
            "Student" => await db.StudentProfiles.AsNoTracking().Where(p => p.UserId == userId).Select(p => p.Id).ToListAsync(ct),
            "Parent" => await db.ParentStudentLinks.AsNoTracking().Where(l => l.ParentUserId == userId && l.IsActive).Select(l => l.StudentProfileId).Distinct().ToListAsync(ct),
            _ => []
        };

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
