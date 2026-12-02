using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tabsan.EduSphere.Application.Lms;

namespace Tabsan.EduSphere.API.Controllers;

/// <summary>Plan M19.13 — a student's own notes (/api/v1/notebook). Nobody else can read them, whatever their role.</summary>
[ApiController]
[Route("api/v1/notebook")]
[Authorize(Roles = "Student")]
public sealed class NotebookController(NotebookService notebook) : ControllerBase
{
    /// <summary>The notes: of a course (?offeringId=), of a page (?page=/Portal/…), or with some words (?search=).</summary>
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] Guid? offeringId, [FromQuery] string? page, [FromQuery] string? search, CancellationToken ct)
        => Ok(await notebook.ListAsync(UserId(), offeringId, page, search, ct));

    [HttpPost]
    public async Task<IActionResult> Add([FromBody] SaveNoteRequest request, CancellationToken ct) => Answer(await notebook.SaveAsync(UserId(), null, request, ct));

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Save(Guid id, [FromBody] SaveNoteRequest request, CancellationToken ct) => Answer(await notebook.SaveAsync(UserId(), id, request, ct));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct) => Answer(await notebook.DeleteAsync(UserId(), id, ct));

    /// <summary>All notes (or one course's) as a text file.</summary>
    [HttpGet("export")]
    public async Task<IActionResult> Export([FromQuery] Guid? offeringId, CancellationToken ct)
        => File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(await notebook.ExportAsync(UserId(), offeringId, ct))).ToArray(), "text/plain; charset=utf-8", "my-notebook.txt");

    private IActionResult Answer<T>(NoteResult<T> r) => r.Ok ? StatusCode(r.Status, r.Value) : StatusCode(r.Status, new { message = r.Error });

    private Guid UserId() => Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var id) ? id : Guid.Empty;
}
