using Tabsan.EduSphere.Domain.Common;

namespace Tabsan.EduSphere.Domain.Lms;

// Course copy and templates: a course's content (modules, pages, assignments, quizzes, files, tools) copied into another
// course offering, e.g. last term's course into this term's, or a department's template into a new class.

/// <summary>Who may start from a template.</summary>
public enum CourseTemplateScope
{
    /// <summary>Teachers and admins of the course's department.</summary>
    Department = 0,
    /// <summary>Every teacher and admin of the school (tenant).</summary>
    Institution = 1
}

/// <summary>A course offering shared as a template: its content is what others copy. The offering stays an ordinary
/// course that its teachers edit with the usual tools.</summary>
public class CourseTemplate : BaseEntity
{
    public const int MaxNameLength = 150;
    public const int MaxDescriptionLength = 1000;

    public Guid OfferingId { get; private set; }
    public string Name { get; private set; } = default!;
    public string? Description { get; private set; }
    public CourseTemplateScope Scope { get; private set; }
    public Guid CreatedByUserId { get; private set; }

    private CourseTemplate() { }

    public CourseTemplate(Guid offeringId, string name, string? description, CourseTemplateScope scope, Guid createdByUserId)
    {
        if (offeringId == Guid.Empty) throw new ArgumentException("Choose the course to share.", nameof(offeringId));
        OfferingId = offeringId;
        CreatedByUserId = createdByUserId;
        Update(name, description, scope);
    }

    public void Update(string name, string? description, CourseTemplateScope scope)
    {
        var n = (name ?? "").Trim();
        if (n.Length == 0) throw new ArgumentException("Enter a name for the template.", nameof(name));
        if (n.Length > MaxNameLength) throw new ArgumentException($"A template name has at most {MaxNameLength} characters.", nameof(name));
        var d = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        if (d is { Length: > MaxDescriptionLength }) throw new ArgumentException($"A description has at most {MaxDescriptionLength} characters.", nameof(description));
        if (!Enum.IsDefined(scope)) throw new ArgumentException("Choose who may use the template.", nameof(scope));
        Name = n;
        Description = d;
        Scope = scope;
        Touch();
    }
}

/// <summary>One copy of a course's content into another offering (kept as the target's copy history).</summary>
public class CourseCopyRun : BaseEntity
{
    public const int MaxSummaryLength = 8000;

    public Guid SourceOfferingId { get; private set; }
    public Guid TargetOfferingId { get; private set; }
    public Guid CopiedByUserId { get; private set; }
    /// <summary>Days added to every copied date (0 = dates kept).</summary>
    public int DateShiftDays { get; private set; }
    /// <summary>True when what was published in the source was published in the copy; otherwise everything arrived hidden.</summary>
    public bool KeptPublishedState { get; private set; }
    /// <summary>What was copied and what was left out (JSON).</summary>
    public string SummaryJson { get; private set; } = "{}";

    private CourseCopyRun() { }

    public CourseCopyRun(Guid sourceOfferingId, Guid targetOfferingId, Guid copiedByUserId, int dateShiftDays, bool keptPublishedState, string summaryJson, DateTime now)
    {
        if (sourceOfferingId == targetOfferingId) throw new ArgumentException("A course cannot be copied into itself.", nameof(targetOfferingId));
        SourceOfferingId = sourceOfferingId;
        TargetOfferingId = targetOfferingId;
        CopiedByUserId = copiedByUserId;
        DateShiftDays = dateShiftDays;
        KeptPublishedState = keptPublishedState;
        SummaryJson = summaryJson.Length > MaxSummaryLength ? summaryJson[..MaxSummaryLength] : summaryJson;
        CreatedAt = now;
    }
}

/// <summary>
/// A course that follows a template: it was copied from the template and receives the template's later changes when they
/// are sent (or when its teacher asks for them). What its teachers changed themselves is kept.
/// </summary>
public class CourseTemplateFollower : BaseEntity
{
    public Guid TemplateOfferingId { get; private set; }
    public Guid OfferingId { get; private set; }
    /// <summary>Days added to the template's dates, as in the first copy.</summary>
    public int DateShiftDays { get; private set; }
    /// <summary>New content arrives published when it is published in the template (as chosen at the first copy).</summary>
    public bool KeepPublished { get; private set; }
    public bool IsFollowing { get; private set; }
    public DateTime? LastSyncedAt { get; private set; }
    public Guid? LastSyncedByUserId { get; private set; }

    private CourseTemplateFollower() { }

    public CourseTemplateFollower(Guid templateOfferingId, Guid offeringId, int dateShiftDays, bool keepPublished, DateTime now)
    {
        if (templateOfferingId == offeringId) throw new ArgumentException("A course cannot follow itself.", nameof(offeringId));
        TemplateOfferingId = templateOfferingId;
        OfferingId = offeringId;
        DateShiftDays = dateShiftDays;
        KeepPublished = keepPublished;
        IsFollowing = true;
        CreatedAt = now;
    }

    /// <summary>Copied again from the template (with these dates): it follows again.</summary>
    public void Follow(int dateShiftDays, bool keepPublished)
    {
        DateShiftDays = dateShiftDays;
        KeepPublished = keepPublished;
        IsFollowing = true;
        Touch();
    }

    public void SetFollowing(bool following)
    {
        IsFollowing = following;
        Touch();
    }

    public void Synced(Guid userId, DateTime now)
    {
        LastSyncedAt = now;
        LastSyncedByUserId = userId;
        Touch();
    }
}

/// <summary>The kinds of content a following course keeps up to date with its template.</summary>
public static class CourseCopyLinkKinds
{
    public const string Module = "module";
    public const string Item = "item";
    public const string Assignment = "assignment";
    public const string Quiz = "quiz";
    public const string Bank = "bank";
}

/// <summary>
/// One piece of a following course's content and the template piece it came from, with fingerprints of both as they were
/// at the last sync: when the template's has changed and the course's has not, the course takes the template's changes.
/// </summary>
public class CourseCopyLink : BaseEntity
{
    public const int MaxKindLength = 20;
    public const int HashLength = 64;

    public Guid FollowerId { get; private set; }
    public string Kind { get; private set; } = default!;
    public Guid SourceId { get; private set; }
    public Guid TargetId { get; private set; }
    public string SourceHash { get; private set; } = "";
    public string TargetHash { get; private set; } = "";

    private CourseCopyLink() { }

    public CourseCopyLink(Guid followerId, string kind, Guid sourceId, Guid targetId, string sourceHash, string targetHash)
    {
        if (string.IsNullOrWhiteSpace(kind) || kind.Length > MaxKindLength) throw new ArgumentException("Unknown kind of content.", nameof(kind));
        FollowerId = followerId;
        Kind = kind;
        SourceId = sourceId;
        TargetId = targetId;
        Synced(sourceHash, targetHash);
    }

    public void Synced(string sourceHash, string targetHash)
    {
        SourceHash = sourceHash.Length > HashLength ? sourceHash[..HashLength] : sourceHash;
        TargetHash = targetHash.Length > HashLength ? targetHash[..HashLength] : targetHash;
        Touch();
    }
}
