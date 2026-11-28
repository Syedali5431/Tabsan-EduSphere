using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tabsan.EduSphere.Application.Interfaces;
using Tabsan.EduSphere.Domain.Lms;
using Tabsan.EduSphere.Infrastructure.Persistence;

namespace Tabsan.EduSphere.API.Controllers;

/// <summary>
/// Pictures for the content editor (/api/v1/editor/images): anyone signed in may add one (PNG, JPEG, GIF or WebP up to
/// 5 MB, checked by its first bytes) and see one. The editor stores the portal's address for it in the content.
/// </summary>
[ApiController]
[Route("api/v1/editor")]
[Authorize]
public sealed class EditorController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly IMediaStorageService _storage;

    public EditorController(ApplicationDbContext db, IMediaStorageService storage)
    {
        _db = db;
        _storage = storage;
    }

    [HttpPost("images")]
    [RequestSizeLimit(EditorImage.MaxBytes + 64 * 1024)]
    public async Task<IActionResult> Upload(IFormFile? file, CancellationToken ct)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var userId)) return Unauthorized();
        if (file is null || file.Length == 0) return BadRequest(new { message = "Choose a picture." });
        if (file.Length > EditorImage.MaxBytes) return BadRequest(new { message = "A picture can be up to 5 MB." });

        await using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer, ct);
        var kind = EditorImage.Detect(buffer.GetBuffer().AsSpan(0, (int)Math.Min(buffer.Length, 16)));
        if (kind is not { } type) return BadRequest(new { message = "Add a PNG, JPEG, GIF or WebP picture." });

        buffer.Position = 0;
        var stored = await _storage.SaveAsync(buffer, "editor-images", type.Extension, type.ContentType, null, ct);
        var image = new EditorImage(stored.StorageKey, type.ContentType, stored.Length, userId);
        _db.EditorImages.Add(image);
        await _db.SaveChangesAsync(ct);
        return StatusCode(StatusCodes.Status201Created, new { id = image.Id, url = $"/Portal/EditorImage/{image.Id}" });
    }

    [HttpGet("images/{id:guid}")]
    public async Task<IActionResult> Image(Guid id, CancellationToken ct)
    {
        var image = await _db.EditorImages.AsNoTracking().FirstOrDefaultAsync(i => i.Id == id, ct);
        if (image is null) return NotFound(new { message = "Picture not found." });
        var bytes = await _storage.ReadAsBytesAsync(image.StorageKey, ct);
        if (bytes is null) return NotFound(new { message = "Picture not found." });
        Response.Headers.CacheControl = "private, max-age=86400";
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        if (image.IsPicture) return File(bytes, image.ContentType);
        // Documents brought in with an imported course are downloaded, under their own name.
        var name = (await _storage.GetMetadataAsync(image.StorageKey, ct))?.DownloadFileName ?? "file" + Path.GetExtension(image.StorageKey);
        return File(bytes, image.ContentType, name);
    }
}
