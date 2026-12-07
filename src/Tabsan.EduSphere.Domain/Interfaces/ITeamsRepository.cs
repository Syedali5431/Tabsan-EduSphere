using Tabsan.EduSphere.Domain.Attendance;
using Tabsan.EduSphere.Domain.LiveClasses;
using Tabsan.EduSphere.Domain.Teams;

namespace Tabsan.EduSphere.Domain.Interfaces;

/// <summary>An enrolled student with everything used to recognise them in a Teams report.</summary>
public sealed record TeamsStudent(Guid StudentProfileId, Guid UserId, string Name, string? Email, string Username, string? RegistrationNumber);

/// <summary>A Microsoft account known to belong to a user (from Microsoft sign-in or a teacher's match).</summary>
public sealed record TeamsKnownAccount(Guid UserId, string? MicrosoftUserId, string? Email);

/// <summary>Microsoft Teams link: settings, account matches, channel links, meeting imports and saved messages.</summary>
public interface ITeamsRepository
{
    Task<TeamsSetting?> GetSettingAsync(Guid? tenantId, CancellationToken ct = default);
    void Add(TeamsSetting setting);

    Task<IReadOnlyList<TeamsStudent>> GetStudentsAsync(Guid offeringId, CancellationToken ct = default);
    /// <summary>Microsoft accounts of these users: Microsoft sign-in links and teachers' matches.</summary>
    Task<IReadOnlyList<TeamsKnownAccount>> GetKnownAccountsAsync(IReadOnlyCollection<Guid> userIds, CancellationToken ct = default);
    /// <summary>The user's email and username (to find a teacher's own Teams meetings).</summary>
    Task<(string? Email, string? Username)> GetUserContactAsync(Guid userId, CancellationToken ct = default);
    Task<IReadOnlyList<TeamsAccountLink>> GetAccountLinksAsync(Guid? tenantId, string? microsoftUserId, string? email, CancellationToken ct = default);
    void Add(TeamsAccountLink link);
    void Remove(TeamsAccountLink link);

    Task<TeamsMeetingImport?> GetImportAsync(Guid liveSessionId, CancellationToken ct = default);
    Task<IReadOnlyList<TeamsMeetingImport>> GetImportsAsync(IReadOnlyCollection<Guid> liveSessionIds, CancellationToken ct = default);
    void Add(TeamsMeetingImport import);
    /// <summary>Classes that ended in the window and whose link is a Teams meeting (or that were made in Teams).</summary>
    Task<IReadOnlyList<LiveSession>> GetTeamsSessionsEndedAsync(DateTime endedAfter, DateTime endedBefore, CancellationToken ct = default);

    Task<IReadOnlyList<TeamsChannelLink>> GetChannelLinksAsync(Guid offeringId, CancellationToken ct = default);
    Task<TeamsChannelLink?> GetChannelLinkAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<TeamsChannelLink>> GetChannelLinksDueAsync(DateTime syncedBefore, CancellationToken ct = default);
    void Add(TeamsChannelLink link);
    void Remove(TeamsChannelLink link);

    Task<IReadOnlyDictionary<string, TeamsChatMessage>> GetMessagesAsync(string threadId, IReadOnlyCollection<string> externalIds, CancellationToken ct = default);
    void Add(TeamsChatMessage message);
    Task<TeamsChatMessage?> GetMessageAsync(Guid id, CancellationToken ct = default);
    /// <summary>
    /// A page of saved messages. Without <paramref name="search"/>: thread starts (messages that reply to nothing), newest
    /// first. With it: every message whose text or sender contains it.
    /// </summary>
    Task<(IReadOnlyList<TeamsChatMessage> Items, int Total)> SearchMessagesAsync(Guid offeringId, Guid? liveSessionId, Guid? channelLinkId, string? search,
        bool includeHidden, int skip, int take, CancellationToken ct = default);
    Task<IReadOnlyList<TeamsChatMessage>> GetRepliesAsync(Guid offeringId, IReadOnlyCollection<string> replyToIds, bool includeHidden, CancellationToken ct = default);
    /// <summary>How many saved messages each class has.</summary>
    Task<IReadOnlyDictionary<Guid, int>> CountMessagesBySessionAsync(Guid offeringId, CancellationToken ct = default);

    /// <summary>The course's attendance marks for a date (tracked, so they can be corrected).</summary>
    Task<IReadOnlyList<AttendanceRecord>> GetAttendanceRecordsAsync(Guid offeringId, DateTime date, CancellationToken ct = default);

    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
