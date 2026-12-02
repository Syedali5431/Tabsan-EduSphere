using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tabsan.EduSphere.Application.Community;

namespace Tabsan.EduSphere.API.Controllers;

/// <summary>
/// Plan M19.7 — polls: everyone votes in the polls for them (in news, in their courses, in the app); teachers ask their
/// classes and admins the school. The service decides who sees, votes and changes what.
/// </summary>
[ApiController]
[Route("api/v1/polls")]
[Authorize]
public sealed class PollsController(PollService polls) : ControllerBase
{
    /// <summary>Polls for the person, optionally of one class or one news post.</summary>
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] Guid? offeringId, [FromQuery] Guid? newsPostId, CancellationToken ct)
        => await MemberAsync(ct) is { } m ? Ok(await polls.ListAsync(m, offeringId, newsPostId, DateTime.UtcNow, ct)) : Unauthorized();

    [HttpGet("manage")]
    public Task<IActionResult> Manage(CancellationToken ct) => As(m => polls.ManageAsync(m, DateTime.UtcNow, ct));

    [HttpGet("{id:guid}")]
    public Task<IActionResult> Get(Guid id, CancellationToken ct) => As(m => polls.GetAsync(m, id, DateTime.UtcNow, ct));

    [HttpPost]
    public Task<IActionResult> Create([FromBody] SavePollRequest request, CancellationToken ct) => As(m => polls.SaveAsync(m, null, request, DateTime.UtcNow, ct));

    [HttpPut("{id:guid}")]
    public Task<IActionResult> Update(Guid id, [FromBody] SavePollRequest request, CancellationToken ct) => As(m => polls.SaveAsync(m, id, request, DateTime.UtcNow, ct));

    [HttpPost("{id:guid}/vote")]
    public Task<IActionResult> Vote(Guid id, [FromBody] PollVoteRequest request, CancellationToken ct) => As(m => polls.VoteAsync(m, id, request, DateTime.UtcNow, ct));

    [HttpPost("{id:guid}/open")]
    public Task<IActionResult> Open(Guid id, CancellationToken ct) => As(m => polls.OpenAsync(m, id, true, DateTime.UtcNow, ct));

    [HttpPost("{id:guid}/close")]
    public Task<IActionResult> Close(Guid id, CancellationToken ct) => As(m => polls.OpenAsync(m, id, false, DateTime.UtcNow, ct));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        if (await MemberAsync(ct) is not { } m) return Unauthorized();
        var result = await polls.DeleteAsync(m, id, ct);
        return result.Ok ? NoContent() : StatusCode(result.Status, new { message = result.Error });
    }

    private async Task<CommunityMember?> MemberAsync(CancellationToken ct)
    {
        var id = Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var userId) ? userId : Guid.Empty;
        var role = User.FindFirstValue(ClaimTypes.Role) ?? User.FindFirstValue("role") ?? string.Empty;
        return id == Guid.Empty ? null : await polls.MemberAsync(id, role, ct);
    }

    private async Task<IActionResult> As<T>(Func<CommunityMember, Task<CommunityResult<T>>> action)
    {
        if (await MemberAsync(HttpContext.RequestAborted) is not { } m) return Unauthorized();
        var result = await action(m);
        return result.Ok ? StatusCode(result.Status, result.Value) : StatusCode(result.Status, new { message = result.Error });
    }
}
