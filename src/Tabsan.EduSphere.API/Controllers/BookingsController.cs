using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tabsan.EduSphere.Application.Community;
using Tabsan.EduSphere.Application.Interfaces;
using Tabsan.EduSphere.Application.Lms.Activities;

namespace Tabsan.EduSphere.API.Controllers;

/// <summary>
/// Bookings (/api/v1/bookings): teachers publish times for a course (parent–teacher interviews or office hours); parents
/// book for their children and students for themselves; either side cancels; reminders the day before.
/// </summary>
[ApiController]
[Route("api/v1/bookings")]
[Authorize]
public sealed class BookingsController : ControllerBase
{
    private readonly BookingService _bookings;
    private readonly IAccessScopeResolver _scope;

    public BookingsController(BookingService bookings, IAccessScopeResolver scope)
    {
        _bookings = bookings;
        _scope = scope;
    }

    /// <summary>What the student or parent can book now, and their upcoming bookings.</summary>
    [HttpGet("open")]
    public async Task<IActionResult> Open(CancellationToken ct) => Answer(await _bookings.OpenAsync(Actor(), DateTime.UtcNow, ct));

    /// <summary>A course's sets of times (staff who run the course).</summary>
    [HttpGet("courses/{offeringId:guid}")]
    public async Task<IActionResult> Course(Guid offeringId, CancellationToken ct) => Answer(await _bookings.CourseSchedulesAsync(Actor(), offeringId, ct));

    [HttpGet("schedules/{id:guid}")]
    public async Task<IActionResult> Schedule(Guid id, CancellationToken ct) => Answer(await _bookings.ScheduleAsync(Actor(), id, DateTime.UtcNow, ct));

    [HttpPost("schedules")]
    public async Task<IActionResult> Create([FromBody] SaveBookingScheduleRequest request, CancellationToken ct)
        => Answer(await _bookings.SaveScheduleAsync(Actor(), null, request, DateTime.UtcNow, ct));

    [HttpPut("schedules/{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] SaveBookingScheduleRequest request, CancellationToken ct)
        => Answer(await _bookings.SaveScheduleAsync(Actor(), id, request, DateTime.UtcNow, ct));

    [HttpDelete("schedules/{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct) => Answer(await _bookings.DeleteScheduleAsync(Actor(), id, DateTime.UtcNow, ct));

    /// <summary>Adds times of the same length between two moments (returns how many were added).</summary>
    [HttpPost("schedules/{id:guid}/slots")]
    public async Task<IActionResult> AddSlots(Guid id, [FromBody] AddBookingSlotsRequest request, CancellationToken ct)
        => Answer(await _bookings.AddSlotsAsync(Actor(), id, request, DateTime.UtcNow, ct));

    [HttpDelete("slots/{slotId:guid}")]
    public async Task<IActionResult> RemoveSlot(Guid slotId, CancellationToken ct) => Answer(await _bookings.RemoveSlotAsync(Actor(), slotId, DateTime.UtcNow, ct));

    /// <summary>Books a time (a parent says which child; an earlier booking in the same set moves).</summary>
    [HttpPost("slots/{slotId:guid}/book")]
    public async Task<IActionResult> Book(Guid slotId, [FromBody] BookSlotRequest? request, CancellationToken ct)
        => Answer(await _bookings.BookAsync(Actor(), slotId, request ?? new BookSlotRequest(null, null), DateTime.UtcNow, ct));

    [HttpPost("{bookingId:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid bookingId, CancellationToken ct) => Answer(await _bookings.CancelAsync(Actor(), bookingId, DateTime.UtcNow, ct));

    private IActionResult Answer<T>(ActivityResult<T> result) => result.Ok ? StatusCode(result.Status, result.Value) : StatusCode(result.Status, new { message = result.Error });

    private BookingActor Actor()
    {
        var id = Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var userId) ? userId : Guid.Empty;
        return new BookingActor(id, User.FindFirstValue(ClaimTypes.Role) ?? User.FindFirstValue("role") ?? "", _scope.GetTenantId());
    }
}
