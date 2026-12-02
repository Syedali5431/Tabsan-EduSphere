using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Tabsan.EduSphere.Application.Interfaces;
using Tabsan.EduSphere.Domain.Auditing;
using Tabsan.EduSphere.Domain.Community;
using Tabsan.EduSphere.Domain.Interfaces;
using Tabsan.EduSphere.Domain.Notifications;

namespace Tabsan.EduSphere.Application.Community;

/// <summary>
/// Plan M19.7: polls. Teachers ask their classes, admins the school (a campus, a year level or a class; students, parents
/// and/or staff), on their own or under a news post (then for the post's audience).
/// <list type="bullet">
///   <item>Everyone in the audience votes once (one answer, or several when allowed) and may change it until the poll closes
///   — by hand or at its closing time.</item>
///   <item>Voters see the results after voting, after closing, or never (as the author chose); those who manage the poll
///   always do, with who voted for what unless the poll is anonymous.</item>
///   <item>The answers can change until the first vote. Opening a poll tells its audience once.</item>
/// </list>
/// </summary>
public sealed class PollService
{
    private readonly IPollStore _polls;
    private readonly ICommunityStore _community;
    private readonly CommunityService _service;
    private readonly INotificationService? _notifications;
    private readonly IAuditService? _audit;
    private readonly ILogger<PollService> _logger;

    public PollService(IPollStore polls, ICommunityStore community, CommunityService service, INotificationService? notifications = null,
        IAuditService? audit = null, ILogger<PollService>? logger = null)
    {
        _polls = polls;
        _community = community;
        _service = service;
        _notifications = notifications;
        _audit = audit;
        _logger = logger ?? NullLogger<PollService>.Instance;
    }

    public Task<CommunityMember?> MemberAsync(Guid userId, string role, CancellationToken ct = default) => _service.MemberAsync(userId, role, ct);

    /// <summary>Whether the person may vote: someone the poll is for (admins only on staff polls of the school or a campus).</summary>
    public static bool CanVote(SchoolPoll p, CommunityMember m) => CommunityService.InAudience(p, m);

    // ── Reading ──────────────────────────────────────────────────────────────

    /// <summary>The polls the person sees (optionally of one class or one news post): open ones they have not voted in first,
    /// then the other open ones, then closed ones (newest first). Drafts only for those who manage them.</summary>
    public async Task<IReadOnlyList<PollDto>> ListAsync(CommunityMember m, Guid? offeringId, Guid? newsPostId, DateTime now, CancellationToken ct = default)
    {
        var polls = (await _polls.PollsAsync(m.TenantId, ct))
            .Where(p => (p.Status != PollStatus.Draft && CommunityService.Sees(p, m)) || CommunityService.CanManage(p, m))
            .Where(p => offeringId is null || p.CourseOfferingId == offeringId)
            .Where(p => newsPostId is null || p.NewsPostId == newsPostId)
            .ToList();
        var dtos = await ToDtosAsync(polls, m, now, ct);
        return dtos.OrderBy(d => d.TakesVotes && d.CanVote && !d.Voted ? 0 : d.TakesVotes ? 1 : d.Status == "Draft" ? 2 : 3)
            .ThenByDescending(d => d.OpenedAt ?? DateTime.MaxValue).Take(100).ToList();
    }

    /// <summary>The polls the person manages, newest first.</summary>
    public async Task<CommunityResult<IReadOnlyList<PollDto>>> ManageAsync(CommunityMember m, DateTime now, CancellationToken ct = default)
    {
        if (!CommunityService.CanWrite(m)) return CommunityResult<IReadOnlyList<PollDto>>.Forbidden("Only teachers and admins make polls.");
        var polls = (await _polls.PollsAsync(m.TenantId, ct)).Where(p => CommunityService.CanManage(p, m)).OrderByDescending(p => p.CreatedAt).Take(300).ToList();
        IReadOnlyList<PollDto> list = await ToDtosAsync(polls, m, now, ct);
        return CommunityResult<IReadOnlyList<PollDto>>.Success(list);
    }

    public async Task<CommunityResult<PollDto>> GetAsync(CommunityMember m, Guid id, DateTime now, CancellationToken ct = default)
    {
        var p = await _polls.PollAsync(id, ct);
        if (p is null || !Visible(p, m)) return CommunityResult<PollDto>.NotFound("Poll not found.");
        return CommunityResult<PollDto>.Success((await ToDtosAsync([p], m, now, ct))[0]);
    }

    private static bool Visible(SchoolPoll p, CommunityMember m)
        => CommunityService.CanManage(p, m) || (p.Status != PollStatus.Draft && CommunityService.Sees(p, m));

    // ── Voting ───────────────────────────────────────────────────────────────

    public async Task<CommunityResult<PollDto>> VoteAsync(CommunityMember m, Guid id, PollVoteRequest r, DateTime now, CancellationToken ct = default)
    {
        var p = await _polls.PollAsync(id, ct);
        if (p is null || !Visible(p, m)) return CommunityResult<PollDto>.NotFound("Poll not found.");
        if (!CanVote(p, m)) return CommunityResult<PollDto>.Forbidden("This poll is not for you to vote in.");
        if (!p.TakesVotes(now)) return CommunityResult<PollDto>.Conflict("The poll is closed.");
        var options = await _polls.OptionsAsync([id], ct);
        var chosen = (r.OptionIds ?? []).Distinct().ToList();
        if (chosen.Count == 0) return CommunityResult<PollDto>.Invalid("Choose an answer.");
        if (!p.AllowMultiple && chosen.Count > 1) return CommunityResult<PollDto>.Invalid("Choose one answer.");
        if (chosen.Any(o => options.All(x => x.Id != o))) return CommunityResult<PollDto>.Invalid("That answer is not part of the poll.");

        var before = (await _polls.VotesAsync([id], ct)).Where(v => v.UserId == m.UserId).ToList();
        foreach (var old in before.Where(v => !chosen.Contains(v.OptionId))) _polls.Remove(old);
        foreach (var option in chosen.Where(o => before.All(v => v.OptionId != o))) _polls.Add(new PollVote(id, option, m.UserId, now));
        await _polls.SaveChangesAsync(ct);
        return CommunityResult<PollDto>.Success((await ToDtosAsync([p], m, now, ct))[0]);
    }

    // ── Writing ──────────────────────────────────────────────────────────────

    public async Task<CommunityResult<PollDto>> SaveAsync(CommunityMember m, Guid? id, SavePollRequest r, DateTime now, CancellationToken ct = default)
    {
        if (!CommunityService.CanWrite(m)) return CommunityResult<PollDto>.Forbidden("Only teachers and admins make polls.");
        SchoolPoll? p = null;
        IReadOnlyList<PollOption> old = [];
        if (id is { } existing)
        {
            p = await _polls.PollAsync(existing, ct);
            if (p is null) return CommunityResult<PollDto>.NotFound("Poll not found.");
            if (!CommunityService.CanManage(p, m)) return CommunityResult<PollDto>.Forbidden("You cannot change this poll.");
            old = await _polls.OptionsAsync([existing], ct);
        }
        if (!Enum.TryParse<PollResults>(r.Results ?? nameof(PollResults.AfterVoting), true, out var results) || !Enum.IsDefined(results))
            return CommunityResult<PollDto>.Invalid("Choose when people see the results.");
        var answers = (r.Options ?? []).Select(o => (o ?? "").Trim()).Where(o => o.Length > 0).ToList();
        if (answers.Count < SchoolPoll.MinOptions) return CommunityResult<PollDto>.Invalid($"Give at least {SchoolPoll.MinOptions} answers.");
        if (answers.Count > SchoolPoll.MaxOptions) return CommunityResult<PollDto>.Invalid($"A poll has at most {SchoolPoll.MaxOptions} answers.");
        if (answers.Distinct(StringComparer.OrdinalIgnoreCase).Count() != answers.Count) return CommunityResult<PollDto>.Invalid("Two answers are the same.");
        if (r.ClosesAt is { } closes && closes <= now && (r.Open || p?.Status == PollStatus.Open))
            return CommunityResult<PollDto>.Invalid("The closing time has passed: choose a later one or none.");

        NewsPost? post = null;
        if (r.NewsPostId is { } postId)
        {
            post = await _community.NewsPostAsync(postId, ct);
            if (post is null || !CommunityService.CanManage(post, m)) return CommunityResult<PollDto>.Invalid("Choose a news post you can change.");
        }

        List<PollOption> options;
        try
        {
            if (p is null) p = new SchoolPoll(m.UserId, r.Question ?? "", r.Description, r.AllowMultiple, r.Anonymous, results, r.ClosesAt, post?.Id);
            else p.Edit(r.Question ?? "", r.Description, r.AllowMultiple, r.Anonymous, results, r.ClosesAt, post?.Id);
            options = answers.Select((a, i) => new PollOption(p.Id, i + 1, a)).ToList();
            if (post is not null) p.SetAudience(post.TenantId, post.CampusId, post.SemesterId, post.CourseOfferingId, post.Roles);
            else if (await _service.ApplyAudienceAsync(p, m, r.Audience, ct) is { } error) return CommunityResult<PollDto>.Invalid(error);
        }
        catch (ArgumentException ex) { return CommunityResult<PollDto>.Invalid(ex.Message.Split(" (Parameter")[0]); }

        var sameAnswers = old.Count == options.Count && old.OrderBy(o => o.Position).Select(o => o.Text).SequenceEqual(options.Select(o => o.Text));
        if (!sameAnswers)
        {
            if (id is not null && (await _polls.VotesAsync([p.Id], ct)).Count > 0)
                return CommunityResult<PollDto>.Conflict("People have voted, so the answers can no longer change. Close this poll and make a new one.");
            foreach (var o in old) _polls.Remove(o);
            foreach (var o in options) _polls.Add(o);
        }
        var opening = r.Open && p.Status != PollStatus.Open;
        var firstTime = opening && p.OpenedAt is null;
        if (opening)
        {
            try { p.Open(now); }
            catch (InvalidOperationException ex) { return CommunityResult<PollDto>.Invalid(ex.Message); }
        }
        if (id is null) _polls.Add(p);
        await _polls.SaveChangesAsync(ct);
        if (firstTime) await TellAsync(p, ct);
        await AuditAsync(id is null ? "PollCreated" : "PollUpdated", p.Id, m, ct);
        return CommunityResult<PollDto>.Success((await ToDtosAsync([p], m, now, ct))[0], id is null ? 201 : 200);
    }

    public async Task<CommunityResult<PollDto>> OpenAsync(CommunityMember m, Guid id, bool open, DateTime now, CancellationToken ct = default)
    {
        var p = await _polls.PollAsync(id, ct);
        if (p is null || !Visible(p, m)) return CommunityResult<PollDto>.NotFound("Poll not found.");
        if (!CommunityService.CanManage(p, m)) return CommunityResult<PollDto>.Forbidden("You cannot change this poll.");
        var firstTime = open && p.OpenedAt is null;
        try
        {
            if (open) p.Open(now);
            else p.Close(now);
        }
        catch (InvalidOperationException ex) { return CommunityResult<PollDto>.Invalid(ex.Message); }
        await _polls.SaveChangesAsync(ct);
        if (firstTime) await TellAsync(p, ct);
        await AuditAsync(open ? "PollOpened" : "PollClosed", p.Id, m, ct);
        return CommunityResult<PollDto>.Success((await ToDtosAsync([p], m, now, ct))[0]);
    }

    /// <summary>Removes a poll nobody has voted in (a poll with votes is closed instead, to keep the result).</summary>
    public async Task<CommunityResult<bool>> DeleteAsync(CommunityMember m, Guid id, CancellationToken ct = default)
    {
        var p = await _polls.PollAsync(id, ct);
        if (p is null || !Visible(p, m)) return CommunityResult<bool>.NotFound("Poll not found.");
        if (!CommunityService.CanManage(p, m)) return CommunityResult<bool>.Forbidden("You cannot change this poll.");
        if ((await _polls.VotesAsync([id], ct)).Count > 0) return CommunityResult<bool>.Conflict("People have voted: close the poll instead.");
        foreach (var o in await _polls.OptionsAsync([id], ct)) _polls.Remove(o);
        _polls.Remove(p);
        await _polls.SaveChangesAsync(ct);
        await AuditAsync("PollDeleted", id, m, ct);
        return CommunityResult<bool>.Success(true);
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    private async Task<List<PollDto>> ToDtosAsync(IReadOnlyList<SchoolPoll> polls, CommunityMember m, DateTime now, CancellationToken ct)
    {
        if (polls.Count == 0) return [];
        var ids = polls.Select(p => p.Id).ToList();
        var options = await _polls.OptionsAsync(ids, ct);
        var votes = await _polls.VotesAsync(ids, ct);
        var names = await _community.AudienceNamesAsync(polls, ct);
        var manages = polls.Where(p => CommunityService.CanManage(p, m)).ToList();
        var voterNames = await _community.NamesAsync(votes.Where(v => manages.Any(p => p.Id == v.PollId && !p.Anonymous)).Select(v => v.UserId)
            .Append(Guid.Empty).Concat(polls.Select(p => p.AuthorUserId)).Distinct().ToList(), ct);
        var posts = new Dictionary<Guid, string>();
        foreach (var postId in polls.Select(p => p.NewsPostId).OfType<Guid>().Distinct())
            if (await _community.NewsPostAsync(postId, ct) is { } post) posts[postId] = post.Title;

        var list = new List<PollDto>();
        foreach (var p in polls)
        {
            var manage = CommunityService.CanManage(p, m);
            var mine = votes.Where(v => v.PollId == p.Id && v.UserId == m.UserId).Select(v => v.OptionId).ToHashSet();
            var voted = mine.Count > 0;
            var showCounts = manage || p.ShowsResults(voted, now);
            var pollVotes = votes.Where(v => v.PollId == p.Id).ToList();
            var voters = pollVotes.Select(v => v.UserId).Distinct().Count();
            int? audience = null;
            if (manage && p.Status != PollStatus.Draft)
            {
                try { audience = (await _community.PeopleAsync(p, ct)).UserIds(p.Roles).Count; }
                catch (Exception ex) when (ex is not OperationCanceledException) { _logger.LogDebug(ex, "Poll audience count failed."); }
            }
            var optionDtos = options.Where(o => o.PollId == p.Id).OrderBy(o => o.Position).Select(o =>
            {
                var count = pollVotes.Count(v => v.OptionId == o.Id);
                IReadOnlyList<string>? who = manage && !p.Anonymous
                    ? pollVotes.Where(v => v.OptionId == o.Id).Select(v => voterNames.GetValueOrDefault(v.UserId) ?? "").Where(n => n.Length > 0).OrderBy(n => n).ToList()
                    : null;
                return new PollOptionDto(o.Id, o.Text, showCounts ? count : null,
                    showCounts ? (voters == 0 ? 0 : (int)Math.Round(100.0 * count / voters)) : null, mine.Contains(o.Id), who);
            }).ToList();
            list.Add(new PollDto(p.Id, p.Title, p.Description, p.AllowMultiple, p.Anonymous, p.Results.ToString(), p.ClosesAt,
                p.HasClosed(now) ? nameof(PollStatus.Closed) : p.Status.ToString(), p.TakesVotes(now), p.HasClosed(now), p.NewsPostId,
                p.NewsPostId is { } np ? posts.GetValueOrDefault(np) : null, CommunityService.DescribeAudience(p, names),
                voterNames.GetValueOrDefault(p.AuthorUserId) ?? "", optionDtos, voted, showCounts, showCounts ? voters : null, audience,
                CanVote(p, m) && p.Status != PollStatus.Draft, manage, p.OpenedAt));
        }
        return list;
    }

    /// <summary>Tells the poll's audience (everyone but the author) that it is open.</summary>
    private async Task TellAsync(SchoolPoll p, CancellationToken ct)
    {
        if (_notifications is null) return;
        try
        {
            var ids = (await _community.PeopleAsync(p, ct)).UserIds(p.Roles).Where(id => id != p.AuthorUserId).Distinct().ToList();
            if (ids.Count == 0) return;
            var body = p.ClosesAt is { } closes ? $"Voting closes on {closes:d MMM yyyy}." : "A poll for you to vote in.";
            await _notifications.SendSystemAsync($"Poll: {p.Title}", body, NotificationType.SchoolNews, ids, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException) { _logger.LogWarning(ex, "Poll notification failed."); }
    }

    private Task AuditAsync(string action, Guid id, CommunityMember m, CancellationToken ct)
        => _audit is null ? Task.CompletedTask
            : _audit.LogAsync(new AuditLog(action, "Poll", id.ToString(), actorUserId: m.UserId, actorRole: m.Role), ct);
}
