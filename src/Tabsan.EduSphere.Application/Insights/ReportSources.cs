namespace Tabsan.EduSphere.Application.Insights;

/// <summary>What custom reports can be about. Column keys are the names of the rows' properties (Infrastructure: InsightReportRows).</summary>
public static class ReportSources
{
    private static ReportColumnDef T(string key, string label) => new(key, label, ReportColumnType.Text);
    private static ReportColumnDef N(string key, string label) => new(key, label, ReportColumnType.Number);
    private static ReportColumnDef D(string key, string label) => new(key, label, ReportColumnType.Date);
    private static ReportColumnDef B(string key, string label) => new(key, label, ReportColumnType.YesNo);

    public static readonly IReadOnlyList<ReportSourceDef> All =
    [
        new("students", "Students", "One row per student: programme, department, status, CGPA and activity.",
            [T("Name", "Student"), T("RegistrationNumber", "Registration number"), T("Email", "Email"), T("Program", "Programme"), T("Department", "Department"),
             T("School", "School"), T("Status", "Status"), N("SemesterNumber", "Semester"), N("Cgpa", "CGPA"), D("AdmissionDate", "Admission date"), D("LastSignIn", "Last sign-in"),
             N("ActiveCourses", "Courses enrolled")],
            ["Name", "RegistrationNumber", "Program", "Status", "Cgpa"]),
        new("enrolments", "Enrolments", "One row per student in each course: attendance, work handed in and average mark.",
            [T("Student", "Student"), T("RegistrationNumber", "Registration number"), T("CourseCode", "Course code"), T("CourseTitle", "Course"),
             T("Department", "Department"), T("School", "School"), T("Term", "Term"), T("Teacher", "Teacher"), T("Status", "Status"), D("EnrolledOn", "Enrolled on"),
             N("AttendancePercent", "Attendance %"), N("HandedIn", "Work handed in"), N("AverageMark", "Average mark %")],
            ["Student", "CourseCode", "AttendancePercent", "HandedIn", "AverageMark"]),
        new("attendance", "Attendance", "One row per class a student was marked for.",
            [T("Student", "Student"), T("RegistrationNumber", "Registration number"), T("CourseCode", "Course code"), T("CourseTitle", "Course"), T("Term", "Term"),
             T("School", "School"), D("Date", "Date"), T("Status", "Attendance"), T("Remarks", "Remarks")],
            ["Student", "CourseCode", "Date", "Status"]),
        new("submissions", "Assignment work", "One row per piece of work handed in (or marked missing).",
            [T("Student", "Student"), T("RegistrationNumber", "Registration number"), T("CourseCode", "Course code"), T("School", "School"), T("Assignment", "Assignment"),
             D("DueDate", "Due date"), D("HandedInAt", "Handed in"), B("Late", "Late"), B("Missing", "Missing"), T("Status", "Status"), N("Marks", "Marks"),
             N("MaxMarks", "Out of"), N("Percent", "Mark %")],
            ["Student", "CourseCode", "Assignment", "HandedInAt", "Late", "Percent"]),
        new("quiz_attempts", "Quiz attempts", "One row per quiz attempt.",
            [T("Student", "Student"), T("RegistrationNumber", "Registration number"), T("CourseCode", "Course code"), T("School", "School"), T("Quiz", "Quiz"), D("StartedAt", "Started"),
             D("FinishedAt", "Finished"), T("Status", "Status"), N("Score", "Score")],
            ["Student", "CourseCode", "Quiz", "FinishedAt", "Score"]),
        new("results", "Results", "One row per result entered for a student in a course.",
            [T("Student", "Student"), T("RegistrationNumber", "Registration number"), T("CourseCode", "Course code"), T("CourseTitle", "Course"), T("Term", "Term"),
             T("School", "School"), T("ResultType", "Result type"), N("Marks", "Marks"), N("MaxMarks", "Out of"), N("Percent", "Mark %"), N("GradePoint", "Grade point"),
             B("Published", "Published")],
            ["Student", "CourseCode", "ResultType", "Percent", "Published"]),
        new("courses", "Courses", "One row per course: teacher, enrolment, assignments and quizzes.",
            [T("CourseCode", "Course code"), T("CourseTitle", "Course"), T("Department", "Department"), T("School", "School"), T("Term", "Term"), T("Teacher", "Teacher"),
             N("Enrolled", "Students enrolled"), N("Capacity", "Places"), N("Assignments", "Assignments"), N("Quizzes", "Quizzes"), B("Open", "Open for enrolment")],
            ["CourseCode", "CourseTitle", "Teacher", "Enrolled", "Assignments"]),
        new("at_risk", "Students at risk", "The latest risk check of each student in each course.",
            [T("Student", "Student"), T("RegistrationNumber", "Registration number"), T("CourseCode", "Course code"), T("CourseTitle", "Course"),
             T("School", "School"), T("Level", "Risk"), N("Score", "Risk score"), D("FlaggedSince", "At risk since"), D("CheckedAt", "Checked"), B("FollowedUp", "Followed up"),
             T("FollowUpNote", "Follow-up note")],
            ["Student", "CourseCode", "Level", "Score", "FollowedUp"])
    ];

    public static ReportSourceDef? Find(string? key) => All.FirstOrDefault(s => string.Equals(s.Key, key?.Trim(), StringComparison.OrdinalIgnoreCase));
}

/// <summary>The filter operators of each column type.</summary>
public static class ReportOperators
{
    public static readonly IReadOnlyDictionary<ReportColumnType, IReadOnlyList<(string Op, string Label)>> ByType = new Dictionary<ReportColumnType, IReadOnlyList<(string, string)>>
    {
        [ReportColumnType.Text] = [("eq", "is"), ("neq", "is not"), ("contains", "contains"), ("starts", "starts with"), ("empty", "is empty"), ("notempty", "is not empty")],
        [ReportColumnType.Number] = [("eq", "="), ("neq", "≠"), ("gt", ">"), ("gte", "≥"), ("lt", "<"), ("lte", "≤"), ("empty", "is empty"), ("notempty", "is not empty")],
        [ReportColumnType.Date] = [("after", "after"), ("before", "before"), ("on", "on"), ("lastdays", "in the last (days)"), ("empty", "is empty"), ("notempty", "is not empty")],
        [ReportColumnType.YesNo] = [("yes", "is yes"), ("no", "is no")]
    };

    public static bool NeedsValue(string op) => op is not ("empty" or "notempty" or "yes" or "no");

    public static bool Allowed(ReportColumnType type, string op) => ByType[type].Any(o => o.Op == op);
}
