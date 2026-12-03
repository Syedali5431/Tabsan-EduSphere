using Tabsan.EduSphere.Domain.Common;

namespace Tabsan.EduSphere.Domain.Identity;

// Plan M19.14: signing in with a printed QR code, for young students.

/// <summary>
/// A student's code for signing in without a password: a printed card (until it expires or is replaced; in lessons only,
/// unless it works at any time), or a code for right now that works once. Only a hash is kept.
/// </summary>
public class SignInCard : BaseEntity
{
    public Guid UserId { get; private set; }
    /// <summary>SHA-256 of the code (hex, lower case).</summary>
    public string CodeHash { get; private set; } = default!;
    public bool OneTime { get; private set; }
    /// <summary>Works only while a teacher of the student has opened signing in with cards.</summary>
    public bool LessonsOnly { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public Guid IssuedByUserId { get; private set; }
    public DateTime? LastUsedAt { get; private set; }
    public int TimesUsed { get; private set; }
    public DateTime? RevokedAt { get; private set; }

    private SignInCard() { }

    public SignInCard(Guid userId, string codeHash, bool oneTime, bool lessonsOnly, DateTime expiresAt, Guid issuedByUserId)
    {
        UserId = userId;
        CodeHash = codeHash;
        OneTime = oneTime;
        LessonsOnly = lessonsOnly && !oneTime;
        ExpiresAt = expiresAt;
        IssuedByUserId = issuedByUserId;
    }

    public bool IsActive(DateTime now) => RevokedAt is null && ExpiresAt > now && !(OneTime && TimesUsed > 0);

    public void Used(DateTime now)
    {
        LastUsedAt = now;
        TimesUsed++;
        Touch();
    }

    public void Revoke(DateTime now)
    {
        RevokedAt ??= now;
        Touch();
    }
}

/// <summary>A teacher (or admin) lets the students of a course sign in with their cards until a time.</summary>
public class CardSignInWindow : BaseEntity
{
    public Guid CourseOfferingId { get; private set; }
    public Guid OpenedByUserId { get; private set; }
    public DateTime OpenUntil { get; private set; }

    private CardSignInWindow() { }

    public CardSignInWindow(Guid courseOfferingId, Guid openedByUserId, DateTime openUntil)
    {
        CourseOfferingId = courseOfferingId;
        Set(openedByUserId, openUntil);
    }

    public void Set(Guid byUserId, DateTime openUntil)
    {
        OpenedByUserId = byUserId;
        OpenUntil = openUntil;
        Touch();
    }
}
