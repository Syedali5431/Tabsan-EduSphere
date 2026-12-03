using Tabsan.EduSphere.Domain.Messaging;

namespace Tabsan.EduSphere.Application.Messaging;

// Plan M19.11: saved message texts, groups of people, and sending a message also by email or SMS.

public sealed record SaveMessageTemplateRequest(string? Name, string? Subject, string? Body, bool IsShared);

/// <param name="Kind">"Chosen", "Course" or "Level".</param>
/// <param name="Who">For courses and classes: "Parents", "Students" or "Both".</param>
/// <param name="MemberIds">For "Chosen": the people (null when changing a group keeps them).</param>
public sealed record SaveMessageGroupRequest(string? Name, string? Kind, string? Who, Guid? CourseOfferingId, Guid? ProgramId, int? Level, IReadOnlyList<Guid>? MemberIds, bool IsShared);

public sealed record MessageTemplateDto(Guid Id, string Name, string Subject, string Body, bool IsShared, bool CanChange);

/// <param name="People">How many of the group the person may write to.</param>
/// <param name="About">The course or class the group follows; null for chosen people.</param>
public sealed record MessageGroupDto(Guid Id, string Name, string Kind, string Who, Guid? CourseOfferingId, Guid? ProgramId, int? Level, string? About, bool IsShared, bool CanChange, int People,
    IReadOnlyList<Guid> MemberIds);

public sealed record MessageCourseDto(Guid Id, string Name);
public sealed record MessageLevelDto(Guid ProgramId, int Level, string Name);

/// <param name="Email">The server can send emails.</param>
/// <param name="Sms">The server can send text messages.</param>
/// <param name="CanShare">Admins may share templates and groups with the school's staff.</param>
public sealed record MessageToolsDto(IReadOnlyList<MessageTemplateDto> Templates, IReadOnlyList<MessageGroupDto> Groups, bool Email, bool Sms, bool CanShare);

/// <summary>What a new group can follow.</summary>
public sealed record MessageGroupOptionsDto(IReadOnlyList<MessageCourseDto> Courses, IReadOnlyList<MessageLevelDto> Levels);

/// <summary>A person a message goes to, with the words that stand for {name} and {student}.</summary>
public sealed record MessageWords(string Name, string Student);

public interface IMessageToolsStore
{
    Task<Guid?> TenantOfAsync(Guid userId, CancellationToken ct = default);
    /// <summary>The person's own templates and the school's shared ones.</summary>
    Task<List<MessageTemplate>> TemplatesAsync(Guid userId, Guid? tenantId, CancellationToken ct = default);
    Task<MessageTemplate?> TemplateAsync(Guid id, CancellationToken ct = default);
    Task<List<MessageGroup>> GroupsAsync(Guid userId, Guid? tenantId, CancellationToken ct = default);
    Task<MessageGroup?> GroupAsync(Guid id, CancellationToken ct = default);
    Task<List<MessageGroupMember>> MembersAsync(IReadOnlyCollection<Guid> groupIds, CancellationToken ct = default);
    /// <summary>The students (user ids) in a course now, and their parents.</summary>
    Task<(IReadOnlyList<Guid> Students, IReadOnlyList<Guid> Parents)> OfCourseAsync(Guid courseOfferingId, CancellationToken ct = default);
    Task<(IReadOnlyList<Guid> Students, IReadOnlyList<Guid> Parents)> OfLevelAsync(Guid programId, int level, CancellationToken ct = default);
    /// <summary>The courses the person teaches, or those of an admin's departments.</summary>
    Task<IReadOnlyList<MessageCourseDto>> CoursesAsync(Guid userId, string role, CancellationToken ct = default);
    /// <summary>Classes and semesters with students (admins).</summary>
    Task<IReadOnlyList<MessageLevelDto>> LevelsAsync(Guid userId, string role, CancellationToken ct = default);
    Task<IReadOnlyDictionary<Guid, string>> CourseNamesAsync(IReadOnlyCollection<Guid> offeringIds, CancellationToken ct = default);
    /// <summary>Each parent's children (user id and name).</summary>
    Task<IReadOnlyList<(Guid ParentUserId, Guid ChildUserId, string Child)>> ChildrenAsync(IReadOnlyCollection<Guid> parentUserIds, CancellationToken ct = default);
    void Add(object entity);
    void Remove(object entity);
    Task SaveAsync(CancellationToken ct = default);
}

/// <summary>One message to send by email and/or SMS besides EduSphere.</summary>
public sealed record DirectDelivery(IReadOnlyList<Guid> UserIds, string SenderName, string Subject, string Body, bool Email, bool Sms);

/// <summary>Sends messages by email and SMS in the background (the sender does not wait for every address).</summary>
public interface IDirectMessageSender
{
    bool EmailReady { get; }
    bool SmsReady { get; }
    /// <summary>How many of the people have an email address, and a phone number.</summary>
    Task<(int Emails, int Phones)> ReachAsync(IReadOnlyCollection<Guid> userIds, CancellationToken ct = default);
    void Enqueue(DirectDelivery delivery);
}
