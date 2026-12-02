using Tabsan.EduSphere.Application.Medical;
using Tabsan.EduSphere.Domain.Community;

namespace Tabsan.EduSphere.Application.Community;

public sealed record ExcursionApprovalDto(Guid Id, int Order, string Step, string Decision, string? DecidedBy, DateTime? DecidedAt, string? Note);

public sealed record ExcursionCountsDto(int Students, int Consented, int Declined, int NoAnswer, int Paid, int ToConfirm, int Unpaid, int Cleared, decimal Collected);

public sealed record ExcursionDto(Guid Id, Guid EventId, string Title, string? Location, DateTime StartsAt, DateTime EndsAt, bool AllDay, AudienceDto Audience,
    string Purpose, string? RiskAssessment, string? Transport, string? Supervision, decimal Cost, DateTime? PaymentDueAt, string ConsentText,
    string Status, string ProposedBy, DateTime? SubmittedAt, DateTime? ApprovedAt, string? DecisionNote, IReadOnlyList<ExcursionApprovalDto> Approvals,
    ExcursionCountsDto? Counts, bool CanEdit, bool CanSubmit, bool CanDecide, string? WaitingFor, bool CanManage);

/// <summary>An event a teacher or admin may plan an excursion for.</summary>
public sealed record ExcursionEventOptionDto(Guid EventId, string Title, DateTime StartsAt, string Category);

public sealed record SaveExcursionRequest(Guid EventId, string? Purpose, string? RiskAssessment, string? Transport, string? Supervision, decimal Cost,
    DateTime? PaymentDueAt, string? ConsentText);

public sealed record DecideExcursionRequest(bool Approve, string? Note);
public sealed record CancelExcursionRequest(string? Reason);

public sealed record ExcursionFamilyRowDto(Guid PermissionId, Guid StudentProfileId, string Student, string? ClassName, string? Parents, string Consent,
    string? AnsweredBy, DateTime? AnsweredAt, string? SignedName, string? ParentNote, string Payment, string? PayMethod, string? PaymentReference,
    decimal? AmountPaid, bool Cleared, bool? Attended, MedicalAlertDto? Medical);

public sealed record ExcursionTrackingDto(ExcursionDto Excursion, IReadOnlyList<ExcursionFamilyRowDto> Rows);

public sealed record RecordExcursionPaymentRequest(string? Status, decimal? Amount, string? Reference);
public sealed record MarkExcursionAttendanceRequest(bool? Attended);

/// <summary>An excursion as a family sees it, for one child, with their answer.</summary>
public sealed record FamilyExcursionDto(Guid ExcursionId, Guid StudentProfileId, string Student, string Title, string? Location, DateTime StartsAt,
    DateTime EndsAt, bool AllDay, string Purpose, string? Transport, string? Supervision, decimal Cost, DateTime? PaymentDueAt, string ConsentText,
    string Status, string Consent, string Payment, string? PayMethod, string? PaymentReference, string? SignedName, string? ParentNote,
    DateTime? AnsweredAt, bool CanAnswer, bool Cleared, string? PaymentInstructions);

/// <param name="PayMethod">"BankTransfer" (with the reference) or "AtOffice"; ignored when there is nothing to pay.</param>
public sealed record AnswerExcursionRequest(Guid StudentProfileId, bool Consent, string? SignedName, string? Note, bool MedicalConfirmed,
    string? PayMethod, string? Reference);

/// <summary>Excursions in the database. Reads by id are tracked.</summary>
public interface IExcursionStore
{
    Task<List<Excursion>> ExcursionsAsync(Guid? tenantId, CancellationToken ct = default);
    Task<Excursion?> ExcursionAsync(Guid id, CancellationToken ct = default);
    Task<bool> EventHasExcursionAsync(Guid eventId, CancellationToken ct = default);
    Task<List<ExcursionApproval>> ApprovalsAsync(IReadOnlyCollection<Guid> excursionIds, CancellationToken ct = default);
    Task<List<ExcursionPermission>> PermissionsAsync(IReadOnlyCollection<Guid> excursionIds, CancellationToken ct = default);
    Task<ExcursionPermission?> PermissionAsync(Guid id, CancellationToken ct = default);
    /// <summary>Active admins of a school (with no school: the SuperAdmins), who decide approval steps.</summary>
    Task<IReadOnlyList<Guid>> ApproverUserIdsAsync(Guid? tenantId, CancellationToken ct = default);
    /// <summary>The linked parents of the students: (parent user, parent name, student).</summary>
    Task<IReadOnlyList<(Guid ParentUserId, string Name, Guid StudentProfileId)>> ParentsAsync(IReadOnlyCollection<Guid> studentProfileIds, CancellationToken ct = default);
    /// <summary>Students' names (for students no longer in the event's audience).</summary>
    Task<IReadOnlyDictionary<Guid, string>> StudentNamesAsync(IReadOnlyCollection<Guid> studentProfileIds, CancellationToken ct = default);
    void Add(object entity);
    void Remove(object entity);
    Task SaveAsync(CancellationToken ct = default);
}
