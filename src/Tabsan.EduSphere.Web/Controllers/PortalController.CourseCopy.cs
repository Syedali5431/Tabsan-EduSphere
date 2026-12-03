using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Tabsan.EduSphere.Application.Lms;
using Tabsan.EduSphere.Web.Models.Portal;
using Tabsan.EduSphere.Web.Services;

namespace Tabsan.EduSphere.Web.Controllers;

/// <summary>
/// Course copy: bring another course's content (last term's, or a template's) into this course, choosing what to copy,
/// moving its dates and deciding whether students see it straight away. Admins share courses as templates here too.
/// The API decides who may copy from and into which course.
/// </summary>
public partial class PortalController
{
    private static readonly JsonSerializerOptions CourseCopyJson = new(JsonSerializerDefaults.Web);

    private static T? ReadCourseCopy<T>(ApiRaw raw) => raw.Ok && !string.IsNullOrWhiteSpace(raw.Body) ? JsonSerializer.Deserialize<T>(raw.Body, CourseCopyJson) : default;

    [HttpGet]
    public async Task<IActionResult> CourseCopy(Guid offeringId, Guid? sourceId, CancellationToken ct)
    {
        ViewData["Title"] = "Copy course content";
        var model = new CourseCopyPageModel
        {
            IsConnected = _api.IsConnected(), OfferingId = offeringId, SourceId = sourceId,
            Message = TempData["PortalMessage"]?.ToString(),
            Result = TempData["CourseCopyResult"] is string done ? JsonSerializer.Deserialize<CourseCopyResultDto>(done, CourseCopyJson) : null,
            Imported = TempData["CourseImportResult"] is string imported ? JsonSerializer.Deserialize<Tabsan.EduSphere.Application.Lms.CourseExchange.CourseImportResultDto>(imported, CourseCopyJson) : null,
            CanShareTemplate = _api.GetSessionIdentity()?.Roles.Any(r => r is "Admin" or "SuperAdmin") == true,
            SyncResults = TempData["TemplateSyncResults"] is string synced ? JsonSerializer.Deserialize<List<TemplateSyncResultDto>>(synced, CourseCopyJson) : null
        };
        if (!model.IsConnected || offeringId == Guid.Empty) return View(model);
        try
        {
            var sources = await _api.CourseCopySendAsync(HttpMethod.Get, $"offerings/{offeringId}/sources", null, ct);
            if (!sources.Ok) { model.Message ??= sources.Message ?? "The courses to copy from could not be loaded."; return View(model); }
            var list = ReadCourseCopy<CourseCopySourcesDto>(sources);
            model.Target = list?.Target;
            model.Sources = list?.Sources.ToList() ?? [];

            if (sourceId is { } source)
            {
                var preview = await _api.CourseCopySendAsync(HttpMethod.Get, $"offerings/{offeringId}/preview?sourceId={source}", null, ct);
                if (preview.Ok) model.Preview = ReadCourseCopy<CourseCopyPreviewDto>(preview);
                else model.Message ??= preview.Message ?? "The course's content could not be loaded.";
            }
            model.History = ReadCourseCopy<List<CourseCopyRunDto>>(await _api.CourseCopySendAsync(HttpMethod.Get, $"offerings/{offeringId}/history", null, ct)) ?? [];
            if (model.CanShareTemplate)
                model.Template = ReadCourseCopy<CourseTemplateDto>(await _api.CourseCopySendAsync(HttpMethod.Get, $"offerings/{offeringId}/template", null, ct));
            if (model.Target?.IsTemplate == true)
                model.Followers = ReadCourseCopy<List<TemplateFollowerDto>>(await _api.CourseCopySendAsync(HttpMethod.Get, $"offerings/{offeringId}/followers", null, ct)) ?? [];
            model.Following = ReadCourseCopy<List<FollowedTemplateDto>>(await _api.CourseCopySendAsync(HttpMethod.Get, $"offerings/{offeringId}/following", null, ct)) ?? [];
        }
        catch (Exception ex) { model.Message ??= ex.Message; }
        return View(model);
    }

    /// <param name="items">Ticked items as "part:id" (parts and ids of <see cref="CourseCopyParts"/>).</param>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CopyCourseContent(Guid offeringId, Guid sourceId, List<string>? items, int shiftDays, bool keepPublished, bool followTemplate,
        CancellationToken ct)
    {
        var parts = new HashSet<string>(StringComparer.Ordinal);
        var ids = new List<Guid>();
        foreach (var value in items ?? [])
        {
            var cut = value.IndexOf(':');
            if (cut <= 0 || !Guid.TryParse(value[(cut + 1)..], out var id)) continue;
            parts.Add(value[..cut]);
            ids.Add(id);
        }
        if (ids.Count == 0)
        {
            TempData["PortalMessage"] = "Choose something to copy.";
            return RedirectToAction(nameof(CourseCopy), new { offeringId, sourceId });
        }

        var raw = await _api.CourseCopySendAsync(HttpMethod.Post, $"offerings/{offeringId}/copy",
            new CourseCopyRequest(sourceId, parts.ToList(), ids, shiftDays, keepPublished, followTemplate), ct);
        if (raw.Ok)
        {
            TempData["CourseCopyResult"] = raw.Body;
            return RedirectToAction(nameof(CourseCopy), new { offeringId });
        }
        TempData["PortalMessage"] = raw.Message ?? "The content could not be copied.";
        return RedirectToAction(nameof(CourseCopy), new { offeringId, sourceId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveCourseTemplate(Guid offeringId, string? name, string? description, string? scope, CancellationToken ct)
    {
        var raw = await _api.CourseCopySendAsync(HttpMethod.Put, $"offerings/{offeringId}/template", new SaveCourseTemplateRequest(name, description, scope), ct);
        TempData["PortalMessage"] = raw.Ok ? "The course is shared as a template." : raw.Message ?? "The template could not be saved.";
        return RedirectToAction(nameof(CourseCopy), new { offeringId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveCourseTemplate(Guid offeringId, CancellationToken ct)
    {
        var raw = await _api.CourseCopySendAsync(HttpMethod.Delete, $"offerings/{offeringId}/template", null, ct);
        TempData["PortalMessage"] = raw.Ok ? "The course is no longer shared as a template." : raw.Message ?? "The template could not be removed.";
        return RedirectToAction(nameof(CourseCopy), new { offeringId });
    }

    /// <summary>The course as a Common Cartridge package (.imscc) for Canvas, Moodle and other systems.</summary>
    [HttpGet]
    public async Task<IActionResult> ExportCourse(Guid offeringId, CancellationToken ct)
    {
        var (file, message) = await _api.CourseExportAsync(offeringId, ct);
        if (file is not null) return File(file.Content, file.ContentType, file.FileName);
        TempData["PortalMessage"] = message ?? "The course could not be exported.";
        return RedirectToAction(nameof(CourseCopy), new { offeringId });
    }

    /// <summary>Brings in a Common Cartridge, a Moodle backup or a QTI quiz file as new modules, hidden from students.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(310L * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 310L * 1024 * 1024)]
    public async Task<IActionResult> ImportCourse(Guid offeringId, IFormFile? file, CancellationToken ct)
    {
        if (file is null || file.Length == 0)
        {
            TempData["PortalMessage"] = "Choose a course file.";
            return RedirectToAction(nameof(CourseCopy), new { offeringId });
        }
        using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer, ct);
        var raw = await _api.CourseImportAsync(offeringId, new UploadPart(Path.GetFileName(file.FileName), file.ContentType, buffer.ToArray()), ct);
        if (raw.Ok) TempData["CourseImportResult"] = raw.Body;
        else TempData["PortalMessage"] = raw.Message ?? "The course file could not be imported.";
        return RedirectToAction(nameof(CourseCopy), new { offeringId });
    }

    // ── Courses that follow a template ──

    /// <summary>Keeps what a sync page shows small: at most a few notes per course.</summary>
    private static string SyncResultsForPage(IEnumerable<TemplateSyncResultDto> results)
        => JsonSerializer.Serialize(results.Select(r => r with { Notes = r.Notes.Take(12).ToList() }).Take(60).ToList(), CourseCopyJson);

    /// <summary>Sends this template's changes to every course that follows it.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SyncTemplateFollowers(Guid offeringId, CancellationToken ct)
    {
        var raw = await _api.CourseCopySendAsync(HttpMethod.Post, $"offerings/{offeringId}/followers/sync", null, ct);
        if (raw.Ok && ReadCourseCopy<List<TemplateSyncResultDto>>(raw) is { } results) TempData["TemplateSyncResults"] = SyncResultsForPage(results);
        else TempData["PortalMessage"] = raw.Message ?? "The changes could not be sent.";
        return Redirect(Url.Action(nameof(CourseCopy), new { offeringId }) + "#template-followers");
    }

    /// <summary>Brings a followed template's latest changes into this course.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SyncFromTemplate(Guid offeringId, Guid templateId, CancellationToken ct)
    {
        var raw = await _api.CourseCopySendAsync(HttpMethod.Post, $"offerings/{offeringId}/following/{templateId}/sync", null, ct);
        if (raw.Ok && ReadCourseCopy<TemplateSyncResultDto>(raw) is { } result) TempData["TemplateSyncResults"] = SyncResultsForPage([result]);
        else TempData["PortalMessage"] = raw.Message ?? "The changes could not be brought in.";
        return Redirect(Url.Action(nameof(CourseCopy), new { offeringId }) + "#template-following");
    }

    /// <summary>Stops, or starts again, this course following a template.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetTemplateFollowing(Guid offeringId, Guid templateId, bool following, CancellationToken ct)
    {
        var raw = await _api.CourseCopySendAsync(HttpMethod.Put, $"offerings/{offeringId}/following/{templateId}", new SetFollowingRequest(following), ct);
        TempData["PortalMessage"] = raw.Ok
            ? following ? "The course follows the template again." : "The course no longer follows the template. Nothing in it has changed."
            : raw.Message ?? "The change could not be saved.";
        return Redirect(Url.Action(nameof(CourseCopy), new { offeringId }) + "#template-following");
    }
}
