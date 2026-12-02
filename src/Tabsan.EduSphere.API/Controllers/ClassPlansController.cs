using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tabsan.EduSphere.Application.AiTools;
using Tabsan.EduSphere.Application.Classes;
using Tabsan.EduSphere.Application.Interfaces;
using Tabsan.EduSphere.Application.Lms.Activities;

namespace Tabsan.EduSphere.API.Controllers;

/// <summary>
/// Plan M19.9 — the class builder (/api/v1/class-plans): admins plan the classes of a year level, balance them and publish
/// them; students and parents name friends (parents also students to keep apart) and see the class once it is published;
/// teachers make requests about students they teach. Under the sis licence.
/// </summary>
[ApiController]
[Route("api/v1/class-plans")]
[Authorize]
public sealed class ClassPlansController(ClassPlanService plans, CourseActivityService people, IAccessScopeResolver scope) : ControllerBase
{
    private const string Admins = "Admin,SuperAdmin";

    [HttpGet, Authorize(Roles = Admins)]
    public Task<IActionResult> List(CancellationToken ct) => As(a => plans.ListAsync(a, DateTime.UtcNow, ct), ct);

    /// <summary>The year levels with students the admin may plan.</summary>
    [HttpGet("levels"), Authorize(Roles = Admins)]
    public Task<IActionResult> Levels(CancellationToken ct) => As(a => plans.LevelsAsync(a, ct), ct);

    [HttpPost, Authorize(Roles = Admins)]
    public Task<IActionResult> Create([FromBody] CreateClassPlanRequest request, CancellationToken ct) => As(a => plans.CreateAsync(a, request, DateTime.UtcNow, ct), ct);

    [HttpGet("{id:guid}"), Authorize(Roles = Admins)]
    public Task<IActionResult> Get(Guid id, CancellationToken ct) => As(a => plans.GetAsync(a, id, DateTime.UtcNow, ct), ct);

    [HttpPut("{id:guid}"), Authorize(Roles = Admins)]
    public Task<IActionResult> Save(Guid id, [FromBody] SaveClassPlanRequest request, CancellationToken ct) => As(a => plans.SaveAsync(a, id, request, DateTime.UtcNow, ct), ct);

    [HttpDelete("{id:guid}"), Authorize(Roles = Admins)]
    public Task<IActionResult> Delete(Guid id, CancellationToken ct) => As(a => plans.DeleteAsync(a, id, ct), ct);

    /// <summary>Adds students who joined the level since and takes out those who left.</summary>
    [HttpPost("{id:guid}/sync"), Authorize(Roles = Admins)]
    public Task<IActionResult> Sync(Guid id, CancellationToken ct) => As(a => plans.SyncAsync(a, id, DateTime.UtcNow, ct), ct);

    [HttpPost("{id:guid}/balance"), Authorize(Roles = Admins)]
    public Task<IActionResult> Balance(Guid id, [FromBody] BalanceClassesRequest request, CancellationToken ct) => As(a => plans.BalanceAsync(a, id, request, DateTime.UtcNow, ct), ct);

    /// <summary>Puts a student in a class (null: in none).</summary>
    [HttpPut("{id:guid}/students/{studentProfileId:guid}/class"), Authorize(Roles = Admins)]
    public Task<IActionResult> Place(Guid id, Guid studentProfileId, [FromBody] PlaceStudentRequest request, CancellationToken ct)
        => As(a => plans.PlaceAsync(a, id, studentProfileId, request, DateTime.UtcNow, ct), ct);

    /// <summary>Whether balancing leaves the student where they are, and the group to spread over the classes.</summary>
    [HttpPut("{id:guid}/students/{studentProfileId:guid}"), Authorize(Roles = Admins)]
    public Task<IActionResult> SaveStudent(Guid id, Guid studentProfileId, [FromBody] SaveClassStudentRequest request, CancellationToken ct)
        => As(a => plans.SaveStudentAsync(a, id, studentProfileId, request, DateTime.UtcNow, ct), ct);

    [HttpPost("{id:guid}/requests/open"), Authorize(Roles = Admins)]
    public Task<IActionResult> OpenRequests(Guid id, [FromBody] OpenClassRequestsRequest request, CancellationToken ct) => As(a => plans.OpenRequestsAsync(a, id, request, DateTime.UtcNow, ct), ct);

    [HttpPost("{id:guid}/requests/close"), Authorize(Roles = Admins)]
    public Task<IActionResult> CloseRequests(Guid id, CancellationToken ct) => As(a => plans.CloseRequestsAsync(a, id, DateTime.UtcNow, ct), ct);

    /// <summary>A student or parent (by name), a teacher or an admin (two students) asks for two students together or apart.</summary>
    [HttpPost("{id:guid}/requests")]
    public Task<IActionResult> AddRequest(Guid id, [FromBody] AddClassRequestRequest request, CancellationToken ct) => As(a => plans.AddRequestAsync(a, id, request, DateTime.UtcNow, ct), ct);

    [HttpPut("{id:guid}/requests/{requestId:guid}"), Authorize(Roles = Admins)]
    public Task<IActionResult> DecideRequest(Guid id, Guid requestId, [FromBody] DecideClassRequestRequest request, CancellationToken ct)
        => As(a => plans.DecideRequestAsync(a, id, requestId, request, DateTime.UtcNow, ct), ct);

    [HttpDelete("{id:guid}/requests/{requestId:guid}")]
    public Task<IActionResult> RemoveRequest(Guid id, Guid requestId, CancellationToken ct) => As(a => plans.RemoveRequestAsync(a, id, requestId, DateTime.UtcNow, ct), ct);

    [HttpPost("{id:guid}/publish"), Authorize(Roles = Admins)]
    public Task<IActionResult> Publish(Guid id, [FromBody] PublishClassPlanRequest request, CancellationToken ct) => As(a => plans.PublishAsync(a, id, request, DateTime.UtcNow, ct), ct);

    [HttpPost("{id:guid}/reopen"), Authorize(Roles = Admins)]
    public Task<IActionResult> Reopen(Guid id, CancellationToken ct) => As(a => plans.ReopenAsync(a, id, DateTime.UtcNow, ct), ct);

    /// <summary>Students and parents: requests they may send, and the class once it is published.</summary>
    [HttpGet("family"), Authorize(Roles = "Student,Parent")]
    public Task<IActionResult> Family(CancellationToken ct) => As(a => plans.FamilyAsync(a, DateTime.UtcNow, ct), ct);

    /// <summary>Teachers: the plans with students they teach and the requests they made.</summary>
    [HttpGet("teaching"), Authorize(Roles = "Faculty")]
    public Task<IActionResult> Teaching(CancellationToken ct) => As(a => plans.TeachingAsync(a, DateTime.UtcNow, ct), ct);

    private async Task<IActionResult> As<T>(Func<ActivityActor, Task<ActivityResult<T>>> action, CancellationToken ct)
    {
        var id = Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var userId) ? userId : Guid.Empty;
        var student = Guid.TryParse(User.FindFirstValue("studentProfileId"), out var s) ? s : (Guid?)null;
        var result = await action(await people.ActorAsync(id, User.FindFirstValue(ClaimTypes.Role) ?? User.FindFirstValue("role") ?? "", scope.GetTenantId(), student, ct));
        return result.Ok ? StatusCode(result.Status, result.Value) : StatusCode(result.Status, new { message = result.Error });
    }
}
