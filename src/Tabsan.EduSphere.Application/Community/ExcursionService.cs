using System.Globalization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Tabsan.EduSphere.Application.Interfaces;
using Tabsan.EduSphere.Application.Medical;
using Tabsan.EduSphere.Domain.Auditing;
using Tabsan.EduSphere.Domain.Community;
using Tabsan.EduSphere.Domain.Interfaces;
using Tabsan.EduSphere.Domain.Notifications;

namespace Tabsan.EduSphere.Application.Community;

/// <summary>
/// Excursions: a teacher (or admin) plans a trip for one of their events — purpose, risk assessment, transport, supervision,
/// cost and consent wording — and sends it for approval. The school's approval steps (Excursions:ApprovalSteps, default
/// "Head of department;Principal") are decided in order by administrators: never by the person who proposed it, and (unless
/// Excursions:AllowSameApprover) each step by someone different. Once every step says yes, the parents of the students the
/// event is for are asked to give consent and pay in one step (a bank transfer reference, or at the office); the office
/// confirms payments or waives them. The roll is the students who are cleared, with their medical alerts.
/// </summary>
public sealed class ExcursionService
{
    public const string DefaultSteps = "Head of department;Principal";

    private readonly IExcursionStore _store;
    private readonly ICommunityStore _community;
    private readonly MedicalRecordService? _medical;
    private readonly INotificationService? _notifications;
    private readonly IAuditService? _audit;
    private readonly IConfiguration? _config;
    private readonly ILogger _logger;

    public ExcursionService(IExcursionStore store, ICommunityStore community, MedicalRecordService? medical = null, INotificationService? notifications = null,
        IAuditService? audit = null, IConfiguration? config = null, ILogger<ExcursionService>? logger = null)
    {
        _store = store;
        _community = community;
        _medical = medical;
        _notifications = notifications;
        _audit = audit;
        _config = config;
        _logger = logger ?? NullLogger<ExcursionService>.Instance;
    }

    /// <summary>The approval steps, in order.</summary>
    public IReadOnlyList<string> Steps()
    {
        var steps = (_config?["Excursions:ApprovalSteps"] ?? DefaultSteps).Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(s => s.Length <= ExcursionApproval.MaxStepLength).Distinct().Take(5).ToList();
        return steps.Count == 0 ? ["Principal"] : steps;
    }

    private bool AllowSameApprover => bool.TryParse(_config?["Excursions:AllowSameApprover"], out var same) && same;

    private string PaymentInstructions => _config?["Excursions:PaymentInstructions"] is { Length: > 0 } text ? text
        : "Pay by bank transfer to the school's account (the office has the details) with your child's name as the reference, or pay at the school office.";

    public Task<CommunityMember?> MemberAsync(Guid userId, string role, CancellationToken ct = default) => _community.MemberAsync(userId, role, ct);

    // ═════════════════════════════════════════════════════════════════════════
    // Staff
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>Events (from today, not cancelled, without an excursion yet) the person may plan an excursion for.</summary>
    public async Task<CommunityResult<IReadOnlyList<ExcursionEventOptionDto>>> EventOptionsAsync(CommunityMember m, DateTime now, CancellationToken ct = default)
    {
        if (!CommunityService.CanWrite(m)) return CommunityResult<IReadOnlyList<ExcursionEventOptionDto>>.Forbidden("Only teachers and admins plan excursions.");
        var list = new List<ExcursionEventOptionDto>();
        foreach (var e in await _community.EventsAsync(m.TenantId, now.Date, now.AddYears(1), ct))
        {
            if (e.Status == EventStatus.Cancelled || !CommunityService.CanManage(e, m) || !ForStudents(e)) continue;
            if (await _store.EventHasExcursionAsync(e.Id, ct)) continue;
            list.Add(new ExcursionEventOptionDto(e.Id, e.Title, e.StartsAt, e.Category.ToString()));
        }
        return CommunityResult<IReadOnlyList<ExcursionEventOptionDto>>.Success(list.OrderByDescending(o => o.Category == nameof(EventCategory.Excursion)).ThenBy(o => o.StartsAt).ToList());
    }

    private static bool ForStudents(SchoolEvent e) => e.Roles.HasFlag(AudienceRoles.Students) || e.Roles.HasFlag(AudienceRoles.Parents);

    /// <summary>Staff: admins see their school's excursions; teachers the ones for their events.</summary>
    public async Task<CommunityResult<IReadOnlyList<ExcursionDto>>> ListAsync(CommunityMember m, DateTime now, CancellationToken ct = default)
    {
        if (!CommunityService.CanWrite(m)) return CommunityResult<IReadOnlyList<ExcursionDto>>.Forbidden("Excursions are planned by teachers and admins.");
        var all = await _store.ExcursionsAsync(m.TenantId, ct);
        var result = new List<ExcursionDto>();
        var approvals = await _store.ApprovalsAsync(all.Select(x => x.Id).ToList(), ct);
        var permissions = await _store.PermissionsAsync(all.Where(x => x.Status == ExcursionStatus.Approved).Select(x => x.Id).ToList(), ct);
        foreach (var x in all)
        {
            var e = await _community.EventAsync(x.EventId, ct);
            if (e is null || !Visible(x, e, m) || e.EndsAt < now.AddDays(-60)) continue;
            result.Add(await DtoAsync(x, e, m, approvals.Where(a => a.ExcursionId == x.Id).ToList(), permissions.Where(p => p.ExcursionId == x.Id).ToList(), ct));
        }
        return CommunityResult<IReadOnlyList<ExcursionDto>>.Success(result
            .OrderByDescending(r => r.CanDecide).ThenBy(r => r.Status == nameof(ExcursionStatus.Cancelled)).ThenBy(r => r.StartsAt).ToList());
    }

    private static bool Visible(Excursion x, SchoolEvent e, CommunityMember m)
        => m.IsManager ? CommunityService.Sees(e, m) : CommunityService.CanManage(e, m) || x.ProposedByUserId == m.UserId;

    private static bool Manages(Excursion x, SchoolEvent e, CommunityMember m) => CommunityService.CanManage(e, m) || x.ProposedByUserId == m.UserId;

    /// <summary>One excursion with its approval steps and (once approved) every student's consent, payment and medical alerts.</summary>
    public async Task<CommunityResult<ExcursionTrackingDto>> GetAsync(CommunityMember m, Guid id, CancellationToken ct = default)
    {
        var (x, e, error) = await LoadAsync(m, id, ct);
        if (error is not null) return CommunityResult<ExcursionTrackingDto>.NotFound(error);
        if (x!.Status == ExcursionStatus.Approved) await SyncAsync(x, e!, ct);
        return CommunityResult<ExcursionTrackingDto>.Success(await TrackingAsync(x, e!, m, ct));
    }

    private async Task<(Excursion?, SchoolEvent?, string?)> LoadAsync(CommunityMember m, Guid id, CancellationToken ct)
    {
        var x = await _store.ExcursionAsync(id, ct);
        var e = x is null ? null : await _community.EventAsync(x.EventId, ct);
        return x is null || e is null || !Visible(x, e, m) ? (null, null, "Excursion not found.") : (x, e, null);
    }

    public async Task<CommunityResult<ExcursionTrackingDto>> SaveAsync(CommunityMember m, Guid? id, SaveExcursionRequest r, CancellationToken ct = default)
    {
        if (!CommunityService.CanWrite(m)) return CommunityResult<ExcursionTrackingDto>.Forbidden("Only teachers and admins plan excursions.");
        Excursion x;
        SchoolEvent? e;
        if (id is { } existing)
        {
            string? error;
            (var found, e, error) = await LoadAsync(m, existing, ct);
            if (error is not null) return CommunityResult<ExcursionTrackingDto>.NotFound(error);
            x = found!;
            if (!Manages(x, e!, m)) return CommunityResult<ExcursionTrackingDto>.Forbidden("Only the teacher who planned it (or an admin of the event) changes an excursion.");
        }
        else
        {
            e = await _community.EventAsync(r.EventId, ct);
            if (e is null || !CommunityService.CanManage(e, m)) return CommunityResult<ExcursionTrackingDto>.NotFound("Choose one of your events.");
            if (e.Status == EventStatus.Cancelled) return CommunityResult<ExcursionTrackingDto>.Invalid("That event is cancelled.");
            if (!ForStudents(e)) return CommunityResult<ExcursionTrackingDto>.Invalid("The event must be for students or parents: they are the ones who go.");
            if (await _store.EventHasExcursionAsync(e.Id, ct)) return CommunityResult<ExcursionTrackingDto>.Conflict("That event already has an excursion.");
            x = new Excursion(e.Id, e.TenantId, m.UserId);
            _store.Add(x);
        }
        try { x.Edit(r.Purpose, r.RiskAssessment, r.Transport, r.Supervision, r.Cost, r.PaymentDueAt, r.ConsentText); }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException) { return CommunityResult<ExcursionTrackingDto>.Invalid(ex.Plain()); }
        if (r.PaymentDueAt is { } due && due > e!.StartsAt) return CommunityResult<ExcursionTrackingDto>.Invalid("Payment is due before the excursion.");
        await _store.SaveAsync(ct);
        await AuditAsync(id is null ? "ExcursionCreated" : "ExcursionUpdated", x.Id, m, ct);
        return CommunityResult<ExcursionTrackingDto>.Success(await TrackingAsync(x, e!, m, ct));
    }

    /// <summary>Sends the excursion for approval: the steps start again from the first.</summary>
    public async Task<CommunityResult<ExcursionTrackingDto>> SubmitAsync(CommunityMember m, Guid id, DateTime now, CancellationToken ct = default)
    {
        var (x, e, error) = await LoadAsync(m, id, ct);
        if (error is not null) return CommunityResult<ExcursionTrackingDto>.NotFound(error);
        if (!Manages(x!, e!, m)) return CommunityResult<ExcursionTrackingDto>.Forbidden("Only the teacher who planned it sends it for approval.");
        if (e!.StartsAt <= now) return CommunityResult<ExcursionTrackingDto>.Invalid("The event has already started.");
        try { x!.Submit(now); }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException) { return CommunityResult<ExcursionTrackingDto>.Invalid(ex.Plain()); }
        foreach (var old in await _store.ApprovalsAsync([x.Id], ct)) _store.Remove(old);
        var steps = Steps();
        for (var i = 0; i < steps.Count; i++) _store.Add(new ExcursionApproval(x.Id, i + 1, steps[i]));
        await _store.SaveAsync(ct);
        await AuditAsync("ExcursionSubmitted", x.Id, m, ct);
        await TellApproversAsync(x, e, steps[0], ct);
        return CommunityResult<ExcursionTrackingDto>.Success(await TrackingAsync(x, e, m, ct));
    }

    /// <summary>An administrator decides the next approval step. The last yes opens the excursion to families.</summary>
    public async Task<CommunityResult<ExcursionTrackingDto>> DecideAsync(CommunityMember m, Guid id, DecideExcursionRequest r, DateTime now, CancellationToken ct = default)
    {
        var (x, e, error) = await LoadAsync(m, id, ct);
        if (error is not null) return CommunityResult<ExcursionTrackingDto>.NotFound(error);
        var approvals = await _store.ApprovalsAsync([x!.Id], ct);
        var why = WhyCannotDecide(x, e!, m, approvals);
        if (why is not null) return CommunityResult<ExcursionTrackingDto>.Forbidden(why);
        var step = approvals.Where(a => a.Decision == ApprovalDecision.Pending).OrderBy(a => a.Order).First();
        try
        {
            step.Decide(r.Approve, r.Note, m.UserId, now);
            if (!r.Approve) x.Reject(r.Note);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException) { return CommunityResult<ExcursionTrackingDto>.Invalid(ex.Plain()); }
        var next = approvals.Where(a => a.Decision == ApprovalDecision.Pending).OrderBy(a => a.Order).FirstOrDefault();
        if (r.Approve && next is null) x.Approve(now);
        await _store.SaveAsync(ct);
        await AuditAsync(r.Approve ? "ExcursionStepApproved" : "ExcursionRejected", x.Id, m, ct);

        if (!r.Approve)
            await NotifyAsync([x.ProposedByUserId], $"Excursion not approved: {e!.Title}", $"{step.Step}: {step.Note}. Change it and send it again from Excursions.", ct);
        else if (next is not null)
            await TellApproversAsync(x, e!, next.Step, ct, except: m.UserId);
        else
        {
            await NotifyAsync([x.ProposedByUserId], $"Excursion approved: {e!.Title}", "Every approval step said yes. Families have been asked for consent" + (x.Cost > 0 ? " and payment." : "."), ct);
            var students = await SyncAsync(x, e, ct);
            var parents = (await _store.ParentsAsync(students, ct)).Select(p => p.ParentUserId).Distinct().ToList();
            await NotifyAsync(parents, $"Consent needed: {e.Title}", FamilyLine(x, e), ct);
        }
        return CommunityResult<ExcursionTrackingDto>.Success(await TrackingAsync(x, e!, m, ct));
    }

    /// <summary>Null when the person may decide the next step; otherwise why not.</summary>
    private string? WhyCannotDecide(Excursion x, SchoolEvent e, CommunityMember m, IReadOnlyList<ExcursionApproval> approvals)
    {
        if (x.Status != ExcursionStatus.AwaitingApproval) return "This excursion is not waiting for approval.";
        if (!m.IsManager || !CommunityService.Sees(e, m)) return "Excursions are approved by the school's administrators.";
        if (x.ProposedByUserId == m.UserId) return "You planned this excursion, so someone else approves it.";
        if (!AllowSameApprover && approvals.Any(a => a.DecidedByUserId == m.UserId)) return "You approved an earlier step: someone else decides this one.";
        return approvals.Any(a => a.Decision == ApprovalDecision.Pending) ? null : "Every step has been decided.";
    }

    public async Task<CommunityResult<ExcursionTrackingDto>> CancelAsync(CommunityMember m, Guid id, CancelExcursionRequest r, CancellationToken ct = default)
    {
        var (x, e, error) = await LoadAsync(m, id, ct);
        if (error is not null) return CommunityResult<ExcursionTrackingDto>.NotFound(error);
        if (!Manages(x!, e!, m) && !(m.IsManager && CommunityService.Sees(e!, m))) return CommunityResult<ExcursionTrackingDto>.Forbidden("You cannot cancel this excursion.");
        var wasOpen = x!.Status == ExcursionStatus.Approved;
        try { x.Cancel(r.Reason); }
        catch (ArgumentException ex) { return CommunityResult<ExcursionTrackingDto>.Invalid(ex.Plain()); }
        await _store.SaveAsync(ct);
        await AuditAsync("ExcursionCancelled", x.Id, m, ct);
        if (wasOpen)
        {
            var students = (await _store.PermissionsAsync([x.Id], ct)).Select(p => p.StudentProfileId).ToList();
            var parents = (await _store.ParentsAsync(students, ct)).Select(p => p.ParentUserId).Distinct().ToList();
            await NotifyAsync(parents, $"Excursion cancelled: {e!.Title}",
                (x.DecisionNote ?? "The school cancelled the excursion.") + (x.Cost > 0 ? " The office will contact you about any payment you made." : ""), ct);
        }
        return CommunityResult<ExcursionTrackingDto>.Success(await TrackingAsync(x, e!, m, ct));
    }

    /// <summary>Reminds the parents who have not answered (or not paid) — at most once an hour.</summary>
    public async Task<CommunityResult<int>> RemindAsync(CommunityMember m, Guid id, DateTime now, CancellationToken ct = default)
    {
        var (x, e, error) = await LoadAsync(m, id, ct);
        if (error is not null) return CommunityResult<int>.NotFound(error);
        if (x!.Status != ExcursionStatus.Approved) return CommunityResult<int>.Invalid("Families are asked once the excursion is approved.");
        if (x.RemindedAt is { } last && now - last < TimeSpan.FromHours(1)) return CommunityResult<int>.Conflict("Families were reminded less than an hour ago.");
        var waiting = (await _store.PermissionsAsync([x.Id], ct))
            .Where(p => p.Consent == ExcursionConsent.Pending || (p.Consent == ExcursionConsent.Given && p.Payment == ExcursionPayment.Unpaid))
            .Select(p => p.StudentProfileId).ToList();
        var parents = (await _store.ParentsAsync(waiting, ct)).Select(p => p.ParentUserId).Distinct().ToList();
        x.MarkReminded(now);
        await _store.SaveAsync(ct);
        await NotifyAsync(parents, $"Reminder: {e!.Title}", FamilyLine(x, e), ct);
        return CommunityResult<int>.Success(parents.Count);
    }

    /// <summary>The office records a payment (Paid with the amount, Waived, or Unpaid to undo).</summary>
    public async Task<CommunityResult<ExcursionFamilyRowDto>> RecordPaymentAsync(CommunityMember m, Guid permissionId, RecordExcursionPaymentRequest r, DateTime now, CancellationToken ct = default)
    {
        var (p, x, e, error) = await PermissionForStaffAsync(m, permissionId, ct);
        if (error is not null) return CommunityResult<ExcursionFamilyRowDto>.NotFound(error);
        if (!Enum.TryParse<ExcursionPayment>(r.Status, true, out var status)) return CommunityResult<ExcursionFamilyRowDto>.Invalid("Choose paid, waived or not paid.");
        try { p!.RecordPayment(status, r.Amount, r.Reference, x!.Cost, m.UserId, now); }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException) { return CommunityResult<ExcursionFamilyRowDto>.Invalid(ex.Plain()); }
        await _store.SaveAsync(ct);
        await AuditAsync("ExcursionPaymentRecorded", x.Id, m, ct);
        return CommunityResult<ExcursionFamilyRowDto>.Success((await RowsAsync(x, e!, [p], ct))[0]);
    }

    /// <summary>On the day: whether a student came (null clears it). Only students who are cleared are on the roll.</summary>
    public async Task<CommunityResult<ExcursionFamilyRowDto>> MarkAttendanceAsync(CommunityMember m, Guid permissionId, MarkExcursionAttendanceRequest r, DateTime now, CancellationToken ct = default)
    {
        var (p, x, e, error) = await PermissionForStaffAsync(m, permissionId, ct);
        if (error is not null) return CommunityResult<ExcursionFamilyRowDto>.NotFound(error);
        if (r.Attended == true && !p!.Cleared) return CommunityResult<ExcursionFamilyRowDto>.Invalid("This student is not cleared to go: consent or payment is missing.");
        p!.MarkAttendance(r.Attended, now);
        await _store.SaveAsync(ct);
        return CommunityResult<ExcursionFamilyRowDto>.Success((await RowsAsync(x!, e!, [p], ct))[0]);
    }

    private async Task<(ExcursionPermission?, Excursion?, SchoolEvent?, string?)> PermissionForStaffAsync(CommunityMember m, Guid permissionId, CancellationToken ct)
    {
        var p = await _store.PermissionAsync(permissionId, ct);
        if (p is null) return (null, null, null, "Student not found on this excursion.");
        var (x, e, error) = await LoadAsync(m, p.ExcursionId, ct);
        if (error is not null || !(Manages(x!, e!, m) || m.IsManager)) return (null, null, null, "Student not found on this excursion.");
        return x!.Status == ExcursionStatus.Approved ? (p, x, e, null) : (null, null, null, "This excursion is not open.");
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Families
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>Parents: each child's approved excursions (from 30 days ago, and cancelled ones they were asked about) with their answer.</summary>
    public async Task<CommunityResult<IReadOnlyList<FamilyExcursionDto>>> FamilyAsync(CommunityMember m, DateTime now, CancellationToken ct = default)
    {
        if (!m.IsParent) return CommunityResult<IReadOnlyList<FamilyExcursionDto>>.Forbidden("This list is for parents.");
        var result = new List<FamilyExcursionDto>();
        var open = (await _store.ExcursionsAsync(m.TenantId, ct)).Where(x => x.ApprovedAt is not null && x.Status is ExcursionStatus.Approved or ExcursionStatus.Cancelled).ToList();
        var permissions = await _store.PermissionsAsync(open.Select(x => x.Id).ToList(), ct);
        var added = false;
        foreach (var x in open)
        {
            var e = await _community.EventAsync(x.EventId, ct);
            if (e is null || e.EndsAt < now.AddDays(-30) || (x.TenantId is { } t && m.TenantId is { } mt && t != mt)) continue;
            foreach (var child in m.Children)
            {
                var p = permissions.FirstOrDefault(p => p.ExcursionId == x.Id && p.StudentProfileId == child.StudentProfileId);
                if (p is null)
                {
                    // A child who joined the class after the excursion was approved.
                    if (x.Status != ExcursionStatus.Approved || !CommunityService.Reaches(e, child)) continue;
                    p = new ExcursionPermission(x.Id, child.StudentProfileId, x.Cost);
                    _store.Add(p);
                    permissions.Add(p);
                    added = true;
                }
                result.Add(Family(x, e, p, child.Name, now));
            }
        }
        if (added) await _store.SaveAsync(ct);
        return CommunityResult<IReadOnlyList<FamilyExcursionDto>>.Success(result.OrderBy(r => r.StartsAt).ThenBy(r => r.Student).ToList());
    }

    /// <summary>A parent gives (or refuses) consent for a child, with the payment in the same step. Changeable until the excursion starts.</summary>
    public async Task<CommunityResult<FamilyExcursionDto>> AnswerAsync(CommunityMember m, Guid excursionId, AnswerExcursionRequest r, DateTime now, CancellationToken ct = default)
    {
        if (!m.IsParent) return CommunityResult<FamilyExcursionDto>.Forbidden("Only a parent gives consent.");
        var child = m.Children.FirstOrDefault(c => c.StudentProfileId == r.StudentProfileId);
        var x = await _store.ExcursionAsync(excursionId, ct);
        var e = x is null ? null : await _community.EventAsync(x.EventId, ct);
        if (child is null || x is null || e is null || x.Status != ExcursionStatus.Approved || !CommunityService.Reaches(e, child)
            || (x.TenantId is { } t && m.TenantId is { } mt && t != mt))
            return CommunityResult<FamilyExcursionDto>.NotFound("Excursion not found.");
        if (now >= e.StartsAt) return CommunityResult<FamilyExcursionDto>.Invalid("The excursion has started: contact the school.");
        var p = (await _store.PermissionsAsync([x.Id], ct)).FirstOrDefault(p => p.StudentProfileId == child.StudentProfileId);
        if (p is null) { p = new ExcursionPermission(x.Id, child.StudentProfileId, x.Cost); _store.Add(p); }
        var method = ExcursionPayMethod.None;
        if (!string.IsNullOrWhiteSpace(r.PayMethod) && (!Enum.TryParse(r.PayMethod, true, out method) || !Enum.IsDefined(method)))
            return CommunityResult<FamilyExcursionDto>.Invalid("Choose how you will pay.");
        try { p.Answer(r.Consent, r.SignedName, r.Note, r.MedicalConfirmed, method, r.Reference, x.Cost, m.UserId, now); }
        catch (ArgumentException ex) { return CommunityResult<FamilyExcursionDto>.Invalid(ex.Plain()); }
        await _store.SaveAsync(ct);
        await AuditAsync(r.Consent ? "ExcursionConsentGiven" : "ExcursionConsentDeclined", x.Id, m, ct);
        return CommunityResult<FamilyExcursionDto>.Success(Family(x, e, p, child.Name, now));
    }

    private FamilyExcursionDto Family(Excursion x, SchoolEvent e, ExcursionPermission p, string student, DateTime now)
        => new(x.Id, p.StudentProfileId, student, e.Title, e.Location, e.StartsAt, e.EndsAt, e.AllDay, x.Purpose, x.Transport, x.Supervision, x.Cost,
            x.PaymentDueAt, x.ConsentText, x.Status.ToString(), p.Consent.ToString(), p.Payment.ToString(),
            p.PayMethod == ExcursionPayMethod.None ? null : p.PayMethod.ToString(), p.PaymentReference, p.SignedName, p.ParentNote, p.AnsweredAt,
            CanAnswer: x.Status == ExcursionStatus.Approved && now < e.StartsAt, p.Cleared, x.Cost > 0 ? PaymentInstructions : null);

    // ═════════════════════════════════════════════════════════════════════════
    // Helpers
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>Adds a place for every student the event is for now (students who left keep theirs); returns them all.</summary>
    private async Task<IReadOnlyList<Guid>> SyncAsync(Excursion x, SchoolEvent e, CancellationToken ct)
    {
        var people = await _community.PeopleAsync(e, ct);
        var existing = (await _store.PermissionsAsync([x.Id], ct)).Select(p => p.StudentProfileId).ToHashSet();
        var added = false;
        foreach (var s in people.Students.Where(s => existing.Add(s.StudentProfileId)))
        {
            _store.Add(new ExcursionPermission(x.Id, s.StudentProfileId, x.Cost));
            added = true;
        }
        if (added) await _store.SaveAsync(ct);
        return existing.ToList();
    }

    private async Task<ExcursionTrackingDto> TrackingAsync(Excursion x, SchoolEvent e, CommunityMember m, CancellationToken ct)
    {
        var approvals = await _store.ApprovalsAsync([x.Id], ct);
        var permissions = x.Status is ExcursionStatus.Approved or ExcursionStatus.Cancelled ? await _store.PermissionsAsync([x.Id], ct) : [];
        var dto = await DtoAsync(x, e, m, approvals, permissions, ct);
        return new ExcursionTrackingDto(dto, permissions.Count == 0 ? [] : await RowsAsync(x, e, permissions, ct));
    }

    private async Task<IReadOnlyList<ExcursionFamilyRowDto>> RowsAsync(Excursion x, SchoolEvent e, IReadOnlyList<ExcursionPermission> permissions, CancellationToken ct)
    {
        var ids = permissions.Select(p => p.StudentProfileId).ToList();
        var people = await _community.PeopleAsync(e, ct);
        var students = people.Students.ToDictionary(s => s.StudentProfileId);
        var parents = await _store.ParentsAsync(ids, ct);
        var names = await _community.NamesAsync(permissions.Where(p => p.AnsweredByUserId is not null).Select(p => p.AnsweredByUserId!.Value).Distinct().ToList(), ct);
        var medical = _medical is null ? [] : await _medical.AlertsForAsync(ids, ct);
        var missing = ids.Where(i => !students.ContainsKey(i)).ToList();
        var others = missing.Count == 0 ? new Dictionary<Guid, string>() : await _store.StudentNamesAsync(missing, ct);
        return permissions.Select(p =>
        {
            var s = students.GetValueOrDefault(p.StudentProfileId);
            var family = string.Join(", ", parents.Where(f => f.StudentProfileId == p.StudentProfileId).Select(f => f.Name).Distinct());
            return new ExcursionFamilyRowDto(p.Id, p.StudentProfileId, s?.Name ?? others.GetValueOrDefault(p.StudentProfileId) ?? "", s?.ClassName,
                family.Length == 0 ? null : family, p.Consent.ToString(), p.AnsweredByUserId is { } a ? names.GetValueOrDefault(a) : null, p.AnsweredAt,
                p.SignedName, p.ParentNote, p.Payment.ToString(), p.PayMethod == ExcursionPayMethod.None ? null : p.PayMethod.ToString(), p.PaymentReference,
                p.AmountPaid, p.Cleared, p.Attended, medical.FirstOrDefault(a => a.StudentProfileId == p.StudentProfileId));
        }).OrderBy(r => r.Student).ToList();
    }

    private async Task<ExcursionDto> DtoAsync(Excursion x, SchoolEvent e, CommunityMember m, IReadOnlyList<ExcursionApproval> approvals,
        IReadOnlyList<ExcursionPermission> permissions, CancellationToken ct)
    {
        var names = await _community.NamesAsync(approvals.Where(a => a.DecidedByUserId is not null).Select(a => a.DecidedByUserId!.Value).Append(x.ProposedByUserId).Distinct().ToList(), ct);
        var audience = CommunityService.DescribeAudience(e, await _community.AudienceNamesAsync([e], ct));
        var next = approvals.Where(a => a.Decision == ApprovalDecision.Pending).OrderBy(a => a.Order).FirstOrDefault();
        ExcursionCountsDto? counts = permissions.Count == 0 ? null : new ExcursionCountsDto(permissions.Count,
            permissions.Count(p => p.Consent == ExcursionConsent.Given), permissions.Count(p => p.Consent == ExcursionConsent.Declined),
            permissions.Count(p => p.Consent == ExcursionConsent.Pending), permissions.Count(p => p.Payment == ExcursionPayment.Paid),
            permissions.Count(p => p.Payment == ExcursionPayment.ToConfirm),
            permissions.Count(p => p.Payment == ExcursionPayment.Unpaid && p.Consent == ExcursionConsent.Given), permissions.Count(p => p.Cleared),
            permissions.Sum(p => p.AmountPaid ?? 0));
        var manages = Manages(x, e, m);
        return new ExcursionDto(x.Id, e.Id, e.Title, e.Location, e.StartsAt, e.EndsAt, e.AllDay, audience, x.Purpose, x.RiskAssessment, x.Transport,
            x.Supervision, x.Cost, x.PaymentDueAt, x.ConsentText, x.Status.ToString(), names.GetValueOrDefault(x.ProposedByUserId) ?? "", x.SubmittedAt,
            x.ApprovedAt, x.DecisionNote,
            approvals.OrderBy(a => a.Order).Select(a => new ExcursionApprovalDto(a.Id, a.Order, a.Step, a.Decision.ToString(),
                a.DecidedByUserId is { } d ? names.GetValueOrDefault(d) : null, a.DecidedAt, a.Note)).ToList(),
            counts, CanEdit: manages && x.CanEdit, CanSubmit: manages && x.CanEdit && x.RiskAssessment is not null,
            CanDecide: WhyCannotDecide(x, e, m, approvals) is null, WaitingFor: x.Status == ExcursionStatus.AwaitingApproval ? next?.Step : null,
            CanManage: manages || m.IsManager);
    }

    private static string FamilyLine(Excursion x, SchoolEvent e)
    {
        var when = e.AllDay ? e.StartsAt.ToString("ddd d MMM", CultureInfo.InvariantCulture) : e.StartsAt.ToString("ddd d MMM, HH:mm", CultureInfo.InvariantCulture) + " UTC";
        var cost = x.Cost > 0 ? $" Cost: {x.Cost.ToString("N2", CultureInfo.InvariantCulture)}" + (x.PaymentDueAt is { } d ? $", due {d.ToString("d MMM", CultureInfo.InvariantCulture)}." : ".") : "";
        return $"{e.Title} ({when}{(e.Location is null ? "" : ", " + e.Location)}).{cost} Give consent{(x.Cost > 0 ? " and pay" : "")} in the EduSphere app: School › Excursions.";
    }

    private async Task TellApproversAsync(Excursion x, SchoolEvent e, string step, CancellationToken ct, Guid? except = null)
    {
        var approvers = (await _store.ApproverUserIdsAsync(x.TenantId, ct)).Where(id => id != x.ProposedByUserId && id != except).ToList();
        await NotifyAsync(approvers, $"Excursion to approve: {e.Title}", $"Step \"{step}\" is waiting. Open Excursions in the portal to approve it or not.", ct);
    }

    private async Task NotifyAsync(IReadOnlyList<Guid> to, string title, string body, CancellationToken ct)
    {
        if (_notifications is null || to.Count == 0) return;
        try { await _notifications.SendSystemAsync(title, body, NotificationType.Excursions, to.Distinct().ToList(), ct); }
        catch (Exception ex) when (ex is not OperationCanceledException) { _logger.LogWarning(ex, "Excursion notification failed."); }
    }

    private Task AuditAsync(string action, Guid id, CommunityMember m, CancellationToken ct)
        => _audit is null ? Task.CompletedTask : _audit.LogAsync(new AuditLog(action, "Excursion", id.ToString(), actorUserId: m.UserId, actorRole: m.Role), ct);
}
