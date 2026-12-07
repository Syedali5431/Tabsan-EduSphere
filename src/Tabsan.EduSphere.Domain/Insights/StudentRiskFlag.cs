using Tabsan.EduSphere.Domain.Common;

namespace Tabsan.EduSphere.Domain.Insights;

/// <summary>How likely a student is to fail or drop out of a course, from their attendance, work, marks and activity.</summary>
public enum RiskLevel
{
    Low = 0,
    Medium = 1,
    High = 2
}

/// <summary>
/// The latest risk check of one student in one course. It remembers whether the teacher was told (so they are told once
/// when a student becomes high risk) and whether someone followed the student up (which stands until the risk rises).
/// </summary>
public class StudentRiskFlag : BaseEntity
{
    public const int MaxNoteLength = 500;
    public const int MaxReasonsLength = 4000;

    public Guid OfferingId { get; private set; }
    public Guid StudentProfileId { get; private set; }
    public RiskLevel Level { get; private set; }
    public int Score { get; private set; }
    /// <summary>The reasons of the latest check, as JSON.</summary>
    public string ReasonsJson { get; private set; } = "[]";
    public DateTime EvaluatedAt { get; private set; }
    /// <summary>When the student last went from low risk to medium or high (null while low).</summary>
    public DateTime? FlaggedAt { get; private set; }
    /// <summary>The highest level the teacher was told about since the student was last low risk.</summary>
    public RiskLevel NotifiedLevel { get; private set; }
    public DateTime? AcknowledgedAt { get; private set; }
    public Guid? AcknowledgedByUserId { get; private set; }
    public RiskLevel? AcknowledgedLevel { get; private set; }
    public string? AcknowledgedNote { get; private set; }

    private StudentRiskFlag() { }

    public StudentRiskFlag(Guid offeringId, Guid studentProfileId)
    {
        OfferingId = offeringId;
        StudentProfileId = studentProfileId;
    }

    /// <summary>
    /// Keeps a new check. A follow-up stands until the risk rises above the level it was made at; going back to low risk
    /// ends the episode. Returns true when the teacher should now be told (newly high risk and not yet told or followed up).
    /// </summary>
    public bool Record(RiskLevel level, int score, string reasonsJson, DateTime now)
    {
        if (level == RiskLevel.Low)
        {
            FlaggedAt = null;
            NotifiedLevel = RiskLevel.Low;
            ClearAcknowledgement();
        }
        else
        {
            FlaggedAt ??= now;
            if (AcknowledgedLevel is { } acknowledged && level > acknowledged) ClearAcknowledgement();
        }
        Level = level;
        Score = Math.Clamp(score, 0, 100);
        ReasonsJson = reasonsJson.Length <= MaxReasonsLength ? reasonsJson : "[]";
        EvaluatedAt = now;
        Touch();
        return level == RiskLevel.High && NotifiedLevel < RiskLevel.High && AcknowledgedAt is null;
    }

    public void MarkNotified() { if (Level > NotifiedLevel) NotifiedLevel = Level; Touch(); }

    /// <summary>Someone has followed the student up (spoken to them, contacted the family, made a plan).</summary>
    public void Acknowledge(Guid userId, string? note, DateTime now)
    {
        if (Level == RiskLevel.Low) throw new InvalidOperationException("This student is not at risk in this course.");
        var n = (note ?? "").Trim();
        if (n.Length > MaxNoteLength) throw new ArgumentException($"Keep the note to {MaxNoteLength} characters.", nameof(note));
        AcknowledgedAt = now;
        AcknowledgedByUserId = userId;
        AcknowledgedLevel = Level;
        AcknowledgedNote = n.Length == 0 ? null : n;
        if (Level > NotifiedLevel) NotifiedLevel = Level;
        Touch();
    }

    private void ClearAcknowledgement()
    {
        AcknowledgedAt = null;
        AcknowledgedByUserId = null;
        AcknowledgedLevel = null;
        AcknowledgedNote = null;
    }
}
