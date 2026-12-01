using Tabsan.EduSphere.Domain.Common;

namespace Tabsan.EduSphere.Domain.Attendance;

/// <summary>Why a student was away, as a parent explains it.</summary>
public enum AbsenceReason
{
    Illness = 1,
    MedicalAppointment = 2,
    FamilyReasons = 3,
    ReligiousOrCulturalDay = 4,
    Travel = 5,
    Other = 9
}

/// <summary>Where an explanation stands with the school.</summary>
public enum AbsenceNoticeStatus
{
    /// <summary>The family has not explained the absence yet.</summary>
    Unexplained = 1,
    /// <summary>The family explained it; the school has not looked at it yet.</summary>
    Explained = 2,
    /// <summary>The school accepted the explanation: the day's absences count as excused.</summary>
    Accepted = 3,
    /// <summary>The school did not accept the explanation; the absences stay unexcused.</summary>
    NotAccepted = 4
}

/// <summary>
/// One student's absences (or late arrivals) on one day, told to the student's parents once, and the family's explanation
/// with the school's decision on it (SchoolBytes-style attendance correspondence).
/// </summary>
public class AbsenceNotice : BaseEntity
{
    public const int MaxNoteLength = 500;
    public const int MaxCoursesLength = 500;

    public Guid StudentProfileId { get; private set; }
    /// <summary>The day (UTC date, no time), as the attendance records store it.</summary>
    public DateTime Date { get; private set; }
    /// <summary>True when at least one class that day was marked absent; false when the student was only late.</summary>
    public bool WasAbsent { get; private set; }
    public int AbsentCount { get; private set; }
    public int LateCount { get; private set; }
    /// <summary>The courses the student missed or was late to, as shown to the family.</summary>
    public string Courses { get; private set; } = "";
    public DateTime NotifiedAt { get; private set; }
    /// <summary>How many parents were told (0 when no parent is linked).</summary>
    public int ParentsTold { get; private set; }

    public AbsenceNoticeStatus Status { get; private set; } = AbsenceNoticeStatus.Unexplained;
    public AbsenceReason? Reason { get; private set; }
    public string? Note { get; private set; }
    public Guid? ExplainedByUserId { get; private set; }
    public DateTime? ExplainedAt { get; private set; }
    public string? ReviewNote { get; private set; }
    public Guid? ReviewedByUserId { get; private set; }
    public DateTime? ReviewedAt { get; private set; }

    private AbsenceNotice() { }

    public AbsenceNotice(Guid studentProfileId, DateTime date, int absentCount, int lateCount, IEnumerable<string> courses, int parentsTold, DateTime now)
    {
        if (absentCount + lateCount <= 0) throw new ArgumentException("A notice needs at least one absence or late arrival.");
        StudentProfileId = studentProfileId;
        Date = date.Date;
        AbsentCount = absentCount;
        LateCount = lateCount;
        WasAbsent = absentCount > 0;
        var list = string.Join(", ", courses.Where(c => !string.IsNullOrWhiteSpace(c)).Select(c => c.Trim()).Distinct());
        Courses = list.Length <= MaxCoursesLength ? list : list[..(MaxCoursesLength - 1)] + "…";
        ParentsTold = parentsTold;
        NotifiedAt = now;
    }

    /// <summary>The family explains (or explains again, until the school has decided).</summary>
    public void Explain(AbsenceReason reason, string? note, Guid byUserId, DateTime now)
    {
        if (Status is AbsenceNoticeStatus.Accepted or AbsenceNoticeStatus.NotAccepted)
            throw new InvalidOperationException("The school has already looked at this absence.");
        if (!Enum.IsDefined(reason)) throw new ArgumentException("Choose a reason.", nameof(reason));
        var n = (note ?? "").Trim();
        if (n.Length > MaxNoteLength) throw new ArgumentException($"Keep the note to {MaxNoteLength} characters.", nameof(note));
        if (reason == AbsenceReason.Other && n.Length == 0) throw new ArgumentException("Say why in the note.", nameof(note));
        Reason = reason;
        Note = n.Length == 0 ? null : n;
        ExplainedByUserId = byUserId;
        ExplainedAt = now;
        Status = AbsenceNoticeStatus.Explained;
        Touch();
    }

    /// <summary>The school accepts the explanation or not (it can change its mind).</summary>
    public void Review(bool accept, string? note, Guid byUserId, DateTime now)
    {
        if (Status == AbsenceNoticeStatus.Unexplained && accept)
            throw new InvalidOperationException("The family has not explained this absence yet.");
        var n = (note ?? "").Trim();
        if (n.Length > MaxNoteLength) throw new ArgumentException($"Keep the note to {MaxNoteLength} characters.", nameof(note));
        ReviewNote = n.Length == 0 ? null : n;
        ReviewedByUserId = byUserId;
        ReviewedAt = now;
        Status = accept ? AbsenceNoticeStatus.Accepted : AbsenceNoticeStatus.NotAccepted;
        Touch();
    }
}
