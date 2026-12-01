using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tabsan.EduSphere.Application.Interfaces;
using Tabsan.EduSphere.Application.Lms.Activities;
using Tabsan.EduSphere.Infrastructure.Persistence;

namespace Tabsan.EduSphere.API.Controllers;

/// <summary>
/// A course's join code (/api/v1/courses/{offeringId}/join-code): the teacher turns it on, shares it, makes a new one or
/// turns it off; students type it to join (POST /api/v1/enrollment/join).
/// </summary>
[ApiController]
[Route("api/v1/courses/{offeringId:guid}/join-code")]
[Authorize(Roles = "SuperAdmin,Admin,Faculty")]
public sealed class CourseJoinCodeController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly CourseActivityService _activities;
    private readonly IAccessScopeResolver _scope;

    public CourseJoinCodeController(ApplicationDbContext db, CourseActivityService activities, IAccessScopeResolver scope)
    {
        _db = db;
        _activities = activities;
        _scope = scope;
    }

    [HttpGet]
    public async Task<IActionResult> Get(Guid offeringId, CancellationToken ct)
    {
        if (await DeniedAsync(offeringId, ct) is { } denied) return denied;
        var code = await _db.CourseOfferings.AsNoTracking().Where(o => o.Id == offeringId).Select(o => o.JoinCode).FirstOrDefaultAsync(ct);
        return Ok(new { joinCode = code });
    }

    /// <summary>Turns on a new join code (an old one stops working).</summary>
    [HttpPost]
    public async Task<IActionResult> Renew(Guid offeringId, CancellationToken ct)
    {
        if (await DeniedAsync(offeringId, ct) is { } denied) return denied;
        var offering = await _db.CourseOfferings.FirstAsync(o => o.Id == offeringId, ct);
        for (var attempt = 0; ; attempt++)
        {
            var code = offering.NewJoinCode();
            if (!await _db.CourseOfferings.AnyAsync(o => o.Id != offeringId && o.JoinCode == code, ct) || attempt >= 5) break;
        }
        await _db.SaveChangesAsync(ct);
        return Ok(new { joinCode = offering.JoinCode });
    }

    [HttpDelete]
    public async Task<IActionResult> Remove(Guid offeringId, CancellationToken ct)
    {
        if (await DeniedAsync(offeringId, ct) is { } denied) return denied;
        var offering = await _db.CourseOfferings.FirstAsync(o => o.Id == offeringId, ct);
        offering.RemoveJoinCode();
        await _db.SaveChangesAsync(ct);
        return Ok(new { joinCode = (string?)null });
    }

    private async Task<IActionResult?> DeniedAsync(Guid offeringId, CancellationToken ct)
    {
        if (!await _db.CourseOfferings.AnyAsync(o => o.Id == offeringId, ct)) return NotFound(new { message = "Course not found." });
        var id = Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var userId) ? userId : Guid.Empty;
        var actor = new ActivityActor(id, User.FindFirstValue(ClaimTypes.Role) ?? User.FindFirstValue("role") ?? "", _scope.GetTenantId(), null);
        return await _activities.CanManageOfferingAsync(actor, offeringId, ct) ? null : StatusCode(403, new { message = "You cannot change this course." });
    }
}
