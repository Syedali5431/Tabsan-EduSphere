using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Tabsan.EduSphere.Application.Teams;
using Tabsan.EduSphere.Infrastructure.LiveClasses;

namespace Tabsan.EduSphere.Infrastructure.Teams;

/// <summary>
/// Microsoft Graph for the Teams link, signed in as the school's Entra app (client credentials). Needs the application
/// permissions OnlineMeetings.Read.All, OnlineMeetingArtifact.Read.All (attendance reports), Chat.Read.All (meeting chats),
/// ChannelMessage.Read.All and Channel.ReadBasic.All (channels) and User.Read.All, plus a Teams application access policy
/// that lets the app read the organisers' meetings.
/// </summary>
public sealed class TeamsGraphClient : ITeamsGraph
{
    public const string GraphUrl = "https://graph.microsoft.com/v1.0";
    private const int MaxPages = 20;
    private readonly HttpClient _http;

    public TeamsGraphClient(HttpClient http) => _http = http;

    private Task<string> TokenAsync(TeamsCredentials c, CancellationToken ct) => TokenCache.GetAsync($"teams-link\n{c.DirectoryTenantId}\n{c.ClientId}\n{c.Secret}", async () =>
    {
        using var response = await _http.PostAsync($"https://login.microsoftonline.com/{Uri.EscapeDataString(c.DirectoryTenantId)}/oauth2/v2.0/token",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["client_id"] = c.ClientId, ["client_secret"] = c.Secret, ["scope"] = "https://graph.microsoft.com/.default", ["grant_type"] = "client_credentials"
            }), ct);
        var text = await response.Content.ReadAsStringAsync(ct);
        if (!response.IsSuccessStatusCode)
            throw new TeamsGraphException((int)response.StatusCode, "Microsoft sign-in failed: check the tenant id, client id and client secret (" + ErrorText(text) + ").");
        using var doc = JsonDocument.Parse(text);
        return (doc.RootElement.GetProperty("access_token").GetString()!, doc.RootElement.TryGetProperty("expires_in", out var e) && e.TryGetInt32(out var s) ? s : 3600);
    });

    private static string ErrorText(string body)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("error_description", out var d)) return (d.GetString() ?? "").Split('\n')[0].Split(" Trace ID")[0].Trim();
            if (doc.RootElement.TryGetProperty("error", out var e) && e.ValueKind == JsonValueKind.Object && e.TryGetProperty("message", out var m)) return m.GetString() ?? "";
        }
        catch (JsonException) { }
        return body.Length > 200 ? body[..200] : body;
    }

    /// <summary>GET a Graph path or next-page link; null on 404.</summary>
    private async Task<JsonDocument?> GetAsync(TeamsCredentials c, string pathOrUrl, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, pathOrUrl.StartsWith("https://", StringComparison.Ordinal) ? pathOrUrl : GraphUrl + pathOrUrl);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await TokenAsync(c, ct));
        using var response = await _http.SendAsync(request, ct);
        var text = await response.Content.ReadAsStringAsync(ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        if (!response.IsSuccessStatusCode)
        {
            var status = (int)response.StatusCode;
            var reason = ErrorText(text);
            throw new TeamsGraphException(status, status is 401 or 403
                ? $"Microsoft refused the request ({reason}). Check that the app has the Teams permissions with administrator consent, and the Teams application access policy."
                : $"Microsoft Teams returned {status} ({reason}).");
        }
        return string.IsNullOrWhiteSpace(text) ? null : JsonDocument.Parse(text);
    }

    /// <summary>Every item of a paged list (up to <see cref="MaxPages"/> pages); <paramref name="keepGoing"/> can stop early.</summary>
    private async Task<List<JsonElement>> ListAsync(TeamsCredentials c, string path, CancellationToken ct, Func<IReadOnlyList<JsonElement>, bool>? keepGoing = null)
    {
        var items = new List<JsonElement>();
        string? next = path;
        for (var page = 0; next is not null && page < MaxPages; page++)
        {
            using var doc = await GetAsync(c, next, ct);
            if (doc is null) break;
            var pageItems = doc.RootElement.TryGetProperty("value", out var v) ? v.EnumerateArray().Select(e => e.Clone()).ToList() : [];
            items.AddRange(pageItems);
            next = doc.RootElement.TryGetProperty("@odata.nextLink", out var n) ? n.GetString() : null;
            if (keepGoing is not null && !keepGoing(pageItems)) break;
        }
        return items;
    }

    private static string? Str(JsonElement e, string name) => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
    private static JsonElement Obj(JsonElement e, string name) => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) ? v : default;
    private static DateTime? Time(JsonElement e, string name)
        => Str(e, name) is { } s && DateTimeOffset.TryParse(s, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AssumeUniversal, out var d)
            ? d.UtcDateTime : null;
    private static string Q(string value) => value.Replace("'", "''");

    public async Task TestAsync(TeamsCredentials credentials, CancellationToken ct = default)
    {
        using var _ = await GetAsync(credentials, "/users?$top=1&$select=id", ct);
    }

    public async Task<TeamsMeetingInfo?> FindMeetingAsync(TeamsCredentials credentials, string organizerId, TeamsMeetingLink link, string? meetingId, CancellationToken ct = default)
    {
        var user = $"/users/{Uri.EscapeDataString(organizerId)}/onlineMeetings";
        JsonElement meeting = default;
        if (!string.IsNullOrWhiteSpace(meetingId))
        {
            using var byId = await GetAsync(credentials, $"{user}/{Uri.EscapeDataString(meetingId)}", ct);
            if (byId is not null) meeting = byId.RootElement.Clone();
        }
        if (meeting.ValueKind != JsonValueKind.Object && !string.IsNullOrWhiteSpace(link.JoinUrl))
        {
            var filter = link.JoinMeetingId is { } joinId
                ? $"joinMeetingIdSettings/joinMeetingId eq '{Q(joinId)}'"
                : $"JoinWebUrl eq '{Q(link.JoinUrl)}'";
            using var found = await GetAsync(credentials, $"{user}?$filter={Uri.EscapeDataString(filter)}", ct);
            if (found?.RootElement.TryGetProperty("value", out var v) == true && v.GetArrayLength() > 0) meeting = v[0].Clone();
        }
        if (meeting.ValueKind != JsonValueKind.Object || Str(meeting, "id") is not { } id) return null;
        return new TeamsMeetingInfo(id, Str(Obj(meeting, "chatInfo"), "threadId"), Str(meeting, "subject"));
    }

    public async Task<IReadOnlyList<TeamsAttendee>> AttendanceAsync(TeamsCredentials credentials, string organizerId, string meetingId, DateTime from, DateTime to,
        CancellationToken ct = default)
    {
        var basePath = $"/users/{Uri.EscapeDataString(organizerId)}/onlineMeetings/{Uri.EscapeDataString(meetingId)}/attendanceReports";
        var reports = await ListAsync(credentials, basePath, ct);
        // A link used for several classes has one report per occurrence: only those that overlap this class.
        var wanted = reports.Where(r => (Time(r, "meetingStartDateTime") ?? DateTime.MinValue) <= to && (Time(r, "meetingEndDateTime") ?? DateTime.MaxValue) >= from)
            .Select(r => Str(r, "id")).Where(x => x is not null).ToList();
        var people = new Dictionary<string, TeamsAttendee>(StringComparer.OrdinalIgnoreCase);
        foreach (var reportId in wanted)
        {
            foreach (var r in await ListAsync(credentials, $"{basePath}/{Uri.EscapeDataString(reportId!)}/attendanceRecords", ct))
            {
                var identity = Obj(r, "identity");
                var oid = Str(identity, "id");
                var email = Str(r, "emailAddress");
                var name = Str(identity, "displayName");
                var seconds = r.TryGetProperty("totalAttendanceInSeconds", out var s) && s.TryGetInt32(out var sec) ? sec : 0;
                var first = r.TryGetProperty("attendanceIntervals", out var intervals) && intervals.ValueKind == JsonValueKind.Array
                    ? intervals.EnumerateArray().Select(i => Time(i, "joinDateTime")).Where(t => t is not null).Min()
                    : null;
                var key = (oid ?? email ?? "name:" + name)?.ToLowerInvariant() ?? Guid.NewGuid().ToString();
                people[key] = people.TryGetValue(key, out var p)
                    ? p with { Seconds = p.Seconds + seconds, FirstJoin = p.FirstJoin is null || (first is not null && first < p.FirstJoin) ? first ?? p.FirstJoin : p.FirstJoin }
                    : new TeamsAttendee(Guid.TryParse(oid, out _) ? oid : null, email, null, name, seconds, first, Str(r, "role"));
            }
        }
        return people.Values.ToList();
    }

    private static TeamsMessage ToMessage(JsonElement m)
    {
        var from = Obj(m, "from");
        var sender = Obj(from, "user").ValueKind == JsonValueKind.Object ? Obj(from, "user") : Obj(from, "application");
        var body = Obj(m, "body");
        var text = TeamsText.ToPlain(Str(body, "content"), !string.Equals(Str(body, "contentType"), "text", StringComparison.OrdinalIgnoreCase));
        if (Str(m, "subject") is { Length: > 0 } subject) text = subject.Trim() + "\n" + text;
        var attachments = m.TryGetProperty("attachments", out var a) && a.ValueKind == JsonValueKind.Array
            ? a.EnumerateArray().Where(x => Str(x, "contentType") is "reference" or "file" || Str(x, "contentUrl") is not null)
                .Select(x => new TeamsAttachment(Str(x, "name") ?? "File", Str(x, "contentUrl"))).ToList()
            : [];
        return new TeamsMessage(Str(m, "id") ?? "", Str(m, "replyToId"), Str(sender, "id"), Str(sender, "displayName"),
            Time(m, "createdDateTime") ?? DateTime.UtcNow, Time(m, "lastEditedDateTime"), text, attachments, Time(m, "deletedDateTime") is not null,
            !string.Equals(Str(m, "messageType"), "message", StringComparison.OrdinalIgnoreCase));
    }

    public async Task<IReadOnlyList<TeamsMessage>> ChatMessagesAsync(TeamsCredentials credentials, string chatId, DateTime from, DateTime to, CancellationToken ct = default)
    {
        var filter = Uri.EscapeDataString($"lastModifiedDateTime gt {DateTime.SpecifyKind(from, DateTimeKind.Utc):yyyy-MM-ddTHH:mm:ssZ}");
        var items = await ListAsync(credentials, $"/chats/{Uri.EscapeDataString(chatId)}/messages?$top=50&$orderby=lastModifiedDateTime%20desc&$filter={filter}", ct);
        return items.Select(ToMessage).Where(m => m.SentAt >= from && m.SentAt <= to).ToList();
    }

    public async Task<IReadOnlyList<TeamsMessage>> ChannelMessagesAsync(TeamsCredentials credentials, string teamId, string channelId, DateTime? since,
        CancellationToken ct = default)
    {
        var path = $"/teams/{Uri.EscapeDataString(teamId)}/channels/{Uri.EscapeDataString(channelId)}/messages?$top=50&$expand=replies";
        // Newest threads come first: stop at a page where nothing changed since the last copy.
        var roots = await ListAsync(credentials, path, ct, page => since is null || page.Any(r => (Time(r, "lastModifiedDateTime") ?? DateTime.MaxValue) >= since
            || (r.TryGetProperty("replies", out var rs) && rs.ValueKind == JsonValueKind.Array && rs.EnumerateArray().Any(x => (Time(x, "lastModifiedDateTime") ?? DateTime.MaxValue) >= since))));
        var result = new List<TeamsMessage>();
        foreach (var r in roots)
        {
            var root = ToMessage(r);
            result.Add(root with { ReplyToId = null });
            if (r.TryGetProperty("replies", out var replies) && replies.ValueKind == JsonValueKind.Array)
                result.AddRange(replies.EnumerateArray().Select(ToMessage).Select(x => x with { ReplyToId = x.ReplyToId ?? root.Id }));
        }
        return since is null ? result : result.Where(m => m.SentAt >= since || m.EditedAt >= since || m.Deleted).ToList();
    }

    public async Task<string?> ChannelNameAsync(TeamsCredentials credentials, string teamId, string channelId, CancellationToken ct = default)
    {
        using var doc = await GetAsync(credentials, $"/teams/{Uri.EscapeDataString(teamId)}/channels/{Uri.EscapeDataString(channelId)}?$select=displayName", ct);
        return doc is null ? null : Str(doc.RootElement, "displayName");
    }
}
