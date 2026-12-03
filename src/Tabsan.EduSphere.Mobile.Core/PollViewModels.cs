using System.Collections.ObjectModel;

namespace Tabsan.EduSphere.Mobile.Core;

// Plan M19.7: polls in the app — the school's, a course's, or the ones under a news post.

public sealed class PollOptionItem
{
    public Guid Id { get; set; }
    public string Text { get; set; } = "";
    public int? Votes { get; set; }
    public int? Percent { get; set; }
    public bool Mine { get; set; }
}

public sealed class PollAudienceItem
{
    public string? CampusName { get; set; }
    public string? CourseName { get; set; }
}

public sealed class PollItem
{
    public Guid Id { get; set; }
    public string Question { get; set; } = "";
    public string? Description { get; set; }
    public bool AllowMultiple { get; set; }
    public bool Anonymous { get; set; }
    public string Results { get; set; } = "AfterVoting";
    public DateTime? ClosesAt { get; set; }
    public string Status { get; set; } = "";
    public bool TakesVotes { get; set; }
    public bool HasClosed { get; set; }
    public string? NewsTitle { get; set; }
    public PollAudienceItem Audience { get; set; } = new();
    public string AuthorName { get; set; } = "";
    public List<PollOptionItem> Options { get; set; } = [];
    public bool Voted { get; set; }
    public bool ShowsResults { get; set; }
    public int? Voters { get; set; }
    public bool CanVote { get; set; }

    /// <summary>Waiting for the person's vote.</summary>
    public bool Waiting => CanVote && TakesVotes && !Voted;

    /// <summary>"Mathematics (Class 9) · closes Fri 4 Dec, 17:00" and the like.</summary>
    public string Line
    {
        get
        {
            var parts = new List<string>();
            if (!string.IsNullOrWhiteSpace(Audience.CourseName)) parts.Add(Audience.CourseName!);
            else if (!string.IsNullOrWhiteSpace(NewsTitle)) parts.Add(NewsTitle!);
            else parts.Add(AppText.Get("WholeSchool"));
            if (HasClosed) parts.Add(AppText.Get("PollClosed"));
            else if (ClosesAt is { } c) parts.Add(string.Format(AppText.Get("PollCloses"), DateTime.SpecifyKind(c, DateTimeKind.Utc).ToLocalTime().ToString("ddd d MMM, HH:mm")));
            if (AllowMultiple) parts.Add(AppText.Get("ChooseOneOrMore"));
            if (Anonymous) parts.Add(AppText.Get("Anonymous"));
            return string.Join(" · ", parts);
        }
    }

    /// <summary>Why the counts are not shown, when they are not.</summary>
    public string? HiddenResultsText => ShowsResults ? null : Results switch
    {
        "AfterClosing" => AppText.Get("ResultsWhenClosed"),
        "StaffOnly" => AppText.Get("ResultsStaffOnly"),
        _ => CanVote ? AppText.Get("VoteToSeeResults") : null
    };
}

/// <summary>Polls for the person: all of them, one course's, or one news post's. Waiting ones first.</summary>
public sealed class PollsViewModel : PageViewModel
{
    private readonly EduSphereClient _client;

    public PollsViewModel(EduSphereClient client, Guid? offeringId = null, Guid? newsPostId = null)
    {
        _client = client;
        OfferingId = offeringId;
        NewsPostId = newsPostId;
        LoadCommand = new AsyncCommand(LoadAsync);
    }

    public Guid? OfferingId { get; }
    public Guid? NewsPostId { get; }
    public ObservableCollection<PollItem> Items { get; } = [];
    public AsyncCommand LoadCommand { get; }

    public Task LoadAsync() => RunAsync(async () =>
    {
        var polls = await _client.GetPollsAsync(OfferingId, NewsPostId);
        Items.Clear();
        foreach (var p in polls.Where(p => p.Status != "Draft").OrderByDescending(p => p.Waiting).ThenByDescending(p => p.TakesVotes)) Items.Add(p);
        OnPropertyChanged(nameof(Items));
    });

    /// <summary>Checks the choice and votes; returns the poll as it is now (null when nothing was sent).</summary>
    public async Task<PollItem?> VoteAsync(PollItem poll, IReadOnlyCollection<Guid> chosen)
    {
        if (chosen.Count == 0) { Error = AppText.Get("ChooseAnAnswer"); return null; }
        if (!poll.AllowMultiple && chosen.Count > 1) { Error = AppText.Get("ChooseOneAnswer"); return null; }
        PollItem? saved = null;
        if (!await RunAsync(async () => saved = await _client.VotePollAsync(poll.Id, chosen))) return null;
        if (saved is null) return null;
        var i = Items.IndexOf(poll);
        if (i >= 0) Items[i] = saved;
        Notice = AppText.Get("ThanksForVoting");
        return saved;
    }
}
