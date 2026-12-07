using Tabsan.EduSphere.Domain.Notifications;

namespace Tabsan.EduSphere.Application.Notifications;

// Plan M19.6: email summaries ("digests") of the notifications a person has not read.

/// <summary>Settings under "EmailDigest".</summary>
public sealed class EmailDigestOptions
{
    public const string SectionName = "EmailDigest";

    /// <summary>False: nobody can turn the summary on and none are sent.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>The portal's address used for links in the email (for example https://school.example.com). Empty: taken from NotificationEmail:PortalUrl.</summary>
    public string PortalBaseUrl { get; set; } = string.Empty;

    /// <summary>At most this many notifications are listed; the rest are counted.</summary>
    public int MaxItems { get; set; } = 40;

    /// <summary>The key that signs the "stop these emails" link. Empty: the sign-in key is used.</summary>
    public string SigningKey { get; set; } = string.Empty;

    /// <summary>"Send me one now" can be used once in this many minutes.</summary>
    public int SendNowMinutes { get; set; } = 10;
}

public sealed record DigestPerson(Guid UserId, string? Email, string Name, bool IsActive);

public sealed record DigestItem(Guid Id, string Title, string Body, NotificationType Type, DateTime CreatedAt);

public sealed record EmailDigestDto(
    bool Available,
    string Frequency,
    int WeeklyDay,
    int LocalHour,
    string TimeZoneId,
    bool AlsoSingleEmails,
    DateTime? NextDueAt,
    DateTime? LastSentAt,
    int LastSentCount,
    string? LastError,
    bool HasEmail,
    string? EmailHint,
    int Waiting);

public sealed record EmailDigestSaveRequest(string Frequency, int WeeklyDay, int LocalHour, string? TimeZoneId, bool AlsoSingleEmails);

public sealed record EmailDigestPreview(string Subject, string Html, int Count);

/// <summary>Email summaries in the database. Reads of settings are tracked.</summary>
public interface IEmailDigestStore
{
    Task<EmailDigestSetting?> GetAsync(Guid userId, CancellationToken ct = default);
    /// <summary>Summaries that are due, oldest first.</summary>
    Task<List<EmailDigestSetting>> DueAsync(DateTime now, int take, CancellationToken ct = default);
    Task<DigestPerson?> PersonAsync(Guid userId, CancellationToken ct = default);
    /// <summary>The person's active notifications received after <paramref name="after"/> and up to <paramref name="upTo"/> that are still unread, newest first.</summary>
    Task<List<DigestItem>> UnreadAsync(Guid userId, DateTime after, DateTime upTo, int take, CancellationToken ct = default);
    Task<int> CountUnreadAsync(Guid userId, DateTime after, DateTime upTo, CancellationToken ct = default);
    /// <summary>Of these people, those whose summary replaces single notification emails.</summary>
    Task<IReadOnlySet<Guid>> ReplacingSingleEmailsAsync(IReadOnlyCollection<Guid> userIds, CancellationToken ct = default);
    void Add(EmailDigestSetting setting);
    Task SaveAsync(CancellationToken ct = default);
}
