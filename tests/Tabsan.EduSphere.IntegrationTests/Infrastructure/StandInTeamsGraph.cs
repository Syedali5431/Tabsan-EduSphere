using System.Collections.Concurrent;
using Tabsan.EduSphere.Application.Teams;

namespace Tabsan.EduSphere.IntegrationTests.Infrastructure;

/// <summary>
/// Microsoft Teams link: a test-only Microsoft Graph that never calls Microsoft. Tests register meetings (by organiser and
/// link), attendance, chats and channels; the stand-in records which organisers were tried.
/// </summary>
public sealed class StandInTeamsGraph : ITeamsGraph
{
    public sealed record Meeting(string Organizer, string JoinUrl, string MeetingId, string ChatId, IReadOnlyList<TeamsAttendee> Attendees);

    public ConcurrentDictionary<string, Meeting> Meetings { get; } = new(StringComparer.OrdinalIgnoreCase);
    public ConcurrentDictionary<string, IReadOnlyList<TeamsMessage>> Chats { get; } = new();
    public ConcurrentDictionary<string, IReadOnlyList<TeamsMessage>> Channels { get; } = new();
    public ConcurrentQueue<string> OrganizersTried { get; } = new();
    public ConcurrentQueue<TeamsCredentials> Credentials { get; } = new();
    public string? FailTestWith { get; set; }

    public Task TestAsync(TeamsCredentials credentials, CancellationToken ct = default)
    {
        Credentials.Enqueue(credentials);
        return FailTestWith is { } error ? Task.FromException(new TeamsGraphException(401, error)) : Task.CompletedTask;
    }

    public Task<TeamsMeetingInfo?> FindMeetingAsync(TeamsCredentials credentials, string organizerId, TeamsMeetingLink link, string? meetingId, CancellationToken ct = default)
    {
        Credentials.Enqueue(credentials);
        OrganizersTried.Enqueue(organizerId);
        var m = Meetings.Values.FirstOrDefault(x => string.Equals(x.Organizer, organizerId, StringComparison.OrdinalIgnoreCase) && x.JoinUrl == link.JoinUrl);
        return Task.FromResult(m is null ? null : new TeamsMeetingInfo(m.MeetingId, m.ChatId, "Class"));
    }

    public Task<IReadOnlyList<TeamsAttendee>> AttendanceAsync(TeamsCredentials credentials, string organizerId, string meetingId, DateTime from, DateTime to, CancellationToken ct = default)
        => Task.FromResult(Meetings.Values.FirstOrDefault(x => x.MeetingId == meetingId)?.Attendees ?? []);

    public Task<IReadOnlyList<TeamsMessage>> ChatMessagesAsync(TeamsCredentials credentials, string chatId, DateTime from, DateTime to, CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<TeamsMessage>>((Chats.GetValueOrDefault(chatId) ?? []).Where(m => m.SentAt >= from && m.SentAt <= to).ToList());

    public Task<IReadOnlyList<TeamsMessage>> ChannelMessagesAsync(TeamsCredentials credentials, string teamId, string channelId, DateTime? since, CancellationToken ct = default)
        => Task.FromResult(Channels.GetValueOrDefault(channelId) ?? []);

    public Task<string?> ChannelNameAsync(TeamsCredentials credentials, string teamId, string channelId, CancellationToken ct = default)
        => Task.FromResult<string?>("Class channel");
}
