using Tabsan.EduSphere.Domain.Common;

namespace Tabsan.EduSphere.Domain.AiChat;

// Plan M19.8: where students may use the AI assistant, and a log of every use of AI.

/// <summary>What a rule is about: the whole course, or one of its assignments, quizzes or activities.</summary>
public enum AiPlaceKind
{
    Course = 0,
    Assignment = 1,
    Quiz = 2,
    Activity = 3
}

/// <summary>
/// A teacher's choice about the AI assistant for students. No rule for a course = allowed; no rule for an item = as in its
/// course. Teachers and admins are never limited by these rules.
/// </summary>
public class AiRule : BaseEntity
{
    public Guid CourseOfferingId { get; private set; }
    public AiPlaceKind Kind { get; private set; }
    /// <summary>The assignment, quiz or activity; the course offering itself for a course rule.</summary>
    public Guid TargetId { get; private set; }
    public bool Allowed { get; private set; }
    public Guid SetByUserId { get; private set; }

    private AiRule() { }

    public AiRule(Guid courseOfferingId, AiPlaceKind kind, Guid targetId, bool allowed, Guid setByUserId)
    {
        if (!Enum.IsDefined(kind)) throw new ArgumentException("Choose what the rule is for.", nameof(kind));
        CourseOfferingId = courseOfferingId;
        Kind = kind;
        TargetId = kind == AiPlaceKind.Course ? courseOfferingId : targetId;
        Allowed = allowed;
        SetByUserId = setByUserId;
    }

    public void Set(bool allowed, Guid byUserId)
    {
        if (Allowed == allowed) return;
        Allowed = allowed;
        SetByUserId = byUserId;
        Touch();
    }

    /// <summary>Whether students may use the assistant at an item (or, with kind Course, in the course).</summary>
    public static bool IsAllowed(IEnumerable<AiRule> courseRules, AiPlaceKind kind, Guid targetId)
    {
        var rules = courseRules as IReadOnlyCollection<AiRule> ?? courseRules.ToList();
        if (kind != AiPlaceKind.Course && rules.FirstOrDefault(r => r.Kind == kind && r.TargetId == targetId) is { } own) return own.Allowed;
        return rules.FirstOrDefault(r => r.Kind == AiPlaceKind.Course)?.Allowed ?? true;
    }
}

public enum AiFeature
{
    Assistant = 0,
    QuizQuestions = 1,
    Rubric = 2,
    LessonPlan = 3,
    Rewrite = 4
}

public enum AiOutcome
{
    Answered = 0,
    /// <summary>A student asked where the assistant is off; nothing reached the AI.</summary>
    Refused = 1,
    /// <summary>The AI gave no usable answer.</summary>
    Failed = 2
}

/// <summary>One use of AI: who, what, where, when and how it went — never what was written or answered.</summary>
public class AiUse : BaseEntity
{
    public Guid UserId { get; private set; }
    public string Role { get; private set; } = "";
    public Guid? TenantId { get; private set; }
    /// <summary>The course's department, else the person's (limits which admins see the entry).</summary>
    public Guid? DepartmentId { get; private set; }
    public AiFeature Feature { get; private set; }
    public AiOutcome Outcome { get; private set; }
    public Guid? CourseOfferingId { get; private set; }
    public AiPlaceKind? Kind { get; private set; }
    public Guid? TargetId { get; private set; }
    public int Tokens { get; private set; }
    public DateTime At { get; private set; }

    private AiUse() { }

    public AiUse(Guid userId, string role, Guid? tenantId, Guid? departmentId, AiFeature feature, AiOutcome outcome, Guid? courseOfferingId,
        AiPlaceKind? kind, Guid? targetId, int tokens, DateTime at)
    {
        UserId = userId;
        Role = role.Length <= 32 ? role : role[..32];
        TenantId = tenantId;
        DepartmentId = departmentId;
        Feature = feature;
        Outcome = outcome;
        CourseOfferingId = courseOfferingId;
        Kind = kind;
        TargetId = targetId;
        Tokens = Math.Max(0, tokens);
        At = at;
    }
}
