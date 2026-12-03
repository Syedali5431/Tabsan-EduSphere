using Tabsan.EduSphere.Domain.Common;

namespace Tabsan.EduSphere.Domain.Medical;

// Student medical records (SchoolBytes-style): conditions and allergies with what to do, medicines with their expiry,
// the family doctor, and sick-bay visits. Sensitive: admins keep them, teachers see only the alerts they need for the
// students they teach (and on excursion lists), families see and add to their own child's. Never sent to the AI.

public enum MedicalKind
{
    Condition = 1,
    Allergy = 2
}

public enum MedicalSeverity
{
    Mild = 1,
    Moderate = 2,
    Severe = 3,
    LifeThreatening = 4
}

public enum SickBayOutcome
{
    ReturnedToClass = 1,
    RestedThenReturned = 2,
    CollectedByFamily = 3,
    SentToHospital = 4
}

internal static class MedicalText
{
    public static string Required(string? text, int max, string what)
    {
        var t = (text ?? "").Trim();
        if (t.Length == 0) throw new ArgumentException($"Enter {what}.");
        if (t.Length > max) throw new ArgumentException($"Keep {what} to {max} characters.");
        return t;
    }

    public static string? Optional(string? text, int max, string what)
    {
        var t = (text ?? "").Trim().Replace("\r\n", "\n");
        if (t.Length > max) throw new ArgumentException($"Keep {what} to {max} characters.");
        return t.Length == 0 ? null : t;
    }
}

/// <summary>A condition (asthma, diabetes, epilepsy…) or an allergy, with how it shows and what staff should do.</summary>
public class MedicalCondition : BaseEntity
{
    public const int MaxNameLength = 200;
    public const int MaxSymptomsLength = 1000;
    public const int MaxCarePlanLength = 2000;
    public const int MaxNotesLength = 1000;

    public Guid StudentProfileId { get; private set; }
    public MedicalKind Kind { get; private set; }
    public string Name { get; private set; } = default!;
    public MedicalSeverity Severity { get; private set; }
    /// <summary>What it looks like when it happens (signs and symptoms).</summary>
    public string? Symptoms { get; private set; }
    /// <summary>What staff should do (the care or action plan).</summary>
    public string? CarePlan { get; private set; }
    public string? Notes { get; private set; }
    /// <summary>Added by a parent and not checked by the school yet.</summary>
    public bool FromParent { get; private set; }
    public bool Checked { get; private set; }
    public Guid UpdatedByUserId { get; private set; }

    private MedicalCondition() { }

    public MedicalCondition(Guid studentProfileId, MedicalKind kind, string name, MedicalSeverity severity, string? symptoms, string? carePlan,
        string? notes, Guid byUserId, bool fromParent)
    {
        StudentProfileId = studentProfileId;
        FromParent = fromParent;
        Checked = !fromParent;
        Edit(kind, name, severity, symptoms, carePlan, notes, byUserId);
    }

    public void Edit(MedicalKind kind, string name, MedicalSeverity severity, string? symptoms, string? carePlan, string? notes, Guid byUserId)
    {
        if (!Enum.IsDefined(kind)) throw new ArgumentException("Choose a condition or an allergy.");
        if (!Enum.IsDefined(severity)) throw new ArgumentException("Choose how serious it is.");
        Kind = kind;
        Name = MedicalText.Required(name, MaxNameLength, "the name");
        Severity = severity;
        Symptoms = MedicalText.Optional(symptoms, MaxSymptomsLength, "the signs");
        CarePlan = MedicalText.Optional(carePlan, MaxCarePlanLength, "what to do");
        Notes = MedicalText.Optional(notes, MaxNotesLength, "the notes");
        if (Severity >= MedicalSeverity.Severe && CarePlan is null) throw new ArgumentException("Say what staff should do for a severe or life-threatening condition.");
        UpdatedByUserId = byUserId;
        Touch();
    }

    /// <summary>The school has checked what a parent added.</summary>
    public void MarkChecked(Guid byUserId) { Checked = true; UpdatedByUserId = byUserId; Touch(); }

    /// <summary>Something staff must know on a roll or excursion list.</summary>
    public bool IsAlert => Severity >= MedicalSeverity.Moderate || Kind == MedicalKind.Allergy;
}

/// <summary>A medicine the student takes (and whether the school keeps some), with its expiry date.</summary>
public class StudentMedication : BaseEntity
{
    public const int MaxNameLength = 200;
    public const int MaxDosageLength = 200;
    public const int MaxInstructionsLength = 1000;

    public Guid StudentProfileId { get; private set; }
    public string Name { get; private set; } = default!;
    public string? Dosage { get; private set; }
    /// <summary>When and how it is given.</summary>
    public string? Instructions { get; private set; }
    /// <summary>The school keeps a supply (an inhaler, an adrenaline pen…).</summary>
    public bool HeldAtSchool { get; private set; }
    public DateTime? ExpiresOn { get; private set; }
    public bool FromParent { get; private set; }
    public bool Checked { get; private set; }
    public Guid UpdatedByUserId { get; private set; }
    /// <summary>When the family was told the school's supply runs out soon (once per expiry date).</summary>
    public DateTime? ExpiryNotifiedAt { get; private set; }

    private StudentMedication() { }

    public StudentMedication(Guid studentProfileId, string name, string? dosage, string? instructions, bool heldAtSchool, DateTime? expiresOn,
        Guid byUserId, bool fromParent)
    {
        StudentProfileId = studentProfileId;
        FromParent = fromParent;
        Checked = !fromParent;
        Edit(name, dosage, instructions, heldAtSchool, expiresOn, byUserId);
    }

    public void Edit(string name, string? dosage, string? instructions, bool heldAtSchool, DateTime? expiresOn, Guid byUserId)
    {
        Name = MedicalText.Required(name, MaxNameLength, "the medicine's name");
        Dosage = MedicalText.Optional(dosage, MaxDosageLength, "the dose");
        Instructions = MedicalText.Optional(instructions, MaxInstructionsLength, "the instructions");
        HeldAtSchool = heldAtSchool;
        if (ExpiresOn?.Date != expiresOn?.Date) ExpiryNotifiedAt = null;
        ExpiresOn = expiresOn?.Date;
        UpdatedByUserId = byUserId;
        Touch();
    }

    public void MarkChecked(Guid byUserId) { Checked = true; UpdatedByUserId = byUserId; Touch(); }

    public void MarkExpiryNotified(DateTime now) { ExpiryNotifiedAt = now; Touch(); }

    public bool ExpiresWithin(DateTime today, int days) => ExpiresOn is { } e && e <= today.Date.AddDays(days);
}

/// <summary>The family doctor and anything else the school should know (one per student).</summary>
public class MedicalProfile : BaseEntity
{
    public const int MaxDoctorLength = 200;
    public const int MaxPhoneLength = 40;
    public const int MaxNotesLength = 2000;

    public Guid StudentProfileId { get; private set; }
    public string? DoctorName { get; private set; }
    public string? DoctorPhone { get; private set; }
    public string? Notes { get; private set; }
    public Guid UpdatedByUserId { get; private set; }

    private MedicalProfile() { }

    public MedicalProfile(Guid studentProfileId) => StudentProfileId = studentProfileId;

    public void Edit(string? doctorName, string? doctorPhone, string? notes, Guid byUserId)
    {
        DoctorName = MedicalText.Optional(doctorName, MaxDoctorLength, "the doctor's name");
        DoctorPhone = MedicalText.Optional(doctorPhone, MaxPhoneLength, "the doctor's phone number");
        Notes = MedicalText.Optional(notes, MaxNotesLength, "the notes");
        UpdatedByUserId = byUserId;
        Touch();
    }
}

/// <summary>A visit to the sick bay (or first aid): why, what was done, and how it ended. The family is told.</summary>
public class SickBayVisit : BaseEntity
{
    public const int MaxComplaintLength = 500;
    public const int MaxTreatmentLength = 1000;

    public Guid StudentProfileId { get; private set; }
    public DateTime VisitedAt { get; private set; }
    public string Complaint { get; private set; } = default!;
    public string? Treatment { get; private set; }
    public SickBayOutcome Outcome { get; private set; }
    public Guid RecordedByUserId { get; private set; }
    public int ParentsTold { get; private set; }

    private SickBayVisit() { }

    public SickBayVisit(Guid studentProfileId, DateTime visitedAt, string complaint, string? treatment, SickBayOutcome outcome, Guid byUserId, DateTime now)
    {
        if (!Enum.IsDefined(outcome)) throw new ArgumentException("Choose how the visit ended.");
        if (visitedAt > now.AddMinutes(5)) throw new ArgumentException("A visit cannot be in the future.");
        StudentProfileId = studentProfileId;
        VisitedAt = visitedAt;
        Complaint = MedicalText.Required(complaint, MaxComplaintLength, "why the student came");
        Treatment = MedicalText.Optional(treatment, MaxTreatmentLength, "what was done");
        Outcome = outcome;
        RecordedByUserId = byUserId;
    }

    public void MarkTold(int parents) { ParentsTold = parents; Touch(); }
}
