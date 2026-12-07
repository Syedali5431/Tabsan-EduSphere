using System.Security.Cryptography;
using Tabsan.EduSphere.Domain.Common;

namespace Tabsan.EduSphere.Domain.Achievements;

// Badges and course certificates (awarded by hand or when a course or module is finished, checkable by anyone with the
// award's link), and students' portfolios of their work, reflections and badges.

/// <summary>How a badge is earned.</summary>
public enum BadgeRule
{
    /// <summary>Teachers or admins give it.</summary>
    Manual = 0,
    /// <summary>Every requirement of the course is complete.</summary>
    CourseCompletion = 1,
    /// <summary>One module of the course is complete.</summary>
    ModuleCompletion = 2
}

/// <summary>A badge of a course (or of the whole school when <see cref="OfferingId"/> is null).</summary>
public class Badge : BaseEntity
{
    public const int MaxNameLength = 100, MaxDescriptionLength = 500, MaxCriteriaLength = 1000;
    public static readonly IReadOnlyList<string> Emblems = ["star", "trophy", "medal", "book", "rocket", "heart", "lightbulb", "globe"];

    public Guid? TenantId { get; private set; }
    public Guid? OfferingId { get; private set; }
    public string Name { get; private set; } = default!;
    public string? Description { get; private set; }
    /// <summary>What a student does to earn it (shown on the badge and its verification page).</summary>
    public string? Criteria { get; private set; }
    public string Emblem { get; private set; } = "star";
    /// <summary>"#rrggbb".</summary>
    public string Color { get; private set; } = "#0d6efd";
    public BadgeRule Rule { get; private set; }
    public Guid? ModuleId { get; private set; }
    /// <summary>Students who earn it can download a certificate (PDF).</summary>
    public bool IssuesCertificate { get; private set; }
    public bool IsActive { get; private set; } = true;
    public Guid CreatedByUserId { get; private set; }

    private Badge() { }

    public Badge(Guid? tenantId, Guid? offeringId, Guid createdByUserId)
    {
        TenantId = tenantId;
        OfferingId = offeringId;
        CreatedByUserId = createdByUserId;
    }

    public void Update(string name, string? description, string? criteria, string? emblem, string? color, BadgeRule rule, Guid? moduleId, bool issuesCertificate)
    {
        var n = (name ?? "").Trim();
        if (n.Length == 0) throw new ArgumentException("Enter a name for the badge.", nameof(name));
        if (n.Length > MaxNameLength) throw new ArgumentException($"A badge name has at most {MaxNameLength} characters.", nameof(name));
        var d = Clip(description, MaxDescriptionLength, "description");
        var c = Clip(criteria, MaxCriteriaLength, "criteria");
        if (!Enum.IsDefined(rule)) throw new ArgumentException("Choose how the badge is earned.", nameof(rule));
        if (rule != BadgeRule.Manual && OfferingId is null) throw new ArgumentException("Only a course's badges are earned by finishing it.", nameof(rule));
        if (rule == BadgeRule.ModuleCompletion && moduleId is null) throw new ArgumentException("Choose the module.", nameof(moduleId));
        var e = (emblem ?? "").Trim().ToLowerInvariant();
        var k = (color ?? "").Trim();
        Name = n;
        Description = d;
        Criteria = c;
        Emblem = Emblems.Contains(e) ? e : "star";
        Color = k.Length == 7 && k[0] == '#' && k[1..].All(Uri.IsHexDigit) ? k.ToLowerInvariant() : "#0d6efd";
        Rule = rule;
        ModuleId = rule == BadgeRule.ModuleCompletion ? moduleId : null;
        IssuesCertificate = issuesCertificate;
        Touch();
    }

    /// <summary>No longer given (awards already made stay).</summary>
    public void Retire() { IsActive = false; Touch(); }

    private static string? Clip(string? text, int max, string what)
    {
        var t = string.IsNullOrWhiteSpace(text) ? null : text.Trim();
        if (t is { Length: > 0 } && t.Length > max) throw new ArgumentException($"The {what} has at most {max} characters.", what);
        return t;
    }
}

/// <summary>A badge given to a student. <see cref="BaseEntity.CreatedAt"/> is when.</summary>
public class BadgeAward : BaseEntity
{
    public const int CodeLength = 16;
    public const int MaxNoteLength = 500;

    public Guid BadgeId { get; private set; }
    public Guid UserId { get; private set; }
    /// <summary>Who gave it; null when the course gave it on completion.</summary>
    public Guid? AwardedByUserId { get; private set; }
    public string? Note { get; private set; }
    /// <summary>The private code in the award's verification link.</summary>
    public string VerificationCode { get; private set; } = default!;
    public DateTime? RevokedAt { get; private set; }
    public Guid? RevokedByUserId { get; private set; }

    private BadgeAward() { }

    public BadgeAward(Guid badgeId, Guid userId, Guid? awardedByUserId, string? note, DateTime now)
    {
        var n = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        if (n is { Length: > MaxNoteLength }) throw new ArgumentException($"A note has at most {MaxNoteLength} characters.", nameof(note));
        BadgeId = badgeId;
        UserId = userId;
        AwardedByUserId = awardedByUserId;
        Note = n;
        VerificationCode = NewCode();
        CreatedAt = now;
    }

    public bool IsRevoked => RevokedAt is not null;

    public void Revoke(Guid byUserId, DateTime at)
    {
        if (RevokedAt is not null) return;
        RevokedAt = at;
        RevokedByUserId = byUserId;
        Touch();
    }

    /// <summary>16 letters and digits (no look-alikes), from a cryptographic random source.</summary>
    public static string NewCode()
    {
        const string alphabet = "abcdefghjkmnpqrstuvwxyz23456789";
        return string.Create(CodeLength, 0, (span, _) =>
        {
            for (var i = 0; i < span.Length; i++) span[i] = alphabet[RandomNumberGenerator.GetInt32(alphabet.Length)];
        });
    }
}

/// <summary>Who sees a portfolio.</summary>
public enum PortfolioVisibility
{
    /// <summary>Only its owner.</summary>
    Private = 0,
    /// <summary>The owner and the school's teachers and admins.</summary>
    School = 1,
    /// <summary>Also anyone with its link (a university application, a job).</summary>
    Link = 2
}

/// <summary>A student's portfolio: pieces of work, reflections, badges, files and links, in their own order.</summary>
public class Portfolio : BaseEntity
{
    public const int MaxTitleLength = 150, MaxSummaryLength = 4000;

    public Guid OwnerUserId { get; private set; }
    public Guid? TenantId { get; private set; }
    public string Title { get; private set; } = default!;
    public string? Summary { get; private set; }
    public PortfolioVisibility Visibility { get; private set; }
    /// <summary>The code in its link while <see cref="Visibility"/> is <see cref="PortfolioVisibility.Link"/>.</summary>
    public string? ShareCode { get; private set; }

    private Portfolio() { }

    public Portfolio(Guid ownerUserId, Guid? tenantId, string title, string? summary, DateTime now)
    {
        OwnerUserId = ownerUserId;
        TenantId = tenantId;
        CreatedAt = now;
        Update(title, summary);
    }

    public void Update(string title, string? summary)
    {
        var t = (title ?? "").Trim();
        if (t.Length == 0) throw new ArgumentException("Enter a title for the portfolio.", nameof(title));
        if (t.Length > MaxTitleLength) throw new ArgumentException($"A title has at most {MaxTitleLength} characters.", nameof(title));
        var s = Common.RichText.Clean(summary);
        if (s is { Length: > MaxSummaryLength }) throw new ArgumentException($"The summary has at most {MaxSummaryLength} characters.", nameof(summary));
        Title = t;
        Summary = string.IsNullOrWhiteSpace(Common.RichText.ToPlainText(s)) ? null : s;
        Touch();
    }

    /// <summary>A new link each time it is shared by link again, so an old link stops working.</summary>
    public void SetVisibility(PortfolioVisibility visibility)
    {
        if (!Enum.IsDefined(visibility)) throw new ArgumentException("Choose who sees the portfolio.", nameof(visibility));
        if (visibility == PortfolioVisibility.Link && Visibility != PortfolioVisibility.Link) ShareCode = BadgeAward.NewCode();
        if (visibility != PortfolioVisibility.Link) ShareCode = null;
        Visibility = visibility;
        Touch();
    }
}

public enum PortfolioEntryKind
{
    /// <summary>Text the student writes (what they learned, what they are proud of).</summary>
    Reflection = 0,
    /// <summary>Work they handed in for an assignment.</summary>
    Work = 1,
    Badge = 2,
    /// <summary>A picture or document they upload.</summary>
    File = 3,
    Link = 4
}

public class PortfolioEntry : BaseEntity
{
    public const int MaxTitleLength = 200, MaxBodyLength = 20_000, MaxUrlLength = 1000;

    public Guid PortfolioId { get; private set; }
    public PortfolioEntryKind Kind { get; private set; }
    public string Title { get; private set; } = default!;
    /// <summary>The reflection, or what the student says about the work, badge, file or link (rich text).</summary>
    public string? Body { get; private set; }
    public Guid? SubmissionId { get; private set; }
    public Guid? BadgeAwardId { get; private set; }
    /// <summary>A content-editor upload.</summary>
    public Guid? FileId { get; private set; }
    public string? Url { get; private set; }
    public int Position { get; private set; }

    private PortfolioEntry() { }

    public PortfolioEntry(Guid portfolioId, PortfolioEntryKind kind, string title, string? body, Guid? submissionId, Guid? badgeAwardId, Guid? fileId, string? url,
        int position, DateTime now)
    {
        if (!Enum.IsDefined(kind)) throw new ArgumentException("Choose what to add.", nameof(kind));
        var u = string.IsNullOrWhiteSpace(url) ? null : url.Trim();
        switch (kind)
        {
            case PortfolioEntryKind.Work when submissionId is null: throw new ArgumentException("Choose the work to add.", nameof(submissionId));
            case PortfolioEntryKind.Badge when badgeAwardId is null: throw new ArgumentException("Choose the badge to add.", nameof(badgeAwardId));
            case PortfolioEntryKind.File when fileId is null: throw new ArgumentException("Choose the file to add.", nameof(fileId));
            case PortfolioEntryKind.Link when u is null || !Uri.TryCreate(u, UriKind.Absolute, out var link) || (link.Scheme != "https" && link.Scheme != "http"):
                throw new ArgumentException("Enter a link that starts with https://.", nameof(url));
        }
        if (u is { Length: > MaxUrlLength }) throw new ArgumentException($"A link has at most {MaxUrlLength} characters.", nameof(url));
        PortfolioId = portfolioId;
        Kind = kind;
        SubmissionId = kind == PortfolioEntryKind.Work ? submissionId : null;
        BadgeAwardId = kind == PortfolioEntryKind.Badge ? badgeAwardId : null;
        FileId = kind == PortfolioEntryKind.File ? fileId : null;
        Url = kind == PortfolioEntryKind.Link ? u : null;
        Position = position;
        CreatedAt = now;
        Update(title, body);
        if (kind == PortfolioEntryKind.Reflection && Body is null) throw new ArgumentException("Write the reflection.", nameof(body));
    }

    public void Update(string title, string? body)
    {
        var t = (title ?? "").Trim();
        if (t.Length == 0) throw new ArgumentException("Enter a title.", nameof(title));
        if (t.Length > MaxTitleLength) throw new ArgumentException($"A title has at most {MaxTitleLength} characters.", nameof(title));
        var b = Common.RichText.Clean(body);
        if (b is { Length: > MaxBodyLength }) throw new ArgumentException($"The text has at most {MaxBodyLength} characters.", nameof(body));
        if (Kind == PortfolioEntryKind.Reflection && string.IsNullOrWhiteSpace(Common.RichText.ToPlainText(b))) throw new ArgumentException("Write the reflection.", nameof(body));
        Title = t;
        Body = string.IsNullOrWhiteSpace(Common.RichText.ToPlainText(b)) ? null : b;
        Touch();
    }

    public void MoveTo(int position) { Position = position; Touch(); }
}
