namespace Tabsan.EduSphere.Infrastructure.Insights;

// The rows of each custom report source. Property names are the column keys of ReportSources (Application);
// they are classes with setters so the database can filter and sort on them after the projection.

public sealed class StudentReportRow
{
    public string? School { get; set; }
    public string Name { get; set; } = "";
    public string RegistrationNumber { get; set; } = "";
    public string? Email { get; set; }
    public string? Program { get; set; }
    public string? Department { get; set; }
    public string Status { get; set; } = "";
    public int SemesterNumber { get; set; }
    public decimal Cgpa { get; set; }
    public DateTime AdmissionDate { get; set; }
    public DateTime? LastSignIn { get; set; }
    public int ActiveCourses { get; set; }
}

public sealed class EnrolmentReportRow
{
    public string? School { get; set; }
    public string Student { get; set; } = "";
    public string RegistrationNumber { get; set; } = "";
    public string CourseCode { get; set; } = "";
    public string CourseTitle { get; set; } = "";
    public string? Department { get; set; }
    public string? Term { get; set; }
    public string? Teacher { get; set; }
    public string Status { get; set; } = "";
    public DateTime EnrolledOn { get; set; }
    public decimal? AttendancePercent { get; set; }
    public int HandedIn { get; set; }
    public decimal? AverageMark { get; set; }
}

public sealed class AttendanceReportRow
{
    public string? School { get; set; }
    public string Student { get; set; } = "";
    public string RegistrationNumber { get; set; } = "";
    public string CourseCode { get; set; } = "";
    public string CourseTitle { get; set; } = "";
    public string? Term { get; set; }
    public DateTime Date { get; set; }
    public string Status { get; set; } = "";
    public string? Remarks { get; set; }
}

public sealed class SubmissionReportRow
{
    public string? School { get; set; }
    public string Student { get; set; } = "";
    public string RegistrationNumber { get; set; } = "";
    public string CourseCode { get; set; } = "";
    public string Assignment { get; set; } = "";
    public DateTime DueDate { get; set; }
    public DateTime HandedInAt { get; set; }
    public bool Late { get; set; }
    public bool Missing { get; set; }
    public string Status { get; set; } = "";
    public decimal? Marks { get; set; }
    public decimal MaxMarks { get; set; }
    public decimal? Percent { get; set; }
}

public sealed class QuizAttemptReportRow
{
    public string? School { get; set; }
    public string Student { get; set; } = "";
    public string RegistrationNumber { get; set; } = "";
    public string CourseCode { get; set; } = "";
    public string Quiz { get; set; } = "";
    public DateTime StartedAt { get; set; }
    public DateTime? FinishedAt { get; set; }
    public string Status { get; set; } = "";
    public decimal? Score { get; set; }
}

public sealed class ResultsReportRow
{
    public string? School { get; set; }
    public string Student { get; set; } = "";
    public string RegistrationNumber { get; set; } = "";
    public string CourseCode { get; set; } = "";
    public string CourseTitle { get; set; } = "";
    public string? Term { get; set; }
    public string ResultType { get; set; } = "";
    public decimal Marks { get; set; }
    public decimal MaxMarks { get; set; }
    public decimal? Percent { get; set; }
    public decimal? GradePoint { get; set; }
    public bool Published { get; set; }
}

public sealed class CourseReportRow
{
    public string? School { get; set; }
    public string CourseCode { get; set; } = "";
    public string CourseTitle { get; set; } = "";
    public string? Department { get; set; }
    public string? Term { get; set; }
    public string? Teacher { get; set; }
    public int Enrolled { get; set; }
    public int Capacity { get; set; }
    public int Assignments { get; set; }
    public int Quizzes { get; set; }
    public bool Open { get; set; }
}

public sealed class RiskReportRow
{
    public string? School { get; set; }
    public string Student { get; set; } = "";
    public string RegistrationNumber { get; set; } = "";
    public string CourseCode { get; set; } = "";
    public string CourseTitle { get; set; } = "";
    public string Level { get; set; } = "";
    public int Score { get; set; }
    public DateTime? FlaggedSince { get; set; }
    public DateTime CheckedAt { get; set; }
    public bool FollowedUp { get; set; }
    public string? FollowUpNote { get; set; }
}
