using Tabsan.EduSphere.Application.Community;
using Tabsan.EduSphere.Domain.Community;

namespace Tabsan.EduSphere.UnitTests;

/// <summary>
/// Polls (Plan M19.7): teachers ask their own classes and admins the school; only the audience votes (once, changing it until
/// the poll closes); results after voting, after closing or for staff only; names only when not anonymous; answers fixed once
/// votes come in; a poll under a news post has the post's audience; opening tells the audience once.
/// </summary>
public partial class CommunityTests
{
    private sealed class Polls : IPollStore
    {
        public readonly List<SchoolPoll> All = [];
        public readonly List<PollOption> Options = [];
        public readonly List<PollVote> Votes = [];

        public Task<IReadOnlyList<SchoolPoll>> PollsAsync(Guid? tenantId, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<SchoolPoll>>(All.ToList());
        public Task<SchoolPoll?> PollAsync(Guid id, CancellationToken ct = default) => Task.FromResult(All.FirstOrDefault(p => p.Id == id));
        public Task<IReadOnlyList<PollOption>> OptionsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<PollOption>>(Options.Where(o => ids.Contains(o.PollId)).ToList());
        public Task<IReadOnlyList<PollVote>> VotesAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<PollVote>>(Votes.Where(v => ids.Contains(v.PollId)).ToList());
        public void Add(object entity)
        {
            switch (entity)
            {
                case SchoolPoll p: All.Add(p); break;
                case PollOption o: Options.Add(o); break;
                case PollVote v: Votes.Add(v); break;
            }
        }
        public void Remove(object entity)
        {
            switch (entity)
            {
                case SchoolPoll p: All.Remove(p); break;
                case PollOption o: Options.Remove(o); break;
                case PollVote v: Votes.Remove(v); break;
            }
        }
        public Task SaveChangesAsync(CancellationToken ct = default) => Task.CompletedTask;
    }

    private static (Polls Polls, Store Store, Notifications Sent, PollService Service) PollWorld()
    {
        var (store, sent, community) = World();
        var polls = new Polls();
        return (polls, store, sent, new PollService(polls, store, community, sent));
    }

    private static SavePollRequest Ask(string question, AudienceRequest audience, string results = "AfterVoting", bool multiple = false, bool anonymous = false,
        bool open = true, DateTime? closes = null, Guid? news = null, params string[] answers)
        => new(question, null, answers.Length > 0 ? answers : ["Monday", "Wednesday", "Friday"], multiple, anonymous, results, closes, news, audience, open);

    private static Guid Option(PollDto poll, string text) => poll.Options.Single(o => o.Text == text).Id;

    [Fact]
    public async Task Teacher_asks_own_class_and_only_its_students_and_parents_vote()
    {
        var (_, _, sent, polls) = PollWorld();
        Assert.Equal("Teachers write to their own classes: choose one of your classes.",
            (await polls.SaveAsync(Teacher(), null, Ask("Test day?", To(Gulberg)), Now)).Error);
        Assert.Equal(403, (await polls.SaveAsync(Ali(), null, Ask("Test day?", To(offering: Maths7)), Now)).Status);

        var created = await polls.SaveAsync(Teacher(), null, Ask("Which day for the test?", To(offering: Maths7, roles: ["Students", "Parents"])), Now);
        Assert.Equal(201, created.Status);
        var poll = created.Value!;
        Assert.Equal("MTH07 — Mathematics", poll.Audience.CourseName);
        var told = Assert.Single(sent.Sent);
        Assert.Equal("Poll: Which day for the test?", told.Title);
        Assert.Contains(AliId, told.To);
        Assert.DoesNotContain(TeacherId, told.To);

        Assert.Single(await polls.ListAsync(Ali(), Maths7, null, Now));
        Assert.Empty(await polls.ListAsync(Sara(), null, null, Now));
        Assert.Equal(404, (await polls.VoteAsync(Sara(), poll.Id, new([Option(poll, "Friday")]), Now)).Status);

        var voted = await polls.VoteAsync(Ali(), poll.Id, new([Option(poll, "Friday")]), Now);
        Assert.True(voted.Ok);
        Assert.True(voted.Value!.Voted);
        Assert.Equal(1, voted.Value.Options.Single(o => o.Text == "Friday").Votes);
        Assert.Equal(100, voted.Value.Options.Single(o => o.Text == "Friday").Percent);
        Assert.True(voted.Value.Options.Single(o => o.Text == "Friday").Mine);
        Assert.True((await polls.VoteAsync(Dad(), poll.Id, new([Option(poll, "Monday")]), Now)).Ok);
    }

    [Fact]
    public async Task One_vote_per_person_changeable_until_it_closes()
    {
        var (store, _, _, polls) = PollWorld();
        var poll = (await polls.SaveAsync(Admin(), null, Ask("Sports day theme?", To(), closes: Now.AddDays(2), answers: ["Olympics", "Superheroes"]), Now)).Value!;
        Assert.Equal("Choose one answer.", (await polls.VoteAsync(Ali(), poll.Id, new([Option(poll, "Olympics"), Option(poll, "Superheroes")]), Now)).Error);
        Assert.Equal("Choose an answer.", (await polls.VoteAsync(Ali(), poll.Id, new([]), Now)).Error);
        Assert.Equal("That answer is not part of the poll.", (await polls.VoteAsync(Ali(), poll.Id, new([Guid.NewGuid()]), Now)).Error);

        await polls.VoteAsync(Ali(), poll.Id, new([Option(poll, "Olympics")]), Now);
        var changed = (await polls.VoteAsync(Ali(), poll.Id, new([Option(poll, "Superheroes")]), Now.AddHours(1))).Value!;
        Assert.Equal(0, changed.Options.Single(o => o.Text == "Olympics").Votes);
        Assert.Equal(1, changed.Options.Single(o => o.Text == "Superheroes").Votes);
        Assert.Equal(1, changed.Voters);

        Assert.Equal(409, (await polls.VoteAsync(Ali(), poll.Id, new([Option(poll, "Olympics")]), Now.AddDays(2))).Status);
        Assert.Equal("Closed", (await polls.GetAsync(Ali(), poll.Id, Now.AddDays(3))).Value!.Status);

        // Staff are asked too: the admin and the teacher vote. In a poll for students and parents they do not.
        Assert.True((await polls.VoteAsync(Admin(), poll.Id, new([Option(poll, "Olympics")]), Now)).Ok);
        Assert.True((await polls.VoteAsync(Teacher(), poll.Id, new([Option(poll, "Olympics")]), Now)).Ok);
        var families = (await polls.SaveAsync(Admin(), null, Ask("Lunch menu?", To(roles: ["Students", "Parents"]), answers: ["Rice", "Pasta"]), Now)).Value!;
        Assert.Equal(403, (await polls.VoteAsync(Admin(), families.Id, new([Option(families, "Rice")]), Now)).Status);
        Assert.Equal(404, (await polls.VoteAsync(Teacher(), families.Id, new([Option(families, "Rice")]), Now)).Status);
    }

    [Fact]
    public async Task Results_shown_as_chosen_and_names_only_when_not_anonymous()
    {
        var (_, _, _, polls) = PollWorld();
        var later = (await polls.SaveAsync(Admin(), null, Ask("Uniform change?", To(), results: "AfterClosing", answers: ["Yes", "No"]), Now)).Value!;
        var mine = (await polls.VoteAsync(Mum(), later.Id, new([Option(later, "Yes")]), Now)).Value!;
        Assert.False(mine.ShowsResults);
        Assert.All(mine.Options, o => Assert.Null(o.Votes));
        Assert.True(mine.Options.Single(o => o.Text == "Yes").Mine, "the voter still sees their own choice");
        var admin = (await polls.GetAsync(Admin(), later.Id, Now)).Value!;
        Assert.Equal(1, admin.Options.Single(o => o.Text == "Yes").Votes);
        Assert.Equal(["Mrs Raza"], admin.Options.Single(o => o.Text == "Yes").Voters);
        await polls.OpenAsync(Admin(), later.Id, false, Now.AddHours(1));
        Assert.True((await polls.GetAsync(Mum(), later.Id, Now.AddHours(2))).Value!.ShowsResults);

        var staffOnly = (await polls.SaveAsync(Admin(), null, Ask("Rate the canteen", To(), results: "StaffOnly", anonymous: true, multiple: true,
            answers: ["Food", "Prices", "Queues"]), Now)).Value!;
        var both = (await polls.VoteAsync(Dad(), staffOnly.Id, new([Option(staffOnly, "Food"), Option(staffOnly, "Queues")]), Now)).Value!;
        Assert.False(both.ShowsResults);
        var counts = (await polls.GetAsync(Admin(), staffOnly.Id, Now)).Value!;
        Assert.Equal(1, counts.Options.Single(o => o.Text == "Queues").Votes);
        Assert.All(counts.Options, o => Assert.Null(o.Voters));
    }

    [Fact]
    public async Task Answers_fixed_once_voted_and_checked_when_saved()
    {
        var (_, _, _, polls) = PollWorld();
        Assert.Equal("Give at least 2 answers.", (await polls.SaveAsync(Admin(), null, Ask("One?", To(), answers: ["Only"]), Now)).Error);
        Assert.Equal("Two answers are the same.", (await polls.SaveAsync(Admin(), null, Ask("Same?", To(), answers: ["Yes", "yes"]), Now)).Error);
        Assert.Equal("Choose when people see the results.", (await polls.SaveAsync(Admin(), null, Ask("When?", To(), results: "Sometimes"), Now)).Error);
        Assert.Equal("The closing time has passed: choose a later one or none.", (await polls.SaveAsync(Admin(), null, Ask("Late?", To(), closes: Now.AddHours(-1)), Now)).Error);

        var draft = (await polls.SaveAsync(Admin(), null, Ask("Trip destination?", To(), open: false), Now)).Value!;
        Assert.Equal("Draft", draft.Status);
        Assert.Empty(await polls.ListAsync(Ali(), null, null, Now));
        Assert.Equal(404, (await polls.VoteAsync(Ali(), draft.Id, new([draft.Options[0].Id]), Now)).Status);

        var open = (await polls.SaveAsync(Admin(), draft.Id, Ask("Trip destination?", To(), answers: ["Zoo", "Museum"]), Now)).Value!;
        await polls.VoteAsync(Ali(), open.Id, new([Option(open, "Zoo")]), Now);
        Assert.Equal(409, (await polls.SaveAsync(Admin(), open.Id, Ask("Trip destination?", To(), answers: ["Zoo", "Park"]), Now)).Status);
        Assert.True((await polls.SaveAsync(Admin(), open.Id, Ask("Trip destination? (pick one)", To(), answers: ["Zoo", "Museum"]), Now)).Ok,
            "the question can still change");
        Assert.Equal(409, (await polls.DeleteAsync(Admin(), open.Id)).Status);
        Assert.Equal(403, (await polls.SaveAsync(Teacher(), open.Id, Ask("Mine now", To(offering: Maths7)), Now)).Status);
    }

    [Fact]
    public async Task Poll_under_news_post_takes_its_audience_and_is_listed_with_it()
    {
        var (_, store, sent, polls) = PollWorld();
        var community = new CommunityService(store, sent);
        var post = (await community.SaveNewsAsync(Admin(), null, News("Sports day", To(Gulberg, roles: ["Parents"])), Now)).Value!;
        var poll = (await polls.SaveAsync(Admin(), null, Ask("Will you come?", To(), news: post.Id, answers: ["Yes", "No", "Maybe"]), Now)).Value!;
        Assert.Equal(Gulberg, poll.Audience.CampusId);
        Assert.Equal(["Parents"], poll.Audience.Roles);
        Assert.Equal("Sports day", poll.NewsTitle);
        Assert.Single(await polls.ListAsync(Dad(), null, post.Id, Now));
        Assert.Empty(await polls.ListAsync(Ali(), null, post.Id, Now));
        Assert.Equal("Choose a news post you can change.", (await polls.SaveAsync(Teacher(), null, Ask("Mine?", To(offering: Maths7), news: post.Id), Now)).Error);

        // Opening again after closing does not tell the audience a second time.
        var before = sent.Sent.Count;
        await polls.OpenAsync(Admin(), poll.Id, false, Now);
        await polls.OpenAsync(Admin(), poll.Id, true, Now);
        Assert.Equal(before, sent.Sent.Count);
    }
}
