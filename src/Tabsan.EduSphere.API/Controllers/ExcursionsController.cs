using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tabsan.EduSphere.Application.Community;

namespace Tabsan.EduSphere.API.Controllers;

/// <summary>
/// Excursions (/api/v1/excursions): teachers and admins plan an excursion for one of their events and send it for approval;
/// administrators decide the approval steps; families give consent and pay in one step; staff follow consent and payments
/// and take the roll (with medical alerts) on the day.
/// </summary>
[ApiController]
[Route("api/v1/excursions")]
[Authorize]
public sealed class ExcursionsController : ControllerBase
{
    private readonly ExcursionService _excursions;

    public ExcursionsController(ExcursionService excursions) => _excursions = excursions;

    /// <summary>Staff: the excursions they plan (admins: their school's), approvals waiting for them first.</summary>
    [HttpGet]
    public Task<IActionResult> List(CancellationToken ct) => As(m => _excursions.ListAsync(m, DateTime.UtcNow, ct));

    /// <summary>Staff: events they may plan an excursion for.</summary>
    [HttpGet("event-options")]
    public Task<IActionResult> EventOptions(CancellationToken ct) => As(m => _excursions.EventOptionsAsync(m, DateTime.UtcNow, ct));

    /// <summary>The approval steps the school uses.</summary>
    [HttpGet("steps")]
    public IActionResult Steps() => Ok(_excursions.Steps());

    /// <summary>Parents: each child's excursions with their consent and payment.</summary>
    [HttpGet("family")]
    public Task<IActionResult> Family(CancellationToken ct) => As(m => _excursions.FamilyAsync(m, DateTime.UtcNow, ct));

    [HttpGet("{id:guid}")]
    public Task<IActionResult> Get(Guid id, CancellationToken ct) => As(m => _excursions.GetAsync(m, id, ct));

    [HttpPost]
    public Task<IActionResult> Create([FromBody] SaveExcursionRequest request, CancellationToken ct) => As(m => _excursions.SaveAsync(m, null, request, ct));

    [HttpPut("{id:guid}")]
    public Task<IActionResult> Update(Guid id, [FromBody] SaveExcursionRequest request, CancellationToken ct) => As(m => _excursions.SaveAsync(m, id, request, ct));

    [HttpPost("{id:guid}/submit")]
    public Task<IActionResult> Submit(Guid id, CancellationToken ct) => As(m => _excursions.SubmitAsync(m, id, DateTime.UtcNow, ct));

    /// <summary>An administrator decides the next approval step (a "no" needs a reason).</summary>
    [HttpPost("{id:guid}/decide")]
    public Task<IActionResult> Decide(Guid id, [FromBody] DecideExcursionRequest request, CancellationToken ct) => As(m => _excursions.DecideAsync(m, id, request, DateTime.UtcNow, ct));

    [HttpPost("{id:guid}/cancel")]
    public Task<IActionResult> Cancel(Guid id, [FromBody] CancelExcursionRequest request, CancellationToken ct) => As(m => _excursions.CancelAsync(m, id, request, ct));

    /// <summary>Reminds the families who have not answered or paid (at most hourly).</summary>
    [HttpPost("{id:guid}/remind")]
    public Task<IActionResult> Remind(Guid id, CancellationToken ct) => As(m => _excursions.RemindAsync(m, id, DateTime.UtcNow, ct));

    /// <summary>A parent's consent (or not) for a child, with how they pay.</summary>
    [HttpPost("{id:guid}/answer")]
    public Task<IActionResult> Answer(Guid id, [FromBody] AnswerExcursionRequest request, CancellationToken ct) => As(m => _excursions.AnswerAsync(m, id, request, DateTime.UtcNow, ct));

    /// <summary>The office records a payment: Paid (amount), Waived or Unpaid.</summary>
    [HttpPost("places/{placeId:guid}/payment")]
    public Task<IActionResult> Payment(Guid placeId, [FromBody] RecordExcursionPaymentRequest request, CancellationToken ct) => As(m => _excursions.RecordPaymentAsync(m, placeId, request, DateTime.UtcNow, ct));

    /// <summary>The roll on the day: attended true/false (null clears).</summary>
    [HttpPost("places/{placeId:guid}/attendance")]
    public Task<IActionResult> Attendance(Guid placeId, [FromBody] MarkExcursionAttendanceRequest request, CancellationToken ct) => As(m => _excursions.MarkAttendanceAsync(m, placeId, request, DateTime.UtcNow, ct));

    private async Task<IActionResult> As<T>(Func<CommunityMember, Task<CommunityResult<T>>> action)
    {
        var id = Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var userId) ? userId : Guid.Empty;
        var role = User.FindFirstValue(ClaimTypes.Role) ?? User.FindFirstValue("role") ?? string.Empty;
        if (id == Guid.Empty || await _excursions.MemberAsync(id, role, HttpContext.RequestAborted) is not { } m) return Unauthorized();
        var result = await action(m);
        return result.Ok ? StatusCode(result.Status, result.Value) : StatusCode(result.Status, new { message = result.Error });
    }
}
