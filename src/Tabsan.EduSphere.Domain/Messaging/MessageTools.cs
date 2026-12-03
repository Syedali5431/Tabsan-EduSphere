using Tabsan.EduSphere.Domain.Common;

namespace Tabsan.EduSphere.Domain.Messaging;

// Plan M19.11: saved message texts and groups of people to write to.

/// <summary>A message staff use again. {name} and {student} are filled in for each person.</summary>
public class MessageTemplate : BaseEntity
{
    public const int MaxNameLength = 100;

    public Guid? TenantId { get; private set; }
    public Guid OwnerUserId { get; private set; }
    public string Name { get; private set; } = default!;
    public string Subject { get; private set; } = default!;
    public string Body { get; private set; } = default!;
    /// <summary>All staff of the school may use it (made by an admin).</summary>
    public bool IsShared { get; private set; }

    private MessageTemplate() { }

    public MessageTemplate(Guid? tenantId, Guid ownerUserId, string? name, string? subject, string? body, bool isShared)
    {
        TenantId = tenantId;
        OwnerUserId = ownerUserId;
        Edit(name, subject, body, isShared);
    }

    public void Edit(string? name, string? subject, string? body, bool isShared)
    {
        Name = DomainText.Required(name, MaxNameLength, "The name");
        Subject = DomainText.Required(subject, Conversation.MaxSubjectLength, "The subject");
        Body = DomainText.Required(body, ConversationMessage.MaxBodyLength, "The message");
        IsShared = isShared;
        Touch();
    }
}

public enum MessageGroupKind : byte
{
    /// <summary>The people chosen one by one.</summary>
    Chosen = 0,
    /// <summary>Whoever is in a course now.</summary>
    Course = 1,
    /// <summary>Whoever is in a class or semester of a programme now (admins).</summary>
    Level = 2
}

/// <summary>Who of a course or class a group means.</summary>
public enum MessageGroupWho : byte
{
    Parents = 0,
    Students = 1,
    Both = 2
}

/// <summary>A group of people to write to. Course and class groups follow who is in them.</summary>
public class MessageGroup : BaseEntity
{
    public const int MaxNameLength = 100;

    public Guid? TenantId { get; private set; }
    public Guid OwnerUserId { get; private set; }
    public string Name { get; private set; } = default!;
    public MessageGroupKind Kind { get; private set; }
    public MessageGroupWho Who { get; private set; }
    public Guid? CourseOfferingId { get; private set; }
    public Guid? ProgramId { get; private set; }
    public int? Level { get; private set; }
    /// <summary>Staff of the school may use it (made by an admin); each reaches only the people they may write to.</summary>
    public bool IsShared { get; private set; }

    private MessageGroup() { }

    public MessageGroup(Guid? tenantId, Guid ownerUserId, string? name, MessageGroupKind kind, MessageGroupWho who, Guid? courseOfferingId, Guid? programId, int? level, bool isShared)
    {
        TenantId = tenantId;
        OwnerUserId = ownerUserId;
        Edit(name, kind, who, courseOfferingId, programId, level, isShared);
    }

    public void Edit(string? name, MessageGroupKind kind, MessageGroupWho who, Guid? courseOfferingId, Guid? programId, int? level, bool isShared)
    {
        if (kind == MessageGroupKind.Course && courseOfferingId is null) throw new ArgumentException("Choose a course.");
        if (kind == MessageGroupKind.Level && (programId is null || level is null)) throw new ArgumentException("Choose a class.");
        Name = DomainText.Required(name, MaxNameLength, "The name");
        Kind = kind;
        Who = who;
        CourseOfferingId = kind == MessageGroupKind.Course ? courseOfferingId : null;
        ProgramId = kind == MessageGroupKind.Level ? programId : null;
        Level = kind == MessageGroupKind.Level ? level : null;
        IsShared = isShared;
        Touch();
    }
}

public class MessageGroupMember : BaseEntity
{
    public Guid GroupId { get; private set; }
    public Guid UserId { get; private set; }

    private MessageGroupMember() { }

    public MessageGroupMember(Guid groupId, Guid userId)
    {
        GroupId = groupId;
        UserId = userId;
    }
}
