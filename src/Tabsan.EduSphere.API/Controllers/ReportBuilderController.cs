using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tabsan.EduSphere.Application.Insights;
using Tabsan.EduSphere.Application.Interfaces;
using Tabsan.EduSphere.Application.Lms.Activities;

namespace Tabsan.EduSphere.API.Controllers;

/// <summary>
/// Custom reports (/api/v1/report-builder): sources and their columns, saved reports (shared with roles, scheduled),
/// running and downloading them. Whoever runs a report sees only the rows they may see.
/// </summary>
[ApiController]
[Route("api/v1/report-builder")]
[Authorize(Roles = "SuperAdmin,Admin,Faculty")]
public sealed class ReportBuilderController : ControllerBase
{
    private readonly ReportBuilderService _reports;
    private readonly IAccessScopeResolver _scope;

    public ReportBuilderController(ReportBuilderService reports, IAccessScopeResolver scope)
    {
        _reports = reports;
        _scope = scope;
    }

    /// <summary>What reports can be about, their columns (with types) and the filters each type offers.</summary>
    [HttpGet("sources")]
    public IActionResult Sources() => Ok(new
    {
        sources = _reports.Sources().Select(s => new
        {
            s.Key, s.Label, s.Description, s.DefaultColumns,
            columns = s.Columns.Select(c => new { c.Key, c.Label, type = c.Type.ToString() })
        }),
        operators = ReportOperators.ByType.ToDictionary(t => t.Key.ToString(),
            t => t.Value.Select(o => new { op = o.Op, label = o.Label, needsValue = ReportOperators.NeedsValue(o.Op) }))
    });

    [HttpGet("reports")]
    public async Task<IActionResult> List(CancellationToken ct) => Answer(await _reports.ListAsync(Actor(), ct));

    [HttpGet("reports/{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct) => Answer(await _reports.GetAsync(Actor(), id, ct));

    [HttpPost("reports")]
    public async Task<IActionResult> Create([FromBody] SaveCustomReportRequest request, CancellationToken ct)
        => Answer(await _reports.SaveAsync(Actor(), null, request, DateTime.UtcNow, ct));

    [HttpPut("reports/{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] SaveCustomReportRequest request, CancellationToken ct)
        => Answer(await _reports.SaveAsync(Actor(), id, request, DateTime.UtcNow, ct));

    [HttpDelete("reports/{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var result = await _reports.DeleteAsync(Actor(), id, ct);
        return result.Ok ? NoContent() : StatusCode(result.Status, new { message = result.Error });
    }

    /// <summary>Makes the caller their own copy of a report.</summary>
    [HttpPost("reports/{id:guid}/copy")]
    public async Task<IActionResult> Copy(Guid id, CancellationToken ct) => Answer(await _reports.CopyAsync(Actor(), id, DateTime.UtcNow, ct));

    /// <summary>Runs a saved report (at most <paramref name="take"/> rows shown, up to 10,000).</summary>
    [HttpGet("reports/{id:guid}/run")]
    public async Task<IActionResult> Run(Guid id, [FromQuery] int take = ReportBuilderService.DefaultShown, CancellationToken ct = default)
        => Answer(await _reports.RunAsync(Actor(), id, take, DateTime.UtcNow, ct));

    /// <summary>Downloads a saved report: format csv, xlsx or pdf.</summary>
    [HttpGet("reports/{id:guid}/export")]
    public async Task<IActionResult> Export(Guid id, [FromQuery] string? format, CancellationToken ct)
    {
        var result = await _reports.ExportAsync(Actor(), id, format, DateTime.UtcNow, ct);
        return result.Ok ? File(result.Value!.Content, result.Value.ContentType, result.Value.FileName) : StatusCode(result.Status, new { message = result.Error });
    }

    /// <summary>Runs a report without saving it (the builder's preview).</summary>
    [HttpPost("run")]
    public async Task<IActionResult> Preview([FromBody] RunReportRequest request, [FromQuery] int take = ReportBuilderService.DefaultShown, CancellationToken ct = default)
        => Answer(await _reports.PreviewAsync(Actor(), request, take, DateTime.UtcNow, ct));

    /// <summary>Downloads a report without saving it: format csv, xlsx or pdf.</summary>
    [HttpPost("export")]
    public async Task<IActionResult> ExportPreview([FromBody] RunReportRequest request, [FromQuery] string? format, CancellationToken ct)
    {
        var result = await _reports.ExportPreviewAsync(Actor(), request, format, DateTime.UtcNow, ct);
        return result.Ok ? File(result.Value!.Content, result.Value.ContentType, result.Value.FileName) : StatusCode(result.Status, new { message = result.Error });
    }

    private IActionResult Answer<T>(ActivityResult<T> result) => result.Ok ? StatusCode(result.Status, result.Value) : StatusCode(result.Status, new { message = result.Error });

    private InsightActor Actor()
    {
        var id = Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var userId) ? userId : Guid.Empty;
        return new InsightActor(id, User.FindFirstValue(ClaimTypes.Role) ?? User.FindFirstValue("role") ?? "", _scope.GetTenantId());
    }
}
