using Tabsan.EduSphere.Application.DTOs.Helpdesk;
using Tabsan.EduSphere.Application.Interfaces;
using Tabsan.EduSphere.Domain.Enums;
using Tabsan.EduSphere.Domain.Helpdesk;
using Tabsan.EduSphere.Domain.Interfaces;
using Tabsan.EduSphere.Domain.Notifications;

namespace Tabsan.EduSphere.Application.Helpdesk;

/// <summary>
/// Application service for Phase 14 — Helpdesk / Support Ticketing System.
/// Delegates data access to IHelpdeskRepository; dispatches in-app notifications
/// via INotificationService on status changes.
/// </summary>
public sealed class HelpdeskService : IHelpdeskService
{
    private readonly IHelpdeskRepository   _helpdesk;
    private readonly IUserRepository       _users;
    private readonly ISupportTicketingProvider _ticketingProvider;

    public HelpdeskService(
        IHelpdeskRepository  helpdesk,
        IUserRepository      users,
        ISupportTicketingProvider ticketingProvider)
    {
        _helpdesk      = helpdesk;
        _users         = users;
        _ticketingProvider = ticketingProvider;
    }

    // ── Submission / Viewing ──────────────────────────────────────────────────

    public async Task<Guid> CreateTicketAsync(CreateTicketRequest request, CancellationToken ct = default)
    {
        var ticket = new SupportTicket(
            request.SubmitterId,
            request.DepartmentId,
            request.Category,
            request.Subject,
            request.Body);

        await _helpdesk.AddTicketAsync(ticket, ct);
        await _helpdesk.SaveChangesAsync(ct);
        return ticket.Id;
    }

    public async Task<TicketDetailDto?> GetTicketDetailAsync(
        Guid ticketId, Guid callerId, string callerRole, CancellationToken ct = default)
    {
        var ticket = await _helpdesk.GetTicketByIdAsync(ticketId, ct);
        if (ticket is null) return null;

        if (!CanViewTicket(ticket, callerId, callerRole)) return null;

        // Staff can see internal notes; submitters cannot
        bool showInternalNotes = callerRole is "SuperAdmin" or "Admin" or "Faculty";
        var messages = await _helpdesk.GetMessagesAsync(ticketId, showInternalNotes, ct);

        var names = await _helpdesk.GetNamesAsync([ticket.SubmitterId, ticket.AssignedToId ?? Guid.Empty], ct);

        var messageDtos = await BuildMessageDtosAsync(messages, ct);

        bool canReopen = ticket.Status == TicketStatus.Resolved
            && ticket.ReopenWindowDays > 0
            && ticket.ResolvedAt.HasValue
            && DateTime.UtcNow <= ticket.ResolvedAt.Value.AddDays(ticket.ReopenWindowDays)
            && callerId == ticket.SubmitterId;

        return new TicketDetailDto(
            ticket.Id,
            ticket.Subject,
            ticket.Body,
            ticket.Category,
            ticket.Status,
            ticket.SubmitterId,
            names.GetValueOrDefault(ticket.SubmitterId, "Unknown"),
            ticket.AssignedToId,
            ticket.AssignedToId is { } assignee ? names.GetValueOrDefault(assignee) : null,
            ticket.DepartmentId,
            ticket.CreatedAt,
            ticket.ResolvedAt,
            ticket.ReopenWindowDays,
            canReopen,
            messageDtos);
    }

    public async Task<TicketSummaryPageDto> GetTicketsAsync(
        Guid callerId, string callerRole,
        HelpdeskScope? scope, TicketStatus? status, int page, int pageSize, CancellationToken ct = default)
    {
        var normalizedPage = page < 1 ? 1 : page;
        var normalizedPageSize = Math.Clamp(pageSize, 10, 100);
        var skip = (normalizedPage - 1) * normalizedPageSize;

        IReadOnlyList<SupportTicket> tickets;
        int totalCount;

        if (callerRole is "SuperAdmin")
        {
            totalCount = await _helpdesk.CountTicketsByDepartmentAsync(null, status, ct);
            tickets = await _helpdesk.GetTicketsByDepartmentAsync(null, status, skip, normalizedPageSize, ct);
        }
        else if (callerRole is "Admin")
        {
            totalCount = await _helpdesk.CountTicketsByDepartmentAsync(scope ?? new HelpdeskScope(callerId, null, []), status, ct);
            tickets = await _helpdesk.GetTicketsByDepartmentAsync(scope ?? new HelpdeskScope(callerId, null, []), status, skip, normalizedPageSize, ct);
        }
        else if (callerRole is "Faculty")
        {
            totalCount = await _helpdesk.CountTicketsByAssigneeOrSubmitterAsync(callerId, status, ct);
            tickets = await _helpdesk.GetTicketsByAssigneeOrSubmitterAsync(callerId, status, skip, normalizedPageSize, ct);
        }
        else
        {
            // Student — own submissions only
            totalCount = await _helpdesk.CountTicketsBySubmitterAsync(callerId, status, ct);
            tickets = await _helpdesk.GetTicketsBySubmitterAsync(callerId, status, skip, normalizedPageSize, ct);
        }

        var people = await _helpdesk.GetNamesAsync(tickets.SelectMany(t => new[] { t.SubmitterId, t.AssignedToId ?? Guid.Empty }).ToList(), ct);
        var summaries = new List<TicketSummaryDto>(tickets.Count);
        foreach (var t in tickets)
        {
            var msgCount = (await _helpdesk.GetMessagesAsync(t.Id, includeInternalNotes: false, ct)).Count;
            summaries.Add(new TicketSummaryDto(
                t.Id, t.Subject, t.Category, t.Status,
                t.SubmitterId, people.GetValueOrDefault(t.SubmitterId, "Unknown"),
                t.AssignedToId, t.AssignedToId is { } a ? people.GetValueOrDefault(a) : null,
                t.DepartmentId, t.CreatedAt, t.ResolvedAt, msgCount));
        }

            return new TicketSummaryPageDto(summaries, normalizedPage, normalizedPageSize, totalCount);
    }

    // ── Messaging ────────────────────────────────────────────────────────────

    public async Task<Guid> AddMessageAsync(AddMessageRequest request, CancellationToken ct = default)
    {
        var ticket = await _helpdesk.GetTicketByIdAsync(request.TicketId, ct)
            ?? throw new InvalidOperationException("Ticket not found.");

        var message = new SupportTicketMessage(
            request.TicketId, request.AuthorId, request.Body, request.IsInternalNote);

        await _helpdesk.AddMessageAsync(message, ct);
        await _helpdesk.SaveChangesAsync(ct);

        // Notify: if author is not the submitter, notify the submitter
        if (!request.IsInternalNote && request.AuthorId != ticket.SubmitterId)
        {
            var author = await _users.GetByIdAsync(request.AuthorId, ct);
            await _ticketingProvider.NotifyTicketReplyAsync(
                ticket.SubmitterId,
                ticket.Subject,
                author?.FullName ?? author?.Username ?? "Staff",
                ct);
        }

        return message.Id;
    }

    // ── Case Management ───────────────────────────────────────────────────────

    public async Task AssignTicketAsync(AssignTicketRequest request, CancellationToken ct = default)
    {
        var ticket = await _helpdesk.GetTicketByIdAsync(request.TicketId, ct)
            ?? throw new InvalidOperationException("Ticket not found.");

        // Somebody the caller can see (of their own school).
        if (await _users.GetByIdAsync(request.AssignedToId, ct) is null) throw new InvalidOperationException("Choose somebody of your school.");
        ticket.Assign(request.AssignedToId);
        await _helpdesk.SaveChangesAsync(ct);
        await _ticketingProvider.NotifyTicketAssignedAsync(request.AssignedToId, ticket.Subject, ct);
    }

    public async Task ResolveTicketAsync(Guid ticketId, Guid callerId, string callerRole, CancellationToken ct = default)
    {
        var ticket = await _helpdesk.GetTicketByIdAsync(ticketId, ct)
            ?? throw new InvalidOperationException("Ticket not found.");

        if (!CanManageTicket(ticket, callerId, callerRole))
            throw new UnauthorizedAccessException("Not authorised to resolve this ticket.");

        ticket.Resolve();
        await _helpdesk.SaveChangesAsync(ct);

        await _ticketingProvider.NotifyTicketResolvedAsync(ticket.SubmitterId, ticket.Subject, ct);
    }

    public async Task CloseTicketAsync(Guid ticketId, Guid callerId, string callerRole, CancellationToken ct = default)
    {
        var ticket = await _helpdesk.GetTicketByIdAsync(ticketId, ct)
            ?? throw new InvalidOperationException("Ticket not found.");

        if (!CanManageTicket(ticket, callerId, callerRole))
            throw new UnauthorizedAccessException("Not authorised to close this ticket.");

        ticket.Close();
        await _helpdesk.SaveChangesAsync(ct);
    }

    public async Task ReopenTicketAsync(Guid ticketId, Guid submitterId, CancellationToken ct = default)
    {
        var ticket = await _helpdesk.GetTicketByIdAsync(ticketId, ct)
            ?? throw new InvalidOperationException("Ticket not found.");

        if (ticket.SubmitterId != submitterId)
            throw new UnauthorizedAccessException("Only the original submitter can re-open a ticket.");

        ticket.Reopen();
        await _helpdesk.SaveChangesAsync(ct);
    }

    public async Task<bool> MayOpenAsync(Guid ticketId, Guid callerId, string callerRole, HelpdeskScope? scope, CancellationToken ct = default)
    {
        if (callerRole is "SuperAdmin") return true;
        if (callerRole is "Admin") return await _helpdesk.IsInScopeAsync(ticketId, scope ?? new HelpdeskScope(callerId, null, []), ct);
        return await _helpdesk.GetTicketByIdAsync(ticketId, ct) is { } ticket && CanViewTicket(ticket, callerId, callerRole);
    }

    // ── Private Helpers ───────────────────────────────────────────────────────

    private static bool CanViewTicket(SupportTicket ticket, Guid callerId, string role) =>
        role is "SuperAdmin" or "Admin"
        || ticket.SubmitterId == callerId
        || ticket.AssignedToId == callerId;

    private static bool CanManageTicket(SupportTicket ticket, Guid callerId, string role) =>
        role is "SuperAdmin" or "Admin"
        || ticket.AssignedToId == callerId;

    private async Task<IReadOnlyList<TicketMessageDto>> BuildMessageDtosAsync(
        IReadOnlyList<SupportTicketMessage> messages, CancellationToken ct)
    {
        var names = await _helpdesk.GetNamesAsync(messages.Select(m => m.AuthorId).ToList(), ct);
        var result = new List<TicketMessageDto>(messages.Count);
        foreach (var m in messages)
        {
            result.Add(new TicketMessageDto(
                m.Id, m.AuthorId, names.GetValueOrDefault(m.AuthorId, "Unknown"),
                m.Body, m.IsInternalNote, m.CreatedAt));
        }
        return result;
    }
}
