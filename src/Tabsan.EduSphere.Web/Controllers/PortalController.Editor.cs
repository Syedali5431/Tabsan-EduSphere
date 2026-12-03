using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Tabsan.EduSphere.Web.Services;

namespace Tabsan.EduSphere.Web.Controllers;

/// <summary>
/// The content editor's pictures: the editor uploads a picture here (the API checks it is a PNG, JPEG, GIF or WebP of up to
/// 5 MB) and content shows it from /Portal/EditorImage/{id} to people who are signed in.
/// </summary>
public partial class PortalController
{
    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> UploadEditorImage(IFormFile? file, CancellationToken ct)
    {
        if (!_api.IsConnected()) return Unauthorized();
        if (file is null || file.Length == 0) return BadRequest(new { message = "Choose a picture." });
        if (file.Length > 5 * 1024 * 1024) return BadRequest(new { message = "A picture can be up to 5 MB." });
        using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer, ct);
        var raw = await _api.EditorImageUploadAsync(new UploadPart(Path.GetFileName(file.FileName), file.ContentType, buffer.ToArray()), ct);
        if (!raw.Ok) return StatusCode(raw.Status, new { message = raw.Message ?? "The picture could not be added." });
        using var doc = JsonDocument.Parse(raw.Body);
        return Json(new { url = doc.RootElement.GetProperty("url").GetString() });
    }

    [HttpGet]
    public async Task<IActionResult> EditorImage(Guid id, CancellationToken ct)
    {
        if (!_api.IsConnected()) return Unauthorized();
        var image = await _api.EditorImageAsync(id, ct);
        if (image is null) return NotFound();
        Response.Headers.CacheControl = "private, max-age=86400";
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        // Pictures are shown; documents brought in with an imported course are downloaded under their own name.
        if (image.ContentType.StartsWith("image/", StringComparison.Ordinal) && image.ContentType != "image/svg+xml") return File(image.Content, image.ContentType);
        return File(image.Content, image.ContentType, string.IsNullOrWhiteSpace(image.FileName) ? "file" : image.FileName);
    }
}
