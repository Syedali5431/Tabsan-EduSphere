using Tabsan.EduSphere.Application.Community;
using Tabsan.EduSphere.Domain.Sports;

namespace Tabsan.EduSphere.Application.Sports;

// Plan M19.12: students choose a sport for a season. An admin lists the sports with their places and opens it; students (or
// their parents) name some, best first; the places are given out (SportAllocator), changed by hand and published to the
// families; and the sports become teams with their students.
public sealed partial class SportsService
{
    private static bool Manages(SportChoiceRound r, CommunityMember m) => Manages(r.TenantId, r.CampusId, m);

    private Task<IReadOnlyList<SportsPerson>> StudentsOfAsync(SportChoiceRound r, CancellationToken ct) => store.StudentsAsync(r.TenantId, r.CampusId, r.LevelFrom, r.LevelTo, null, 5000, ct);

    public async Task<CommunityResult<IReadOnlyList<SportRoundSummaryDto>>> RoundsAsync(CommunityMember m, DateTime now, CancellationToken ct = default)
    {
        if (!m.IsManager) return CommunityResult<IReadOnlyList<SportRoundSummaryDto>>.Forbidden("Only admins manage the choice of sports.");
        var rounds = (await store.RoundsAsync(m.TenantId, ct)).Where(r => Manages(r, m)).Take(50).ToList();
        var campuses = await store.CampusesAsync(m.TenantId, ct);
        var choices = (await store.ChoicesAsync(rounds.Select(r => r.Id).ToList(), ct)).ToLookup(c => c.RoundId);
        var result = new List<SportRoundSummaryDto>();
        foreach (var r in rounds) result.Add(Summary(r, campuses, await StudentsOfAsync(r, ct), choices[r.Id].ToList(), now));
        return CommunityResult<IReadOnlyList<SportRoundSummaryDto>>.Success(result);
    }

    private static SportRoundSummaryDto Summary(SportChoiceRound r, IReadOnlyList<SportsCampusDto> campuses, IReadOnlyList<SportsPerson> students, IReadOnlyList<SportChoice> choices, DateTime now)
    {
        var by = choices.ToDictionary(c => c.StudentProfileId);
        return new SportRoundSummaryDto(r.Id, r.Name, campuses.FirstOrDefault(c => c.Id == r.CampusId)?.Name, r.LevelFrom, r.LevelTo, r.ChoicesEach, r.ClosesAt, r.Status.ToString(), r.TakesChoices(now),
            students.Count, students.Count(s => by.GetValueOrDefault(s.StudentProfileId)?.ChosenAt is not null), students.Count(s => by.GetValueOrDefault(s.StudentProfileId)?.GivenOptionId is null));
    }

    private async Task<(SportChoiceRound? Round, CommunityResult<SportRoundDto>? Error)> RoundForAsync(CommunityMember m, Guid id, CancellationToken ct)
        => m.IsManager && await store.RoundAsync(id, ct) is { } r && Manages(r, m) ? (r, null) : (null, CommunityResult<SportRoundDto>.NotFound("Not found."));

    public async Task<CommunityResult<SportRoundDto>> RoundAsync(CommunityMember m, Guid id, DateTime now, CancellationToken ct = default)
    {
        var (r, error) = await RoundForAsync(m, id, ct);
        if (error is not null) return error;
        var options = await store.OptionsAsync([id], ct);
        var choices = await store.ChoicesAsync([id], ct);
        var students = await StudentsOfAsync(r!, ct);
        var here = students.Select(s => s.StudentProfileId).ToHashSet();
        var counted = choices.Where(c => here.Contains(c.StudentProfileId)).ToList();
        var by = counted.ToDictionary(c => c.StudentProfileId);
        var names = options.ToDictionary(o => o.Id, o => o.Name);
        return CommunityResult<SportRoundDto>.Success(new SportRoundDto(Summary(r!, await store.CampusesAsync(m.TenantId, ct), students, choices, now), r!.CampusId, r.Details,
            options.Select(o => new SportOptionDto(o.Id, o.Name, o.Details, o.Places, counted.Count(c => c.ChosenOptionIds.FirstOrDefault() == o.Id), counted.Count(c => c.GivenOptionId == o.Id), o.TeamId)).ToList(),
            students.OrderBy(s => s.Level).ThenBy(s => s.Name, StringComparer.CurrentCulture).Select(s =>
            {
                var c = by.GetValueOrDefault(s.StudentProfileId);
                var chosen = c?.ChosenOptionIds ?? [];
                var rank = c?.GivenOptionId is { } g ? chosen.ToList().IndexOf(g) : -1;
                return new SportRoundStudentDto(s.StudentProfileId, s.Name, s.ClassName, chosen.Select(x => names.GetValueOrDefault(x) ?? "—").ToList(), c?.GivenOptionId, rank < 0 ? null : rank + 1);
            }).ToList()));
    }

    public async Task<CommunityResult<SportRoundDto>> SaveRoundAsync(CommunityMember m, Guid? id, SaveSportRoundRequest q, DateTime now, CancellationToken ct = default)
    {
        if (!m.IsManager) return CommunityResult<SportRoundDto>.Forbidden("Only admins manage the choice of sports.");
        var wanted = (q.Options ?? []).Where(o => !string.IsNullOrWhiteSpace(o.Name)).ToList();
        if (wanted.Count is < 1 or > SportChoiceRound.MaxOptions) return CommunityResult<SportRoundDto>.Invalid($"Give 1 to {SportChoiceRound.MaxOptions} sports.");
        if (wanted.Select(o => o.Name!.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() != wanted.Count) return CommunityResult<SportRoundDto>.Invalid("Two sports have the same name.");
        var closes = Utc(q.ClosesAt);
        SportChoiceRound round;
        try
        {
            if (id is { } own)
            {
                var (found, error) = await RoundForAsync(m, own, ct);
                if (error is not null) return error;
                round = found!;
                if (round.Status == SportChoiceStatus.Published) return CommunityResult<SportRoundDto>.Conflict("The sports are published already.");
                round.Edit(q.Name, q.Details, q.LevelFrom, q.LevelTo, q.ChoicesEach, closes);
            }
            else
            {
                var (tenant, error) = await PlaceAsync(m, q.CampusId, ct);
                if (error is not null) return CommunityResult<SportRoundDto>.Invalid(error);
                store.Add(round = new SportChoiceRound(tenant, q.CampusId, q.Name, q.Details, q.LevelFrom, q.LevelTo, q.ChoicesEach, closes, m.UserId));
            }
            var options = id is null ? [] : await store.OptionsAsync([round.Id], ct);
            var choices = id is null ? [] : await store.ChoicesAsync([round.Id], ct);
            if (wanted.Any(o => o.Id is { } x && options.All(e => e.Id != x))) return CommunityResult<SportRoundDto>.Invalid("One of the sports is not in this list.");
            foreach (var gone in options.Where(o => wanted.All(w => w.Id != o.Id)).ToList())
            {
                if (choices.Any(c => c.GivenOptionId == gone.Id || c.ChosenOptionIds.Contains(gone.Id))) return CommunityResult<SportRoundDto>.Conflict($"{gone.Name} has been chosen already, so it cannot be removed.");
                store.Remove(gone);
            }
            for (var i = 0; i < wanted.Count; i++)
            {
                var w = wanted[i];
                if (w.Id is { } x) options.First(o => o.Id == x).Edit(w.Name, w.Details, w.Places, i);
                else store.Add(new SportOption(round.Id, w.Name, w.Details, w.Places, i));
            }
        }
        catch (ArgumentException ex) { return CommunityResult<SportRoundDto>.Invalid(ex.Plain()); }
        await store.SaveAsync(ct);
        return await RoundAsync(m, round.Id, now, ct);
    }

    public async Task<CommunityResult<bool>> DeleteRoundAsync(CommunityMember m, Guid id, CancellationToken ct = default)
    {
        var (r, error) = await RoundForAsync(m, id, ct);
        if (error is not null) return CommunityResult<bool>.NotFound(error.Error!);
        if (r!.Status == SportChoiceStatus.Published) return CommunityResult<bool>.Conflict("The sports are published already.");
        store.Remove(r);
        await store.SaveAsync(ct);
        return CommunityResult<bool>.Success(true);
    }

    public async Task<CommunityResult<SportRoundDto>> OpenRoundAsync(CommunityMember m, Guid id, SportTellRequest q, DateTime now, CancellationToken ct = default)
    {
        var (r, error) = await RoundForAsync(m, id, ct);
        if (error is not null) return error;
        if (r!.Status != SportChoiceStatus.Draft) return CommunityResult<SportRoundDto>.Conflict("It is open already.");
        if (r.ClosesAt <= now) return CommunityResult<SportRoundDto>.Invalid("The closing time has passed. Change it first.");
        r.Open();
        await store.SaveAsync(ct);
        if (q.Tell)
            await TellFamiliesAsync((await StudentsOfAsync(r, ct)).Select(s => s.StudentProfileId).ToList(), m.UserId, $"Choose a sport: {r.Name}",
                _ => $"Choose up to {r.ChoicesEach}, best first, under Sports.", ct);
        return await RoundAsync(m, id, now, ct);
    }

    /// <summary>Gives out the places: first choices before second ones; a lot where there are too many.</summary>
    public async Task<CommunityResult<SportRoundDto>> AllocateAsync(CommunityMember m, Guid id, AllocateSportsRequest q, DateTime now, CancellationToken ct = default)
    {
        var (r, error) = await RoundForAsync(m, id, ct);
        if (error is not null) return error;
        if (r!.Status == SportChoiceStatus.Published) return CommunityResult<SportRoundDto>.Conflict("The sports are published already.");
        var here = (await StudentsOfAsync(r, ct)).Select(s => s.StudentProfileId).ToHashSet();
        var options = await store.OptionsAsync([id], ct);
        var choices = (await store.ChoicesAsync([id], ct)).ToList();
        if (!q.KeepGiven) foreach (var c in choices) c.Give(null);
        foreach (var c in choices.Where(c => !here.Contains(c.StudentProfileId))) c.Give(null);
        var places = options.ToDictionary(o => o.Id, o => o.Places is { } p ? (int?)Math.Max(0, p - choices.Count(c => c.GivenOptionId == o.Id)) : null);
        var given = SportAllocator.Allocate(id, choices.Where(c => here.Contains(c.StudentProfileId) && c.GivenOptionId is null).Select(c => new SportWish(c.StudentProfileId, c.ChosenOptionIds)).ToList(), places);
        foreach (var c in choices) if (given.TryGetValue(c.StudentProfileId, out var option)) c.Give(option);
        await store.SaveAsync(ct);
        return await RoundAsync(m, id, now, ct);
    }

    /// <summary>Puts a student in a sport by hand (null: in none), also beyond its places.</summary>
    public async Task<CommunityResult<SportRoundDto>> GiveAsync(CommunityMember m, Guid id, Guid studentProfileId, GiveSportRequest q, DateTime now, CancellationToken ct = default)
    {
        var (r, error) = await RoundForAsync(m, id, ct);
        if (error is not null) return error;
        if (r!.Status == SportChoiceStatus.Published) return CommunityResult<SportRoundDto>.Conflict("The sports are published already.");
        if (q.OptionId is { } o && (await store.OptionsAsync([id], ct)).All(x => x.Id != o)) return CommunityResult<SportRoundDto>.Invalid("Choose one of the sports.");
        if ((await StudentsOfAsync(r, ct)).All(s => s.StudentProfileId != studentProfileId)) return CommunityResult<SportRoundDto>.NotFound("The student is not in these year levels.");
        var choice = (await store.ChoicesAsync([id], ct)).FirstOrDefault(c => c.StudentProfileId == studentProfileId);
        if (choice is null) store.Add(choice = new SportChoice(id, studentProfileId));
        choice.Give(q.OptionId);
        await store.SaveAsync(ct);
        return await RoundAsync(m, id, now, ct);
    }

    public async Task<CommunityResult<SportRoundDto>> PublishRoundAsync(CommunityMember m, Guid id, SportTellRequest q, DateTime now, CancellationToken ct = default)
    {
        var (r, error) = await RoundForAsync(m, id, ct);
        if (error is not null) return error;
        if (r!.Status == SportChoiceStatus.Published) return CommunityResult<SportRoundDto>.Conflict("The sports are published already.");
        var options = (await store.OptionsAsync([id], ct)).ToDictionary(o => o.Id, o => o.Name);
        var given = (await store.ChoicesAsync([id], ct)).Where(c => c.GivenOptionId is not null).ToList();
        if (given.Count == 0) return CommunityResult<SportRoundDto>.Invalid("Give out the places first.");
        r.Publish();
        await store.SaveAsync(ct);
        if (q.Tell)
            foreach (var g in given.GroupBy(c => c.GivenOptionId!.Value))
                await TellFamiliesAsync(g.Select(c => c.StudentProfileId).ToList(), m.UserId, $"{r.Name}: {options.GetValueOrDefault(g.Key)}", p => $"{p} is in {options.GetValueOrDefault(g.Key)}.", ct);
        return await RoundAsync(m, id, now, ct);
    }

    /// <summary>Makes a team of each sport with students (once), with them as its members.</summary>
    public async Task<CommunityResult<SportRoundDto>> MakeTeamsAsync(CommunityMember m, Guid id, MakeTeamsRequest q, DateTime now, CancellationToken ct = default)
    {
        var (r, error) = await RoundForAsync(m, id, ct);
        if (error is not null) return error;
        if (r!.Status != SportChoiceStatus.Published) return CommunityResult<SportRoundDto>.Conflict("Publish the sports first.");
        var given = (await store.ChoicesAsync([id], ct)).Where(c => c.GivenOptionId is not null).ToLookup(c => c.GivenOptionId!.Value, c => c.StudentProfileId);
        var made = 0;
        try
        {
            foreach (var o in (await store.OptionsAsync([id], ct)).Where(o => o.TeamId is null && given[o.Id].Any()))
            {
                var team = new Team(r.TenantId, r.CampusId, o.Name, o.Name, string.IsNullOrWhiteSpace(q.Season) ? null : q.Season, o.Details, null, null);
                store.Add(team);
                foreach (var s in given[o.Id].Distinct().Take(MaxMembers)) store.Add(new TeamMember(team.Id, s));
                o.MadeTeam(team.Id);
                made++;
            }
        }
        catch (ArgumentException ex) { return CommunityResult<SportRoundDto>.Invalid(ex.Plain()); }
        if (made == 0) return CommunityResult<SportRoundDto>.Conflict("The teams have been made already.");
        await store.SaveAsync(ct);
        return await RoundAsync(m, id, now, ct);
    }

    // ── Students and parents ─────────────────────────────────────────────────

    public async Task<CommunityResult<IReadOnlyList<MySportRoundDto>>> MyRoundsAsync(CommunityMember m, DateTime now, CancellationToken ct = default)
    {
        var own = await OwnStudentsAsync(m, ct);
        if (own.Count == 0) return CommunityResult<IReadOnlyList<MySportRoundDto>>.Success([]);
        var people = await store.PeopleAsync(own.Keys.ToList(), ct);
        // Published ones are shown for a school year; a round that closed without being published, until the school publishes it.
        var rounds = (await store.RoundsAsync(m.TenantId, ct)).Where(r => r.Status != SportChoiceStatus.Draft && r.ClosesAt > now.AddDays(-300)).ToList();
        var options = (await store.OptionsAsync(rounds.Select(r => r.Id).ToList(), ct)).ToLookup(o => o.RoundId);
        var choices = (await store.ChoicesAsync(rounds.Select(r => r.Id).ToList(), ct)).Where(c => own.ContainsKey(c.StudentProfileId)).ToDictionary(c => (c.RoundId, c.StudentProfileId));
        var result = new List<MySportRoundDto>();
        foreach (var r in rounds)
            foreach (var p in people.Values.Where(p => For(r, p) || choices.ContainsKey((r.Id, p.StudentProfileId))))
            {
                var c = choices.GetValueOrDefault((r.Id, p.StudentProfileId));
                var given = r.Status == SportChoiceStatus.Published && c?.GivenOptionId is { } g ? options[r.Id].FirstOrDefault(o => o.Id == g) : null;
                result.Add(new MySportRoundDto(r.Id, p.StudentProfileId, p.Name, r.Name, r.Details, r.ChoicesEach, r.ClosesAt, r.TakesChoices(now), r.Status == SportChoiceStatus.Published,
                    options[r.Id].Select(o => new MySportOptionDto(o.Id, o.Name, o.Details, o.Places)).ToList(), c?.ChosenOptionIds ?? [], given?.Name, given?.TeamId));
            }
        return CommunityResult<IReadOnlyList<MySportRoundDto>>.Success(result.OrderByDescending(x => x.TakesChoices).ThenByDescending(x => x.ClosesAt).ToList());
    }

    private static bool For(SportChoiceRound r, SportsPerson p)
        => p.TenantId == r.TenantId && (r.CampusId is null || p.CampusId == r.CampusId) && p.Level >= r.LevelFrom && p.Level <= r.LevelTo;

    public async Task<CommunityResult<IReadOnlyList<MySportRoundDto>>> ChooseAsync(CommunityMember m, Guid roundId, ChooseSportsRequest q, DateTime now, CancellationToken ct = default)
    {
        var own = await OwnStudentsAsync(m, ct);
        Guid? student = q.StudentProfileId is { } chosen ? (own.ContainsKey(chosen) ? chosen : null) : own.Count == 1 ? own.Keys.First() : null;
        var r = await store.RoundAsync(roundId, ct);
        if (r is null || r.Status == SportChoiceStatus.Draft || student is not { } s || (await store.PeopleAsync([s], ct)).GetValueOrDefault(s) is not { } p || !For(r, p))
            return CommunityResult<IReadOnlyList<MySportRoundDto>>.NotFound("Not found.");
        if (!r.TakesChoices(now)) return CommunityResult<IReadOnlyList<MySportRoundDto>>.Conflict("Choosing has closed.");
        var wanted = (q.OptionIds ?? []).Where(o => o != Guid.Empty).Distinct().ToList();
        if (wanted.Count == 0) return CommunityResult<IReadOnlyList<MySportRoundDto>>.Invalid("Choose at least one sport.");
        if (wanted.Count > r.ChoicesEach) return CommunityResult<IReadOnlyList<MySportRoundDto>>.Invalid($"Choose up to {r.ChoicesEach}.");
        var options = (await store.OptionsAsync([roundId], ct)).Select(o => o.Id).ToHashSet();
        if (wanted.Any(w => !options.Contains(w))) return CommunityResult<IReadOnlyList<MySportRoundDto>>.Invalid("Choose from the sports in the list.");
        var choice = (await store.ChoicesAsync([roundId], ct)).FirstOrDefault(c => c.StudentProfileId == s);
        if (choice is null) store.Add(choice = new SportChoice(roundId, s));
        choice.Choose(wanted, now);
        await store.SaveAsync(ct);
        return await MyRoundsAsync(m, now, ct);
    }
}
