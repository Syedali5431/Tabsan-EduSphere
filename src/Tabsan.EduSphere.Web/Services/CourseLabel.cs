namespace Tabsan.EduSphere.Web.Services;

/// <summary>How a course is named in lists.</summary>
public static class CourseLabel
{
    /// <summary>"Algebra (Spring 2026)"; the term is left out when the title already ends with it ("Mathematics (Class 9)").</summary>
    public static string For(string? title, string? term)
        => string.IsNullOrWhiteSpace(term) || (title ?? "").TrimEnd().EndsWith($"({term.Trim()})", StringComparison.OrdinalIgnoreCase) ? title ?? "" : $"{title} ({term})";
}
