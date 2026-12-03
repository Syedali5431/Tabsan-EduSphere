using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tabsan.EduSphere.Application.Community;
using Tabsan.EduSphere.Application.Facilities;

namespace Tabsan.EduSphere.API.Controllers;

/// <summary>
/// Plan M19.10 — booking rooms and equipment (/api/v1/facilities): staff see a day with the timetable's lessons and everybody's
/// bookings and book what is free; admins decide what can be booked and approve bookings. Under the attendance licence, as the timetable.
/// </summary>
[ApiController]
[Route("api/v1/facilities")]
[Authorize(Roles = "SuperAdmin,Admin,Faculty,Finance")]
public sealed class FacilitiesController(FacilityService facilities) : ControllerBase
{
    private const string Admins = "SuperAdmin,Admin";

    /// <summary>Everything that can be booked, with what is on that day (?date=2026-12-03).</summary>
    [HttpGet("day")]
    public Task<IActionResult> Day([FromQuery] DateOnly date, CancellationToken ct) => As(m => facilities.DayAsync(m, date, ct), ct);

    [HttpGet("bookings/mine")]
    public Task<IActionResult> Mine(CancellationToken ct) => As(m => facilities.MineAsync(m, DateTime.UtcNow, ct), ct);

    [HttpGet("bookings/waiting"), Authorize(Roles = Admins)]
    public Task<IActionResult> Waiting(CancellationToken ct) => As(m => facilities.WaitingAsync(m, DateTime.UtcNow, ct), ct);

    /// <summary>Books a room or equipment, once or every week; 409 when it is taken.</summary>
    [HttpPost("bookings")]
    public Task<IActionResult> Book([FromBody] BookResourceRequest request, CancellationToken ct) => As(m => facilities.BookAsync(m, request, DateTime.UtcNow, ct), ct);

    [HttpPost("bookings/{id:guid}/decide"), Authorize(Roles = Admins)]
    public Task<IActionResult> Decide(Guid id, [FromBody] DecideResourceBookingRequest request, CancellationToken ct) => As(m => facilities.DecideAsync(m, id, request, ct), ct);

    [HttpPost("bookings/{id:guid}/cancel")]
    public Task<IActionResult> Cancel(Guid id, [FromBody] CancelResourceBookingRequest request, CancellationToken ct) => As(m => facilities.CancelAsync(m, id, request, ct), ct);

    /// <summary>What can be booked, also what is switched off, and the timetable's rooms that cannot be booked yet.</summary>
    [HttpGet("resources"), Authorize(Roles = Admins)]
    public Task<IActionResult> Resources(CancellationToken ct) => As(m => facilities.ManageAsync(m, ct), ct);

    [HttpPost("resources"), Authorize(Roles = Admins)]
    public Task<IActionResult> Create([FromBody] SaveResourceRequest request, CancellationToken ct) => As(m => facilities.SaveResourceAsync(m, null, request, ct), ct);

    [HttpPut("resources/{id:guid}"), Authorize(Roles = Admins)]
    public Task<IActionResult> Save(Guid id, [FromBody] SaveResourceRequest request, CancellationToken ct) => As(m => facilities.SaveResourceAsync(m, id, request, ct), ct);

    [HttpPost("resources/timetable-rooms"), Authorize(Roles = Admins)]
    public Task<IActionResult> AddTimetableRooms([FromBody] AddTimetableRoomsRequest request, CancellationToken ct) => As(m => facilities.AddTimetableRoomsAsync(m, request, ct), ct);

    private async Task<IActionResult> As<T>(Func<CommunityMember, Task<CommunityResult<T>>> action, CancellationToken ct)
    {
        var id = Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var userId) ? userId : Guid.Empty;
        if (id == Guid.Empty || await facilities.MemberAsync(id, User.FindFirstValue(ClaimTypes.Role) ?? User.FindFirstValue("role") ?? "", ct) is not { } m) return Unauthorized();
        var result = await action(m);
        return result.Ok ? StatusCode(result.Status, result.Value) : StatusCode(result.Status, new { message = result.Error });
    }
}
