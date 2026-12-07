using Tabsan.EduSphere.Domain.Common;

namespace Tabsan.EduSphere.Domain.Lms;

/// <summary>A picture added in the content editor (a lesson page, an assignment, an announcement, a discussion post), kept in
/// media storage and shown at /Portal/EditorImage/{id} to people who are signed in.</summary>
public class EditorImage : BaseEntity
{
    public const long MaxBytes = 5 * 1024 * 1024;

    public string StorageKey { get; private set; } = default!;
    public string ContentType { get; private set; } = default!;
    public long Length { get; private set; }
    public Guid UploadedByUserId { get; private set; }

    private EditorImage() { }

    public EditorImage(string storageKey, string contentType, long length, Guid uploadedByUserId)
    {
        StorageKey = storageKey;
        ContentType = contentType;
        Length = length;
        UploadedByUserId = uploadedByUserId;
    }

    public bool IsPicture => ContentType.StartsWith("image/", StringComparison.Ordinal);

    /// <summary>
    /// A file brought in with an imported course: a picture, or a document people download (PDF, Word, Excel, PowerPoint,
    /// text). The type comes from the first bytes (and, for Office files, the name); anything else (web pages, SVG,
    /// scripts, programs) is refused.
    /// </summary>
    public static (string ContentType, string Extension)? DetectImported(string fileName, ReadOnlySpan<byte> head)
    {
        if (Detect(head) is { } picture) return picture;
        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        if (head.Length >= 5 && head[..5].SequenceEqual("%PDF-"u8)) return ("application/pdf", ".pdf");
        var zip = head.Length >= 4 && head[0] == 0x50 && head[1] == 0x4B && head[2] == 0x03 && head[3] == 0x04;
        var ole = head.Length >= 8 && head[..8].SequenceEqual(new byte[] { 0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1 });
        return ext switch
        {
            ".docx" when zip => ("application/vnd.openxmlformats-officedocument.wordprocessingml.document", ext),
            ".xlsx" when zip => ("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", ext),
            ".pptx" when zip => ("application/vnd.openxmlformats-officedocument.presentationml.presentation", ext),
            ".doc" when ole => ("application/msword", ext),
            ".xls" when ole => ("application/vnd.ms-excel", ext),
            ".ppt" when ole => ("application/vnd.ms-powerpoint", ext),
            ".txt" or ".csv" when !head.Contains((byte)0) && !LooksLikeMarkup(head) => (ext == ".csv" ? "text/csv" : "text/plain", ext),
            _ => null
        };
    }

    private static bool LooksLikeMarkup(ReadOnlySpan<byte> head)
    {
        var start = 0;
        while (start < head.Length && head[start] is (byte)' ' or (byte)'\t' or (byte)'\r' or (byte)'\n' or 0xEF or 0xBB or 0xBF) start++;
        return start < head.Length && head[start] == (byte)'<';
    }

    /// <summary>The picture type from the file's first bytes (PNG, JPEG, GIF or WebP), else null; the name and stated
    /// type are not trusted.</summary>
    public static (string ContentType, string Extension)? Detect(ReadOnlySpan<byte> head)
    {
        if (head.Length >= 8 && head[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A })) return ("image/png", ".png");
        if (head.Length >= 3 && head[0] == 0xFF && head[1] == 0xD8 && head[2] == 0xFF) return ("image/jpeg", ".jpg");
        if (head.Length >= 6 && head[..4].SequenceEqual("GIF8"u8) && (head[4] == (byte)'7' || head[4] == (byte)'9') && head[5] == (byte)'a') return ("image/gif", ".gif");
        if (head.Length >= 12 && head[..4].SequenceEqual("RIFF"u8) && head[8..12].SequenceEqual("WEBP"u8)) return ("image/webp", ".webp");
        return null;
    }
}
