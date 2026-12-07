using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tabsan.EduSphere.Application.AiTools;
using Tabsan.EduSphere.Application.Auth;
using Tabsan.EduSphere.Application.Interfaces;
using Tabsan.EduSphere.Application.Lms.Activities;

namespace Tabsan.EduSphere.API.Controllers;

/// <summary>
/// Plan M19.14 — sign-in cards for students (/api/v1/sign-in-cards): teachers (their courses) and admins (their departments) make
/// and stop cards, and open signing in with them for a lesson. Signing in itself is POST /api/v1/auth/card.
/// </summary>
[ApiController]
[Route("api/v1/sign-in-cards")]
[Authorize(Roles = "SuperAdmin,Admin,Faculty")]
public sealed class SignInCardsController(CardSignInService cards, CourseActivityService people, IAccessScopeResolver scope) : ControllerBase
{
    [HttpGet]
    public Task<IActionResult> Courses(CancellationToken ct) => As(a => cards.CoursesAsync(a, DateTime.UtcNow, ct), ct);

    [HttpGet("{offeringId:guid}")]
    public Task<IActionResult> Course(Guid offeringId, CancellationToken ct) => As(a => cards.CourseAsync(a, offeringId, DateTime.UtcNow, ct), ct);

    /// <summary>New cards; the answer holds the codes, which are not kept and cannot be shown again.</summary>
    [HttpPost("{offeringId:guid}")]
    public Task<IActionResult> Make(Guid offeringId, [FromBody] MakeCardsRequest request, CancellationToken ct) => As(a => cards.MakeAsync(a, offeringId, request, DateTime.UtcNow, ct), ct);

    /// <summary>Opens signing in with cards for some minutes; 0 closes it.</summary>
    [HttpPost("{offeringId:guid}/open")]
    public Task<IActionResult> Open(Guid offeringId, [FromBody] OpenCardSignInRequest request, CancellationToken ct) => As(a => cards.OpenWindowAsync(a, offeringId, request, DateTime.UtcNow, ct), ct);

    /// <summary>A code that works once, within ten minutes (a forgotten password).</summary>
    [HttpPost("{offeringId:guid}/students/{studentProfileId:guid}/now")]
    public Task<IActionResult> Now(Guid offeringId, Guid studentProfileId, CancellationToken ct) => As(a => cards.OneTimeAsync(a, offeringId, studentProfileId, DateTime.UtcNow, ct), ct);

    [HttpDelete("{offeringId:guid}/students/{studentProfileId:guid}")]
    public Task<IActionResult> Stop(Guid offeringId, Guid studentProfileId, CancellationToken ct) => As(a => cards.StopAsync(a, offeringId, studentProfileId, DateTime.UtcNow, ct), ct);

    private async Task<IActionResult> As<T>(Func<ActivityActor, Task<ActivityResult<T>>> action, CancellationToken ct)
    {
        var id = Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var userId) ? userId : Guid.Empty;
        Response.Headers.CacheControl = "no-store"; // codes
        var result = await action(await people.ActorAsync(id, User.FindFirstValue(ClaimTypes.Role) ?? User.FindFirstValue("role") ?? "", scope.GetTenantId(), null, ct));
        return result.Ok ? StatusCode(result.Status, result.Value) : StatusCode(result.Status, new { message = result.Error });
    }
}
