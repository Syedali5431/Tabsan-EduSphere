using Microsoft.AspNetCore.Mvc;
using Tabsan.EduSphere.Application.Sports;
using Tabsan.EduSphere.Web.Models.Portal;

namespace Tabsan.EduSphere.Web.Controllers;

/// <summary>
/// Plan M19.12 — Sports: the school's teams, matches and results; a team's page (members, fixtures, who is coming); and choosing a
/// sport for a season (students choose, admins give out the places). Parents use the app.
/// </summary>
public partial class PortalController
{
    [HttpGet]
    public async Task<IActionResult> Sports(CancellationToken ct)
    {
        ViewData["Title"] = "Sports";
        var model = new SportsPageModel { IsConnected = _api.IsConnected(), Message = TempData["PortalMessage"]?.ToString() };
        if (!model.IsConnected) return View(model);
        var who = _api.GetSessionIdentity();
        model.IsAdmin = who is { IsAdmin: true } or { IsSuperAdmin: true };
        try
        {
            var raw = await _api.SendV1Async(HttpMethod.Get, "sports", null, ct);
            if (raw.Ok) model.Overview = ReadJson<SportsOverviewDto>(raw.Body);
            else model.Message ??= raw.Message ?? "The sports could not be loaded.";
            if (model.IsAdmin) model.Rounds = ReadJson<List<SportRoundSummaryDto>>((await _api.SendV1Async(HttpMethod.Get, "sports/choices", null, ct)).Body) ?? [];
            else if (who is { IsStudent: true }) model.MyRounds = ReadJson<List<MySportRoundDto>>((await _api.SendV1Async(HttpMethod.Get, "sports/choices/mine", null, ct)).Body) ?? [];
        }
        catch (Exception ex) when (ex is not OperationCanceledException) { model.Message ??= ex.Message; }
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> SportsTeam(Guid id, string? search, Guid? fixture, CancellationToken ct)
    {
        ViewData["Title"] = "Sports";
        var raw = await _api.SendV1Async(HttpMethod.Get, $"sports/teams/{id}", null, ct);
        if (!raw.Ok || ReadJson<TeamDto>(raw.Body) is not { } team) return SportsDone(raw.Message ?? "Team not found.");
        var who = _api.GetSessionIdentity();
        var model = new SportsTeamPageModel { Team = team, Message = TempData["PortalMessage"]?.ToString(), Search = search, EditFixtureId = fixture, IsAdmin = who is { IsAdmin: true } or { IsSuperAdmin: true } };
        if (team.CanCoach && !string.IsNullOrWhiteSpace(search))
            model.Found = ReadJson<List<SportsStudentDto>>((await _api.SendV1Async(HttpMethod.Get, $"sports/teams/{id}/students?search={Uri.EscapeDataString(search.Trim())}", null, ct)).Body) ?? [];
        if (team.Team.CanManage) model.Coaches = ReadJson<SportsOverviewDto>((await _api.SendV1Async(HttpMethod.Get, "sports", null, ct)).Body)?.Coaches.ToList() ?? [];
        return View(model);
    }

    private IActionResult SportsDone(string message)
    {
        TempData["PortalMessage"] = message;
        return RedirectToAction(nameof(Sports));
    }

    private async Task<IActionResult> TeamSendAsync(HttpMethod method, string path, object? body, Guid teamId, string done, CancellationToken ct)
    {
        var raw = await _api.SendV1Async(method, "sports/" + path, body, ct);
        TempData["PortalMessage"] = raw.Ok ? done : raw.Message ?? "That could not be saved.";
        return RedirectToAction(nameof(SportsTeam), new { id = teamId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveTeam(Guid? id, Guid? campusId, string? name, string? sport, string? season, string? details, Guid? coachUserId, Guid? assistantUserId, bool isActive, CancellationToken ct)
    {
        var raw = await _api.SendV1Async(id is null ? HttpMethod.Post : HttpMethod.Put, id is null ? "sports/teams" : $"sports/teams/{id}",
            new SaveTeamRequest(campusId, name, sport, season, details, coachUserId, assistantUserId, id is null || isActive), ct);
        TempData["PortalMessage"] = raw.Ok ? "Team saved." : raw.Message ?? "That could not be saved.";
        return (raw.Ok ? ReadJson<TeamDto>(raw.Body)?.Team.Id : id) is { } team ? RedirectToAction(nameof(SportsTeam), new { id = team }) : RedirectToAction(nameof(Sports));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> AddTeamMembers(Guid id, List<Guid>? studentProfileIds, CancellationToken ct)
        => TeamSendAsync(HttpMethod.Post, $"teams/{id}/members", new AddTeamMembersRequest(studentProfileIds ?? []), id, "Added to the team.", ct);

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> SaveTeamMember(Guid id, Guid studentProfileId, string? position, bool isCaptain, bool remove, CancellationToken ct)
        => remove ? TeamSendAsync(HttpMethod.Delete, $"teams/{id}/members/{studentProfileId}", null, id, "Taken out of the team.", ct)
            : TeamSendAsync(HttpMethod.Put, $"teams/{id}/members/{studentProfileId}", new SaveTeamMemberRequest(position, isCaptain), id, "Saved.", ct);

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> SaveFixture(Guid id, Guid? fixtureId, string? kind, string? title, bool isHome, string? startsAt, string? endsAt, string? place, string? notes, bool asksWhoIsComing, bool tell, CancellationToken ct)
        => TeamSendAsync(fixtureId is null ? HttpMethod.Post : HttpMethod.Put, fixtureId is null ? $"teams/{id}/fixtures" : $"teams/{id}/fixtures/{fixtureId}",
            new SaveFixtureRequest(kind, title, isHome, CommunityFormat.Parse(startsAt) ?? default, CommunityFormat.Parse(endsAt) ?? default, place, notes, asksWhoIsComing, tell), id, "Fixture saved.", ct);

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> CancelFixture(Guid id, Guid fixtureId, string? reason, CancellationToken ct)
        => TeamSendAsync(HttpMethod.Post, $"fixtures/{fixtureId}/cancel", new CancelFixtureRequest(reason), id, "Fixture cancelled. The team was told.", ct);

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> RecordFixture(Guid id, Guid fixtureId, int? ourScore, int? theirScore, string? report, bool tell, CancellationToken ct)
        => TeamSendAsync(HttpMethod.Post, $"fixtures/{fixtureId}/result", new RecordResultRequest(ourScore, theirScore, report, tell), id, "Result saved.", ct);

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> ReplyFixture(Guid id, Guid fixtureId, bool coming, string? note, CancellationToken ct)
        => TeamSendAsync(HttpMethod.Post, $"fixtures/{fixtureId}/reply", new FixtureReplyRequest(null, coming, note), id, "Thank you. The coach sees your answer.", ct);

    // ── Choosing a sport ─────────────────────────────────────────────────────

    /// <summary>Admins: a new choice of sports (no id) or one with its students.</summary>
    [HttpGet]
    public async Task<IActionResult> SportChoice(Guid? id, CancellationToken ct)
    {
        ViewData["Title"] = "Choice of sports";
        if (_api.GetSessionIdentity() is not ({ IsAdmin: true } or { IsSuperAdmin: true })) return RedirectToAction(nameof(Sports));
        var model = new SportChoicePageModel { Message = TempData["PortalMessage"]?.ToString() };
        if (id is { } round)
        {
            var raw = await _api.SendV1Async(HttpMethod.Get, $"sports/choices/{round}", null, ct);
            model.Round = raw.Ok ? ReadJson<SportRoundDto>(raw.Body) : null;
            if (model.Round is null) return SportsDone(raw.Message ?? "Not found.");
        }
        var overview = ReadJson<SportsOverviewDto>((await _api.SendV1Async(HttpMethod.Get, "sports", null, ct)).Body);
        model.Campuses = overview?.Campuses.ToList() ?? [];
        model.WholeSchool = overview?.WholeSchool == true;
        return View(model);
    }

    private async Task<IActionResult> ChoiceSendAsync(HttpMethod method, Guid id, string path, object? body, string done, CancellationToken ct)
    {
        var raw = await _api.SendV1Async(method, $"sports/choices/{id}{path}", body, ct);
        TempData["PortalMessage"] = raw.Ok ? done : raw.Message ?? "That could not be saved.";
        return RedirectToAction(nameof(SportChoice), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveSportChoice(Guid? id, Guid? campusId, string? name, string? details, int levelFrom, int levelTo, int choicesEach, string? closesAt, List<string?>? optionIds,
        List<string?>? optionNames, List<string?>? optionDetails, List<string?>? optionPlaces, CancellationToken ct)
    {
        var options = (optionNames ?? []).Select((n, i) => new SportOptionRequest(Guid.TryParse(optionIds?.ElementAtOrDefault(i), out var o) ? o : null, n, optionDetails?.ElementAtOrDefault(i),
            int.TryParse(optionPlaces?.ElementAtOrDefault(i), out var p) ? p : null)).ToList();
        var raw = await _api.SendV1Async(id is null ? HttpMethod.Post : HttpMethod.Put, id is null ? "sports/choices" : $"sports/choices/{id}",
            new SaveSportRoundRequest(campusId, name, details, levelFrom, levelTo, choicesEach, CommunityFormat.Parse(closesAt) ?? default, options), ct);
        TempData["PortalMessage"] = raw.Ok ? "Saved." : raw.Message ?? "That could not be saved.";
        return RedirectToAction(nameof(SportChoice), new { id = raw.Ok ? ReadJson<SportRoundDto>(raw.Body)?.Round.Id : id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteSportChoice(Guid id, CancellationToken ct)
    {
        var raw = await _api.SendV1Async(HttpMethod.Delete, $"sports/choices/{id}", null, ct);
        if (raw.Ok) return SportsDone("Deleted.");
        TempData["PortalMessage"] = raw.Message ?? "That could not be saved.";
        return RedirectToAction(nameof(SportChoice), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> OpenSportChoice(Guid id, bool tell, CancellationToken ct) => ChoiceSendAsync(HttpMethod.Post, id, "/open", new SportTellRequest(tell), "Students can choose now.", ct);

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> AllocateSports(Guid id, bool keepGiven, CancellationToken ct) => ChoiceSendAsync(HttpMethod.Post, id, "/allocate", new AllocateSportsRequest(keepGiven), "The places are given out.", ct);

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> GiveSport(Guid id, Guid studentProfileId, Guid? optionId, CancellationToken ct)
        => ChoiceSendAsync(HttpMethod.Put, id, $"/students/{studentProfileId}", new GiveSportRequest(optionId), "Saved.", ct);

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> PublishSportChoice(Guid id, bool tell, CancellationToken ct) => ChoiceSendAsync(HttpMethod.Post, id, "/publish", new SportTellRequest(tell), "Published: each student sees their sport.", ct);

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> MakeSportTeams(Guid id, string? season, CancellationToken ct) => ChoiceSendAsync(HttpMethod.Post, id, "/teams", new MakeTeamsRequest(season), "The teams are made. Give each a coach.", ct);

    /// <summary>A student's choices, best first.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ChooseSports(Guid id, List<string?>? optionIds, CancellationToken ct)
    {
        var chosen = (optionIds ?? []).Select(o => Guid.TryParse(o, out var g) ? g : Guid.Empty).Where(g => g != Guid.Empty).ToList();
        var raw = await _api.SendV1Async(HttpMethod.Post, $"sports/choices/{id}/choose", new ChooseSportsRequest(null, chosen), ct);
        return SportsDone(raw.Ok ? "Your choices are saved. You can change them until choosing closes." : raw.Message ?? "That could not be saved.");
    }
}
