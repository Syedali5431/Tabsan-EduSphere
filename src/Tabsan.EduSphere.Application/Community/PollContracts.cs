using Tabsan.EduSphere.Domain.Community;

namespace Tabsan.EduSphere.Application.Community;

// Plan M19.7: polls in news, courses and the app.

/// <param name="Votes">How many chose it (null when the person may not see the results yet).</param>
/// <param name="Voters">Who chose it (only for those who manage a poll that is not anonymous).</param>
public sealed record PollOptionDto(Guid Id, string Text, int? Votes, int? Percent, bool Mine, IReadOnlyList<string>? Voters);

public sealed record PollDto(
    Guid Id,
    string Question,
    string? Description,
    bool AllowMultiple,
    bool Anonymous,
    string Results,
    DateTime? ClosesAt,
    string Status,
    bool TakesVotes,
    bool HasClosed,
    Guid? NewsPostId,
    string? NewsTitle,
    AudienceDto Audience,
    string AuthorName,
    IReadOnlyList<PollOptionDto> Options,
    bool Voted,
    bool ShowsResults,
    int? Voters,
    int? AudienceSize,
    bool CanVote,
    bool CanManage,
    DateTime? OpenedAt);

/// <param name="Options">The answers in order (2–10).</param>
/// <param name="Results">"AfterVoting", "AfterClosing" or "StaffOnly".</param>
/// <param name="NewsPostId">Show it under this news post (its audience is then the post's).</param>
/// <param name="Open">True opens it for voting (and tells the audience the first time).</param>
public sealed record SavePollRequest(string? Question, string? Description, IReadOnlyList<string>? Options, bool AllowMultiple, bool Anonymous,
    string? Results, DateTime? ClosesAt, Guid? NewsPostId, AudienceRequest? Audience, bool Open);

public sealed record PollVoteRequest(IReadOnlyList<Guid>? OptionIds);

/// <summary>Polls in the database. Reads by id are tracked.</summary>
public interface IPollStore
{
    /// <summary>Polls of a school (and every-school polls); null = every poll.</summary>
    Task<IReadOnlyList<SchoolPoll>> PollsAsync(Guid? tenantId, CancellationToken ct = default);
    Task<SchoolPoll?> PollAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<PollOption>> OptionsAsync(IReadOnlyCollection<Guid> pollIds, CancellationToken ct = default);
    Task<IReadOnlyList<PollVote>> VotesAsync(IReadOnlyCollection<Guid> pollIds, CancellationToken ct = default);
    void Add(object entity);
    void Remove(object entity);
    Task SaveChangesAsync(CancellationToken ct = default);
}
