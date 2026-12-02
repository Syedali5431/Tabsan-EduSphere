using Microsoft.EntityFrameworkCore;
using Tabsan.EduSphere.Application.Community;
using Tabsan.EduSphere.Domain.Community;
using Tabsan.EduSphere.Infrastructure.Persistence;

namespace Tabsan.EduSphere.Infrastructure.Community;

/// <summary>Excursions in the database (see <see cref="ExcursionService"/>).</summary>
public sealed class ExcursionStore(ApplicationDbContext db) : IExcursionStore
{
    public Task<List<Excursion>> ExcursionsAsync(Guid? tenantId, CancellationToken ct = default)
        => db.Excursions.Where(x => tenantId == null || x.TenantId == null || x.TenantId == tenantId).OrderBy(x => x.CreatedAt).Take(1000).ToListAsync(ct);

    public Task<Excursion?> ExcursionAsync(Guid id, CancellationToken ct = default) => db.Excursions.FirstOrDefaultAsync(x => x.Id == id, ct);

    public Task<bool> EventHasExcursionAsync(Guid eventId, CancellationToken ct = default) => db.Excursions.AnyAsync(x => x.EventId == eventId, ct);

    public async Task<List<ExcursionApproval>> ApprovalsAsync(IReadOnlyCollection<Guid> excursionIds, CancellationToken ct = default)
    {
        var ids = excursionIds.Distinct().ToList();
        return ids.Count == 0 ? [] : await db.ExcursionApprovals.Where(a => ids.Contains(a.ExcursionId)).OrderBy(a => a.Order).ToListAsync(ct);
    }

    public async Task<List<ExcursionPermission>> PermissionsAsync(IReadOnlyCollection<Guid> excursionIds, CancellationToken ct = default)
    {
        var ids = excursionIds.Distinct().ToList();
        return ids.Count == 0 ? [] : await db.ExcursionPermissions.Where(p => ids.Contains(p.ExcursionId)).ToListAsync(ct);
    }

    public Task<ExcursionPermission?> PermissionAsync(Guid id, CancellationToken ct = default) => db.ExcursionPermissions.FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<IReadOnlyList<Guid>> ApproverUserIdsAsync(Guid? tenantId, CancellationToken ct = default)
    {
        var admins = await db.Users.IgnoreQueryFilters().AsNoTracking()
            .Where(u => u.IsActive && u.Role.Name == "Admin" && tenantId != null && u.TenantId == tenantId).Select(u => u.Id).ToListAsync(ct);
        if (admins.Count > 0) return admins;
        return await db.Users.IgnoreQueryFilters().AsNoTracking()
            .Where(u => u.IsActive && u.Role.Name == "SuperAdmin").Select(u => u.Id).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<(Guid ParentUserId, string Name, Guid StudentProfileId)>> ParentsAsync(IReadOnlyCollection<Guid> studentProfileIds, CancellationToken ct = default)
    {
        var ids = studentProfileIds.Distinct().ToList();
        if (ids.Count == 0) return [];
        var rows = await (from l in db.ParentStudentLinks.IgnoreQueryFilters().AsNoTracking()
                          join u in db.Users.IgnoreQueryFilters().AsNoTracking() on l.ParentUserId equals u.Id
                          where l.IsActive && u.IsActive && ids.Contains(l.StudentProfileId)
                          select new { u.Id, Name = u.FullName ?? u.Username, l.StudentProfileId }).ToListAsync(ct);
        return rows.Select(r => (r.Id, r.Name, r.StudentProfileId)).ToList();
    }

    public async Task<IReadOnlyDictionary<Guid, string>> StudentNamesAsync(IReadOnlyCollection<Guid> studentProfileIds, CancellationToken ct = default)
    {
        var ids = studentProfileIds.Distinct().ToList();
        if (ids.Count == 0) return new Dictionary<Guid, string>();
        var rows = await (from p in db.StudentProfiles.IgnoreQueryFilters().AsNoTracking()
                          join u in db.Users.IgnoreQueryFilters().AsNoTracking() on p.UserId equals u.Id
                          where ids.Contains(p.Id)
                          select new { p.Id, Name = u.FullName ?? u.Username }).ToListAsync(ct);
        return rows.ToDictionary(r => r.Id, r => r.Name);
    }

    public void Add(object entity) => db.Add(entity);
    public void Remove(object entity) => db.Remove(entity);
    public Task SaveAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}
