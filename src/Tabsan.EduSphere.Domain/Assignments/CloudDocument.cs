using System.Text.RegularExpressions;

namespace Tabsan.EduSphere.Domain.Assignments;

/// <summary>A Google or Microsoft 365 document recognised from its link.</summary>
/// <param name="Provider">"Google" or "Microsoft".</param>
/// <param name="Kind">Document, Spreadsheet, Presentation, Form or File.</param>
/// <param name="PreviewUrl">An address that shows the document inside a page (null when the link cannot be embedded).</param>
/// <param name="CopyUrl">An address that makes the student their own copy (Google only).</param>
public sealed record CloudDocumentInfo(string Provider, string Kind, string Url, string? PreviewUrl, string? CopyUrl);

/// <summary>
/// Recognises links to Google Docs, Sheets, Slides, Forms and Drive files, and to Word, Excel and PowerPoint documents in
/// OneDrive or SharePoint, so students can hand in a document they work on online and teachers can mark it in a preview.
/// Anything else is not a cloud document.
/// </summary>
public static partial class CloudDocument
{
    public const int MaxUrlLength = 1000;

    public static CloudDocumentInfo? Recognise(string? url)
    {
        var text = (url ?? "").Trim();
        if (text.Length == 0 || text.Length > MaxUrlLength || !Uri.TryCreate(text, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps) return null;
        var host = uri.Host.ToLowerInvariant();

        if (host == "docs.google.com" && GoogleDoc().Match(uri.AbsolutePath) is { Success: true } doc)
        {
            var (type, id) = (doc.Groups[1].Value, doc.Groups[2].Value);
            var kind = type switch { "document" => "Document", "spreadsheets" => "Spreadsheet", "presentation" => "Presentation", _ => "Form" };
            return type == "forms"
                ? new CloudDocumentInfo("Google", kind, text, $"https://docs.google.com/forms/d/{id}/viewform?embedded=true", null)
                : new CloudDocumentInfo("Google", kind, text, $"https://docs.google.com/{type}/d/{id}/preview", $"https://docs.google.com/{type}/d/{id}/copy");
        }
        if (host == "drive.google.com" && GoogleFile().Match(uri.AbsolutePath) is { Success: true } file)
            return new CloudDocumentInfo("Google", "File", text, $"https://drive.google.com/file/d/{file.Groups[1].Value}/preview", null);

        var microsoft = host is "onedrive.live.com" or "1drv.ms" or "office.com" or "www.office.com" || host.EndsWith(".sharepoint.com", StringComparison.Ordinal);
        if (!microsoft) return null;
        var path = uri.AbsolutePath.ToLowerInvariant();
        var kindMs = path.Contains("/:w:") || path.EndsWith(".docx") || text.Contains("app=Word", StringComparison.OrdinalIgnoreCase) ? "Document"
            : path.Contains("/:x:") || path.EndsWith(".xlsx") || text.Contains("app=Excel", StringComparison.OrdinalIgnoreCase) ? "Spreadsheet"
            : path.Contains("/:p:") || path.EndsWith(".pptx") || text.Contains("app=PowerPoint", StringComparison.OrdinalIgnoreCase) ? "Presentation"
            : "File";
        string? preview = null;
        if (host.EndsWith(".sharepoint.com", StringComparison.Ordinal))
            preview = text + (text.Contains('?') ? "&" : "?") + "action=embedview";
        else if (host == "onedrive.live.com")
            preview = OneDriveAction().Replace(text, "/embed?", 1);
        return new CloudDocumentInfo("Microsoft", kindMs, text, preview, null);
    }

    [GeneratedRegex(@"^/(document|spreadsheets|presentation|forms)/d/([A-Za-z0-9_-]{10,})")]
    private static partial Regex GoogleDoc();

    [GeneratedRegex(@"^/file/d/([A-Za-z0-9_-]{10,})")]
    private static partial Regex GoogleFile();

    [GeneratedRegex(@"/(redir|edit|view)\?", RegexOptions.IgnoreCase)]
    private static partial Regex OneDriveAction();
}
