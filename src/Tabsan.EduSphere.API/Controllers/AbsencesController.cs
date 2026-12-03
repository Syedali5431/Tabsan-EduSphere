using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tabsan.EduSphere.Application.Attendance;
using Tabsan.EduSphere.Application.Interfaces;

namespace Tabsan.EduSphere.API.Controllers;

/// <summary>
/// Absence alerts (/api/v1/absences): families see the absences they were told about and explain them; staff see the
/// explanations and accept them (the day's absences become excused) or not.
/// </summary>
[ApiController]
[Route("api/v1/absences")]
[Authorize]
public sealed class AbsencesController : ControllerBase
{
    private readonly AbsenceAlertService _absences;
    private readonly IAccessScopeResolver _scope;

    public AbsencesController(AbsenceAlertService absences, IAccessScopeResolver scope)
    {
        _absences = absences;
        _scope = scope;
    }

    /// <summary>A parent's children's (or a student's own) absences from the last 60 days.</summary>
    [HttpGet("mine")]
    public async Task<IActionResult> Mine(CancellationToken ct) => Answer(await _absences.MineAsync(Actor(), DateTime.UtcNow, ct));

    /// <summary>Staff: absences of their school (admins) or of the students they teach; ?status=Unexplained|Explained|Accepted|NotAccepted.</summary>
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? status, CancellationToken ct) => Answer(await _absences.ListAsync(Actor(), status, DateTime.UtcNow, ct));

    /// <summary>A parent explains an absence: reason (Illness, MedicalAppointment, FamilyReasons, ReligiousOrCulturalDay, Travel, Other) and a note.</summary>
    [HttpPost("{id:guid}/explain")]
    public async Task<IActionResult> Explain(Guid id, [FromBody] ExplainAbsenceRequest request, CancellationToken ct)
        => Answer(await _absences.ExplainAsync(Actor(), id, request, DateTime.UtcNow, ct));

    /// <summary>Staff accept the explanation (absences become excused) or not.</summary>
    [HttpPost("{id:guid}/review")]
    public async Task<IActionResult> Review(Guid id, [FromBody] ReviewAbsenceRequest request, CancellationToken ct)
        => Answer(await _absences.ReviewAsync(Actor(), id, request, DateTime.UtcNow, ct));

    private IActionResult Answer<T>(AbsenceResult<T> result) => result.Ok ? StatusCode(result.Status, result.Value) : StatusCode(result.Status, new { message = result.Error });

    private AbsenceActor Actor()
    {
        var id = Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var userId) ? userId : Guid.Empty;
        return new AbsenceActor(id, User.FindFirstValue(ClaimTypes.Role) ?? User.FindFirstValue("role") ?? "", _scope.GetTenantId());
    }
}
