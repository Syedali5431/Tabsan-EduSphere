using Tabsan.EduSphere.Domain.Achievements;
using Tabsan.EduSphere.Domain.Lms;

namespace Tabsan.EduSphere.Application.Achievements;

public sealed record AchievementActor(Guid UserId, string Role, Guid? TenantId);

public sealed record AchievementOffering(Guid OfferingId, string CourseCode, string CourseTitle, string SemesterName, Guid? TenantId, Guid DepartmentId,
    Guid? TeacherUserId);

public sealed record AchievementStudent(Guid UserId, Guid StudentProfileId, string Name, string? RegistrationNumber);

/// <summary>A piece of handed-in work a student can add to a portfolio.</summary>
public sealed record PortfolioWorkDto(Guid SubmissionId, Guid UserId, string AssignmentTitle, string Course, DateTime SubmittedAt, string? Text, string? FileUrl,
    decimal? Marks, decimal? MaxMarks);

// ── Badges ──────────────────────────────────────────────────────────────────

/// <param name="Rule">Manual, CourseCompletion or ModuleCompletion.</param>
public sealed record SaveBadgeRequest(Guid? OfferingId, string? Name, string? Description, string? Criteria, string? Emblem, string? Color, string? Rule,
    Guid? ModuleId, bool IssuesCertificate);

public sealed record BadgeDto(Guid Id, Guid? OfferingId, string Name, string? Description, string? Criteria, string Emblem, string Color, string Rule,
    Guid? ModuleId, string? ModuleTitle, bool IssuesCertificate, bool IsActive, int Awarded);

public sealed record BadgeModuleDto(Guid Id, string Title);

/// <summary>A course's badges (and the school's), its modules for completion badges, and whether the person may change them.</summary>
public sealed record CourseBadgesDto(Guid? OfferingId, string? Course, IReadOnlyList<BadgeDto> Badges, IReadOnlyList<BadgeModuleDto> Modules, bool CanManage);

public sealed record AwardBadgeRequest(IReadOnlyList<Guid>? UserIds, string? Note);

public sealed record BadgeAwardDto(Guid Id, Guid BadgeId, Guid UserId, string StudentName, DateTime AwardedAt, string? AwardedBy, string? Note, bool Revoked,
    string VerificationCode);

/// <summary>The people who can be given the badge (the class, or the school's students found by a search) and those who have it.</summary>
public sealed record BadgeAwardsDto(BadgeDto Badge, IReadOnlyList<BadgeAwardDto> Awards, IReadOnlyList<AchievementStudent> Candidates);

/// <summary>A badge as its owner sees it.</summary>
public sealed record MyBadgeDto(Guid AwardId, string Name, string? Description, string? Criteria, string Emblem, string Color, string? Course, DateTime AwardedAt,
    string? Note, bool HasCertificate, string VerificationCode);

/// <summary>What the award's verification link shows anyone who opens it.</summary>
public sealed record BadgeVerificationDto(bool Valid, string? Revoked, string StudentName, string BadgeName, string? Description, string? Criteria, string Emblem,
    string Color, string? Course, string School, DateTime AwardedAt, bool HasCertificate);

// ── Portfolios ──────────────────────────────────────────────────────────────

public sealed record SavePortfolioRequest(string? Title, string? Summary, string? Visibility);

/// <param name="Kind">Reflection, Work, Badge, File or Link.</param>
public sealed record AddPortfolioEntryRequest(string? Kind, string? Title, string? Body, Guid? SubmissionId, Guid? BadgeAwardId, Guid? FileId, string? Url);

public sealed record UpdatePortfolioEntryRequest(string? Title, string? Body);

public sealed record MovePortfolioEntryRequest(bool Up);

public sealed record PortfolioSummaryDto(Guid Id, string Title, string Visibility, string? ShareCode, int Entries, DateTime UpdatedAt, string? Owner = null);

public sealed record PortfolioEntryDto(Guid Id, string Kind, string Title, string? Body, int Position, PortfolioWorkDto? Work, MyBadgeDto? Badge, string? FileUrl,
    string? FileName, bool FileIsPicture, string? Url);

public sealed record PortfolioDto(Guid Id, Guid OwnerUserId, string Owner, string Title, string? Summary, string Visibility, string? ShareCode, bool Mine,
    IReadOnlyList<PortfolioEntryDto> Entries, DateTime UpdatedAt);

public sealed record AchievementResult<T>(bool Ok, int Status, T? Value, string? Error)
{
    public static AchievementResult<T> Success(T value, int status = 200) => new(true, status, value, null);
    public static AchievementResult<T> Invalid(string error) => new(false, 400, default, error);
    public static AchievementResult<T> Forbidden(string error) => new(false, 403, default, error);
    public static AchievementResult<T> NotFound(string error = "Not found.") => new(false, 404, default, error);
}

/// <summary>Makes a course certificate (PDF) for a badge that issues one.</summary>
public interface ICourseCertificatePdf
{
    byte[] Create(string studentName, string badgeName, string? course, string school, string? criteria, DateTime awardedAt, string verificationUrl);
}

/// <summary>Reads and keeps badges, awards and portfolios (Infrastructure: the database).</summary>
public interface IAchievementStore
{
    Task<Guid?> TenantOfAsync(Guid userId, CancellationToken ct = default);
    Task<string> SchoolNameAsync(Guid? tenantId, CancellationToken ct = default);
    Task<AchievementOffering?> OfferingAsync(Guid offeringId, CancellationToken ct = default);
    Task<IReadOnlyList<Guid>> DepartmentsOfAsync(Guid userId, string role, CancellationToken ct = default);
    /// <summary>The students enrolled in the course (active enrolments).</summary>
    Task<IReadOnlyList<AchievementStudent>> RosterAsync(Guid offeringId, CancellationToken ct = default);
    Task<IReadOnlyList<AchievementStudent>> StudentsAsync(Guid? tenantId, string? search, int limit, CancellationToken ct = default);
    Task<Guid?> UserOfStudentAsync(Guid studentProfileId, CancellationToken ct = default);
    Task<IReadOnlyDictionary<Guid, string>> NamesAsync(IReadOnlyCollection<Guid> userIds, CancellationToken ct = default);
    Task<IReadOnlyList<BadgeModuleDto>> ModulesAsync(Guid offeringId, CancellationToken ct = default);
    Task<IReadOnlyDictionary<Guid, string>> CourseNamesAsync(IReadOnlyCollection<Guid> offeringIds, CancellationToken ct = default);

    /// <summary>The course's badges, or the school's own badges when <paramref name="offeringId"/> is null.</summary>
    Task<IReadOnlyList<Badge>> BadgesAsync(Guid? tenantId, Guid? offeringId, CancellationToken ct = default);
    /// <summary>The course's active badges earned by finishing the course or a module.</summary>
    Task<IReadOnlyList<Badge>> AutomaticBadgesAsync(Guid offeringId, CancellationToken ct = default);
    Task<Badge?> BadgeAsync(Guid badgeId, CancellationToken ct = default);
    Task<IReadOnlyDictionary<Guid, Badge>> BadgesByIdAsync(IReadOnlyCollection<Guid> badgeIds, CancellationToken ct = default);
    Task<IReadOnlyDictionary<Guid, int>> AwardCountsAsync(IReadOnlyCollection<Guid> badgeIds, CancellationToken ct = default);
    Task<IReadOnlyList<BadgeAward>> AwardsOfBadgeAsync(Guid badgeId, CancellationToken ct = default);
    Task<IReadOnlyList<BadgeAward>> AwardsOfUserAsync(Guid userId, CancellationToken ct = default);
    Task<BadgeAward?> AwardAsync(Guid awardId, CancellationToken ct = default);
    Task<BadgeAward?> AwardByCodeAsync(string code, CancellationToken ct = default);

    Task<IReadOnlyList<Portfolio>> PortfoliosOfAsync(Guid userId, CancellationToken ct = default);
    Task<Portfolio?> PortfolioAsync(Guid portfolioId, CancellationToken ct = default);
    Task<Portfolio?> PortfolioByCodeAsync(string code, CancellationToken ct = default);
    Task<List<PortfolioEntry>> EntriesAsync(Guid portfolioId, CancellationToken ct = default);
    Task<IReadOnlyDictionary<Guid, int>> EntryCountsAsync(IReadOnlyCollection<Guid> portfolioIds, CancellationToken ct = default);
    Task<PortfolioEntry?> EntryAsync(Guid entryId, CancellationToken ct = default);
    /// <summary>Portfolios of the school shared with staff (or by link), newest first, optionally by the owner's name.</summary>
    Task<IReadOnlyList<Portfolio>> SharedPortfoliosAsync(Guid? tenantId, bool everySchool, string? search, int limit, CancellationToken ct = default);
    /// <summary>Work the user handed in, newest first.</summary>
    Task<IReadOnlyList<PortfolioWorkDto>> WorkOfAsync(Guid userId, CancellationToken ct = default);
    Task<IReadOnlyDictionary<Guid, PortfolioWorkDto>> WorkAsync(IReadOnlyCollection<Guid> submissionIds, CancellationToken ct = default);
    Task<IReadOnlyDictionary<Guid, EditorImage>> FilesAsync(IReadOnlyCollection<Guid> fileIds, CancellationToken ct = default);

    void Add(Badge badge);
    void Add(BadgeAward award);
    void Add(Portfolio portfolio);
    void Add(PortfolioEntry entry);
    void Remove(Portfolio portfolio);
    void Remove(PortfolioEntry entry);
    Task SaveChangesAsync(CancellationToken ct = default);
}
