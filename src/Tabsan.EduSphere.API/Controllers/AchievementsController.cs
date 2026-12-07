using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tabsan.EduSphere.Application.Achievements;
using Tabsan.EduSphere.Application.Interfaces;

namespace Tabsan.EduSphere.API.Controllers;

/// <summary>
/// Badges, course certificates and portfolios (/api/v1/achievements). Teachers and admins make and give badges; students
/// see theirs, download certificates and keep portfolios. An award's verification and a portfolio shared by link need no
/// sign-in: their private code is the permission.
/// </summary>
[ApiController]
[Route("api/v1/achievements")]
[Authorize]
public sealed class AchievementsController : ControllerBase
{
    private readonly AchievementService _achievements;
    private readonly IAccessScopeResolver _scope;

    public AchievementsController(AchievementService achievements, IAccessScopeResolver scope)
    {
        _achievements = achievements;
        _scope = scope;
    }

    // ── Badges ──

    /// <summary>A course's badges (?offeringId=) with the school's, or the school's own badges.</summary>
    [HttpGet("badges")]
    public async Task<IActionResult> Badges([FromQuery] Guid? offeringId, CancellationToken ct) => Answer(await _achievements.BadgesAsync(Actor(), offeringId, ct));

    [HttpPost("badges")]
    public async Task<IActionResult> CreateBadge([FromBody] SaveBadgeRequest request, CancellationToken ct)
        => Answer(await _achievements.SaveBadgeAsync(Actor(), null, request, DateTime.UtcNow, ct));

    [HttpPut("badges/{id:guid}")]
    public async Task<IActionResult> UpdateBadge(Guid id, [FromBody] SaveBadgeRequest request, CancellationToken ct)
        => Answer(await _achievements.SaveBadgeAsync(Actor(), id, request, DateTime.UtcNow, ct));

    [HttpPost("badges/{id:guid}/retire")]
    public async Task<IActionResult> RetireBadge(Guid id, CancellationToken ct) => Answer(await _achievements.RetireBadgeAsync(Actor(), id, ct));

    /// <summary>Who has the badge, and who can be given it (?search= finds the school's students for a school badge).</summary>
    [HttpGet("badges/{id:guid}/awards")]
    public async Task<IActionResult> Awards(Guid id, [FromQuery] string? search, CancellationToken ct) => Answer(await _achievements.AwardsAsync(Actor(), id, search, ct));

    [HttpPost("badges/{id:guid}/awards")]
    public async Task<IActionResult> Award(Guid id, [FromBody] AwardBadgeRequest request, CancellationToken ct)
        => Answer(await _achievements.AwardAsync(Actor(), id, request, DateTime.UtcNow, ct));

    [HttpPost("awards/{id:guid}/revoke")]
    public async Task<IActionResult> Revoke(Guid id, CancellationToken ct) => Answer(await _achievements.RevokeAsync(Actor(), id, DateTime.UtcNow, ct));

    [HttpGet("my/badges")]
    public async Task<IActionResult> MyBadges(CancellationToken ct) => Ok(await _achievements.MyBadgesAsync(Actor().UserId, ct));

    /// <summary>The award's certificate (PDF), for its owner and the course's staff.</summary>
    [HttpGet("awards/{id:guid}/certificate")]
    public async Task<IActionResult> Certificate(Guid id, CancellationToken ct)
    {
        var result = await _achievements.CertificateAsync(Actor(), id, null, ct);
        return result.Ok ? File(result.Value.Pdf, "application/pdf", result.Value.FileName) : StatusCode(result.Status, new { message = result.Error });
    }

    /// <summary>What the award's private link shows anyone (404 when there is no such award).</summary>
    [AllowAnonymous]
    [HttpGet("verify/{code}")]
    public async Task<IActionResult> Verify(string code, CancellationToken ct)
        => await _achievements.VerifyAsync(code, ct) is { } v ? Ok(v) : NotFound(new { message = "Not found." });

    /// <summary>The award as an Open Badges 2.0 assertion.</summary>
    [AllowAnonymous]
    [HttpGet("verify/{code}/openbadge")]
    public async Task<IActionResult> OpenBadge(string code, CancellationToken ct)
        => await _achievements.OpenBadgeAsync(code, ct) is { } badge ? new JsonResult(badge) { ContentType = "application/ld+json" } : NotFound(new { message = "Not found." });

    [AllowAnonymous]
    [HttpGet("verify/{code}/certificate")]
    public async Task<IActionResult> VerifiedCertificate(string code, CancellationToken ct)
    {
        var result = await _achievements.CertificateAsync(null, null, code, ct);
        return result.Ok ? File(result.Value.Pdf, "application/pdf", result.Value.FileName) : StatusCode(result.Status, new { message = result.Error });
    }

    // ── Portfolios ──

    [HttpGet("my/portfolios")]
    public async Task<IActionResult> MyPortfolios(CancellationToken ct) => Ok(await _achievements.MyPortfoliosAsync(Actor().UserId, ct));

    /// <summary>The work and badges the student can add to a portfolio.</summary>
    [HttpGet("my/addable")]
    public async Task<IActionResult> Addable(CancellationToken ct)
    {
        var (work, badges) = await _achievements.AddableAsync(Actor().UserId, ct);
        return Ok(new { work, badges });
    }

    /// <summary>Portfolios the school's students shared with staff (?search= by title or name).</summary>
    [HttpGet("portfolios")]
    public async Task<IActionResult> Shared([FromQuery] string? search, CancellationToken ct) => Answer(await _achievements.SharedAsync(Actor(), search, ct));

    [HttpPost("portfolios")]
    public async Task<IActionResult> CreatePortfolio([FromBody] SavePortfolioRequest request, CancellationToken ct)
        => Answer(await _achievements.CreatePortfolioAsync(Actor(), request, DateTime.UtcNow, ct));

    [HttpGet("portfolios/{id:guid}")]
    public async Task<IActionResult> Portfolio(Guid id, CancellationToken ct) => Answer(await _achievements.PortfolioAsync(Actor(), id, ct));

    [HttpPut("portfolios/{id:guid}")]
    public async Task<IActionResult> UpdatePortfolio(Guid id, [FromBody] SavePortfolioRequest request, CancellationToken ct)
        => Answer(await _achievements.UpdatePortfolioAsync(Actor(), id, request, ct));

    [HttpDelete("portfolios/{id:guid}")]
    public async Task<IActionResult> DeletePortfolio(Guid id, CancellationToken ct) => Answer(await _achievements.DeletePortfolioAsync(Actor(), id, ct));

    [HttpPost("portfolios/{id:guid}/entries")]
    public async Task<IActionResult> AddEntry(Guid id, [FromBody] AddPortfolioEntryRequest request, CancellationToken ct)
        => Answer(await _achievements.AddEntryAsync(Actor(), id, request, DateTime.UtcNow, ct));

    [HttpPut("entries/{id:guid}")]
    public async Task<IActionResult> UpdateEntry(Guid id, [FromBody] UpdatePortfolioEntryRequest request, CancellationToken ct)
        => Answer(await _achievements.UpdateEntryAsync(Actor(), id, request, ct));

    [HttpDelete("entries/{id:guid}")]
    public async Task<IActionResult> RemoveEntry(Guid id, CancellationToken ct) => Answer(await _achievements.RemoveEntryAsync(Actor(), id, ct));

    [HttpPost("entries/{id:guid}/move")]
    public async Task<IActionResult> MoveEntry(Guid id, [FromBody] MovePortfolioEntryRequest request, CancellationToken ct)
        => Answer(await _achievements.MoveEntryAsync(Actor(), id, request?.Up ?? true, ct));

    /// <summary>A portfolio shared by link (no sign-in).</summary>
    [AllowAnonymous]
    [HttpGet("shared/{code}")]
    public async Task<IActionResult> SharedPortfolio(string code, CancellationToken ct)
        => await _achievements.SharedPortfolioAsync(code, ct) is { } p ? Ok(p) : NotFound(new { message = "Not found." });

    private IActionResult Answer<T>(AchievementResult<T> result) => result.Ok ? StatusCode(result.Status, result.Value) : StatusCode(result.Status, new { message = result.Error });

    private AchievementActor Actor()
    {
        var id = Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var userId) ? userId : Guid.Empty;
        return new AchievementActor(id, User.FindFirstValue(ClaimTypes.Role) ?? User.FindFirstValue("role") ?? "", _scope.GetTenantId());
    }
}
