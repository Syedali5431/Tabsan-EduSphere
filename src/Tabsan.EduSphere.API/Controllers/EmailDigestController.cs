using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tabsan.EduSphere.Application.Notifications;

namespace Tabsan.EduSphere.API.Controllers;

/// <summary>
/// Plan M19.6 — the signed-in person's email summary of unread notifications: the setting, a preview,
/// "send me one now", and the signed "stop these emails" link (no sign-in needed).
/// </summary>
[ApiController]
[Route("api/v1/email-digest")]
[Authorize]
public sealed class EmailDigestController(EmailDigestService digests) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct)
        => UserId() is { } id ? Ok(await digests.GetAsync(id, DateTime.UtcNow, ct)) : Unauthorized();

    [HttpPut]
    public async Task<IActionResult> Save([FromBody] EmailDigestSaveRequest request, CancellationToken ct)
    {
        if (UserId() is not { } id) return Unauthorized();
        if (request is null) return BadRequest(new { message = "Choose how often." });
        var (value, error) = await digests.SaveAsync(id, request, DateTime.UtcNow, ct);
        return error is null ? Ok(value) : BadRequest(new { message = error });
    }

    [HttpGet("preview")]
    public async Task<IActionResult> Preview(CancellationToken ct)
        => UserId() is { } id ? Ok(await digests.PreviewAsync(id, DateTime.UtcNow, ct)) : Unauthorized();

    [HttpPost("send-now")]
    public async Task<IActionResult> SendNow(CancellationToken ct)
    {
        if (UserId() is not { } id) return Unauthorized();
        var (sent, error) = await digests.SendNowAsync(id, DateTime.UtcNow, ct);
        return sent > 0 ? Ok(new { sent }) : BadRequest(new { message = error ?? "Nothing was sent." });
    }

    /// <summary>The link in every summary email: turns the summary off when its signature matches.</summary>
    [AllowAnonymous]
    [HttpPost("stop")]
    public async Task<IActionResult> Stop([FromQuery] Guid u, [FromQuery] string? t, CancellationToken ct)
        => await digests.StopAsync(u, t, DateTime.UtcNow, ct) ? NoContent() : BadRequest(new { message = "This link is not valid." });

    private Guid? UserId() => Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
}
