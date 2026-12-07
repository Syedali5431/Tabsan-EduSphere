using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tabsan.EduSphere.Application.Interfaces;
using Tabsan.EduSphere.Application.Messaging;

namespace Tabsan.EduSphere.API.Controllers;

/// <summary>
/// Message safeguarding for the school's admins (/api/v1/messages/safeguarding): reported and flagged messages, their
/// review, paused messaging and the school's message settings. Reporting a message is on the messages API, for everyone.
/// </summary>
[ApiController]
[Route("api/v1/messages/safeguarding")]
[Authorize(Roles = "Admin,SuperAdmin")]
public sealed class MessageSafeguardingController : ControllerBase
{
    private readonly MessageSafeguardingService _safeguarding;
    private readonly IAccessScopeResolver _scope;

    public MessageSafeguardingController(MessageSafeguardingService safeguarding, IAccessScopeResolver scope)
    {
        _safeguarding = safeguarding;
        _scope = scope;
    }

    /// <summary>Open reports (or ?closed=true for reviewed ones, ?page= for older), how many are open, and paused messaging.</summary>
    [HttpGet("reports")]
    public async Task<IActionResult> Reports([FromQuery] bool closed, [FromQuery] int page, CancellationToken ct)
        => Answer(await _safeguarding.QueueAsync(Actor(), closed, page, DateTime.UtcNow, ct));

    /// <summary>A report with the messages around it (recorded in the audit log).</summary>
    [HttpGet("reports/{id:guid}")]
    public async Task<IActionResult> Report(Guid id, CancellationToken ct) => Answer(await _safeguarding.DetailAsync(Actor(), id, DateTime.UtcNow, ct));

    [HttpPost("reports/{id:guid}/review")]
    public async Task<IActionResult> Review(Guid id, [FromBody] ReviewMessageReportRequest request, CancellationToken ct)
        => Answer(await _safeguarding.ReviewAsync(Actor(), id, request, DateTime.UtcNow, ct));

    [HttpPost("pauses/{id:guid}/lift")]
    public async Task<IActionResult> LiftPause(Guid id, CancellationToken ct) => Answer(await _safeguarding.LiftPauseAsync(Actor(), id, DateTime.UtcNow, ct));

    [HttpGet("settings")]
    public async Task<IActionResult> Settings(CancellationToken ct) => Answer(await _safeguarding.SettingsAsync(Actor(), ct));

    [HttpPut("settings")]
    public async Task<IActionResult> SaveSettings([FromBody] SaveMessagingSettingsRequest request, CancellationToken ct)
        => Answer(await _safeguarding.SaveSettingsAsync(Actor(), request, ct));

    private IActionResult Answer<T>(MessagingResult<T> result)
        => result.Ok ? Ok(result.Value) : StatusCode(result.Status, new { message = result.Error });

    private SafeguardingActor Actor()
    {
        var id = Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var userId) ? userId : Guid.Empty;
        return new SafeguardingActor(id, User.FindFirstValue(ClaimTypes.Role) ?? User.FindFirstValue("role") ?? "", _scope.GetTenantId());
    }
}
