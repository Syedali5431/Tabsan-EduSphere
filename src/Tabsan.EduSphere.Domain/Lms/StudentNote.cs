using Tabsan.EduSphere.Domain.Common;

namespace Tabsan.EduSphere.Domain.Lms;

/// <summary>
/// Plan M19.13 — a student's own note, about a course and the page it was written on (or about nothing in particular). Nobody
/// but the student reads it.
/// </summary>
public class StudentNote : BaseEntity
{
    public const int MaxTitleLength = 150;
    public const int MaxBodyLength = 20000;
    public const int MaxPageTitleLength = 200;
    public const int MaxPagePathLength = 400;

    public Guid UserId { get; private set; }
    public Guid? CourseOfferingId { get; private set; }
    public string Title { get; private set; } = default!;
    public string Body { get; private set; } = default!;
    /// <summary>The page it was written on ("Photosynthesis") and its address in the portal (/Portal/…).</summary>
    public string? PageTitle { get; private set; }
    public string? PagePath { get; private set; }
    public bool IsPinned { get; private set; }

    private StudentNote() { }

    public StudentNote(Guid userId, Guid? courseOfferingId, string? title, string? body, string? pageTitle, string? pagePath, bool isPinned)
    {
        UserId = userId;
        if (IsPortalPath(pagePath))
        {
            PagePath = pagePath!.Trim();
            var name = (pageTitle ?? "").Trim();
            PageTitle = name.Length == 0 ? null : name.Length > MaxPageTitleLength ? name[..MaxPageTitleLength] : name;
        }
        Edit(courseOfferingId, title, body, isPinned);
    }

    /// <summary>Only addresses inside the portal: a note never links anywhere else.</summary>
    public static bool IsPortalPath(string? path)
    {
        var p = (path ?? "").Trim();
        return p.Length is > 0 and <= MaxPagePathLength && p.StartsWith("/Portal/", StringComparison.OrdinalIgnoreCase)
               && !p.Contains("..") && !p.Contains('\\') && !p.Contains("//") && !p.Any(char.IsControl);
    }

    public void Edit(Guid? courseOfferingId, string? title, string? body, bool isPinned)
    {
        var text = (body ?? "").ReplaceLineEndings("\n").TrimEnd();
        if (string.IsNullOrWhiteSpace(text) && string.IsNullOrWhiteSpace(title)) throw new ArgumentException("Write something first.");
        if (text.Length > MaxBodyLength) throw new ArgumentException($"A note can be up to {MaxBodyLength} characters.");
        var heading = (title ?? "").Trim();
        // Without a title the first line names the note.
        if (heading.Length == 0) heading = text.TrimStart().Split('\n')[0].Trim();
        Title = heading.Length > MaxTitleLength ? heading[..(MaxTitleLength - 1)].TrimEnd() + "…" : heading;
        Body = text;
        CourseOfferingId = courseOfferingId;
        IsPinned = isPinned;
        Touch();
    }
}
