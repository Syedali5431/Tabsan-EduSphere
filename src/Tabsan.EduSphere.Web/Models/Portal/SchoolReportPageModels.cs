using Tabsan.EduSphere.Application.SchoolReports;

namespace Tabsan.EduSphere.Web.Models.Portal;

/// <summary>Plan M20.1: the sets of reports (admins and teachers), or a student's own reports.</summary>
public sealed class SchoolReportsPageModel
{
    public bool IsConnected { get; set; }
    public string? Message { get; set; }
    public ReportRoundsDto? Rounds { get; set; }
    public List<MyReportDto>? Mine { get; set; }
}

/// <summary>One set of reports: the steps, the courses, the classes and the students of one class.</summary>
public sealed class ReportRoundPageModel
{
    public string? Message { get; set; }
    public required ReportBoardDto Board { get; set; }
    /// <summary>HandedIn, Open (being written or sent back) or Approved.</summary>
    public required string Show { get; set; }
    public ReportClassDto? Class { get; set; }

    public static string ShowOf(ReportCourseDto c) => c.Status is "Writing" or "SentBack" ? "Open" : c.Status;
    public IReadOnlyList<ReportCourseDto> Courses => Board.Courses.Where(c => ShowOf(c) == Show).ToList();
    public IReadOnlyList<ReportStudentDto> Students => Class is { } c ? Board.Students.Where(s => s.DepartmentId == c.DepartmentId && s.Level == c.Level).ToList() : [];
}

public sealed class ReportCoursePageModel
{
    public string? Message { get; set; }
    public required SubjectReportsDto Reports { get; set; }
    public bool AiAvailable { get; set; }
}

public sealed class ReportClassPageModel
{
    public string? Message { get; set; }
    public required GeneralCommentsDto Reports { get; set; }
    public bool AiAvailable { get; set; }
}

public sealed class StudentReportPageModel
{
    public string? Message { get; set; }
    public required StudentReportDto Report { get; set; }
    public bool IsFamily { get; set; }
    public bool AiAvailable { get; set; }
}

/// <param name="Types">The kinds of results shown; none = all.</param>
/// <param name="AllTypes">Those the school has.</param>
public sealed record ReportSettingsModel(string? Name, DateOnly From, DateOnly To, DateTime DueAt, IReadOnlyList<string> Types, bool Ratings, bool Attendance, bool Outcomes, string? Message,
    IReadOnlyList<string> AllTypes);

public static class ReportWords
{
    public static readonly string[] Ratings = ["Excellent", "Good", "Satisfactory", "NeedsImprovement"];

    /// <summary>The English words (the key of the translation) for a rating, a status or how far an outcome is.</summary>
    public static string Of(string? value) => value switch
    {
        "NeedsImprovement" => "Needs improvement",
        "HandedIn" => "Handed in",
        "SentBack" => "Sent back",
        "Writing" => "Being written",
        "mastered" => "Achieved",
        "near" => "Nearly there",
        "below" => "Still learning",
        null or "none" => "—",
        _ => value
    };

    public static string First(string name) => name.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? name;
    public static string Number(decimal? n) => n is { } v ? v.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) : "—";
}
