using Tabsan.EduSphere.Domain.AiChat;

namespace Tabsan.EduSphere.Application.AiTools;

// Plan M19.8: AI on or off per course and activity, and the AI use log.

/// <summary>An assignment, quiz, activity or whole course, with the course it belongs to.</summary>
public sealed record AiPlace(AiPlaceKind Kind, Guid TargetId, Guid OfferingId, string Title);

/// <summary>Whether the person may use the assistant now, why not, and where they are (null = not in a course of theirs).</summary>
/// <param name="Reason">Why not, for pages that word it in the person's language: "OpenQuiz", "Course" or "Item" (with the place's title).</param>
public sealed record AiDecision(bool Allowed, string? Message, AiPlace? Place, string? Reason = null);

/// <param name="Rule">"Course" (as in the course), "On" or "Off".</param>
/// <param name="Allowed">What that comes to for students.</param>
public sealed record AiItemRuleDto(string Kind, Guid TargetId, string Title, string Rule, bool Allowed);

public sealed record AiCourseRulesDto(Guid OfferingId, string Course, bool CourseAllowed, IReadOnlyList<AiItemRuleDto> Items);

public sealed record AiItemRuleRequest(string? Kind, Guid TargetId, string? Rule);

/// <summary>The course's rule and the rules to change (items not listed keep theirs).</summary>
public sealed record SaveAiRulesRequest(bool CourseAllowed, IReadOnlyList<AiItemRuleRequest>? Items);

/// <summary>What a student sees: the course's rule and the items that differ from it.</summary>
public sealed record AiMyCourseDto(bool CourseAllowed, IReadOnlyList<AiMyItemDto> Items);

public sealed record AiMyItemDto(string Kind, Guid TargetId, bool Allowed);

public sealed record AiUseRowDto(DateTime At, string Person, string Role, string Feature, string Outcome, string? Course, string? Place, string? PlaceKind, int Tokens);

public sealed record AiUseLogDto(int Days, int Total, int Answered, int Refused, int Failed, int People, long Tokens, int Page, int Pages,
    IReadOnlyList<AiUseRowDto> Rows);

public sealed record AiPerson(Guid? TenantId, Guid? DepartmentId);

/// <summary>Which log entries to read. Null limits nothing.</summary>
/// <param name="DepartmentIds">Entries of these departments (or of none).</param>
/// <param name="StudentsOrUserId">Only students' entries and this person's own.</param>
public sealed record AiUseFilter(DateTime Since, Guid? TenantId, IReadOnlyCollection<Guid>? DepartmentIds, Guid? OfferingId, Guid? StudentsOrUserId,
    AiFeature? Feature, AiOutcome? Outcome);

public sealed record AiUseTotals(int Total, int Answered, int Refused, int Failed, int People, long Tokens);

public interface IAiGovernanceStore
{
    /// <summary>The place behind an id from a page: an assignment, quiz, activity, course, module item or quiz attempt.</summary>
    Task<AiPlace?> PlaceAsync(string kind, Guid id, CancellationToken ct = default);
    /// <summary>The course's assignments, quizzes and activities, by kind and title.</summary>
    Task<IReadOnlyList<AiPlace>> ItemsAsync(Guid offeringId, CancellationToken ct = default);
    /// <summary>Rules of these courses (tracked).</summary>
    Task<List<AiRule>> RulesAsync(IReadOnlyCollection<Guid> offeringIds, CancellationToken ct = default);
    /// <summary>The quizzes the student has an unfinished attempt at (deadline not passed) in courses they are enrolled in.</summary>
    Task<IReadOnlyList<AiPlace>> OpenQuizzesAsync(Guid studentProfileId, DateTime now, CancellationToken ct = default);
    Task<AiPerson> PersonAsync(Guid userId, CancellationToken ct = default);
    Task<AiUseTotals> TotalsAsync(AiUseFilter filter, CancellationToken ct = default);
    Task<IReadOnlyList<AiUseRowDto>> UsesAsync(AiUseFilter filter, int skip, int take, CancellationToken ct = default);
    void Add(AiRule rule);
    void Add(AiUse use);
    void Remove(AiRule rule);
    Task SaveAsync(CancellationToken ct = default);
}
