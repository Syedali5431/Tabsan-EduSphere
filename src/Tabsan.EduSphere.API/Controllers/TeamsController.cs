using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tabsan.EduSphere.Application.Interfaces;
using Tabsan.EduSphere.Application.LiveClasses;
using Tabsan.EduSphere.Application.Teams;
using Tabsan.EduSphere.Domain.Interfaces;
using Tabsan.EduSphere.Infrastructure.Persistence;

namespace Tabsan.EduSphere.API.Controllers;

/// <summary>
/// Microsoft Teams link under /api/v1/teams, part of the licensed "live_classes" module. Settings: Admin/SuperAdmin.
/// Reading a class's Teams attendance, uploading the attendance file, matching people, linking channels and hiding saved
/// messages: staff of the course's school/campus. The saved chat: those staff and the course's enrolled students.
/// </summary>
[ApiController]
[Route("api/v1/teams")]
[Authorize]
public sealed class TeamsController : ControllerBase
{
    private const string Staff = "SuperAdmin,Admin,Faculty";

    private readonly TeamsService _service;
    private readonly LiveClassService _live;
    private readonly ILiveClassRepository _repo;
    private readonly IAccessScopeResolver _scope;
    private readonly ApplicationDbContext _db;

    public TeamsController(TeamsService service, LiveClassService live, ILiveClassRepository repo, IAccessScopeResolver scope, ApplicationDbContext db)
    {
        _service = service;
        _live = live;
        _repo = repo;
        _scope = scope;
        _db = db;
    }

    // ── settings ──

    [HttpGet("settings")]
    [Authorize(Roles = "SuperAdmin,Admin")]
    public async Task<IActionResult> GetSettings([FromQuery] bool installationDefault, CancellationToken ct)
    {
        var (tenant, denied) = TenantFor(installationDefault);
        if (denied is not null) return denied;
        return Ok(await _service.GetSettingsAsync(tenant, ct));
    }

    [HttpPut("settings")]
    [Authorize(Roles = "SuperAdmin,Admin")]
    public async Task<IActionResult> SaveSettings([FromBody] SaveTeamsSettingsRequest request, [FromQuery] bool installationDefault, CancellationToken ct)
    {
        var (tenant, denied) = TenantFor(installationDefault);
        if (denied is not null) return denied;
        return ToResult(await _service.SaveSettingsAsync(tenant, request, UserId(), ct));
    }

    [HttpPost("settings/test")]
    [Authorize(Roles = "SuperAdmin,Admin")]
    public async Task<IActionResult> Test([FromQuery] bool installationDefault, CancellationToken ct)
    {
        var (tenant, denied) = TenantFor(installationDefault);
        if (denied is not null) return denied;
        var result = await _service.TestAsync(tenant, ct);
        return result.Ok ? Ok(new { message = result.Value }) : StatusCode(result.Status, new { message = result.Error });
    }

    private (Guid? Tenant, IActionResult? Denied) TenantFor(bool installationDefault)
    {
        var tenant = _scope.GetTenantId();
        if (_scope.IsSuperAdmin()) return (installationDefault ? null : tenant, null);
        return installationDefault ? (null, Forbid()) : (tenant, null);
    }

    // ── a class's Teams meeting ──

    [HttpGet("sessions/{sessionId:guid}")]
    [Authorize(Roles = Staff)]
    public async Task<IActionResult> Session(Guid sessionId, CancellationToken ct)
    {
        if (await SessionDeniedAsync(sessionId, ct) is { } denied) return denied;
        return await _service.SessionAsync(sessionId, ct) is { } dto ? Ok(dto) : NotFound();
    }

    [HttpPost("sessions/{sessionId:guid}/import")]
    [Authorize(Roles = Staff)]
    public async Task<IActionResult> Import(Guid sessionId, CancellationToken ct)
    {
        if (await SessionDeniedAsync(sessionId, ct) is { } denied) return denied;
        return ToResult(await _service.ImportAsync(sessionId, UserId(), DateTime.UtcNow, ct));
    }

    [HttpPost("sessions/{sessionId:guid}/attendance-file")]
    [Authorize(Roles = Staff)]
    [RequestSizeLimit(TeamsAttendanceFile.MaxBytes + 64 * 1024)]
    public async Task<IActionResult> AttendanceFile(Guid sessionId, IFormFile? file, CancellationToken ct)
    {
        if (await SessionDeniedAsync(sessionId, ct) is { } denied) return denied;
        if (file is null || file.Length == 0) return BadRequest(new { message = "Choose the attendance file from Teams." });
        if (file.Length > TeamsAttendanceFile.MaxBytes) return BadRequest(new { message = "Choose the attendance file from Teams (up to 5 MB)." });
        using var ms = new MemoryStream();
        await file.CopyToAsync(ms, ct);
        return ToResult(await _service.ImportFileAsync(sessionId, ms.ToArray(), UserId(), DateTime.UtcNow, ct));
    }

    [HttpPost("sessions/{sessionId:guid}/match")]
    [Authorize(Roles = Staff)]
    public async Task<IActionResult> Match(Guid sessionId, [FromBody] MatchTeamsAttendeeRequest request, CancellationToken ct)
    {
        if (await SessionDeniedAsync(sessionId, ct) is { } denied) return denied;
        return ToResult(await _service.MatchAsync(sessionId, request, UserId(), DateTime.UtcNow, ct));
    }

    [HttpPost("offerings/{offeringId:guid}/meetings")]
    [Authorize(Roles = Staff)]
    public async Task<IActionResult> AddMeeting(Guid offeringId, [FromBody] AddTeamsMeetingRequest request, CancellationToken ct)
    {
        if (await OfferingDeniedAsync(offeringId, ct) is { } denied) return denied;
        var result = await _service.AddTeamsMeetingAsync(offeringId, request, UserId(), DateTime.UtcNow, ct);
        if (!result.Ok) return StatusCode(result.Status, new { message = result.Error });
        var read = await _service.ImportAsync(result.Value, UserId(), DateTime.UtcNow, ct);
        return StatusCode(201, new { sessionId = result.Value, import = read.Value, message = read.Error });
    }

    // ── channels ──

    [HttpGet("offerings/{offeringId:guid}/channels")]
    [Authorize(Roles = Staff)]
    public async Task<IActionResult> Channels(Guid offeringId, CancellationToken ct)
    {
        if (await OfferingDeniedAsync(offeringId, ct) is { } denied) return denied;
        return Ok(await _service.ChannelsAsync(offeringId, ct));
    }

    [HttpPost("offerings/{offeringId:guid}/channels")]
    [Authorize(Roles = Staff)]
    public async Task<IActionResult> AddChannel(Guid offeringId, [FromBody] AddTeamsChannelRequest request, CancellationToken ct)
    {
        if (await OfferingDeniedAsync(offeringId, ct) is { } denied) return denied;
        return ToResult(await _service.AddChannelAsync(offeringId, request, UserId(), DateTime.UtcNow, ct));
    }

    [HttpPost("channels/{linkId:guid}/sync")]
    [Authorize(Roles = Staff)]
    public async Task<IActionResult> SyncChannel(Guid linkId, CancellationToken ct)
    {
        if (await _service.OfferingOfChannelAsync(linkId, ct) is not { } offeringId) return NotFound();
        if (await OfferingDeniedAsync(offeringId, ct) is { } denied) return denied;
        var result = await _service.SyncChannelNowAsync(linkId, DateTime.UtcNow, ct);
        return result.Ok ? Ok(new { added = result.Value }) : StatusCode(result.Status, new { message = result.Error });
    }

    [HttpDelete("channels/{linkId:guid}")]
    [Authorize(Roles = Staff)]
    public async Task<IActionResult> RemoveChannel(Guid linkId, CancellationToken ct)
    {
        if (await _service.OfferingOfChannelAsync(linkId, ct) is not { } offeringId) return NotFound();
        if (await OfferingDeniedAsync(offeringId, ct) is { } denied) return denied;
        var result = await _service.RemoveChannelAsync(linkId, UserId(), ct);
        return result.Ok ? NoContent() : StatusCode(result.Status, new { message = result.Error });
    }

    // ── saved chat ──

    [HttpGet("offerings/{offeringId:guid}/messages")]
    public async Task<IActionResult> Messages(Guid offeringId, [FromQuery] Guid? sessionId, [FromQuery] Guid? channelId, [FromQuery] string? search,
        [FromQuery] int page, CancellationToken ct)
    {
        if (await ParticipantDeniedAsync(offeringId, ct) is { } denied) return denied;
        return await _service.ArchiveAsync(offeringId, sessionId, channelId, search, page, IsStaff(), ct) is { } dto ? Ok(dto) : NotFound();
    }

    [HttpPost("messages/{messageId:guid}/hide")]
    [Authorize(Roles = Staff)]
    public async Task<IActionResult> Hide(Guid messageId, [FromQuery] bool hidden, CancellationToken ct)
    {
        if (await _service.OfferingOfMessageAsync(messageId, ct) is not { } offeringId) return NotFound();
        if (await OfferingDeniedAsync(offeringId, ct) is { } denied) return denied;
        var result = await _service.HideMessageAsync(messageId, hidden, UserId(), ct);
        return result.Ok ? Ok(new { hidden = result.Value }) : StatusCode(result.Status, new { message = result.Error });
    }

    // ── helpers ──

    private bool IsStaff() => User.IsInRole("Faculty") || User.IsInRole("Admin") || User.IsInRole("SuperAdmin");

    private Guid UserId() => Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : Guid.Empty;

    private async Task<Guid?> StudentAsync(CancellationToken ct)
    {
        if (Guid.TryParse(User.FindFirstValue("studentProfileId"), out var id)) return id;
        var userId = UserId();
        return await _db.StudentProfiles.AsNoTracking().Where(s => s.UserId == userId).Select(s => (Guid?)s.Id).FirstOrDefaultAsync(ct);
    }

    private async Task<IActionResult?> SessionDeniedAsync(Guid sessionId, CancellationToken ct)
        => await _live.OfferingOfSessionAsync(sessionId, ct) is { } offeringId ? await OfferingDeniedAsync(offeringId, ct) : NotFound();

    /// <summary>Staff within the tenant/campus, or students enrolled in the course.</summary>
    private async Task<IActionResult?> ParticipantDeniedAsync(Guid offeringId, CancellationToken ct)
    {
        if (IsStaff()) return await OfferingDeniedAsync(offeringId, ct);
        if (await _repo.GetOfferingAsync(offeringId, ct) is null) return NotFound();
        return await StudentAsync(ct) is { } sp && await _repo.IsEnrolledAsync(offeringId, sp, ct) ? null : Forbid();
    }

    private async Task<IActionResult?> OfferingDeniedAsync(Guid offeringId, CancellationToken ct)
    {
        var o = await _repo.GetOfferingAsync(offeringId, ct);
        if (o is null) return NotFound();
        if (_scope.IsSuperAdmin()) return null;
        var tenant = _scope.GetTenantId();
        if (tenant.HasValue && o.TenantId != tenant) return Forbid();
        if (!await _scope.CoversOfferingAsync(offeringId, o.CampusId, ct)) return Forbid();
        return null;
    }

    private IActionResult ToResult<T>(LiveResult<T> result)
        => result.Ok ? StatusCode(result.Status, result.Value) : StatusCode(result.Status, new { message = result.Error });
}
