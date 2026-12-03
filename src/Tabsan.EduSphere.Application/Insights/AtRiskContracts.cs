using Tabsan.EduSphere.Domain.Insights;

namespace Tabsan.EduSphere.Application.Insights;

/// <summary>Who is asking (staff only: teachers see their courses, admins their departments, super admins every school).</summary>
public sealed record InsightActor(Guid UserId, string Role, Guid? TenantId)
{
    public bool IsStaff => Role is "SuperAdmin" or "Admin" or "Faculty";
}

/// <summary>A course (offering) and the term it runs in.</summary>
public sealed record RiskOffering(Guid OfferingId, string Course, Guid? TenantId, Guid DepartmentId, Guid? TeacherUserId, DateTime TermStart, DateTime TermEnd,
    string? School = null);

/// <summary>A student enrolled in a course, and what is known about them there.</summary>
public sealed record RiskStudentSignals(Guid StudentProfileId, Guid UserId, string Name, string RegistrationNumber, RiskSignals Signals);

public sealed record RiskReasonDto(string Key, int Points, string Text, IReadOnlyList<string> Args);

public sealed record StudentRiskDto(
    Guid StudentProfileId,
    Guid UserId,
    string Name,
    string RegistrationNumber,
    int Score,
    string Level,
    IReadOnlyList<RiskReasonDto> Reasons,
    decimal? AttendancePercent,
    decimal? AverageGrade,
    int MissingWork,
    int? DaysInactive,
    DateTime? FlaggedAt,
    DateTime? AcknowledgedAt,
    string? AcknowledgedBy,
    string? AcknowledgedNote);

public sealed record CourseRiskDto(Guid OfferingId, string Course, DateTime EvaluatedAt, int High, int Medium, int Low, IReadOnlyList<StudentRiskDto> Students);

public sealed record CourseRiskSummaryDto(Guid OfferingId, string Course, string? Teacher, int Enrolled, int High, int Medium, DateTime? EvaluatedAt,
    string? School = null);

public sealed record StudentRiskSummaryDto(Guid StudentProfileId, string Name, string RegistrationNumber, int HighCourses, int MediumCourses, IReadOnlyList<string> Courses);

public sealed record RiskOverviewDto(IReadOnlyList<CourseRiskSummaryDto> Courses, IReadOnlyList<StudentRiskSummaryDto> Students);

public sealed record AcknowledgeRiskRequest(string? Note);

/// <summary>Reads what the risk model needs and keeps its checks (Infrastructure: the database).</summary>
public interface IRiskStore
{
    Task<RiskOffering?> OfferingAsync(Guid offeringId, CancellationToken ct = default);
    Task<IReadOnlyList<Guid>> DepartmentsOfAsync(Guid userId, string role, CancellationToken ct = default);

    /// <summary>Courses running now (their term started and ended no more than two weeks ago) that the actor may see; null actor or a super admin → every school's.</summary>
    Task<IReadOnlyList<RiskOffering>> CurrentOfferingsAsync(InsightActor? actor, DateTime now, CancellationToken ct = default);

    /// <summary>Every actively enrolled student of the course and their attendance, work, marks and activity.</summary>
    Task<IReadOnlyList<RiskStudentSignals>> SignalsAsync(Guid offeringId, DateTime now, CancellationToken ct = default);

    /// <summary>The course's kept checks (tracked).</summary>
    Task<List<StudentRiskFlag>> FlagsAsync(Guid offeringId, CancellationToken ct = default);

    /// <summary>The kept checks of several courses (not tracked).</summary>
    Task<IReadOnlyList<StudentRiskFlag>> FlagsAsync(IReadOnlyCollection<Guid> offeringIds, CancellationToken ct = default);

    Task<IReadOnlyDictionary<Guid, int>> EnrolledCountsAsync(IReadOnlyCollection<Guid> offeringIds, CancellationToken ct = default);
    Task<IReadOnlyDictionary<Guid, (string Name, string RegistrationNumber)>> StudentsAsync(IReadOnlyCollection<Guid> studentProfileIds, CancellationToken ct = default);
    Task<IReadOnlyDictionary<Guid, string>> NamesAsync(IReadOnlyCollection<Guid> userIds, CancellationToken ct = default);

    void Add(StudentRiskFlag flag);
    Task SaveAsync(CancellationToken ct = default);
}
