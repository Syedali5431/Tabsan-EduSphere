using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tabsan.EduSphere.Application.Interfaces;
using Tabsan.EduSphere.Application.Medical;

namespace Tabsan.EduSphere.API.Controllers;

/// <summary>
/// Student medical records (/api/v1/medical): admins keep them, teachers see the alerts of the students they teach, parents
/// see and add to their own children's. Every staff look at a record and every change is audited.
/// </summary>
[ApiController]
[Route("api/v1/medical")]
[Authorize]
public sealed class MedicalController : ControllerBase
{
    private readonly MedicalRecordService _medical;
    private readonly IAccessScopeResolver _scope;

    public MedicalController(MedicalRecordService medical, IAccessScopeResolver scope)
    {
        _medical = medical;
        _scope = scope;
    }

    /// <summary>Admins: students with medical information (?q= searches every student) and medicines expiring soon.</summary>
    [HttpGet]
    public async Task<IActionResult> Overview([FromQuery] string? q, CancellationToken ct) => Answer(await _medical.OverviewAsync(Actor(), q, DateTime.UtcNow, ct));

    /// <summary>Parents: their children.</summary>
    [HttpGet("children")]
    public async Task<IActionResult> Children(CancellationToken ct) => Answer(await _medical.ChildrenAsync(Actor(), ct));

    /// <summary>Teachers: alerts for the students they teach; admins: for their school.</summary>
    [HttpGet("alerts")]
    public async Task<IActionResult> Alerts(CancellationToken ct) => Answer(await _medical.AlertsAsync(Actor(), ct));

    [HttpGet("students/{studentId:guid}")]
    public async Task<IActionResult> Record(Guid studentId, CancellationToken ct) => Answer(await _medical.RecordAsync(Actor(), studentId, DateTime.UtcNow, ct));

    [HttpPut("students/{studentId:guid}/profile")]
    public async Task<IActionResult> Profile(Guid studentId, [FromBody] SaveMedicalProfileRequest request, CancellationToken ct)
        => Answer(await _medical.SaveProfileAsync(Actor(), studentId, request, DateTime.UtcNow, ct));

    [HttpPost("students/{studentId:guid}/conditions")]
    public async Task<IActionResult> AddCondition(Guid studentId, [FromBody] SaveConditionRequest request, CancellationToken ct)
        => Answer(await _medical.SaveConditionAsync(Actor(), studentId, null, request, DateTime.UtcNow, ct));

    [HttpPut("students/{studentId:guid}/conditions/{id:guid}")]
    public async Task<IActionResult> UpdateCondition(Guid studentId, Guid id, [FromBody] SaveConditionRequest request, CancellationToken ct)
        => Answer(await _medical.SaveConditionAsync(Actor(), studentId, id, request, DateTime.UtcNow, ct));

    [HttpDelete("students/{studentId:guid}/conditions/{id:guid}")]
    public async Task<IActionResult> RemoveCondition(Guid studentId, Guid id, CancellationToken ct)
        => Answer(await _medical.RemoveConditionAsync(Actor(), studentId, id, DateTime.UtcNow, ct));

    [HttpPost("students/{studentId:guid}/medications")]
    public async Task<IActionResult> AddMedication(Guid studentId, [FromBody] SaveMedicationRequest request, CancellationToken ct)
        => Answer(await _medical.SaveMedicationAsync(Actor(), studentId, null, request, DateTime.UtcNow, ct));

    [HttpPut("students/{studentId:guid}/medications/{id:guid}")]
    public async Task<IActionResult> UpdateMedication(Guid studentId, Guid id, [FromBody] SaveMedicationRequest request, CancellationToken ct)
        => Answer(await _medical.SaveMedicationAsync(Actor(), studentId, id, request, DateTime.UtcNow, ct));

    [HttpDelete("students/{studentId:guid}/medications/{id:guid}")]
    public async Task<IActionResult> RemoveMedication(Guid studentId, Guid id, CancellationToken ct)
        => Answer(await _medical.RemoveMedicationAsync(Actor(), studentId, id, DateTime.UtcNow, ct));

    /// <summary>Admins: mark a condition or medicine a parent added as checked.</summary>
    [HttpPost("students/{studentId:guid}/check/{id:guid}")]
    public async Task<IActionResult> Check(Guid studentId, Guid id, CancellationToken ct) => Answer(await _medical.CheckAsync(Actor(), studentId, id, DateTime.UtcNow, ct));

    /// <summary>Admins: a sick-bay visit (the parents are told).</summary>
    [HttpPost("students/{studentId:guid}/visits")]
    public async Task<IActionResult> Visit(Guid studentId, [FromBody] RecordSickBayRequest request, CancellationToken ct)
        => Answer(await _medical.RecordVisitAsync(Actor(), studentId, request, DateTime.UtcNow, ct));

    private IActionResult Answer<T>(MedicalResult<T> result) => result.Ok ? StatusCode(result.Status, result.Value) : StatusCode(result.Status, new { message = result.Error });

    private MedicalActor Actor()
    {
        var id = Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var userId) ? userId : Guid.Empty;
        return new MedicalActor(id, User.FindFirstValue(ClaimTypes.Role) ?? User.FindFirstValue("role") ?? "", _scope.GetTenantId());
    }
}
