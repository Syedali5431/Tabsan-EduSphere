using Tabsan.EduSphere.Domain.Lms;

namespace Tabsan.EduSphere.Application.Lms.Activities;

public sealed record ActivityActor(Guid UserId, string Role, Guid? TenantId, Guid? StudentProfileId);

public sealed record ActivityOffering(Guid OfferingId, string Course, Guid? TenantId, Guid DepartmentId, Guid? TeacherUserId);

public sealed record SaveActivityRequest(string? Kind, string? Title, string? Description, bool StudentsContribute, bool NeedsApproval, bool IsPublished);

public sealed record ActivitySummaryDto(Guid Id, Guid OfferingId, string Kind, string Title, bool IsPublished, int Count);

public sealed record ActivityDto(Guid Id, Guid OfferingId, string Course, string Kind, string Title, string? Description, bool IsPublished,
    bool StudentsContribute, bool NeedsApproval, bool CanManage, bool CanContribute);

public sealed record WikiPageSummaryDto(Guid Id, string Title, int Version, DateTime UpdatedAt, string LastEditedBy);

public sealed record WikiRevisionDto(int Version, string EditedBy, DateTime At);

public sealed record WikiPageDto(Guid Id, string Title, string Body, int Version, DateTime UpdatedAt, string LastEditedBy, IReadOnlyList<WikiRevisionDto> Revisions);

public sealed record GlossaryEntryDto(Guid Id, string Term, string Definition, string? Aliases, string Author, bool Approved, bool Mine);

public sealed record DatabaseFieldDto(Guid Id, string Name, string Type, IReadOnlyList<string> Choices, bool Required, int Position);

public sealed record DatabaseRecordDto(Guid Id, string Author, DateTime CreatedAt, bool Approved, bool Mine, IReadOnlyDictionary<Guid, string> Values);

public sealed record LessonChoiceDto(int Index, string Text, bool? Correct, Guid? NextPageId, bool? EndsLesson);

public sealed record LessonPageDto(Guid Id, string Title, string Body, string? Question, IReadOnlyList<LessonChoiceDto> Choices, int Position);

public sealed record LessonAttemptDto(Guid StudentProfileId, string Student, bool Finished, decimal ScorePercent, int Answered, DateTime StartedAt);

/// <summary>Where the student is in a lesson. <see cref="LastAnswerCorrect"/> says how the last question went.</summary>
public sealed record LessonPlayDto(Guid ActivityId, string Title, bool Finished, decimal ScorePercent, int Answered, int Correct, LessonPageDto? Page,
    bool? LastAnswerCorrect, int PageCount);

/// <summary>An activity with what it holds (only the parts of its kind are filled in).</summary>
public sealed record ActivityDetailDto(ActivityDto Activity, IReadOnlyList<WikiPageSummaryDto> WikiPages, IReadOnlyList<GlossaryEntryDto> Glossary,
    IReadOnlyList<DatabaseFieldDto> Fields, IReadOnlyList<DatabaseRecordDto> Records, IReadOnlyList<LessonPageDto> LessonPages,
    IReadOnlyList<LessonAttemptDto> LessonAttempts);

public sealed record SaveWikiPageRequest(string? Title, string? Body, int Version);

public sealed record SaveGlossaryEntryRequest(string? Term, string? Definition, string? Aliases);

/// <param name="Type">Text, LongText, Number, Date, Url or Choice.</param>
public sealed record SaveDatabaseFieldRequest(string? Name, string? Type, string? Options, bool Required);

public sealed record SaveDatabaseRecordRequest(IReadOnlyDictionary<Guid, string?>? Values);

/// <param name="Next">"next" (the following page), "end", or a page id.</param>
public sealed record LessonChoiceRequest(string? Text, bool Correct, string? Next);

public sealed record SaveLessonPageRequest(string? Title, string? Body, string? Question, IReadOnlyList<LessonChoiceRequest>? Choices);

public sealed record LessonAnswerRequest(int? Choice);

public sealed record ActivityResult<T>(bool Ok, int Status, T? Value, string? Error)
{
    public static ActivityResult<T> Success(T value, int status = 200) => new(true, status, value, null);
    public static ActivityResult<T> Invalid(string error) => new(false, 400, default, error);
    public static ActivityResult<T> Forbidden(string error) => new(false, 403, default, error);
    public static ActivityResult<T> NotFound(string error = "Not found.") => new(false, 404, default, error);
    public static ActivityResult<T> Conflict(string error) => new(false, 409, default, error);
}

/// <summary>Reads and keeps activities and what they hold (Infrastructure: the database). Reads by id are tracked.</summary>
public interface IActivityStore
{
    Task<ActivityOffering?> OfferingAsync(Guid offeringId, CancellationToken ct = default);
    Task<IReadOnlyList<Guid>> DepartmentsOfAsync(Guid userId, string role, CancellationToken ct = default);
    Task<bool> IsEnrolledAsync(Guid offeringId, Guid studentProfileId, CancellationToken ct = default);
    Task<Guid?> StudentOfUserAsync(Guid userId, CancellationToken ct = default);
    Task<IReadOnlyDictionary<Guid, string>> NamesAsync(IReadOnlyCollection<Guid> userIds, CancellationToken ct = default);
    Task<IReadOnlyDictionary<Guid, string>> StudentNamesAsync(IReadOnlyCollection<Guid> studentProfileIds, CancellationToken ct = default);

    Task<IReadOnlyList<CourseActivity>> ActivitiesAsync(Guid offeringId, CancellationToken ct = default);
    Task<IReadOnlyDictionary<Guid, int>> CountsAsync(IReadOnlyCollection<CourseActivity> activities, CancellationToken ct = default);
    Task<CourseActivity?> ActivityAsync(Guid activityId, CancellationToken ct = default);

    Task<List<WikiPage>> WikiPagesAsync(Guid activityId, CancellationToken ct = default);
    Task<WikiPage?> WikiPageAsync(Guid pageId, CancellationToken ct = default);
    Task<IReadOnlyList<WikiRevision>> RevisionsAsync(Guid pageId, CancellationToken ct = default);

    Task<List<GlossaryEntry>> GlossaryAsync(Guid activityId, CancellationToken ct = default);
    Task<GlossaryEntry?> GlossaryEntryAsync(Guid entryId, CancellationToken ct = default);

    Task<List<DatabaseField>> FieldsAsync(Guid activityId, CancellationToken ct = default);
    Task<DatabaseField?> FieldAsync(Guid fieldId, CancellationToken ct = default);
    Task<List<DatabaseRecord>> RecordsAsync(Guid activityId, CancellationToken ct = default);
    Task<DatabaseRecord?> RecordAsync(Guid recordId, CancellationToken ct = default);

    Task<List<LessonPage>> LessonPagesAsync(Guid activityId, CancellationToken ct = default);
    Task<LessonPage?> LessonPageAsync(Guid pageId, CancellationToken ct = default);
    /// <summary>The student's latest attempt at the lesson.</summary>
    Task<LessonAttempt?> AttemptAsync(Guid activityId, Guid studentProfileId, CancellationToken ct = default);
    Task<IReadOnlyList<LessonAttempt>> AttemptsAsync(Guid activityId, CancellationToken ct = default);

    void Add(object entity);
    void Remove(object entity);
    Task SaveChangesAsync(CancellationToken ct = default);
}
