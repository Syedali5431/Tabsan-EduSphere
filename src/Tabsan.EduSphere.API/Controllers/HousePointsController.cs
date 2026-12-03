using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tabsan.EduSphere.Application.Interfaces;
using Tabsan.EduSphere.Application.Pastoral;

namespace Tabsan.EduSphere.API.Controllers;

/// <summary>
/// House points (/api/v1/house-points): the leaderboard, houses and who is in them (admins), points given by staff, and a
/// student's or parent's view of their house.
/// </summary>
[ApiController]
[Route("api/v1/house-points")]
[Authorize]
public sealed class HousePointsController : ControllerBase
{
    private readonly HousePointsService _houses;
    private readonly IAccessScopeResolver _scope;

    public HousePointsController(HousePointsService houses, IAccessScopeResolver scope)
    {
        _houses = houses;
        _scope = scope;
    }

    /// <summary>The houses with their points (since ?since=, default all time) and the latest points given.</summary>
    [HttpGet]
    public async Task<IActionResult> Board([FromQuery] DateTime? since, CancellationToken ct) => Answer(await _houses.BoardAsync(Actor(), since, ct));

    [HttpGet("mine")]
    public async Task<IActionResult> Mine(CancellationToken ct) => Answer(await _houses.MineAsync(Actor(), ct));

    [HttpGet("houses/{id:guid}/members")]
    public async Task<IActionResult> Members(Guid id, CancellationToken ct) => Answer(await _houses.MembersAsync(Actor(), id, ct));

    [HttpPost("houses")]
    public async Task<IActionResult> CreateHouse([FromBody] SaveHouseRequest request, CancellationToken ct) => Answer(await _houses.SaveHouseAsync(Actor(), null, request, ct));

    [HttpPut("houses/{id:guid}")]
    public async Task<IActionResult> UpdateHouse(Guid id, [FromBody] SaveHouseRequest request, CancellationToken ct) => Answer(await _houses.SaveHouseAsync(Actor(), id, request, ct));

    /// <summary>Puts students in a house (by profile id or registration number).</summary>
    [HttpPost("members")]
    public async Task<IActionResult> Assign([FromBody] AssignHouseRequest request, CancellationToken ct) => Answer(await _houses.AssignAsync(Actor(), request, ct));

    /// <summary>Sorts students without a house into the houses evenly.</summary>
    [HttpPost("sort")]
    public async Task<IActionResult> Sort(CancellationToken ct) => Answer(await _houses.SortUnassignedAsync(Actor(), ct));

    [HttpPost("awards")]
    public async Task<IActionResult> Award([FromBody] AwardPointsRequest request, CancellationToken ct) => Answer(await _houses.AwardAsync(Actor(), request, DateTime.UtcNow, ct));

    [HttpDelete("awards/{id:guid}")]
    public async Task<IActionResult> RemoveAward(Guid id, CancellationToken ct) => Answer(await _houses.RemoveAwardAsync(Actor(), id, DateTime.UtcNow, ct));

    private IActionResult Answer<T>(PastoralResult<T> result) => result.Ok ? StatusCode(result.Status, result.Value) : StatusCode(result.Status, new { message = result.Error });

    private HouseActor Actor()
    {
        var id = Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var userId) ? userId : Guid.Empty;
        return new HouseActor(id, User.FindFirstValue(ClaimTypes.Role) ?? User.FindFirstValue("role") ?? "", _scope.GetTenantId());
    }
}
