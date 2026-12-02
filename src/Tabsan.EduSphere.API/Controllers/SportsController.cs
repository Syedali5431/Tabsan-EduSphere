using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tabsan.EduSphere.Application.Community;
using Tabsan.EduSphere.Application.Sports;

namespace Tabsan.EduSphere.API.Controllers;

/// <summary>
/// Plan M19.12 — sports (/api/v1/sports): teams with members, fixtures and results, and students choosing a sport for a season.
/// The service decides who sees and changes what. Under the notifications licence, as events.
/// </summary>
[ApiController]
[Route("api/v1/sports")]
[Authorize]
public sealed class SportsController(SportsService sports) : ControllerBase
{
    private const string Admins = "SuperAdmin,Admin";
    private const string Families = "Student,Parent";

    /// <summary>The teams, the school's matches to come and the latest results.</summary>
    [HttpGet]
    public Task<IActionResult> Overview(CancellationToken ct) => As(m => sports.OverviewAsync(m, DateTime.UtcNow, ct), ct);

    [HttpPost("teams"), Authorize(Roles = Admins)]
    public Task<IActionResult> CreateTeam([FromBody] SaveTeamRequest request, CancellationToken ct) => As(m => sports.SaveTeamAsync(m, null, request, DateTime.UtcNow, ct), ct);

    [HttpGet("teams/{id:guid}")]
    public Task<IActionResult> Team(Guid id, CancellationToken ct) => As(m => sports.TeamAsync(m, id, DateTime.UtcNow, ct), ct);

    [HttpPut("teams/{id:guid}"), Authorize(Roles = Admins)]
    public Task<IActionResult> SaveTeam(Guid id, [FromBody] SaveTeamRequest request, CancellationToken ct) => As(m => sports.SaveTeamAsync(m, id, request, DateTime.UtcNow, ct), ct);

    /// <summary>Students who can be added (?search= name or registration number, at least two letters).</summary>
    [HttpGet("teams/{id:guid}/students")]
    public Task<IActionResult> FindStudents(Guid id, [FromQuery] string? search, CancellationToken ct) => As(m => sports.FindStudentsAsync(m, id, search, ct), ct);

    [HttpPost("teams/{id:guid}/members")]
    public Task<IActionResult> AddMembers(Guid id, [FromBody] AddTeamMembersRequest request, CancellationToken ct) => As(m => sports.AddMembersAsync(m, id, request, DateTime.UtcNow, ct), ct);

    [HttpPut("teams/{id:guid}/members/{studentProfileId:guid}")]
    public Task<IActionResult> SaveMember(Guid id, Guid studentProfileId, [FromBody] SaveTeamMemberRequest request, CancellationToken ct)
        => As(m => sports.SaveMemberAsync(m, id, studentProfileId, request, DateTime.UtcNow, ct), ct);

    [HttpDelete("teams/{id:guid}/members/{studentProfileId:guid}")]
    public Task<IActionResult> RemoveMember(Guid id, Guid studentProfileId, CancellationToken ct) => As(m => sports.RemoveMemberAsync(m, id, studentProfileId, DateTime.UtcNow, ct), ct);

    [HttpPost("teams/{id:guid}/fixtures")]
    public Task<IActionResult> AddFixture(Guid id, [FromBody] SaveFixtureRequest request, CancellationToken ct) => As(m => sports.SaveFixtureAsync(m, id, null, request, DateTime.UtcNow, ct), ct);

    [HttpPut("teams/{id:guid}/fixtures/{fixtureId:guid}")]
    public Task<IActionResult> SaveFixture(Guid id, Guid fixtureId, [FromBody] SaveFixtureRequest request, CancellationToken ct)
        => As(m => sports.SaveFixtureAsync(m, id, fixtureId, request, DateTime.UtcNow, ct), ct);

    [HttpPost("fixtures/{fixtureId:guid}/cancel")]
    public Task<IActionResult> Cancel(Guid fixtureId, [FromBody] CancelFixtureRequest request, CancellationToken ct) => As(m => sports.CancelFixtureAsync(m, fixtureId, request, DateTime.UtcNow, ct), ct);

    [HttpPost("fixtures/{fixtureId:guid}/result")]
    public Task<IActionResult> Result(Guid fixtureId, [FromBody] RecordResultRequest request, CancellationToken ct) => As(m => sports.RecordResultAsync(m, fixtureId, request, DateTime.UtcNow, ct), ct);

    /// <summary>A student, or a parent for a child, says whether they are coming.</summary>
    [HttpPost("fixtures/{fixtureId:guid}/reply"), Authorize(Roles = Families)]
    public Task<IActionResult> Reply(Guid fixtureId, [FromBody] FixtureReplyRequest request, CancellationToken ct) => As(m => sports.ReplyAsync(m, fixtureId, request, DateTime.UtcNow, ct), ct);

    // ── Choosing a sport ──

    [HttpGet("choices"), Authorize(Roles = Admins)]
    public Task<IActionResult> Rounds(CancellationToken ct) => As(m => sports.RoundsAsync(m, DateTime.UtcNow, ct), ct);

    [HttpPost("choices"), Authorize(Roles = Admins)]
    public Task<IActionResult> CreateRound([FromBody] SaveSportRoundRequest request, CancellationToken ct) => As(m => sports.SaveRoundAsync(m, null, request, DateTime.UtcNow, ct), ct);

    [HttpGet("choices/{id:guid}"), Authorize(Roles = Admins)]
    public Task<IActionResult> Round(Guid id, CancellationToken ct) => As(m => sports.RoundAsync(m, id, DateTime.UtcNow, ct), ct);

    [HttpPut("choices/{id:guid}"), Authorize(Roles = Admins)]
    public Task<IActionResult> SaveRound(Guid id, [FromBody] SaveSportRoundRequest request, CancellationToken ct) => As(m => sports.SaveRoundAsync(m, id, request, DateTime.UtcNow, ct), ct);

    [HttpDelete("choices/{id:guid}"), Authorize(Roles = Admins)]
    public Task<IActionResult> DeleteRound(Guid id, CancellationToken ct) => As(m => sports.DeleteRoundAsync(m, id, ct), ct);

    [HttpPost("choices/{id:guid}/open"), Authorize(Roles = Admins)]
    public Task<IActionResult> OpenRound(Guid id, [FromBody] SportTellRequest request, CancellationToken ct) => As(m => sports.OpenRoundAsync(m, id, request, DateTime.UtcNow, ct), ct);

    [HttpPost("choices/{id:guid}/allocate"), Authorize(Roles = Admins)]
    public Task<IActionResult> Allocate(Guid id, [FromBody] AllocateSportsRequest request, CancellationToken ct) => As(m => sports.AllocateAsync(m, id, request, DateTime.UtcNow, ct), ct);

    [HttpPut("choices/{id:guid}/students/{studentProfileId:guid}"), Authorize(Roles = Admins)]
    public Task<IActionResult> Give(Guid id, Guid studentProfileId, [FromBody] GiveSportRequest request, CancellationToken ct)
        => As(m => sports.GiveAsync(m, id, studentProfileId, request, DateTime.UtcNow, ct), ct);

    [HttpPost("choices/{id:guid}/publish"), Authorize(Roles = Admins)]
    public Task<IActionResult> PublishRound(Guid id, [FromBody] SportTellRequest request, CancellationToken ct) => As(m => sports.PublishRoundAsync(m, id, request, DateTime.UtcNow, ct), ct);

    [HttpPost("choices/{id:guid}/teams"), Authorize(Roles = Admins)]
    public Task<IActionResult> MakeTeams(Guid id, [FromBody] MakeTeamsRequest request, CancellationToken ct) => As(m => sports.MakeTeamsAsync(m, id, request, DateTime.UtcNow, ct), ct);

    [HttpGet("choices/mine"), Authorize(Roles = Families)]
    public Task<IActionResult> MyRounds(CancellationToken ct) => As(m => sports.MyRoundsAsync(m, DateTime.UtcNow, ct), ct);

    [HttpPost("choices/{id:guid}/choose"), Authorize(Roles = Families)]
    public Task<IActionResult> Choose(Guid id, [FromBody] ChooseSportsRequest request, CancellationToken ct) => As(m => sports.ChooseAsync(m, id, request, DateTime.UtcNow, ct), ct);

    private async Task<IActionResult> As<T>(Func<CommunityMember, Task<CommunityResult<T>>> action, CancellationToken ct)
    {
        var id = Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var userId) ? userId : Guid.Empty;
        if (id == Guid.Empty || await sports.MemberAsync(id, User.FindFirstValue(ClaimTypes.Role) ?? User.FindFirstValue("role") ?? "", ct) is not { } m) return Unauthorized();
        var result = await action(m);
        return result.Ok ? StatusCode(result.Status, result.Value) : StatusCode(result.Status, new { message = result.Error });
    }
}
