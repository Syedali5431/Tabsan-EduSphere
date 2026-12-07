using Tabsan.EduSphere.Domain.Common;

namespace Tabsan.EduSphere.Domain.Community;

// Excursions (SchoolBytes-style): a teacher proposes a trip for an event, it goes through the school's approval steps
// (for example head of department, then principal), and once approved the families give consent and pay in one step.
// The roll on the day is the students who are cleared (consent given, paid or nothing to pay), with their medical alerts.

public enum ExcursionStatus
{
    Draft = 0,
    AwaitingApproval = 1,
    /// <summary>Every approval step said yes: families are asked for consent (and payment).</summary>
    Approved = 2,
    Rejected = 3,
    Cancelled = 4
}

public enum ApprovalDecision
{
    Pending = 0,
    Approved = 1,
    Rejected = 2
}

public enum ExcursionConsent
{
    Pending = 0,
    Given = 1,
    Declined = 2
}

public enum ExcursionPayment
{
    /// <summary>The trip is free.</summary>
    NotRequired = 0,
    Unpaid = 1,
    /// <summary>The family says it paid (bank transfer with a reference); the office has to confirm it.</summary>
    ToConfirm = 2,
    Paid = 3,
    /// <summary>The school let the student go without paying.</summary>
    Waived = 4
}

public enum ExcursionPayMethod
{
    None = 0,
    BankTransfer = 1,
    /// <summary>Cash or card at the school office.</summary>
    AtOffice = 2
}

public class Excursion : BaseEntity
{
    public const int MaxPurposeLength = 2000;
    public const int MaxRiskLength = 4000;
    public const int MaxTransportLength = 300;
    public const int MaxSupervisionLength = 500;
    public const int MaxConsentLength = 3000;
    public const int MaxReasonLength = 500;
    public const decimal MaxCost = 100_000m;

    public const string DefaultConsentText =
        "I give permission for my child to take part in this excursion and to travel as described. I confirm that the school " +
        "has my child's current medical details, and I agree that staff may arrange first aid or emergency medical treatment if I cannot be reached.";

    /// <summary>The school event the excursion is for (its dates, place and audience: the students who may go).</summary>
    public Guid EventId { get; private set; }
    public Guid? TenantId { get; private set; }
    public Guid ProposedByUserId { get; private set; }
    /// <summary>What students will learn (the educational purpose).</summary>
    public string Purpose { get; private set; } = default!;
    /// <summary>The risks and how they are managed.</summary>
    public string? RiskAssessment { get; private set; }
    public string? Transport { get; private set; }
    /// <summary>Supervising staff and the adult-to-student ratio.</summary>
    public string? Supervision { get; private set; }
    /// <summary>What each student pays (0 = free).</summary>
    public decimal Cost { get; private set; }
    public DateTime? PaymentDueAt { get; private set; }
    /// <summary>What a parent agrees to.</summary>
    public string ConsentText { get; private set; } = DefaultConsentText;
    public ExcursionStatus Status { get; private set; }
    public DateTime? SubmittedAt { get; private set; }
    public DateTime? ApprovedAt { get; private set; }
    public string? DecisionNote { get; private set; }
    public DateTime? RemindedAt { get; private set; }

    private Excursion() { }

    public Excursion(Guid eventId, Guid? tenantId, Guid proposedByUserId)
    {
        EventId = eventId;
        TenantId = tenantId;
        ProposedByUserId = proposedByUserId;
    }

    public bool CanEdit => Status is ExcursionStatus.Draft or ExcursionStatus.Rejected;

    public void Edit(string? purpose, string? riskAssessment, string? transport, string? supervision, decimal cost, DateTime? paymentDueAt, string? consentText)
    {
        if (!CanEdit) throw new InvalidOperationException("Only a draft (or a rejected excursion) can be changed.");
        var p = (purpose ?? "").Trim();
        if (p.Length == 0) throw new ArgumentException("Say what students will learn on the excursion.");
        if (p.Length > MaxPurposeLength) throw new ArgumentException($"Keep the purpose to {MaxPurposeLength} characters.");
        if (cost < 0 || cost > MaxCost) throw new ArgumentException("The cost must be between 0 and 100,000.");
        Purpose = p;
        RiskAssessment = Clean(riskAssessment, MaxRiskLength, "the risk assessment");
        Transport = Clean(transport, MaxTransportLength, "the transport");
        Supervision = Clean(supervision, MaxSupervisionLength, "the supervision");
        Cost = decimal.Round(cost, 2);
        PaymentDueAt = Cost > 0 ? paymentDueAt : null;
        ConsentText = Clean(consentText, MaxConsentLength, "the consent wording") ?? DefaultConsentText;
        if (Status == ExcursionStatus.Rejected) Status = ExcursionStatus.Draft;
        Touch();
    }

    public void Submit(DateTime now)
    {
        if (!CanEdit) throw new InvalidOperationException("This excursion has already been sent for approval.");
        if (RiskAssessment is null) throw new ArgumentException("Fill in the risk assessment before sending the excursion for approval.");
        Status = ExcursionStatus.AwaitingApproval;
        SubmittedAt = now;
        DecisionNote = null;
        Touch();
    }

    public void Approve(DateTime now)
    {
        if (Status != ExcursionStatus.AwaitingApproval) throw new InvalidOperationException("This excursion is not waiting for approval.");
        Status = ExcursionStatus.Approved;
        ApprovedAt = now;
        Touch();
    }

    public void Reject(string? note)
    {
        if (Status != ExcursionStatus.AwaitingApproval) throw new InvalidOperationException("This excursion is not waiting for approval.");
        Status = ExcursionStatus.Rejected;
        DecisionNote = Clean(note, MaxReasonLength, "the reason");
        Touch();
    }

    public void Cancel(string? reason)
    {
        if (Status == ExcursionStatus.Cancelled) return;
        Status = ExcursionStatus.Cancelled;
        DecisionNote = Clean(reason, MaxReasonLength, "the reason");
        Touch();
    }

    public void MarkReminded(DateTime now) { RemindedAt = now; Touch(); }

    private static string? Clean(string? text, int max, string what)
    {
        var t = (text ?? "").Trim().Replace("\r\n", "\n");
        if (t.Length > max) throw new ArgumentException($"Keep {what} to {max} characters.");
        return t.Length == 0 ? null : t;
    }
}

/// <summary>One step of an excursion's approval (in order): who decided, when, and why.</summary>
public class ExcursionApproval : BaseEntity
{
    public const int MaxStepLength = 100;

    public Guid ExcursionId { get; private set; }
    public int Order { get; private set; }
    public string Step { get; private set; } = default!;
    public ApprovalDecision Decision { get; private set; }
    public Guid? DecidedByUserId { get; private set; }
    public DateTime? DecidedAt { get; private set; }
    public string? Note { get; private set; }

    private ExcursionApproval() { }

    public ExcursionApproval(Guid excursionId, int order, string step)
    {
        var s = (step ?? "").Trim();
        if (s.Length == 0 || s.Length > MaxStepLength) throw new ArgumentException("An approval step needs a name of up to 100 characters.");
        ExcursionId = excursionId;
        Order = order;
        Step = s;
    }

    public void Decide(bool approve, string? note, Guid byUserId, DateTime now)
    {
        if (Decision != ApprovalDecision.Pending) throw new InvalidOperationException("This step has already been decided.");
        var n = (note ?? "").Trim();
        if (n.Length > Excursion.MaxReasonLength) throw new ArgumentException("Keep the note to 500 characters.");
        if (!approve && n.Length == 0) throw new ArgumentException("Say why the excursion is not approved.");
        Decision = approve ? ApprovalDecision.Approved : ApprovalDecision.Rejected;
        Note = n.Length == 0 ? null : n;
        DecidedByUserId = byUserId;
        DecidedAt = now;
        Touch();
    }
}

/// <summary>One student's place on an excursion: the family's consent and payment, and whether they came on the day.</summary>
public class ExcursionPermission : BaseEntity
{
    public const int MaxNameLength = 200;
    public const int MaxNoteLength = 500;
    public const int MaxReferenceLength = 100;

    public Guid ExcursionId { get; private set; }
    public Guid StudentProfileId { get; private set; }
    public ExcursionConsent Consent { get; private set; }
    public Guid? AnsweredByUserId { get; private set; }
    public DateTime? AnsweredAt { get; private set; }
    /// <summary>The parent's typed name as their signature.</summary>
    public string? SignedName { get; private set; }
    public string? ParentNote { get; private set; }
    /// <summary>The parent confirmed the school has the child's current medical details.</summary>
    public bool MedicalConfirmed { get; private set; }
    public ExcursionPayment Payment { get; private set; }
    public ExcursionPayMethod PayMethod { get; private set; }
    public string? PaymentReference { get; private set; }
    public decimal? AmountPaid { get; private set; }
    public Guid? PaymentRecordedByUserId { get; private set; }
    public DateTime? PaymentRecordedAt { get; private set; }
    /// <summary>On the day: null = not checked yet.</summary>
    public bool? Attended { get; private set; }
    public DateTime? CheckedAt { get; private set; }

    private ExcursionPermission() { }

    public ExcursionPermission(Guid excursionId, Guid studentProfileId, decimal cost)
    {
        ExcursionId = excursionId;
        StudentProfileId = studentProfileId;
        Payment = cost > 0 ? ExcursionPayment.Unpaid : ExcursionPayment.NotRequired;
    }

    /// <summary>Consent given and nothing left to pay: the student goes on the roll.</summary>
    public bool Cleared => Consent == ExcursionConsent.Given && Payment is ExcursionPayment.NotRequired or ExcursionPayment.Paid or ExcursionPayment.Waived;

    /// <summary>The family's answer, with the payment in the same step: consent (signed with their name), medical details
    /// confirmed, and — when there is something to pay — how they pay (a bank transfer reference, or at the office).</summary>
    public void Answer(bool consent, string? signedName, string? note, bool medicalConfirmed, ExcursionPayMethod method, string? reference,
        decimal cost, Guid byUserId, DateTime now)
    {
        var n = (note ?? "").Trim();
        if (n.Length > MaxNoteLength) throw new ArgumentException("Keep the note to 500 characters.");
        if (consent)
        {
            var name = (signedName ?? "").Trim();
            if (name.Length == 0) throw new ArgumentException("Type your full name to sign.");
            if (name.Length > MaxNameLength) throw new ArgumentException("Keep the name to 200 characters.");
            if (!medicalConfirmed) throw new ArgumentException("Confirm that the school has your child's current medical details.");
            if (cost > 0 && Payment is ExcursionPayment.Unpaid or ExcursionPayment.ToConfirm)
            {
                var r = (reference ?? "").Trim();
                switch (method)
                {
                    case ExcursionPayMethod.BankTransfer:
                        if (r.Length == 0) throw new ArgumentException("Enter the bank transfer's reference.");
                        if (r.Length > MaxReferenceLength) throw new ArgumentException("Keep the reference to 100 characters.");
                        PaymentReference = r;
                        Payment = ExcursionPayment.ToConfirm;
                        break;
                    case ExcursionPayMethod.AtOffice:
                        PaymentReference = null;
                        Payment = ExcursionPayment.Unpaid;
                        break;
                    default:
                        throw new ArgumentException("Choose how you will pay.");
                }
                PayMethod = method;
            }
            SignedName = name;
            MedicalConfirmed = true;
            Consent = ExcursionConsent.Given;
        }
        else
        {
            Consent = ExcursionConsent.Declined;
            SignedName = null;
            if (Payment == ExcursionPayment.ToConfirm) { Payment = ExcursionPayment.Unpaid; PaymentReference = null; PayMethod = ExcursionPayMethod.None; }
        }
        ParentNote = n.Length == 0 ? null : n;
        AnsweredByUserId = byUserId;
        AnsweredAt = now;
        Touch();
    }

    /// <summary>The office records the payment (paid, with the amount) or lets the student go without paying (waived), or undoes it.</summary>
    public void RecordPayment(ExcursionPayment status, decimal? amount, string? reference, decimal cost, Guid byUserId, DateTime now)
    {
        if (cost <= 0) throw new InvalidOperationException("This excursion is free.");
        if (status is not (ExcursionPayment.Paid or ExcursionPayment.Waived or ExcursionPayment.Unpaid)) throw new ArgumentException("Choose paid, waived or not paid.");
        if (status == ExcursionPayment.Paid && amount is { } a && (a <= 0 || a > Excursion.MaxCost)) throw new ArgumentException("Enter the amount paid.");
        var r = (reference ?? "").Trim();
        if (r.Length > MaxReferenceLength) throw new ArgumentException("Keep the reference to 100 characters.");
        Payment = status;
        AmountPaid = status == ExcursionPayment.Paid ? decimal.Round(amount ?? cost, 2) : null;
        if (r.Length > 0) PaymentReference = r;
        PaymentRecordedByUserId = byUserId;
        PaymentRecordedAt = now;
        Touch();
    }

    public void MarkAttendance(bool? attended, DateTime now)
    {
        Attended = attended;
        CheckedAt = attended is null ? null : now;
        Touch();
    }
}
