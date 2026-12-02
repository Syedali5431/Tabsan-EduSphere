using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tabsan.EduSphere.Application.Community;
using Tabsan.EduSphere.Application.Interfaces;
using Tabsan.EduSphere.Application.SchoolReports;

namespace Tabsan.EduSphere.API.Controllers;

/// <summary>
/// Plan M20.1 — school reports (/api/v1/school-reports): admins start a round, teachers write about each student, the school approves,
/// and families get the reports. The service decides who sees and changes what. Under the sis licence.
/// </summary>
[ApiController]
[Route("api/v1/school-reports")]
[Authorize]
public sealed class SchoolReportsController(SchoolReportService reports, ISchoolReportPdf pdf, IPortalBrandingService branding) : ControllerBase
{
    private const string Admins = "SuperAdmin,Admin";
    private const string Staff = "SuperAdmin,Admin,Faculty";
    private const string Families = "Student,Parent";

    [HttpGet, Authorize(Roles = Staff)]
    public Task<IActionResult> List(CancellationToken ct) => As(m => reports.ListAsync(m, ct), ct);

    [HttpPost, Authorize(Roles = Admins)]
    public Task<IActionResult> Create([FromBody] SaveReportRoundRequest request, CancellationToken ct) => As(m => reports.SaveRoundAsync(m, null, request, ct), ct);

    [HttpGet("{id:guid}"), Authorize(Roles = Staff)]
    public Task<IActionResult> Get(Guid id, CancellationToken ct) => As(m => reports.GetAsync(m, id, ct), ct);

    /// <summary>The name, period, what is shown and the message. The campus and the classes stay as they were made.</summary>
    [HttpPut("{id:guid}"), Authorize(Roles = Admins)]
    public Task<IActionResult> Save(Guid id, [FromBody] SaveReportRoundRequest request, CancellationToken ct) => As(m => reports.SaveRoundAsync(m, id, request, ct), ct);

    [HttpDelete("{id:guid}"), Authorize(Roles = Admins)]
    public Task<IActionResult> Delete(Guid id, CancellationToken ct) => As(m => reports.DeleteAsync(m, id, ct), ct);

    [HttpPost("{id:guid}/open"), Authorize(Roles = Admins)]
    public Task<IActionResult> Open(Guid id, [FromBody] ReportTellRequest request, CancellationToken ct) => As(m => reports.OpenAsync(m, id, request, DateTime.UtcNow, ct), ct);

    /// <summary>Reminds the teachers who have not finished; the answer is how many were told.</summary>
    [HttpPost("{id:guid}/remind"), Authorize(Roles = Admins)]
    public Task<IActionResult> Remind(Guid id, CancellationToken ct) => As(m => reports.RemindAsync(m, id, ct), ct);

    [HttpPost("{id:guid}/approve-all"), Authorize(Roles = Admins)]
    public Task<IActionResult> ApproveAll(Guid id, CancellationToken ct) => As(m => reports.ApproveAllAsync(m, id, ct), ct);

    [HttpPost("{id:guid}/publish"), Authorize(Roles = Admins)]
    public Task<IActionResult> Publish(Guid id, [FromBody] PublishReportsRequest request, CancellationToken ct) => As(m => reports.PublishAsync(m, id, request, DateTime.UtcNow, ct), ct);

    /// <summary>Who writes the general comments of a class (null: nobody).</summary>
    [HttpPut("{id:guid}/class-teacher"), Authorize(Roles = Admins)]
    public Task<IActionResult> SetClassTeacher(Guid id, [FromBody] SetClassTeacherRequest request, CancellationToken ct) => As(m => reports.SetClassTeacherAsync(m, id, request, ct), ct);

    [HttpGet("{id:guid}/courses/{offeringId:guid}"), Authorize(Roles = Staff)]
    public Task<IActionResult> Course(Guid id, Guid offeringId, CancellationToken ct) => As(m => reports.CourseReportsAsync(m, id, offeringId, ct), ct);

    [HttpPut("{id:guid}/courses/{offeringId:guid}"), Authorize(Roles = Staff)]
    public Task<IActionResult> Write(Guid id, Guid offeringId, [FromBody] WriteSubjectReportsRequest request, CancellationToken ct) => As(m => reports.WriteAsync(m, id, offeringId, request, DateTime.UtcNow, ct), ct);

    [HttpPost("{id:guid}/courses/{offeringId:guid}/decide"), Authorize(Roles = Admins)]
    public Task<IActionResult> Decide(Guid id, Guid offeringId, [FromBody] DecideReportCourseRequest request, CancellationToken ct) => As(m => reports.DecideAsync(m, id, offeringId, request, ct), ct);

    [HttpGet("{id:guid}/general"), Authorize(Roles = Staff)]
    public Task<IActionResult> General(Guid id, [FromQuery] Guid departmentId, [FromQuery] int level, CancellationToken ct) => As(m => reports.ClassReportsAsync(m, id, departmentId, level, ct), ct);

    [HttpPut("{id:guid}/general"), Authorize(Roles = Staff)]
    public Task<IActionResult> WriteGeneral(Guid id, [FromBody] WriteGeneralCommentsRequest request, CancellationToken ct) => As(m => reports.WriteGeneralAsync(m, id, request, ct), ct);

    [HttpGet("{id:guid}/students/{studentProfileId:guid}")]
    public Task<IActionResult> Student(Guid id, Guid studentProfileId, CancellationToken ct) => As(m => reports.StudentAsync(m, id, studentProfileId, DateTime.UtcNow, ct), ct);

    /// <summary>Changes the words of one report; once published the family gets the corrected one.</summary>
    [HttpPut("{id:guid}/students/{studentProfileId:guid}"), Authorize(Roles = Admins)]
    public Task<IActionResult> Correct(Guid id, Guid studentProfileId, [FromBody] CorrectReportRequest request, CancellationToken ct)
        => As(m => reports.CorrectAsync(m, id, studentProfileId, request, DateTime.UtcNow, ct), ct);

    [HttpPut("{id:guid}/students/{studentProfileId:guid}/held"), Authorize(Roles = Admins)]
    public Task<IActionResult> Hold(Guid id, Guid studentProfileId, [FromBody] HoldReportRequest request, CancellationToken ct) => As(m => reports.HoldAsync(m, id, studentProfileId, request, ct), ct);

    [HttpGet("{id:guid}/students/{studentProfileId:guid}/pdf")]
    public Task<IActionResult> StudentPdf(Guid id, Guid studentProfileId, CancellationToken ct)
        => FileAsync(async m => await reports.StudentAsync(m, id, studentProfileId, DateTime.UtcNow, ct) is { Ok: true } one
            ? CommunityResult<IReadOnlyList<StudentReportDto>>.Success([one.Value!]) : CommunityResult<IReadOnlyList<StudentReportDto>>.NotFound("Report not found."), ct);

    /// <summary>The reports of a class in one file, to print (held back ones are left out).</summary>
    [HttpGet("{id:guid}/pdf"), Authorize(Roles = Staff)]
    public Task<IActionResult> ClassPdf(Guid id, [FromQuery] Guid? departmentId, [FromQuery] int? level, CancellationToken ct) => FileAsync(m => reports.PrintAsync(m, id, departmentId, level, ct), ct);

    /// <summary>The published reports of the student or the parent's children (?studentProfileId= of one child).</summary>
    [HttpGet("mine"), Authorize(Roles = Families)]
    public Task<IActionResult> Mine([FromQuery] Guid? studentProfileId, CancellationToken ct) => As(m => reports.MineAsync(m, studentProfileId, ct), ct);

    [HttpGet("phrases"), Authorize(Roles = Staff)]
    public Task<IActionResult> Phrases(CancellationToken ct) => As(m => reports.MyPhrasesAsync(m, ct), ct);

    [HttpPost("phrases"), Authorize(Roles = Staff)]
    public Task<IActionResult> AddPhrase([FromBody] SaveReportPhraseRequest request, CancellationToken ct) => As(m => reports.AddPhraseAsync(m, request, ct), ct);

    [HttpDelete("phrases/{phraseId:guid}"), Authorize(Roles = Staff)]
    public Task<IActionResult> RemovePhrase(Guid phraseId, CancellationToken ct) => As(m => reports.RemovePhraseAsync(m, phraseId, ct), ct);

    private async Task<CommunityMember?> MemberAsync(CancellationToken ct)
        => Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var id) && id != Guid.Empty
            ? await reports.MemberAsync(id, User.FindFirstValue(ClaimTypes.Role) ?? User.FindFirstValue("role") ?? "", ct) : null;

    private async Task<IActionResult> As<T>(Func<CommunityMember, Task<CommunityResult<T>>> action, CancellationToken ct)
    {
        if (await MemberAsync(ct) is not { } m) return Unauthorized();
        var result = await action(m);
        return result.Ok ? StatusCode(result.Status, result.Value) : StatusCode(result.Status, new { message = result.Error });
    }

    private async Task<IActionResult> FileAsync(Func<CommunityMember, Task<CommunityResult<IReadOnlyList<StudentReportDto>>>> read, CancellationToken ct)
    {
        if (await MemberAsync(ct) is not { } m) return Unauthorized();
        var result = await read(m);
        if (!result.Ok) return StatusCode(result.Status, new { message = result.Error });
        var list = result.Value!;
        var first = list[0].Report;
        var name = list.Count == 1 ? $"{first.Round} - {first.Student}" : $"{first.Round} - {first.ClassName}";
        foreach (var c in Path.GetInvalidFileNameChars().Concat("<>:\"/\\|?*")) name = name.Replace(c, '-');
        return File(pdf.Create(list.Select(x => (x.Report, !x.Final, x.PublishedAt, x.CorrectedAt)).ToList(), Logo((await branding.GetAsync(ct)).LogoImage)), "application/pdf", name + ".pdf");
    }

    /// <summary>A logo uploaded in Portal Settings (kept as a data address); other kinds of pictures are left out.</summary>
    private static byte[]? Logo(string? image)
    {
        if (image is null || !(image.StartsWith("data:image/png;base64,", StringComparison.OrdinalIgnoreCase) || image.StartsWith("data:image/jpeg;base64,", StringComparison.OrdinalIgnoreCase))) return null;
        try { return Convert.FromBase64String(image[(image.IndexOf(',') + 1)..]); }
        catch (FormatException) { return null; }
    }
}
