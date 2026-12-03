using Tabsan.EduSphere.Application.Community;

namespace Tabsan.EduSphere.Web.Models.Portal;

// Plan M19.7: polls.

public sealed class PollsPageModel
{
    public bool IsConnected { get; set; }
    public string? Message { get; set; }
    public bool CanWrite { get; set; }
    /// <summary>"vote" or "manage".</summary>
    public string Tab { get; set; } = "vote";
    public Guid? OfferingId { get; set; }
    public List<PollDto> Polls { get; set; } = [];
    public List<PollDto> Managed { get; set; } = [];
}

public sealed class EditPollPageModel
{
    public bool IsConnected { get; set; }
    public string? Message { get; set; }
    public Guid? Id { get; set; }
    public PollInput Input { get; set; } = new();
    public AudienceOptionsDto? Options { get; set; }
    /// <summary>News posts the person can put the poll under.</summary>
    public List<NewsManageDto> NewsPosts { get; set; } = [];
    public bool HasVotes { get; set; }
}

public sealed class PollInput
{
    public string? Question { get; set; }
    public string? Description { get; set; }
    /// <summary>One answer per line.</summary>
    public string? Answers { get; set; }
    public bool AllowMultiple { get; set; }
    public bool Anonymous { get; set; }
    public string Results { get; set; } = "AfterVoting";
    /// <summary>UTC, ISO 8601 (the page fills it from the local time picked).</summary>
    public string? ClosesAt { get; set; }
    public Guid? NewsPostId { get; set; }
    public AudienceInput Audience { get; set; } = new();

    public IReadOnlyList<string> AnswerList()
        => (Answers ?? "").Replace("\r\n", "\n").Split('\n').Select(a => a.Trim()).Where(a => a.Length > 0).ToList();
}

/// <summary>One poll on a page; votes come back to <see cref="ReturnUrl"/>.</summary>
public sealed record PollCardModel(PollDto Poll, string ReturnUrl);
