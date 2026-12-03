using System.Globalization;
using Microsoft.Extensions.Logging;
using Tabsan.EduSphere.Application.Community;
using Tabsan.EduSphere.Application.Interfaces;
using Tabsan.EduSphere.Domain.Notifications;
using Tabsan.EduSphere.Domain.Sports;

namespace Tabsan.EduSphere.Application.Sports;

/// <summary>
/// Plan M19.12 — sports teams and other activity groups. Admins make teams and name their coaches; coaches keep the members,
/// fixtures and results. Everybody in the school sees the teams, matches and results; who is in a team, its training and its notes
/// are for the team's families, coaches and admins. Choosing a sport is in SportsService.Choices.cs.
/// </summary>
public sealed partial class SportsService(ISportsStore store, ICommunityStore community, INotificationService? notifications = null, ILogger<SportsService>? logger = null)
{
    public const int MaxMembers = 200;

    public Task<CommunityMember?> MemberAsync(Guid userId, string role, CancellationToken ct = default) => community.MemberAsync(userId, role, ct);

    // ── Who may do what ──────────────────────────────────────────────────────

    private static bool InSchool(Guid? tenantId, CommunityMember m) => m.TenantId is null ? m.IsSuperAdmin : tenantId == m.TenantId;

    private static bool Manages(Guid? tenantId, Guid? campusId, CommunityMember m)
        => InSchool(tenantId, m) && (m.IsSuperAdmin || (m.IsAdmin && (m.AdminCampuses is null || (campusId is { } c && m.AdminCampuses.Contains(c)))));

    private static bool Manages(Team t, CommunityMember m) => Manages(t.TenantId, t.CampusId, m);
    private static bool Coaches(Team t, CommunityMember m) => Manages(t, m) || (m.IsFaculty && t.IsCoach(m.UserId) && InSchool(t.TenantId, m));

    /// <summary>The student themself, or a parent's children.</summary>
    private async Task<IReadOnlyDictionary<Guid, string>> OwnStudentsAsync(CommunityMember m, CancellationToken ct)
    {
        if (m.IsParent) return m.Children.ToDictionary(c => c.StudentProfileId, c => c.Name);
        return m.IsStudent && await store.StudentOfUserAsync(m.UserId, ct) is { } own ? new Dictionary<Guid, string> { [own] = m.Name } : new Dictionary<Guid, string>();
    }

    private static bool Sees(Team t, CommunityMember m, bool insider)
        => InSchool(t.TenantId, m) && (insider || Coaches(t, m) || (t.IsActive && (t.CampusId is null || m.Campuses.Count == 0 || m.Campuses.Contains(t.CampusId.Value))));

    private static bool ForEveryone(Fixture f) => f.Kind == FixtureKind.Match;

    // ── Seeing ───────────────────────────────────────────────────────────────

    public async Task<CommunityResult<SportsOverviewDto>> OverviewAsync(CommunityMember m, DateTime now, CancellationToken ct = default)
    {
        var own = await OwnStudentsAsync(m, ct);
        var all = await store.TeamsAsync(m.TenantId, ct);
        var members = (await store.MembersAsync(all.Select(t => t.Id).ToList(), ct)).ToLookup(x => x.TeamId);
        var teams = all.Where(t => Sees(t, m, members[t.Id].Any(x => own.ContainsKey(x.StudentProfileId)))).ToList();
        var fixtures = await store.FixturesAsync(teams.Select(t => t.Id).ToList(), ct);
        var dtos = await FixtureDtosAsync(fixtures, teams, members, own, m, ct);
        var names = await store.NamesAsync(teams.Where(t => t.CoachUserId is not null).Select(t => t.CoachUserId!.Value).Distinct().ToList(), ct);
        var campuses = await store.CampusesAsync(m.TenantId, ct);
        var summaries = teams.Select(t => Summary(t, members[t.Id].ToList(), dtos.Where(f => f.TeamId == t.Id).ToList(), names, campuses, own, m, now))
            .OrderByDescending(t => t.IsActive).ThenByDescending(t => t.Mine).ThenBy(t => t.Sport).ThenBy(t => t.Name).ToList();
        return CommunityResult<SportsOverviewDto>.Success(new SportsOverviewDto(summaries,
            dtos.Where(f => f.Status == nameof(FixtureStatus.Planned) && f.EndsAt >= now && f.StartsAt <= now.AddDays(60)).OrderBy(f => f.StartsAt).Take(60).ToList(),
            dtos.Where(f => f.Status == nameof(FixtureStatus.Played) && f.StartsAt >= now.AddDays(-120)).OrderByDescending(f => f.StartsAt).Take(60).ToList(),
            m.IsManager, m.IsManager ? campuses.Where(c => m.AdminCampuses is null || m.AdminCampuses.Contains(c.Id)).ToList() : [],
            m.IsManager ? await store.StaffAsync(m.TenantId, ct) : [], m.AdminCampuses is null));
    }

    private static TeamSummaryDto Summary(Team t, IReadOnlyList<TeamMember> members, IReadOnlyList<FixtureDto> fixtures, IReadOnlyDictionary<Guid, string> names,
        IReadOnlyList<SportsCampusDto> campuses, IReadOnlyDictionary<Guid, string> own, CommunityMember m, DateTime now)
        => new(t.Id, t.Name, t.Sport, t.Season, t.CampusId, campuses.FirstOrDefault(c => c.Id == t.CampusId)?.Name, t.CoachUserId is { } coach ? names.GetValueOrDefault(coach) : null,
            members.Count, t.IsActive, t.IsCoach(m.UserId) || members.Any(x => own.ContainsKey(x.StudentProfileId)), Manages(t, m),
            fixtures.Count(f => f.Outcome == "Won"), fixtures.Count(f => f.Outcome == "Drawn"), fixtures.Count(f => f.Outcome == "Lost"),
            fixtures.Where(f => f.Status == nameof(FixtureStatus.Planned) && f.EndsAt >= now).MinBy(f => f.StartsAt));

    /// <summary>The fixtures the person may see (matches; everything of their own team), with notes and answers where they may see those.</summary>
    private async Task<List<FixtureDto>> FixtureDtosAsync(IReadOnlyCollection<Fixture> fixtures, IReadOnlyCollection<Team> teams, ILookup<Guid, TeamMember> members,
        IReadOnlyDictionary<Guid, string> own, CommunityMember m, CancellationToken ct)
    {
        var byId = teams.ToDictionary(t => t.Id);
        var inside = teams.Where(t => Coaches(t, m) || members[t.Id].Any(x => own.ContainsKey(x.StudentProfileId))).Select(t => t.Id).ToHashSet();
        var shown = fixtures.Where(f => inside.Contains(f.TeamId) || ForEveryone(f)).ToList();
        var replies = (await store.RepliesAsync(shown.Where(f => f.AsksWhoIsComing && inside.Contains(f.TeamId)).Select(f => f.Id).ToList(), ct)).ToLookup(r => r.FixtureId);
        return shown.Select(f =>
        {
            var t = byId[f.TeamId];
            var insider = inside.Contains(t.Id);
            var team = members[t.Id].Select(x => x.StudentProfileId).ToHashSet();
            var said = replies[f.Id].Where(r => team.Contains(r.StudentProfileId)).ToDictionary(r => r.StudentProfileId);
            var counts = Coaches(t, m) && f.AsksWhoIsComing;
            return new FixtureDto(f.Id, t.Id, t.Name, t.Sport, f.Kind.ToString(), f.Title, f.IsHome, f.StartsAt, f.EndsAt, f.Place, insider ? f.Notes : null, f.AsksWhoIsComing,
                f.Status.ToString(), f.CancelReason, f.OurScore, f.TheirScore, f.Outcome, f.Report,
                counts ? said.Values.Count(r => r.Answer == FixtureAnswer.Coming) : null, counts ? said.Values.Count(r => r.Answer == FixtureAnswer.NotComing) : null, counts ? team.Count - said.Count : null,
                own.Where(o => team.Contains(o.Key)).Select(o => new MyFixtureAnswerDto(o.Key, o.Value, said.GetValueOrDefault(o.Key) is { } r ? r.Answer == FixtureAnswer.Coming : null,
                    said.GetValueOrDefault(o.Key)?.Note)).ToList());
        }).ToList();
    }

    public async Task<CommunityResult<TeamDto>> TeamAsync(CommunityMember m, Guid id, DateTime now, CancellationToken ct = default)
    {
        var own = await OwnStudentsAsync(m, ct);
        var t = await store.TeamAsync(id, ct);
        var members = t is null ? [] : await store.MembersAsync([id], ct);
        var insider = t is not null && (Coaches(t, m) || members.Any(x => own.ContainsKey(x.StudentProfileId)));
        if (t is null || !Sees(t, m, insider)) return CommunityResult<TeamDto>.NotFound("Team not found.");
        var fixtures = await FixtureDtosAsync(await store.FixturesAsync([id], ct), [t], members.ToLookup(x => x.TeamId), own, m, ct);
        var names = await store.NamesAsync(new[] { t.CoachUserId, t.AssistantUserId }.Where(x => x is not null).Select(x => x!.Value).ToList(), ct);
        var people = insider ? await store.PeopleAsync(members.Select(x => x.StudentProfileId).ToList(), ct) : new Dictionary<Guid, SportsPerson>();
        var list = members.Where(x => people.ContainsKey(x.StudentProfileId)).Select(x => new TeamMemberDto(x.StudentProfileId, people[x.StudentProfileId].Name, people[x.StudentProfileId].ClassName,
            x.Position, x.IsCaptain, own.ContainsKey(x.StudentProfileId))).OrderByDescending(x => x.IsCaptain).ThenBy(x => x.Name, StringComparer.CurrentCulture).ToList();
        var replies = new List<FixtureReplyDto>();
        if (Coaches(t, m))
        {
            var asked = fixtures.Where(f => f.AsksWhoIsComing && f.Status == nameof(FixtureStatus.Planned) && f.EndsAt >= now).Select(f => f.Id).ToList();
            var said = (await store.RepliesAsync(asked, ct)).ToDictionary(r => (r.FixtureId, r.StudentProfileId));
            foreach (var f in asked)
                replies.AddRange(list.Select(x => new FixtureReplyDto(f, x.StudentProfileId, x.Name, said.GetValueOrDefault((f, x.StudentProfileId)) is { } r ? r.Answer == FixtureAnswer.Coming : null,
                    said.GetValueOrDefault((f, x.StudentProfileId))?.Note)));
        }
        return CommunityResult<TeamDto>.Success(new TeamDto(Summary(t, members, fixtures, names, await store.CampusesAsync(m.TenantId, ct), own, m, now), t.Details, t.CoachUserId, t.AssistantUserId,
            t.AssistantUserId is { } a ? names.GetValueOrDefault(a) : null, Coaches(t, m), insider, list, fixtures.OrderBy(f => f.StartsAt).ToList(), replies));
    }

    /// <summary>For the calendar: fixtures of the teams the person is in or coaches, or a parent's children (one child when given).</summary>
    public async Task<IReadOnlyList<FixtureDto>> CalendarAsync(CommunityMember m, Guid? childId, DateTime from, DateTime to, CancellationToken ct = default)
    {
        if (!(m.IsStudent || m.IsParent || m.IsFaculty)) return [];
        var own = await OwnStudentsAsync(m, ct);
        if (childId is { } child) own = own.Where(o => o.Key == child).ToDictionary(o => o.Key, o => o.Value);
        var teams = await store.TeamsAsync(m.TenantId, ct);
        var members = (await store.MembersAsync(teams.Select(t => t.Id).ToList(), ct)).ToLookup(x => x.TeamId);
        var mine = teams.Where(t => InSchool(t.TenantId, m) && ((m.IsFaculty && t.IsCoach(m.UserId)) || members[t.Id].Any(x => own.ContainsKey(x.StudentProfileId)))).ToList();
        var fixtures = (await store.FixturesAsync(mine.Select(t => t.Id).ToList(), ct)).Where(f => f.StartsAt < to && f.EndsAt > from).ToList();
        return await FixtureDtosAsync(fixtures, mine, members, own, m, ct);
    }

    // ── Teams and members ────────────────────────────────────────────────────

    public async Task<CommunityResult<TeamDto>> SaveTeamAsync(CommunityMember m, Guid? id, SaveTeamRequest r, DateTime now, CancellationToken ct = default)
    {
        if (!m.IsManager) return CommunityResult<TeamDto>.Forbidden("Only admins make and change teams.");
        Team? team = null;
        if (id is { } own && ((team = await store.TeamAsync(own, ct)) is null || !Manages(team, m))) return CommunityResult<TeamDto>.NotFound("Team not found.");
        var staff = (await store.StaffAsync(m.TenantId, ct)).Select(s => s.UserId).ToHashSet();
        foreach (var coach in new[] { r.CoachUserId, r.AssistantUserId })
            if (coach is { } c && !staff.Contains(c) && team?.IsCoach(c) != true) return CommunityResult<TeamDto>.Invalid("Choose a coach from the school's teachers.");
        try
        {
            if (team is not null) team.Edit(r.Name, r.Sport, r.Season, r.Details, r.CoachUserId, r.AssistantUserId, r.IsActive);
            else
            {
                var (tenant, error) = await PlaceAsync(m, r.CampusId, ct);
                if (error is not null) return CommunityResult<TeamDto>.Invalid(error);
                team = new Team(tenant, r.CampusId, r.Name, r.Sport, r.Season, r.Details, r.CoachUserId, r.AssistantUserId);
                store.Add(team);
            }
        }
        catch (ArgumentException ex) { return CommunityResult<TeamDto>.Invalid(ex.Plain()); }
        await store.SaveAsync(ct);
        return await TeamAsync(m, team.Id, now, ct);
    }

    /// <summary>The school of a new team or round, when the admin may make one for the campus.</summary>
    private async Task<(Guid? TenantId, string? Error)> PlaceAsync(CommunityMember m, Guid? campusId, CancellationToken ct)
    {
        if (campusId is not { } c) return m.AdminCampuses is not null || m.TenantId is null ? (null, "Choose a campus.") : (m.TenantId, null);
        if (await community.CampusAsync(c, ct) is not { } campus || (m.TenantId is { } t && campus.TenantId != t)) return (null, "Campus not found.");
        return m.AdminCampuses is { } mine && !mine.Contains(c) ? (null, "Choose one of your campuses.") : (campus.TenantId, null);
    }

    private async Task<(Team? Team, CommunityResult<TeamDto>? Error)> ForCoachAsync(CommunityMember m, Guid id, CancellationToken ct)
        => await store.TeamAsync(id, ct) is { } t && Coaches(t, m) ? (t, null) : (null, CommunityResult<TeamDto>.NotFound("Team not found."));

    [System.Text.RegularExpressions.GeneratedRegex(@"^(?:class|year|semester|کلاس|جماعت|الصف|صف)\s*(\d{1,2})$", System.Text.RegularExpressions.RegexOptions.IgnoreCase)]
    private static partial System.Text.RegularExpressions.Regex ClassSearch();

    /// <summary>Students a coach may add: of the team's campus, by name, registration number or class.</summary>
    public async Task<CommunityResult<IReadOnlyList<SportsStudentDto>>> FindStudentsAsync(CommunityMember m, Guid id, string? search, CancellationToken ct = default)
    {
        var (t, error) = await ForCoachAsync(m, id, ct);
        if (error is not null) return CommunityResult<IReadOnlyList<SportsStudentDto>>.NotFound(error.Error!);
        if ((search ?? "").Trim().Length < 2) return CommunityResult<IReadOnlyList<SportsStudentDto>>.Success([]);
        var members = (await store.MembersAsync([id], ct)).Select(x => x.StudentProfileId).ToHashSet();
        // "Class 9" (or "Semester 3"): everybody in it; anything else is a name or registration number.
        var level = ClassSearch().Match(search!.Trim()) is { Success: true } c ? int.Parse(c.Groups[1].Value, CultureInfo.InvariantCulture) : (int?)null;
        return CommunityResult<IReadOnlyList<SportsStudentDto>>.Success((await store.StudentsAsync(t!.TenantId, t.CampusId, level ?? 0, level ?? 99, level is null ? search!.Trim() : null, 300, ct))
            .Where(s => !members.Contains(s.StudentProfileId)).Take(200).Select(s => new SportsStudentDto(s.StudentProfileId, s.Name, s.RegistrationNumber, s.ClassName)).ToList());
    }

    public async Task<CommunityResult<TeamDto>> AddMembersAsync(CommunityMember m, Guid id, AddTeamMembersRequest r, DateTime now, CancellationToken ct = default)
    {
        var (t, error) = await ForCoachAsync(m, id, ct);
        if (error is not null) return error;
        var wanted = (r.StudentProfileIds ?? []).Distinct().ToList();
        if (wanted.Count == 0) return CommunityResult<TeamDto>.Invalid("Choose at least one student.");
        var members = (await store.MembersAsync([id], ct)).Select(x => x.StudentProfileId).ToHashSet();
        if (members.Union(wanted).Count() > MaxMembers) return CommunityResult<TeamDto>.Invalid($"A team can have up to {MaxMembers} students.");
        var people = await store.PeopleAsync(wanted, ct);
        if (wanted.Any(w => people.GetValueOrDefault(w) is not { } p || p.TenantId != t!.TenantId || (t.CampusId is { } c && p.CampusId != c))) return CommunityResult<TeamDto>.Invalid("One of the students is not in this school or campus.");
        var added = wanted.Where(w => !members.Contains(w)).ToList();
        foreach (var s in added) store.Add(new TeamMember(id, s));
        await store.SaveAsync(ct);
        await TellFamiliesAsync(added, m.UserId, $"In the team: {t!.Name}", p => $"{p} is in {t.Name} ({t.Sport}). The fixtures are in the calendar.", ct);
        return await TeamAsync(m, id, now, ct);
    }

    public async Task<CommunityResult<TeamDto>> SaveMemberAsync(CommunityMember m, Guid id, Guid studentProfileId, SaveTeamMemberRequest r, DateTime now, CancellationToken ct = default)
    {
        var (_, error) = await ForCoachAsync(m, id, ct);
        if (error is not null) return error;
        if ((await store.MembersAsync([id], ct)).FirstOrDefault(x => x.StudentProfileId == studentProfileId) is not { } member) return CommunityResult<TeamDto>.NotFound("The student is not in this team.");
        try { member.Edit(r.Position, r.IsCaptain); }
        catch (ArgumentException ex) { return CommunityResult<TeamDto>.Invalid(ex.Plain()); }
        await store.SaveAsync(ct);
        return await TeamAsync(m, id, now, ct);
    }

    public async Task<CommunityResult<TeamDto>> RemoveMemberAsync(CommunityMember m, Guid id, Guid studentProfileId, DateTime now, CancellationToken ct = default)
    {
        var (_, error) = await ForCoachAsync(m, id, ct);
        if (error is not null) return error;
        if ((await store.MembersAsync([id], ct)).FirstOrDefault(x => x.StudentProfileId == studentProfileId) is not { } member) return CommunityResult<TeamDto>.NotFound("The student is not in this team.");
        store.Remove(member);
        await store.SaveAsync(ct);
        return await TeamAsync(m, id, now, ct);
    }

    // ── Fixtures and results ─────────────────────────────────────────────────

    public async Task<CommunityResult<TeamDto>> SaveFixtureAsync(CommunityMember m, Guid teamId, Guid? id, SaveFixtureRequest r, DateTime now, CancellationToken ct = default)
    {
        var (t, error) = await ForCoachAsync(m, teamId, ct);
        if (error is not null) return error;
        if (!Enum.TryParse<FixtureKind>(r.Kind, true, out var kind)) return CommunityResult<TeamDto>.Invalid("Choose a match, training or something else.");
        var (starts, ends) = (Utc(r.StartsAt), Utc(r.EndsAt));
        if (id is null && ends < now.AddDays(-400)) return CommunityResult<TeamDto>.Invalid("Choose a later date.");
        Fixture f;
        var moved = false;
        try
        {
            if (id is { } own)
            {
                if (await store.FixtureAsync(own, ct) is not { } found || found.TeamId != teamId) return CommunityResult<TeamDto>.NotFound("Fixture not found.");
                if (found.Status == FixtureStatus.Cancelled) return CommunityResult<TeamDto>.Conflict("This fixture was cancelled.");
                f = found;
                moved = f.StartsAt != starts || f.Place != (string.IsNullOrWhiteSpace(r.Place) ? null : r.Place.Trim());
                f.Edit(kind, r.Title, r.IsHome, starts, ends, r.Place, r.Notes, r.AsksWhoIsComing);
            }
            else store.Add(f = new Fixture(teamId, kind, r.Title, r.IsHome, starts, ends, r.Place, r.Notes, r.AsksWhoIsComing));
        }
        catch (ArgumentException ex) { return CommunityResult<TeamDto>.Invalid(ex.Plain()); }
        await store.SaveAsync(ct);
        if (r.Tell && ends > now && (id is null || moved))
            await TellTeamAsync(t!, m.UserId, id is null ? $"{t!.Name}: {What(f)}" : $"{t!.Name}: {What(f)} changed",
                $"{When(f, now)}{(f.Place is null ? "" : $", {f.Place}")}.{(f.AsksWhoIsComing ? " Please say whether you are coming." : "")}", ct);
        return await TeamAsync(m, teamId, now, ct);
    }

    private static DateTime Utc(DateTime d) => d.Kind == DateTimeKind.Local ? d.ToUniversalTime() : DateTime.SpecifyKind(d, DateTimeKind.Utc);

    private static string What(Fixture f) => f.Kind switch { FixtureKind.Match => $"match against {f.Title}", FixtureKind.Training => f.Title ?? "training", _ => f.Title! };

    /// <summary>The day only: the notification does not know the reader's time zone; the app and the calendar show the time.</summary>
    private static string When(Fixture f, DateTime now)
    {
        var days = (f.StartsAt.Date - now.Date).Days;
        return f.StartsAt.ToString("dddd d MMMM", CultureInfo.InvariantCulture) + (days is > 1 and < 60 ? $" (in {days} days)" : "");
    }

    public async Task<CommunityResult<TeamDto>> CancelFixtureAsync(CommunityMember m, Guid fixtureId, CancelFixtureRequest r, DateTime now, CancellationToken ct = default)
    {
        var f = await store.FixtureAsync(fixtureId, ct);
        if (f is null) return CommunityResult<TeamDto>.NotFound("Fixture not found.");
        var (t, error) = await ForCoachAsync(m, f.TeamId, ct);
        if (error is not null) return error;
        try { f.Cancel(r.Reason); }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException) { return CommunityResult<TeamDto>.Invalid(ex.Plain()); }
        await store.SaveAsync(ct);
        if (f.EndsAt > now) await TellTeamAsync(t!, m.UserId, $"{t!.Name}: {What(f)} cancelled", $"{When(f, now)}.{(f.CancelReason is null ? "" : " " + f.CancelReason)}", ct);
        return await TeamAsync(m, f.TeamId, now, ct);
    }

    public async Task<CommunityResult<TeamDto>> RecordResultAsync(CommunityMember m, Guid fixtureId, RecordResultRequest r, DateTime now, CancellationToken ct = default)
    {
        var f = await store.FixtureAsync(fixtureId, ct);
        if (f is null) return CommunityResult<TeamDto>.NotFound("Fixture not found.");
        var (t, error) = await ForCoachAsync(m, f.TeamId, ct);
        if (error is not null) return error;
        if (f.StartsAt > now) return CommunityResult<TeamDto>.Invalid("It has not started yet.");
        try { f.Record(r.OurScore, r.TheirScore, r.Report); }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException) { return CommunityResult<TeamDto>.Invalid(ex.Plain()); }
        await store.SaveAsync(ct);
        if (r.Tell) await TellTeamAsync(t!, m.UserId, $"{t!.Name}: result", (f.OurScore is null ? What(f) : $"{What(f)}: {f.Outcome} {f.OurScore}–{f.TheirScore}") + ".", ct);
        return await TeamAsync(m, f.TeamId, now, ct);
    }

    /// <summary>A student (or a parent for a child) says whether they are coming.</summary>
    public async Task<CommunityResult<TeamDto>> ReplyAsync(CommunityMember m, Guid fixtureId, FixtureReplyRequest r, DateTime now, CancellationToken ct = default)
    {
        var f = await store.FixtureAsync(fixtureId, ct);
        var own = await OwnStudentsAsync(m, ct);
        var team = f is null ? null : await store.TeamAsync(f.TeamId, ct);
        var inTeam = f is null ? [] : (await store.MembersAsync([f.TeamId], ct)).Select(x => x.StudentProfileId).Where(own.ContainsKey).ToList();
        Guid? student = r.StudentProfileId is { } chosen ? (inTeam.Contains(chosen) ? chosen : null) : inTeam.Count == 1 ? inTeam[0] : null;
        if (f is null || team is null || !InSchool(team.TenantId, m) || student is not { } s) return CommunityResult<TeamDto>.NotFound("Fixture not found.");
        if (!f.AsksWhoIsComing || f.Status != FixtureStatus.Planned || f.StartsAt <= now) return CommunityResult<TeamDto>.Conflict("It does not take answers any more.");
        var answer = r.Coming ? FixtureAnswer.Coming : FixtureAnswer.NotComing;
        try
        {
            if ((await store.RepliesAsync([fixtureId], ct)).FirstOrDefault(x => x.StudentProfileId == s) is { } reply) reply.Set(answer, r.Note, m.UserId);
            else store.Add(new FixtureReply(fixtureId, s, answer, r.Note, m.UserId));
        }
        catch (ArgumentException ex) { return CommunityResult<TeamDto>.Invalid(ex.Plain()); }
        await store.SaveAsync(ct);
        return await TeamAsync(m, f.TeamId, now, ct);
    }

    // ── Telling people ───────────────────────────────────────────────────────

    private async Task TellTeamAsync(Team t, Guid except, string title, string body, CancellationToken ct)
    {
        var members = (await store.MembersAsync([t.Id], ct)).Select(x => x.StudentProfileId).ToList();
        var people = await store.PeopleAsync(members, ct);
        var parents = await store.ParentsAsync(members, ct);
        await TellAsync(people.Values.Select(p => p.UserId).Concat(parents.Select(p => p.ParentUserId)).Concat(new[] { t.CoachUserId, t.AssistantUserId }.Where(c => c is not null).Select(c => c!.Value))
            .Where(u => u != except).Distinct().ToList(), title, body, ct);
    }

    /// <summary>Each student and their parents, with the student's name in the text ("You are" for the student).</summary>
    private async Task TellFamiliesAsync(IReadOnlyCollection<Guid> studentProfileIds, Guid except, string title, Func<string, string> body, CancellationToken ct)
    {
        if (studentProfileIds.Count == 0) return;
        var people = await store.PeopleAsync(studentProfileIds, ct);
        var parents = (await store.ParentsAsync(studentProfileIds, ct)).ToLookup(p => p.StudentProfileId, p => p.ParentUserId);
        foreach (var p in people.Values)
            await TellAsync(parents[p.StudentProfileId].Append(p.UserId).Where(u => u != except).Distinct().ToList(), title, body(p.Name), ct);
    }

    private async Task TellAsync(IReadOnlyList<Guid> userIds, string title, string body, CancellationToken ct)
    {
        if (notifications is null || userIds.Count == 0) return;
        try { await notifications.SendSystemAsync(title, body, NotificationType.Sports, userIds, ct); }
        catch (Exception ex) when (ex is not OperationCanceledException) { logger?.LogWarning(ex, "A sports notification could not be sent."); }
    }
}
