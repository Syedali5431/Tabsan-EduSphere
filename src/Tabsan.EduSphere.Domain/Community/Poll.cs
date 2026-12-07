using Tabsan.EduSphere.Domain.Common;

namespace Tabsan.EduSphere.Domain.Community;

// Plan M19.7: polls. A poll is a question with two to ten answers for an audience like news (the whole school, a campus,
// a year level or one class; students, parents and/or staff). A poll for one class is that course's poll; a poll can also
// sit under a news post. Everyone in the audience votes once (and may change their vote until it closes).

public enum PollStatus
{
    Draft = 0,
    Open = 1,
    Closed = 2
}

/// <summary>When voters see how everyone voted. The people who manage the poll always see the results.</summary>
public enum PollResults
{
    /// <summary>As soon as the person has voted.</summary>
    AfterVoting = 0,
    /// <summary>Once the poll has closed.</summary>
    AfterClosing = 1,
    /// <summary>Never (only those who manage the poll).</summary>
    StaffOnly = 2
}

public class SchoolPoll : CommunityItem
{
    public const int MaxDescriptionLength = 2000;
    public const int MinOptions = 2;
    public const int MaxOptions = 10;

    public string? Description { get; private set; }
    public bool AllowMultiple { get; private set; }
    /// <summary>True: nobody (not even the author) sees who voted for what, only the counts.</summary>
    public bool Anonymous { get; private set; }
    public PollResults Results { get; private set; }
    /// <summary>Votes are taken until then (null = until it is closed by hand).</summary>
    public DateTime? ClosesAt { get; private set; }
    /// <summary>The news post the poll is shown under (null = on its own).</summary>
    public Guid? NewsPostId { get; private set; }
    public PollStatus Status { get; private set; }
    public DateTime? OpenedAt { get; private set; }
    public DateTime? ClosedAt { get; private set; }

    private SchoolPoll() { }

    public SchoolPoll(Guid authorUserId, string question, string? description, bool allowMultiple, bool anonymous, PollResults results,
        DateTime? closesAt, Guid? newsPostId)
    {
        AuthorUserId = authorUserId;
        Edit(question, description, allowMultiple, anonymous, results, closesAt, newsPostId);
    }

    public void Edit(string question, string? description, bool allowMultiple, bool anonymous, PollResults results, DateTime? closesAt, Guid? newsPostId)
    {
        if (!Enum.IsDefined(results)) throw new ArgumentException("Choose when people see the results.", nameof(results));
        Title = CleanTitle(question);
        Description = CleanText(description, MaxDescriptionLength, "The description has at most {0:N0} characters.");
        AllowMultiple = allowMultiple;
        Anonymous = anonymous;
        Results = results;
        ClosesAt = closesAt;
        NewsPostId = newsPostId;
        Touch();
    }

    public void Open(DateTime now)
    {
        if (ClosesAt is { } closes && closes <= now) throw new InvalidOperationException("The closing time has passed: choose a later one or none.");
        Status = PollStatus.Open;
        OpenedAt ??= now;
        ClosedAt = null;
        Touch();
    }

    public void Close(DateTime now)
    {
        if (Status == PollStatus.Draft) throw new InvalidOperationException("A draft poll is not open.");
        if (Status == PollStatus.Closed) return;
        Status = PollStatus.Closed;
        ClosedAt = now;
        Touch();
    }

    /// <summary>Votes are taken while the poll is open and its closing time has not passed.</summary>
    public bool TakesVotes(DateTime now) => Status == PollStatus.Open && (ClosesAt is null || now < ClosesAt);

    /// <summary>Closed by hand or by its closing time.</summary>
    public bool HasClosed(DateTime now) => Status == PollStatus.Closed || (Status == PollStatus.Open && ClosesAt is { } c && now >= c);

    /// <summary>Whether a voter (not someone who manages it) sees the counts.</summary>
    public bool ShowsResults(bool voted, DateTime now) => Results switch
    {
        PollResults.AfterVoting => voted || HasClosed(now),
        PollResults.AfterClosing => HasClosed(now),
        _ => false
    };
}

public class PollOption : BaseEntity
{
    public const int MaxTextLength = 200;

    public Guid PollId { get; private set; }
    public int Position { get; private set; }
    public string Text { get; private set; } = default!;

    private PollOption() { }

    public PollOption(Guid pollId, int position, string text)
    {
        var t = (text ?? "").Trim();
        if (t.Length == 0) throw new ArgumentException("An answer cannot be empty.", nameof(text));
        if (t.Length > MaxTextLength) throw new ArgumentException($"An answer has at most {MaxTextLength} characters.", nameof(text));
        PollId = pollId;
        Position = position;
        Text = t;
    }
}

/// <summary>One person's choice (several rows when the poll allows more than one answer).</summary>
public class PollVote : BaseEntity
{
    public Guid PollId { get; private set; }
    public Guid OptionId { get; private set; }
    public Guid UserId { get; private set; }
    public DateTime VotedAt { get; private set; }

    private PollVote() { }

    public PollVote(Guid pollId, Guid optionId, Guid userId, DateTime now)
    {
        PollId = pollId;
        OptionId = optionId;
        UserId = userId;
        VotedAt = now;
    }
}
