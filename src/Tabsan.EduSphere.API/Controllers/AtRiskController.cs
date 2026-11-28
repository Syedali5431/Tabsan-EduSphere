using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tabsan.EduSphere.Application.Insights;
using Tabsan.EduSphere.Application.Interfaces;
using Tabsan.EduSphere.Application.Lms.Activities;

namespace Tabsan.EduSphere.API.Controllers;

/// <summary>Students at risk (/api/v1/at-risk): an explained risk score per student and course, and follow-ups. Staff only.</summary>
[ApiController]
[Route("api/v1/at-risk")]
[Authorize(Roles = "SuperAdmin,Admin,Faculty")]
public sealed class AtRiskController : ControllerBase
{
    private readonly AtRiskService _risk;
    private readonly IAccessScopeResolver _scope;

    public AtRiskController(AtRiskService risk, IAccessScopeResolver scope)
    {
        _risk = risk;
        _scope = scope;
    }

    /// <summary>The courses running now that the caller sees, with how many students are at risk, and students at risk in several courses.</summary>
    [HttpGet("overview")]
    public async Task<IActionResult> Overview(CancellationToken ct) => Answer(await _risk.OverviewAsync(Actor(), DateTime.UtcNow, ct));

    /// <summary>Checks every course the caller sees now.</summary>
    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh(CancellationToken ct) => Answer(await _risk.RefreshAsync(Actor(), DateTime.UtcNow, ct));

    /// <summary>Checks the course now: every student with their score, level and the reasons.</summary>
    [HttpGet("offerings/{offeringId:guid}")]
    public async Task<IActionResult> Course(Guid offeringId, CancellationToken ct) => Answer(await _risk.CourseAsync(Actor(), offeringId, DateTime.UtcNow, ct));

    /// <summary>Records that the student was followed up (with an optional note).</summary>
    [HttpPost("offerings/{offeringId:guid}/students/{studentProfileId:guid}/acknowledge")]
    public async Task<IActionResult> Acknowledge(Guid offeringId, Guid studentProfileId, [FromBody] AcknowledgeRiskRequest? request, CancellationToken ct)
        => Answer(await _risk.AcknowledgeAsync(Actor(), offeringId, studentProfileId, request?.Note, DateTime.UtcNow, ct));

    private IActionResult Answer<T>(ActivityResult<T> result) => result.Ok ? StatusCode(result.Status, result.Value) : StatusCode(result.Status, new { message = result.Error });

    private InsightActor Actor()
    {
        var id = Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var userId) ? userId : Guid.Empty;
        return new InsightActor(id, User.FindFirstValue(ClaimTypes.Role) ?? User.FindFirstValue("role") ?? "", _scope.GetTenantId());
    }
}
