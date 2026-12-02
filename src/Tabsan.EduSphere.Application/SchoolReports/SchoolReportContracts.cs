using Tabsan.EduSphere.Application.Community;
using Tabsan.EduSphere.Domain.SchoolReports;

namespace Tabsan.EduSphere.Application.SchoolReports;

// ── The report as a family gets it (kept with the student's report once published) ──

public sealed record ReportMark(string Type, decimal Obtained, decimal Max);
/// <param name="Status">"mastered", "near" or "below".</param>
public sealed record ReportOutcome(string Code, string Title, string Status, string? Rating);
public sealed record ReportSubject(Guid OfferingId, string Course, string Code, string? Teacher, IReadOnlyList<ReportMark> Marks, decimal? Percent, string? Grade,
    string? Effort, string? Behaviour, string? Comment, IReadOnlyList<ReportOutcome> Outcomes);
/// <param name="DaysAbsent">Days with at least one lesson missed, explained or not.</param>
public sealed record ReportAttendance(int Lessons, int Present, int Late, int Absent, int Excused, int DaysAbsent, decimal Percent);
public sealed record ReportContent(string Student, string RegistrationNumber, string ClassName, string Programme, string? Campus, string School, string Round,
    DateOnly From, DateOnly To, string? Message, IReadOnlyList<ReportSubject> Subjects, decimal? Average, string? Grade, ReportAttendance? Attendance,
    string? GeneralComment, string? GeneralBy);

// ── What people send ─────────────────────────────────────────────────────────

/// <param name="ResultTypes">The kinds of results to show; none = every published result.</param>
public sealed record SaveReportRoundRequest(Guid? CampusId, int InstitutionType, int LevelFrom, int LevelTo, string? Name, DateOnly PeriodFrom, DateOnly PeriodTo, DateTime DueAt,
    IReadOnlyList<string>? ResultTypes, bool ShowsAttendance, bool ShowsOutcomes, bool AsksRatings, string? Message);
public sealed record ReportTellRequest(bool Tell);
/// <param name="AcceptMissing">Publish although comments are missing or not approved.</param>
public sealed record PublishReportsRequest(bool Tell, bool AcceptMissing);
public sealed record WriteSubjectReport(Guid StudentProfileId, string? Comment, string? Effort, string? Behaviour);
/// <param name="HandIn">Also give it to the school: the teacher cannot change it until it is sent back.</param>
public sealed record WriteSubjectReportsRequest(IReadOnlyList<WriteSubjectReport>? Students, bool HandIn);
public sealed record DecideReportCourseRequest(bool Approve, string? Note);
public sealed record WriteGeneralComment(Guid StudentProfileId, string? Comment);
public sealed record WriteGeneralCommentsRequest(Guid DepartmentId, int Level, IReadOnlyList<WriteGeneralComment>? Students);
public sealed record SetClassTeacherRequest(Guid DepartmentId, int Level, Guid? TeacherUserId);
public sealed record HoldReportRequest(bool Held, string? Reason);
public sealed record CorrectSubjectReport(Guid OfferingId, string? Comment, string? Effort, string? Behaviour);
/// <param name="Tell">After publishing: tell the family that the report was corrected.</param>
public sealed record CorrectReportRequest(string? GeneralComment, IReadOnlyList<CorrectSubjectReport>? Subjects, bool Tell);
public sealed record SaveReportPhraseRequest(string? Text);

// ── What they get ────────────────────────────────────────────────────────────

public sealed record ReportCampusDto(Guid Id, string Name, Guid? TenantId);
public sealed record ReportTeacherDto(Guid UserId, string Name);

/// <param name="Mine">For a teacher: courses and classes of theirs still to finish.</param>
public sealed record ReportRoundDto(Guid Id, string Name, Guid? CampusId, string? Campus, string Levels, DateOnly PeriodFrom, DateOnly PeriodTo, DateTime DueAt, string Status,
    DateTime? PublishedAt, int Courses, int HandedIn, int Approved, int Students, int Seen, int Mine);

public sealed record ReportRoundsDto(IReadOnlyList<ReportRoundDto> Rounds, bool CanManage, bool WholeSchool, IReadOnlyList<ReportCampusDto> Campuses, IReadOnlyList<string> ResultTypes);

/// <param name="Written">Students with a comment (and ratings where they are asked).</param>
/// <param name="Mine">The reader teaches it.</param>
public sealed record ReportCourseDto(Guid OfferingId, string Course, string Code, string ClassName, string? Campus, Guid? TeacherUserId, string? Teacher, int Students, int Written,
    string Status, DateTime? HandedInAt, string? Note, bool Mine);

public sealed record ReportClassDto(Guid DepartmentId, int Level, string Name, Guid? TeacherUserId, string? Teacher, int Students, int Written, bool Mine);

public sealed record ReportStudentDto(Guid StudentProfileId, string Name, string RegistrationNumber, Guid DepartmentId, int Level, string ClassName, int Subjects, int Missing,
    bool General, bool Held, string? HeldReason, DateTime? PublishedAt, DateTime? CorrectedAt, DateTime? SeenAt);

/// <summary>A round: for admins everything, for a teacher their courses and classes.</summary>
public sealed record ReportBoardDto(ReportRoundDto Round, int InstitutionType, int LevelFrom, int LevelTo, IReadOnlyList<string> ShownTypes, bool ShowsAttendance, bool ShowsOutcomes,
    bool AsksRatings, string? Message, bool CanManage, IReadOnlyList<ReportCourseDto> Courses, IReadOnlyList<ReportClassDto> Classes, IReadOnlyList<ReportStudentDto> Students,
    IReadOnlyList<ReportTeacherDto> Teachers, IReadOnlyList<string> ResultTypes);

/// <param name="Before">The teacher's comment in the last published report of the same course title.</param>
public sealed record SubjectReportRowDto(Guid StudentProfileId, string Name, string RegistrationNumber, IReadOnlyList<ReportMark> Marks, decimal? Percent, string? Grade,
    decimal? Attendance, string? Comment, string? Effort, string? Behaviour, string? Before);
public sealed record SubjectReportsDto(Guid RoundId, string Round, string RoundStatus, DateTime DueAt, bool AsksRatings, ReportCourseDto Course, bool CanWrite, bool CanDecide,
    IReadOnlyList<SubjectReportRowDto> Students, IReadOnlyList<ReportPhraseDto> Phrases);

public sealed record GeneralCommentRowDto(Guid StudentProfileId, string Name, string RegistrationNumber, ReportContent Report);
public sealed record GeneralCommentsDto(Guid RoundId, string Round, string RoundStatus, DateTime DueAt, ReportClassDto Class, bool CanWrite,
    IReadOnlyList<GeneralCommentRowDto> Students, IReadOnlyList<ReportPhraseDto> Phrases);

public sealed record ReportPhraseDto(Guid Id, string Text);

/// <summary>One student's report. <paramref name="Final"/>: as the family has it; otherwise as it would be now.</summary>
public sealed record StudentReportDto(Guid RoundId, Guid StudentProfileId, bool Final, bool CanCorrect, bool Held, string? HeldReason, DateTime? PublishedAt, DateTime? CorrectedAt,
    DateTime? SeenAt, ReportContent Report);

public sealed record MyReportDto(Guid RoundId, Guid StudentProfileId, string Student, string Name, string ClassName, DateTime PublishedAt, DateTime? CorrectedAt, decimal? Average,
    string? Grade, bool IsNew);

// ── What the store answers ───────────────────────────────────────────────────

public sealed record ReportPerson(Guid StudentProfileId, Guid UserId, string Name, string RegistrationNumber, Guid DepartmentId, string Department, string Programme, int Level,
    int InstitutionType, Guid? CampusId);
public sealed record ReportOffering(Guid Id, Guid CourseId, string Title, string Code, string Semester, Guid? CampusId, Guid? TeacherUserId, string? Teacher);
public sealed record ReportResult(Guid StudentProfileId, Guid OfferingId, string Type, decimal Obtained, decimal Max);
/// <param name="Status">1 present, 2 absent, 3 late, 4 excused.</param>
public sealed record ReportAttendanceCount(Guid StudentProfileId, Guid OfferingId, int Status, int Count);
public sealed record ReportOutcomeResult(Guid StudentProfileId, Guid OfferingId, Guid OutcomeId, decimal Percent, DateTime At);
public sealed record ReportOutcomeInfo(Guid Id, string Code, string Title, int Method, int? Parameter, decimal MasteryPoints, IReadOnlyList<(string Description, decimal Points)> Ratings);

public interface ISchoolReportStore
{
    Task<List<ReportRound>> RoundsAsync(Guid? tenantId, CancellationToken ct = default);
    Task<ReportRound?> RoundAsync(Guid id, CancellationToken ct = default);
    Task<List<ReportCourse>> CoursesAsync(IReadOnlyCollection<Guid> roundIds, CancellationToken ct = default);
    Task<List<ReportClassTeacher>> ClassTeachersAsync(IReadOnlyCollection<Guid> roundIds, CancellationToken ct = default);
    /// <param name="offeringId">Only of this course.</param>
    Task<List<SubjectReport>> SubjectReportsAsync(Guid roundId, Guid? offeringId, IReadOnlyCollection<Guid>? studentProfileIds, CancellationToken ct = default);
    Task<List<StudentReport>> StudentReportsAsync(Guid roundId, IReadOnlyCollection<Guid>? studentProfileIds, CancellationToken ct = default);
    /// <summary>Every report a family has (published and not held back), newest first.</summary>
    Task<List<StudentReport>> FamilyReportsAsync(IReadOnlyCollection<Guid> studentProfileIds, CancellationToken ct = default);
    /// <summary>For each student, what was written about the course (by its code) in the latest round published before.</summary>
    Task<IReadOnlyDictionary<Guid, string>> CommentsBeforeAsync(Guid roundId, Guid courseId, IReadOnlyCollection<Guid> studentProfileIds, CancellationToken ct = default);
    Task<List<ReportPhrase>> PhrasesAsync(Guid ownerUserId, CancellationToken ct = default);

    /// <summary>The active students of the round's campus, kind of school and levels.</summary>
    Task<IReadOnlyList<ReportPerson>> StudentsAsync(ReportRound round, CancellationToken ct = default);
    Task<IReadOnlyDictionary<Guid, ReportPerson>> PeopleAsync(IReadOnlyCollection<Guid> studentProfileIds, CancellationToken ct = default);
    /// <summary>Courses that run during the period, and who is in them.</summary>
    Task<(IReadOnlyList<ReportOffering> Offerings, ILookup<Guid, Guid> Students)> OfferingsAsync(ReportRound round, IReadOnlyCollection<Guid> studentProfileIds, CancellationToken ct = default);
    /// <summary>Published results.</summary>
    Task<IReadOnlyList<ReportResult>> ResultsAsync(IReadOnlyCollection<Guid> studentProfileIds, IReadOnlyCollection<Guid> offeringIds, CancellationToken ct = default);
    Task<IReadOnlyList<ReportAttendanceCount>> AttendanceAsync(IReadOnlyCollection<Guid> studentProfileIds, DateOnly from, DateOnly to, CancellationToken ct = default);
    Task<IReadOnlyDictionary<Guid, int>> DaysAbsentAsync(IReadOnlyCollection<Guid> studentProfileIds, DateOnly from, DateOnly to, CancellationToken ct = default);
    Task<IReadOnlyList<ReportOutcomeResult>> OutcomeResultsAsync(IReadOnlyCollection<Guid> studentProfileIds, IReadOnlyCollection<Guid> offeringIds, CancellationToken ct = default);
    Task<IReadOnlyDictionary<Guid, ReportOutcomeInfo>> OutcomesAsync(IReadOnlyCollection<Guid> outcomeIds, CancellationToken ct = default);
    /// <summary>The grade bands (JSON) of the courses, and of the kind of school.</summary>
    Task<(IReadOnlyDictionary<Guid, string> Courses, string? Institution)> GradeRangesAsync(IReadOnlyCollection<Guid> courseIds, int institutionType, CancellationToken ct = default);
    Task<IReadOnlyList<string>> ResultTypesAsync(Guid? tenantId, CancellationToken ct = default);
    Task<string> SchoolNameAsync(Guid? tenantId, CancellationToken ct = default);

    Task<IReadOnlyList<ReportCampusDto>> CampusesAsync(Guid? tenantId, CancellationToken ct = default);
    Task<IReadOnlyList<ReportTeacherDto>> TeachersAsync(Guid? tenantId, CancellationToken ct = default);
    Task<IReadOnlyDictionary<Guid, string>> NamesAsync(IReadOnlyCollection<Guid> userIds, CancellationToken ct = default);
    Task<Guid?> StudentOfUserAsync(Guid userId, CancellationToken ct = default);
    Task<IReadOnlyList<(Guid ParentUserId, Guid StudentProfileId)>> ParentsAsync(IReadOnlyCollection<Guid> studentProfileIds, CancellationToken ct = default);
    void Add(object entity);
    void Remove(object entity);
    Task SaveAsync(CancellationToken ct = default);
}

/// <summary>Reports as a PDF, in the reader's language.</summary>
public interface ISchoolReportPdf
{
    /// <param name="logo">The school's logo (PNG or JPEG), when there is one.</param>
    byte[] Create(IReadOnlyList<(ReportContent Report, bool Draft, DateTime? PublishedAt, DateTime? CorrectedAt)> reports, byte[]? logo);
}
