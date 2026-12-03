using Microsoft.EntityFrameworkCore;
using Tabsan.EduSphere.Domain.Enums;
using Tabsan.EduSphere.Domain.Helpdesk;
using Tabsan.EduSphere.Domain.Interfaces;
using Tabsan.EduSphere.Infrastructure.Persistence;

namespace Tabsan.EduSphere.Infrastructure.Repositories;

/// <summary>EF Core implementation of IHelpdeskRepository (Phase 14).</summary>
public class HelpdeskRepository : IHelpdeskRepository
{
    private readonly ApplicationDbContext _db;
    public HelpdeskRepository(ApplicationDbContext db) => _db = db;

    // ── Tickets ──────────────────────────────────────────────────────────────

    public Task<SupportTicket?> GetTicketByIdAsync(Guid id, CancellationToken ct = default)
        => _db.SupportTickets
              .Include(t => t.Messages)
              .FirstOrDefaultAsync(t => t.Id == id, ct);

    /// <summary>An admin's tickets: of their departments, of people of their school without a department, and their own. Null = every ticket.</summary>
    private IQueryable<SupportTicket> InScope(HelpdeskScope? scope)
    {
        if (scope is null) return _db.SupportTickets;
        var (me, tenant, departments) = (scope.CallerId, scope.TenantId, scope.DepartmentIds.ToList());
        return _db.SupportTickets.Where(t => t.SubmitterId == me || t.AssignedToId == me
            || (t.DepartmentId != null && departments.Contains(t.DepartmentId.Value))
            || (t.DepartmentId == null && tenant != null && _db.Users.IgnoreQueryFilters().Any(u => u.Id == t.SubmitterId && u.TenantId == tenant)));
    }

    public Task<bool> IsInScopeAsync(Guid ticketId, HelpdeskScope? scope, CancellationToken ct = default) => InScope(scope).AnyAsync(t => t.Id == ticketId, ct);

    public async Task<IReadOnlyDictionary<Guid, string>> GetNamesAsync(IReadOnlyCollection<Guid> userIds, CancellationToken ct = default)
    {
        var ids = userIds.Distinct().ToList();
        return await _db.Users.IgnoreQueryFilters().AsNoTracking().Where(u => ids.Contains(u.Id)).Select(u => new { u.Id, Name = u.FullName ?? u.Username }).ToDictionaryAsync(u => u.Id, u => u.Name, ct);
    }

    public async Task<IReadOnlyList<SupportTicket>> GetTicketsBySubmitterAsync(
        Guid submitterId,
        TicketStatus? status,
        int skip,
        int take,
        CancellationToken ct = default)
    {
        var query = _db.SupportTickets.Where(t => t.SubmitterId == submitterId);

        if (status.HasValue)
            query = query.Where(t => t.Status == status.Value);

        return await query
            .OrderByDescending(t => t.CreatedAt)
            .Skip(skip)
            .Take(take)
            .ToListAsync(ct);
    }

    public Task<int> CountTicketsBySubmitterAsync(Guid submitterId, TicketStatus? status, CancellationToken ct = default)
    {
        var query = _db.SupportTickets.Where(t => t.SubmitterId == submitterId);

        if (status.HasValue)
            query = query.Where(t => t.Status == status.Value);

        return query.CountAsync(ct);
    }

    public async Task<IReadOnlyList<SupportTicket>> GetTicketsByDepartmentAsync(
        HelpdeskScope? scope,
        TicketStatus? status,
        int skip,
        int take,
        CancellationToken ct = default)
    {
        var query = InScope(scope);

        if (status.HasValue)
            query = query.Where(t => t.Status == status.Value);

        return await query
            .OrderByDescending(t => t.CreatedAt)
            .Skip(skip)
            .Take(take)
            .ToListAsync(ct);
    }

    public Task<int> CountTicketsByDepartmentAsync(HelpdeskScope? scope, TicketStatus? status, CancellationToken ct = default)
    {
        var query = InScope(scope);

        if (status.HasValue)
            query = query.Where(t => t.Status == status.Value);

        return query.CountAsync(ct);
    }

    public async Task<IReadOnlyList<SupportTicket>> GetTicketsByAssigneeOrSubmitterAsync(
        Guid userId,
        TicketStatus? status,
        int skip,
        int take,
        CancellationToken ct = default)
    {
        var query = _db.SupportTickets
            .Where(t => t.AssignedToId == userId || t.SubmitterId == userId);

        if (status.HasValue)
            query = query.Where(t => t.Status == status.Value);

        return await query
            .OrderByDescending(t => t.CreatedAt)
            .Skip(skip)
            .Take(take)
            .ToListAsync(ct);
    }

    public Task<int> CountTicketsByAssigneeOrSubmitterAsync(Guid userId, TicketStatus? status, CancellationToken ct = default)
    {
        var query = _db.SupportTickets
            .Where(t => t.AssignedToId == userId || t.SubmitterId == userId);

        if (status.HasValue)
            query = query.Where(t => t.Status == status.Value);

        return query.CountAsync(ct);
    }

    public async Task AddTicketAsync(SupportTicket ticket, CancellationToken ct = default)
        => await _db.SupportTickets.AddAsync(ticket, ct);

    // ── Messages ─────────────────────────────────────────────────────────────

    public async Task<IReadOnlyList<SupportTicketMessage>> GetMessagesAsync(
        Guid ticketId, bool includeInternalNotes, CancellationToken ct = default)
    {
        var query = _db.SupportTicketMessages.Where(m => m.TicketId == ticketId);
        if (!includeInternalNotes)
            query = query.Where(m => !m.IsInternalNote);
        return await query.OrderBy(m => m.CreatedAt).ToListAsync(ct);
    }

    public async Task AddMessageAsync(SupportTicketMessage message, CancellationToken ct = default)
        => await _db.SupportTicketMessages.AddAsync(message, ct);

    // ── Persistence ──────────────────────────────────────────────────────────

    public Task<int> SaveChangesAsync(CancellationToken ct = default) => _db.SaveChangesAsync(ct);
}
