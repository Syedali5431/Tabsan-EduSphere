using Tabsan.EduSphere.Domain.Common;

namespace Tabsan.EduSphere.Domain.Teams;

// Microsoft Teams link: who attended a Teams class (matched to students, so attendance is marked against their student
// records) and the class's Teams chat, saved in EduSphere for teachers and students to read later.

/// <summary>
/// A school's connection to Microsoft Teams through a Microsoft Entra app (application permissions, client secret
/// encrypted at rest). A school without its own row uses the installation default (TenantId null), and when neither
/// exists the live-class connection is used if Microsoft Teams is the school's conferencing service.
/// </summary>
public class TeamsSetting : BaseEntity
{
    public Guid? TenantId { get; private set; }
    public bool IsEnabled { get; private set; }
    /// <summary>The Microsoft Entra tenant (directory) id.</summary>
    public string? DirectoryTenantId { get; private set; }
    /// <summary>The Entra application (client) id.</summary>
    public string? ClientId { get; private set; }
    public string? SecretEncrypted { get; private set; }
    /// <summary>Save each Teams class's meeting chat after the class.</summary>
    public bool SaveMeetingChats { get; private set; } = true;
    /// <summary>Copy the messages of Teams channels linked to courses every hour.</summary>
    public bool SyncChannels { get; private set; } = true;

    private TeamsSetting() { }

    public TeamsSetting(Guid? tenantId) => TenantId = tenantId;

    public void Configure(bool enabled, string? directoryTenantId, string? clientId, bool saveMeetingChats, bool syncChannels)
    {
        IsEnabled = enabled;
        DirectoryTenantId = Clean(directoryTenantId, 200);
        ClientId = Clean(clientId, 200);
        SaveMeetingChats = saveMeetingChats;
        SyncChannels = syncChannels;
        Touch();
    }

    public void SetEncryptedSecret(string? cipher)
    {
        SecretEncrypted = string.IsNullOrWhiteSpace(cipher) ? null : cipher;
        Touch();
    }

    public bool IsComplete => DirectoryTenantId is not null && ClientId is not null && SecretEncrypted is not null;

    internal static string? Clean(string? value, int max)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var v = value.Trim();
        return v.Length > max ? throw new ArgumentException($"Values are limited to {max} characters.") : v;
    }
}

/// <summary>
/// A Microsoft account a teacher matched to an EduSphere user (for students whose Teams address is not their school
/// email). Used for every later class.
/// </summary>
public class TeamsAccountLink : BaseEntity
{
    public Guid? TenantId { get; private set; }
    public Guid UserId { get; private set; }
    /// <summary>The Microsoft (Entra) object id, when Teams reported one.</summary>
    public string? MicrosoftUserId { get; private set; }
    /// <summary>The Microsoft sign-in address or email, lower case.</summary>
    public string? MicrosoftEmail { get; private set; }
    /// <summary>The name Teams showed (for display only).</summary>
    public string? DisplayName { get; private set; }
    public Guid LinkedByUserId { get; private set; }

    private TeamsAccountLink() { }

    public TeamsAccountLink(Guid? tenantId, Guid userId, string? microsoftUserId, string? microsoftEmail, string? displayName, Guid linkedBy)
    {
        if (string.IsNullOrWhiteSpace(microsoftUserId) && string.IsNullOrWhiteSpace(microsoftEmail))
            throw new ArgumentException("A Microsoft account id or email is needed.");
        TenantId = tenantId;
        UserId = userId;
        MicrosoftUserId = TeamsSetting.Clean(microsoftUserId, 100)?.ToLowerInvariant();
        MicrosoftEmail = TeamsSetting.Clean(microsoftEmail, 256)?.ToLowerInvariant();
        DisplayName = TeamsSetting.Clean(displayName, 200);
        LinkedByUserId = linkedBy;
    }
}

/// <summary>A Teams channel whose messages are copied into a course's saved chat.</summary>
public class TeamsChannelLink : BaseEntity
{
    public Guid CourseOfferingId { get; private set; }
    /// <summary>The team's group id.</summary>
    public string TeamId { get; private set; } = default!;
    /// <summary>The channel id (19:…@thread.tacv2).</summary>
    public string ChannelId { get; private set; } = default!;
    public string? ChannelName { get; private set; }
    public bool IsEnabled { get; private set; } = true;
    public DateTime? LastSyncedAt { get; private set; }
    public DateTime? LastTriedAt { get; private set; }
    public string? LastError { get; private set; }
    public Guid CreatedByUserId { get; private set; }

    private TeamsChannelLink() { }

    public TeamsChannelLink(Guid courseOfferingId, string teamId, string channelId, string? channelName, Guid createdBy)
    {
        CourseOfferingId = courseOfferingId;
        TeamId = TeamsSetting.Clean(teamId, 100) ?? throw new ArgumentException("The team id is missing.");
        ChannelId = TeamsSetting.Clean(channelId, 200) ?? throw new ArgumentException("The channel id is missing.");
        ChannelName = TeamsSetting.Clean(channelName, 200);
        CreatedByUserId = createdBy;
    }

    public void Synced(DateTime now, string? channelName, string? error)
    {
        LastTriedAt = now;
        if (error is null) LastSyncedAt = now;
        if (!string.IsNullOrWhiteSpace(channelName)) ChannelName = channelName.Length > 200 ? channelName[..200] : channelName;
        LastError = error is { Length: > 500 } ? error[..500] : error;
        Touch();
    }

    public void SetEnabled(bool enabled) { IsEnabled = enabled; Touch(); }
}

/// <summary>What was read from Teams for one live class: the meeting, its attendance and its chat.</summary>
public class TeamsMeetingImport : BaseEntity
{
    public Guid LiveSessionId { get; private set; }
    /// <summary>"Teams" (read through Microsoft Graph) or "File" (an attendance file the teacher uploaded).</summary>
    public string Source { get; private set; } = "Teams";
    public string? OrganizerId { get; private set; }
    public string? MeetingId { get; private set; }
    public string? ChatThreadId { get; private set; }
    public DateTime? AttendanceImportedAt { get; private set; }
    public DateTime? ChatImportedAt { get; private set; }
    public int Attendees { get; private set; }
    public int Matched { get; private set; }
    /// <summary>JSON list of the people Teams reported, with the student each was matched to (or none).</summary>
    public string? AttendeesJson { get; private set; }
    public string? LastError { get; private set; }
    public DateTime? LastTriedAt { get; private set; }

    private TeamsMeetingImport() { }

    public TeamsMeetingImport(Guid liveSessionId) => LiveSessionId = liveSessionId;

    public void SetMeeting(string? organizerId, string? meetingId, string? chatThreadId)
    {
        OrganizerId = organizerId ?? OrganizerId;
        MeetingId = meetingId ?? MeetingId;
        ChatThreadId = chatThreadId ?? ChatThreadId;
        Touch();
    }

    public void AttendanceRead(DateTime now, string source, int attendees, int matched, string attendeesJson)
    {
        Source = source;
        AttendanceImportedAt = now;
        Attendees = attendees;
        Matched = matched;
        AttendeesJson = attendeesJson;
        Touch();
    }

    public void ChatRead(DateTime now) { ChatImportedAt = now; Touch(); }

    public void Tried(DateTime now, string? error)
    {
        LastTriedAt = now;
        LastError = error is { Length: > 500 } ? error[..500] : error;
        Touch();
    }
}

/// <summary>A Teams message saved for a course (from a class's meeting chat or a linked channel).</summary>
public class TeamsChatMessage : BaseEntity
{
    public Guid CourseOfferingId { get; private set; }
    public Guid? LiveSessionId { get; private set; }
    public Guid? ChannelLinkId { get; private set; }
    /// <summary>The Teams chat or channel the message is in.</summary>
    public string ThreadId { get; private set; } = default!;
    public string ExternalMessageId { get; private set; } = default!;
    /// <summary>The Teams id of the message this replies to (channel threads).</summary>
    public string? ReplyToId { get; private set; }
    public string? SenderMicrosoftId { get; private set; }
    public string SenderName { get; private set; } = default!;
    public Guid? SenderUserId { get; private set; }
    public DateTime SentAt { get; private set; }
    public DateTime? EditedAt { get; private set; }
    /// <summary>Plain text (formatting removed).</summary>
    public string Body { get; private set; } = string.Empty;
    /// <summary>JSON list of attachments (name and link).</summary>
    public string? AttachmentsJson { get; private set; }
    public bool IsDeleted { get; private set; }
    /// <summary>Removed from the saved chat by a teacher.</summary>
    public bool IsHidden { get; private set; }

    public const int MaxBody = 8000;

    private TeamsChatMessage() { }

    public TeamsChatMessage(Guid courseOfferingId, Guid? liveSessionId, Guid? channelLinkId, string threadId, string externalMessageId, string? replyToId)
    {
        CourseOfferingId = courseOfferingId;
        LiveSessionId = liveSessionId;
        ChannelLinkId = channelLinkId;
        ThreadId = threadId.Length > 200 ? threadId[..200] : threadId;
        ExternalMessageId = externalMessageId.Length > 100 ? externalMessageId[..100] : externalMessageId;
        ReplyToId = replyToId is { Length: > 100 } ? replyToId[..100] : replyToId;
    }

    public void SetContent(string? senderMicrosoftId, string? senderName, Guid? senderUserId, DateTime sentAt, DateTime? editedAt, string? body,
        string? attachmentsJson, bool deleted)
    {
        SenderMicrosoftId = senderMicrosoftId is { Length: > 100 } ? senderMicrosoftId[..100] : senderMicrosoftId;
        var name = string.IsNullOrWhiteSpace(senderName) ? "Unknown" : senderName.Trim();
        SenderName = name.Length > 200 ? name[..200] : name;
        SenderUserId = senderUserId;
        SentAt = sentAt;
        EditedAt = editedAt;
        IsDeleted = deleted;
        var text = deleted ? string.Empty : (body ?? string.Empty).Trim();
        Body = text.Length > MaxBody ? text[..MaxBody] : text;
        AttachmentsJson = deleted ? null : attachmentsJson is { Length: > 4000 } ? attachmentsJson[..4000] : attachmentsJson;
        Touch();
    }

    public void SetHidden(bool hidden) { IsHidden = hidden; Touch(); }
}
