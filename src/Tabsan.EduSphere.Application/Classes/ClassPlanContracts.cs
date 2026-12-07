using Tabsan.EduSphere.Domain.Classes;

namespace Tabsan.EduSphere.Application.Classes;

// ── What people send ─────────────────────────────────────────────────────────

/// <param name="Classes">The classes' names, for example "10A", "10B".</param>
/// <param name="MoveUp">For the next level (next year); false regroups the students' present level.</param>
public sealed record CreateClassPlanRequest(Guid ProgramId, int Level, bool MoveUp, string? Name, IReadOnlyList<string>? Classes, int MaxSize, int FriendsEach);
public sealed record PlannedClassRequest(Guid? Id, string? Name, Guid? TeacherUserId);
public sealed record SaveClassPlanRequest(string? Name, int MaxSize, int FriendsEach, IReadOnlyList<PlannedClassRequest>? Classes);
public sealed record OpenClassRequestsRequest(DateTime Until, bool Tell);
/// <param name="ClassId">Null = take the student out of their class.</param>
public sealed record PlaceStudentRequest(Guid? ClassId);
public sealed record SaveClassStudentRequest(bool Locked, string? Label);
/// <param name="KeepPlaced">Only students without a class are placed; false places everybody who is not locked again.</param>
public sealed record BalanceClassesRequest(bool KeepPlaced);
public sealed record AddClassRequestRequest(Guid StudentProfileId, Guid? OtherStudentProfileId, string? OtherName, string? Kind, string? Note, bool Must);
public sealed record DecideClassRequestRequest(bool Must, bool Declined, Guid? OtherStudentProfileId);
/// <param name="AcceptProblems">Publish although a request that must be kept is not, or a class is too full.</param>
public sealed record PublishClassPlanRequest(bool Tell, bool AcceptProblems);

// ── What they get ────────────────────────────────────────────────────────────

/// <summary>A year level students can be planned from.</summary>
public sealed record ClassPlanLevelDto(Guid ProgramId, string Program, string Department, int Level, string LevelName, string? NextLevelName, int Students);

public sealed record ClassPlanSummaryDto(Guid Id, string Name, string Program, string Department, string FromLevel, string ToLevel, string Status, int Students, int Classes,
    int WithoutClass, int Requests, bool RequestsOpen, DateTime? RequestsUntil, DateTime? PublishedAt);

public sealed record ClassPlanStudentDto(Guid StudentProfileId, string Name, string RegistrationNumber, decimal? Average, bool SupportPlan, string? Label, bool Locked,
    int FriendsAsked, int FriendsMet);

public sealed record ClassPlanLabelDto(string Label, int Count);
public sealed record PlannedClassDto(Guid Id, string Name, Guid? TeacherUserId, string? Teacher, decimal? Average, int SupportPlans, IReadOnlyList<ClassPlanLabelDto> Labels,
    IReadOnlyList<ClassPlanStudentDto> Students);

/// <param name="Met">Null when it is not used: set aside, not linked to a student, or one of the two has no class yet.</param>
public sealed record ClassRequestDto(Guid Id, Guid StudentProfileId, string Student, Guid? OtherStudentProfileId, string Other, string Kind, string Source, string By,
    string? Note, bool Must, bool Declined, bool? Met);

/// <param name="Kind">"Apart", "Together" (a request that must be kept is not), "Full" or "NoFriend" (none of the friends they named).</param>
/// <param name="Serious">Publishing asks before going on.</param>
public sealed record ClassPlanProblemDto(string Kind, bool Serious, string? Student, string? Other, string? ClassName);

public sealed record ClassTeacherDto(Guid UserId, string Name);

/// <param name="AverageOutOf">100, or 4 where grade points are used.</param>
/// <param name="Joined">Students of the level who are not in the plan yet.</param>
/// <param name="Left">Students of the plan who have left the level.</param>
public sealed record ClassPlanBoardDto(ClassPlanSummaryDto Plan, Guid DepartmentId, int MaxSize, int FriendsEach, int AverageOutOf, IReadOnlyList<PlannedClassDto> Classes,
    IReadOnlyList<ClassPlanStudentDto> WithoutClass, IReadOnlyList<ClassRequestDto> Requests, IReadOnlyList<ClassPlanProblemDto> Problems,
    IReadOnlyList<ClassTeacherDto> Teachers, int FriendWishes, int FriendWishesMet, int Joined, int Left);

public sealed record MyClassRequestDto(Guid Id, string Other, string Kind, string? Note);

/// <summary>For a family: the requests they may send for a student, or the student's class once it is published.</summary>
/// <param name="ApartEach">How many students they may ask to be kept apart from (parents; 0 for students).</param>
public sealed record FamilyClassPlanDto(Guid PlanId, Guid StudentProfileId, string Student, string Name, string ToLevel, bool Open, DateTime? Until, int FriendsEach,
    int ApartEach, IReadOnlyList<MyClassRequestDto> Requests, string? ClassName, string? Teacher);

public sealed record TeacherClassStudentDto(Guid StudentProfileId, string Name, string? ClassName);
/// <summary>For a teacher: a plan with students they teach (their class once published), and the requests they made.</summary>
public sealed record TeacherClassPlanDto(Guid PlanId, string Name, string FromLevel, string ToLevel, string Status, IReadOnlyList<TeacherClassStudentDto> Students,
    IReadOnlyList<ClassRequestDto> Requests);

// ── What the store answers ───────────────────────────────────────────────────

/// <param name="InstitutionType">0 university, 1 school, 2 college.</param>
/// <param name="Levels">The programme's number of semesters (universities).</param>
public sealed record ClassProgram(Guid Id, string Name, Guid DepartmentId, string Department, Guid? TenantId, int InstitutionType, int Levels);
public sealed record ClassLevelCount(Guid ProgramId, int Level, int Students);
public sealed record ClassPerson(Guid StudentProfileId, Guid UserId, string Name, string RegistrationNumber, decimal Cgpa);

public interface IClassPlanStore
{
    /// <param name="departmentIds">Null = every department (of the tenant, when given).</param>
    Task<IReadOnlyList<ClassProgram>> ProgramsAsync(Guid? tenantId, IReadOnlyCollection<Guid>? departmentIds, CancellationToken ct = default);
    Task<ClassProgram?> ProgramAsync(Guid programId, CancellationToken ct = default);
    Task<IReadOnlyList<ClassLevelCount>> LevelCountsAsync(IReadOnlyCollection<Guid> programIds, CancellationToken ct = default);
    /// <summary>The active students of a programme who are in a level now.</summary>
    Task<IReadOnlyList<Guid>> StudentsInAsync(Guid programId, int level, CancellationToken ct = default);
    Task<IReadOnlyDictionary<Guid, ClassPerson>> PeopleAsync(IReadOnlyCollection<Guid> studentProfileIds, CancellationToken ct = default);
    /// <summary>Students with an active support plan that staff may know about (not confidential ones).</summary>
    Task<IReadOnlySet<Guid>> WithSupportPlanAsync(IReadOnlyCollection<Guid> studentProfileIds, CancellationToken ct = default);
    Task<IReadOnlyList<ClassTeacherDto>> TeachersAsync(Guid departmentId, CancellationToken ct = default);
    Task<IReadOnlyDictionary<Guid, string>> NamesAsync(IReadOnlyCollection<Guid> userIds, CancellationToken ct = default);
    Task<IReadOnlyList<Guid>> ChildrenOfAsync(Guid parentUserId, CancellationToken ct = default);
    Task<IReadOnlyList<(Guid ParentUserId, Guid StudentProfileId)>> ParentsOfAsync(IReadOnlyCollection<Guid> studentProfileIds, CancellationToken ct = default);
    Task<IReadOnlyList<Guid>> StudentsTaughtByAsync(Guid facultyUserId, CancellationToken ct = default);

    Task<List<ClassPlan>> PlansAsync(IReadOnlyCollection<Guid> programIds, CancellationToken ct = default);
    Task<List<ClassPlan>> PlansWithAsync(IReadOnlyCollection<Guid> studentProfileIds, CancellationToken ct = default);
    Task<ClassPlan?> PlanAsync(Guid id, CancellationToken ct = default);
    Task<List<PlannedClass>> ClassesAsync(IReadOnlyCollection<Guid> planIds, CancellationToken ct = default);
    Task<List<ClassPlanStudent>> MembersAsync(IReadOnlyCollection<Guid> planIds, CancellationToken ct = default);
    Task<List<ClassRequest>> RequestsAsync(IReadOnlyCollection<Guid> planIds, CancellationToken ct = default);
    void Add(object entity);
    void Remove(object entity);
    Task SaveAsync(CancellationToken ct = default);
}
