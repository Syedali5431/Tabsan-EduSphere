namespace Tabsan.EduSphere.Web.Models.Portal;

/// <summary>A course open for enrolment, as the catalogue lists it.</summary>
public sealed record CatalogCourse(
    Guid OfferingId,
    string CourseCode,
    string CourseTitle,
    int CreditHours,
    string? Department,
    string? Term,
    DateTime TermStart,
    DateTime TermEnd,
    string? Teacher,
    int Places,
    int SeatsLeft,
    List<string> Prerequisites,
    string? MyStatus);

/// <summary>The course catalogue: open courses to browse and join, and a box for a teacher's join code.</summary>
public sealed class CourseCatalogPageModel
{
    public bool IsConnected { get; set; }
    public string? Message { get; set; }
    public string? Search { get; set; }
    public List<CatalogCourse> Courses { get; set; } = [];
}
