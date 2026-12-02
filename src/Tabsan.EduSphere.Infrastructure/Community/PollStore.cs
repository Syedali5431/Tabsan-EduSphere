using Microsoft.EntityFrameworkCore;
using Tabsan.EduSphere.Application.Community;
using Tabsan.EduSphere.Domain.Community;
using Tabsan.EduSphere.Infrastructure.Persistence;

namespace Tabsan.EduSphere.Infrastructure.Community;

/// <summary>Plan M19.7: polls in the database (see <see cref="PollService"/>).</summary>
public sealed class PollStore(ApplicationDbContext db) : IPollStore
{
    public async Task<IReadOnlyList<SchoolPoll>> PollsAsync(Guid? tenantId, CancellationToken ct = default)
        => await db.SchoolPolls.Where(p => tenantId == null || p.TenantId == null || p.TenantId == tenantId).ToListAsync(ct);

    public Task<SchoolPoll?> PollAsync(Guid id, CancellationToken ct = default) => db.SchoolPolls.FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<IReadOnlyList<PollOption>> OptionsAsync(IReadOnlyCollection<Guid> pollIds, CancellationToken ct = default)
    {
        var ids = pollIds.Distinct().ToList();
        return ids.Count == 0 ? [] : await db.PollOptions.Where(o => ids.Contains(o.PollId)).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<PollVote>> VotesAsync(IReadOnlyCollection<Guid> pollIds, CancellationToken ct = default)
    {
        var ids = pollIds.Distinct().ToList();
        return ids.Count == 0 ? [] : await db.PollVotes.Where(v => ids.Contains(v.PollId)).ToListAsync(ct);
    }

    public void Add(object entity) => db.Add(entity);

    public void Remove(object entity) => db.Remove(entity);

    public Task SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}
