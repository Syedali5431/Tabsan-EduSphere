using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Tabsan.EduSphere.Domain.Interfaces;

namespace Tabsan.EduSphere.Application.Teams;

// ── Microsoft Graph ─────────────────────────────────────────────────────────

/// <summary>The Entra app's credentials (application permissions).</summary>
public sealed record TeamsCredentials(string DirectoryTenantId, string ClientId, string Secret);

public sealed record TeamsMeetingInfo(string MeetingId, string? ChatThreadId, string? Subject);

/// <summary>A person in a Teams attendance report (Graph or the downloaded file). Seconds are the total time in the meeting.</summary>
public sealed record TeamsAttendee(string? MicrosoftUserId, string? Email, string? SignInName, string? Name, int Seconds, DateTime? FirstJoin, string? Role);

public sealed record TeamsAttachment(string Name, string? Url);

public sealed record TeamsMessage(string Id, string? ReplyToId, string? SenderId, string? SenderName, DateTime SentAt, DateTime? EditedAt, string Body,
    IReadOnlyList<TeamsAttachment> Attachments, bool Deleted, bool IsSystem);

/// <summary>Microsoft refused or failed a request; the message is plain enough to show an administrator.</summary>
public sealed class TeamsGraphException(int status, string message) : Exception(message)
{
    public int Status { get; } = status;
}

/// <summary>
/// Microsoft Graph calls used by the Teams link (application permissions: OnlineMeetings.Read.All,
/// OnlineMeetingArtifact.Read.All, Chat.Read.All, ChannelMessage.Read.All, Channel.ReadBasic.All, User.Read.All).
/// </summary>
public interface ITeamsGraph
{
    Task TestAsync(TeamsCredentials credentials, CancellationToken ct = default);
    /// <summary>The organiser's meeting with this link (null when the organiser has no such meeting).</summary>
    Task<TeamsMeetingInfo?> FindMeetingAsync(TeamsCredentials credentials, string organizerId, TeamsMeetingLink link, string? meetingId, CancellationToken ct = default);
    /// <summary>Everyone in the meeting's attendance reports for occurrences that overlap the window, totalled per person.</summary>
    Task<IReadOnlyList<TeamsAttendee>> AttendanceAsync(TeamsCredentials credentials, string organizerId, string meetingId, DateTime from, DateTime to, CancellationToken ct = default);
    /// <summary>Messages of a chat (a meeting's chat) sent in the window.</summary>
    Task<IReadOnlyList<TeamsMessage>> ChatMessagesAsync(TeamsCredentials credentials, string chatId, DateTime from, DateTime to, CancellationToken ct = default);
    /// <summary>A channel's messages and replies changed since <paramref name="since"/> (all recent ones when null).</summary>
    Task<IReadOnlyList<TeamsMessage>> ChannelMessagesAsync(TeamsCredentials credentials, string teamId, string channelId, DateTime? since, CancellationToken ct = default);
    Task<string?> ChannelNameAsync(TeamsCredentials credentials, string teamId, string channelId, CancellationToken ct = default);
}

// ── DTOs ────────────────────────────────────────────────────────────────────

public sealed record TeamsSettingsDto(Guid? TenantId, bool IsEnabled, string? DirectoryTenantId, string? ClientId, bool HasSecret, bool SaveMeetingChats,
    bool SyncChannels, bool IsComplete, bool Inherited, bool UsesLiveClassConnection);

public sealed record SaveTeamsSettingsRequest(bool IsEnabled, string? DirectoryTenantId, string? ClientId, string? Secret, bool SaveMeetingChats, bool SyncChannels);

/// <summary>
/// One person from the Teams report. <see cref="How"/>: "account" (their Microsoft account is linked), "email", "studentId"
/// (address or display name is the student's ID or username), "name" (the only student with that name), "manual" (a
/// teacher matched them) or null (not matched).
/// </summary>
public sealed record TeamsAttendeeRowDto(string Key, string? Name, string? Email, int Minutes, DateTime? FirstJoin, string? Role,
    Guid? StudentProfileId, string? StudentName, string? RegistrationNumber, string? How);

public sealed record TeamsStudentOptionDto(Guid StudentProfileId, string Name, string? RegistrationNumber);

public sealed record TeamsSessionDto(Guid SessionId, Guid OfferingId, string Title, DateTime StartsAt, bool IsTeamsMeeting, bool Connected, string? Source,
    DateTime? AttendanceImportedAt, DateTime? ChatImportedAt, int Messages, string? LastError,
    IReadOnlyList<TeamsAttendeeRowDto> Attendees, IReadOnlyList<TeamsStudentOptionDto> Students);

public sealed record TeamsImportResultDto(int Attendees, int Matched, int Messages, int MarksUpdated, string? Warning);

public sealed record MatchTeamsAttendeeRequest(string Key, Guid StudentProfileId);

public sealed record TeamsChannelDto(Guid Id, string? Name, string TeamId, string ChannelId, bool IsEnabled, DateTime? LastSyncedAt, string? LastError, int Messages);

public sealed record AddTeamsChannelRequest(string Url);

public sealed record AddTeamsMeetingRequest(string Url, string Title, DateTime StartsAt, int DurationMinutes, bool MarkAttendance, int MinimumMinutes);

public sealed record TeamsAttachmentDto(string Name, string? Url);

public sealed record TeamsMessageDto(Guid Id, string? Where, Guid? SessionId, Guid? ChannelLinkId, string SenderName, bool FromStudent, DateTime SentAt,
    DateTime? EditedAt, string Body, bool IsDeleted, bool IsHidden, IReadOnlyList<TeamsAttachmentDto> Attachments, IReadOnlyList<TeamsMessageDto> Replies);

public sealed record TeamsArchiveSessionDto(Guid SessionId, string Title, DateTime StartsAt, int Messages);

public sealed record TeamsArchiveDto(Guid OfferingId, string Course, bool Connected, IReadOnlyList<TeamsChannelDto> Channels, IReadOnlyList<TeamsArchiveSessionDto> Sessions,
    IReadOnlyList<TeamsMessageDto> Messages, int Total, int Page, int PageSize, bool Searching);

// ── Links ───────────────────────────────────────────────────────────────────

/// <summary>
/// A Teams meeting link. Classic links (…/l/meetup-join/19%3ameeting_…%40thread.v2/0?context={"Tid":…,"Oid":…}) carry the
/// meeting chat's id and the organiser's Microsoft object id; short links (…/meet/123456789?p=…) carry the meeting id.
/// </summary>
public sealed record TeamsMeetingLink(string JoinUrl, string? ChatThreadId, string? OrganizerId, string? DirectoryTenantId, string? JoinMeetingId);

/// <summary>A Teams channel ("Get link to channel": …/l/channel/19%3a…%40thread.tacv2/Name?groupId=…&amp;tenantId=…).</summary>
public sealed record TeamsChannelRef(string TeamId, string ChannelId, string? Name);

public static class TeamsLinks
{
    private static bool IsTeamsHost(Uri u)
        => u.Scheme == Uri.UriSchemeHttps && (u.Host.Equals("teams.microsoft.com", StringComparison.OrdinalIgnoreCase)
            || u.Host.EndsWith(".teams.microsoft.com", StringComparison.OrdinalIgnoreCase)
            || u.Host.Equals("teams.cloud.microsoft", StringComparison.OrdinalIgnoreCase)
            || u.Host.EndsWith(".teams.microsoft.us", StringComparison.OrdinalIgnoreCase));

    private static Dictionary<string, string> Query(Uri u)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var part in u.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var i = part.IndexOf('=');
            var key = Uri.UnescapeDataString((i < 0 ? part : part[..i]).Replace('+', ' '));
            result[key] = i < 0 ? string.Empty : Uri.UnescapeDataString(part[(i + 1)..].Replace('+', ' '));
        }
        return result;
    }

    private static string[] Segments(Uri u) => u.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);

    public static bool IsMeetingLink(string? url) => ParseMeetingLink(url) is not null;

    public static TeamsMeetingLink? ParseMeetingLink(string? url)
    {
        if (string.IsNullOrWhiteSpace(url) || !Uri.TryCreate(url.Trim(), UriKind.Absolute, out var u) || !IsTeamsHost(u)) return null;
        var seg = Segments(u);
        var meetup = Array.FindIndex(seg, s => s.Equals("meetup-join", StringComparison.OrdinalIgnoreCase));
        if (meetup >= 0 && seg.Length > meetup + 1)
        {
            var thread = Uri.UnescapeDataString(Uri.UnescapeDataString(seg[meetup + 1]));
            string? oid = null, tid = null;
            if (Query(u).TryGetValue("context", out var context) && context.TrimStart().StartsWith('{'))
            {
                try
                {
                    using var doc = JsonDocument.Parse(context);
                    oid = doc.RootElement.TryGetProperty("Oid", out var o) ? o.GetString() : null;
                    tid = doc.RootElement.TryGetProperty("Tid", out var t) ? t.GetString() : null;
                }
                catch (JsonException) { }
            }
            return new TeamsMeetingLink(url.Trim(), thread.StartsWith("19:", StringComparison.Ordinal) ? thread : null,
                Guid.TryParse(oid, out _) ? oid : null, Guid.TryParse(tid, out _) ? tid : null, null);
        }
        var meet = Array.FindIndex(seg, s => s.Equals("meet", StringComparison.OrdinalIgnoreCase));
        if (meet >= 0 && seg.Length > meet + 1 && seg[meet + 1].All(char.IsDigit))
            return new TeamsMeetingLink(url.Trim(), null, null, null, seg[meet + 1]);
        return null;
    }

    public static TeamsChannelRef? ParseChannelLink(string? url)
    {
        if (string.IsNullOrWhiteSpace(url) || !Uri.TryCreate(url.Trim(), UriKind.Absolute, out var u) || !IsTeamsHost(u)) return null;
        var seg = Segments(u);
        var i = Array.FindIndex(seg, s => s.Equals("channel", StringComparison.OrdinalIgnoreCase) || s.Equals("message", StringComparison.OrdinalIgnoreCase));
        if (i < 0 || seg.Length <= i + 1) return null;
        var channel = Uri.UnescapeDataString(Uri.UnescapeDataString(seg[i + 1]));
        var q = Query(u);
        if (!channel.StartsWith("19:", StringComparison.Ordinal) || !q.TryGetValue("groupId", out var team) || !Guid.TryParse(team, out _)) return null;
        var name = seg[i].Equals("channel", StringComparison.OrdinalIgnoreCase) && seg.Length > i + 2 ? Uri.UnescapeDataString(seg[i + 2]) : null;
        return new TeamsChannelRef(team, channel, string.IsNullOrWhiteSpace(name) ? null : name);
    }
}

// ── Message text ────────────────────────────────────────────────────────────

public static partial class TeamsText
{
    [GeneratedRegex(@"<(script|style)[^>]*>.*?</\1>", RegexOptions.IgnoreCase | RegexOptions.Singleline)] private static partial Regex ScriptRx();
    [GeneratedRegex(@"<attachment[^>]*>.*?</attachment>|<attachment[^>]*/>", RegexOptions.IgnoreCase | RegexOptions.Singleline)] private static partial Regex AttachmentRx();
    [GeneratedRegex(@"<br\s*/?>", RegexOptions.IgnoreCase)] private static partial Regex BreakRx();
    [GeneratedRegex(@"</(p|div|li|tr|h[1-6]|blockquote)>", RegexOptions.IgnoreCase)] private static partial Regex BlockEndRx();
    [GeneratedRegex(@"<img[^>]*>", RegexOptions.IgnoreCase)] private static partial Regex ImageRx();
    [GeneratedRegex(@"<[^>]+>")] private static partial Regex TagRx();
    [GeneratedRegex(@"[ \t]+\n")] private static partial Regex TrailingRx();
    [GeneratedRegex(@"\n{3,}")] private static partial Regex BlankLinesRx();

    /// <summary>Plain text of a Teams message body (HTML formatting removed; pictures shown as [picture]).</summary>
    public static string ToPlain(string? body, bool isHtml)
    {
        if (string.IsNullOrWhiteSpace(body)) return string.Empty;
        if (!isHtml) return body.Trim();
        var s = ScriptRx().Replace(body, "");
        s = AttachmentRx().Replace(s, "");
        s = BreakRx().Replace(s, "\n");
        s = BlockEndRx().Replace(s, "\n");
        s = ImageRx().Replace(s, "[picture]");
        s = TagRx().Replace(s, "");
        s = WebUtility.HtmlDecode(s).Replace("\r", "").Replace(' ', ' ');
        s = TrailingRx().Replace(s, "\n");
        return BlankLinesRx().Replace(s, "\n\n").Trim();
    }
}

// ── Attendance file ─────────────────────────────────────────────────────────

/// <summary>
/// Reads the attendance file a Teams organiser downloads (Meeting → Attendance → Download): tab- or comma-separated,
/// usually UTF-16. Current files have a "Participants" section (Name, First Join, Last Leave, In-Meeting Duration,
/// Email, Participant ID (UPN), Role); older files list "Full Name, User Action, Timestamp" joins and leaves.
/// </summary>
public static partial class TeamsAttendanceFile
{
    public const int MaxBytes = 5 * 1024 * 1024;

    [GeneratedRegex(@"(\d+)\s*h", RegexOptions.IgnoreCase)] private static partial Regex HoursRx();
    [GeneratedRegex(@"(\d+)\s*m(?!s)", RegexOptions.IgnoreCase)] private static partial Regex MinutesRx();
    [GeneratedRegex(@"(\d+)\s*s", RegexOptions.IgnoreCase)] private static partial Regex SecondsRx();
    [GeneratedRegex(@"^\s*\d+\.\s")] private static partial Regex SectionRx();

    public static string Decode(byte[] bytes)
    {
        if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE) return Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2);
        if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF) return Encoding.BigEndianUnicode.GetString(bytes, 2, bytes.Length - 2);
        if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF) return Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
        // UTF-16 without a byte-order mark: every other byte is zero for Latin text.
        if (bytes.Length >= 4 && bytes[1] == 0 && bytes[3] == 0 && bytes[0] != 0) return Encoding.Unicode.GetString(bytes);
        return Encoding.UTF8.GetString(bytes);
    }

    public static int ParseDuration(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return 0;
        var v = value.Trim();
        if (TimeSpan.TryParseExact(v, [@"h\:mm\:ss", @"hh\:mm\:ss", @"m\:ss"], CultureInfo.InvariantCulture, out var ts)) return (int)ts.TotalSeconds;
        int Get(Regex rx) => rx.Match(v) is { Success: true } m ? int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) : 0;
        return Get(HoursRx()) * 3600 + Get(MinutesRx()) * 60 + Get(SecondsRx());
    }

    private static DateTime? ParseTime(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var v = value.Trim().Replace(' ', ' ');
        foreach (var culture in new[] { CultureInfo.GetCultureInfo("en-US"), CultureInfo.InvariantCulture, CultureInfo.GetCultureInfo("en-GB") })
            if (DateTime.TryParse(v, culture, DateTimeStyles.AllowWhiteSpaces, out var d)) return d;
        return null;
    }

    private static List<string> SplitLine(string line, char delimiter)
    {
        var cells = new List<string>();
        var sb = new StringBuilder();
        var quoted = false;
        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (quoted)
            {
                if (c == '"' && i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; }
                else if (c == '"') quoted = false;
                else sb.Append(c);
            }
            else if (c == '"' && sb.Length == 0) quoted = true;
            else if (c == delimiter) { cells.Add(sb.ToString().Trim()); sb.Clear(); }
            else sb.Append(c);
        }
        cells.Add(sb.ToString().Trim());
        return cells;
    }

    private static int Col(List<string> header, params string[] names)
    {
        for (var i = 0; i < header.Count; i++)
            foreach (var n in names)
                if (header[i].Equals(n, StringComparison.OrdinalIgnoreCase)) return i;
        for (var i = 0; i < header.Count; i++)
            foreach (var n in names)
                if (header[i].Contains(n, StringComparison.OrdinalIgnoreCase)) return i;
        return -1;
    }

    /// <summary>The people in the file, totalled per person. Throws <see cref="FormatException"/> when it is not a Teams attendance file.</summary>
    public static IReadOnlyList<TeamsAttendee> Parse(byte[] bytes)
    {
        var lines = Decode(bytes).Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        var delimiter = lines.Any(l => l.Contains('\t')) ? '\t' : ',';
        var rows = lines.Select(l => SplitLine(l, delimiter)).ToList();

        // Prefer the "Participants" section; otherwise the first table with a name column.
        var start = rows.FindIndex(r => r.Count == 1 && r[0].Contains("Participants", StringComparison.OrdinalIgnoreCase));
        int HeaderFrom(int from) => rows.FindIndex(Math.Max(0, from), r => Col(r, "Name", "Full Name") >= 0
            && (Col(r, "Duration") >= 0 || Col(r, "User Action") >= 0));
        var headerAt = HeaderFrom(start < 0 ? 0 : start);
        if (headerAt < 0 && start >= 0) headerAt = HeaderFrom(0);
        if (headerAt < 0) throw new FormatException("This is not a Teams attendance file. In Teams, open the meeting, choose Attendance and download the file.");

        var header = rows[headerAt];
        int name = Col(header, "Name", "Full Name"), email = Col(header, "Email"), upn = Col(header, "Participant ID", "UPN"), duration = Col(header, "Duration"),
            first = Col(header, "First Join", "Join Time"), role = Col(header, "Role"), action = Col(header, "User Action"), stamp = Col(header, "Timestamp");
        string? Cell(List<string> r, int i) => i >= 0 && i < r.Count && !string.IsNullOrWhiteSpace(r[i]) ? r[i] : null;

        var people = new Dictionary<string, (string? Name, string? Email, string? Upn, int Seconds, DateTime? First, string? Role, DateTime? OpenJoin)>(StringComparer.OrdinalIgnoreCase);
        DateTime? lastStamp = null;
        for (var i = headerAt + 1; i < rows.Count; i++)
        {
            var r = rows[i];
            if (r.All(string.IsNullOrWhiteSpace) || (r.Count == 1 && SectionRx().IsMatch(r[0]))) break;
            var n = Cell(r, name);
            if (n is null) continue;
            var e = Cell(r, email);
            var u = Cell(r, upn);
            var key = (e ?? u ?? "name:" + n).ToLowerInvariant();
            people.TryGetValue(key, out var p);
            p.Name ??= n; p.Email ??= e; p.Upn ??= u; p.Role ??= Cell(r, role);
            if (action >= 0)
            {
                var at = ParseTime(Cell(r, stamp));
                if (at is { } t) lastStamp = lastStamp is null || t > lastStamp ? t : lastStamp;
                var verb = Cell(r, action) ?? "";
                if (verb.StartsWith("Join", StringComparison.OrdinalIgnoreCase)) { p.OpenJoin ??= at; if (p.First is null || at < p.First) p.First = at; }
                else if (verb.StartsWith("Left", StringComparison.OrdinalIgnoreCase) && p.OpenJoin is { } j && at is { } l) { p.Seconds += (int)Math.Max(0, (l - j).TotalSeconds); p.OpenJoin = null; }
            }
            else
            {
                p.Seconds += ParseDuration(Cell(r, duration));
                var at = ParseTime(Cell(r, first));
                if (at is not null && (p.First is null || at < p.First)) p.First = at;
            }
            people[key] = p;
        }
        // Old files: anyone still in the meeting at the end stayed until the last recorded time.
        return people.Values.Select(p => new TeamsAttendee(null, p.Email ?? (p.Upn?.Contains('@') == true ? p.Upn : null), p.Upn, p.Name,
                p.Seconds + (p.OpenJoin is { } open && lastStamp is { } last ? (int)Math.Max(0, (last - open).TotalSeconds) : 0), p.First, p.Role))
            .ToList();
    }
}

// ── Matching people to students ─────────────────────────────────────────────

public static partial class TeamsMatcher
{
    [GeneratedRegex(@"[^a-z0-9]")] private static partial Regex NonAlnumRx();
    [GeneratedRegex(@"\s+")] private static partial Regex SpacesRx();

    private static string Compact(string v) => NonAlnumRx().Replace(v.ToLowerInvariant(), "");
    private static string NameKey(string v) => SpacesRx().Replace(v.Trim().ToLowerInvariant(), " ");
    private static string? Local(string? email) => email is null ? null : email.Contains('@') ? email[..email.IndexOf('@')] : email;

    /// <summary>The key a person is remembered by: Microsoft id, then address, then name.</summary>
    public static string KeyOf(TeamsAttendee a)
        => (a.MicrosoftUserId ?? a.Email ?? a.SignInName ?? "name:" + (a.Name ?? "")).Trim().ToLowerInvariant();

    /// <summary>
    /// Finds the student a Teams participant is: a linked Microsoft account; their email or sign-in address; an address or
    /// display name that is their student ID (registration number) or username; or a display name that only one enrolled
    /// student has.
    /// </summary>
    public static (TeamsStudent? Student, string? How) Match(TeamsAttendee a, IReadOnlyList<TeamsStudent> students, IReadOnlyList<TeamsKnownAccount> known)
    {
        TeamsStudent? ByUser(Guid userId) => students.FirstOrDefault(s => s.UserId == userId);

        if (a.MicrosoftUserId is { } oid
            && known.FirstOrDefault(k => string.Equals(k.MicrosoftUserId, oid, StringComparison.OrdinalIgnoreCase)) is { } byId && ByUser(byId.UserId) is { } s1)
            return (s1, "account");

        var addresses = new[] { a.Email, a.SignInName }.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x!.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        foreach (var address in addresses)
        {
            if (known.FirstOrDefault(k => string.Equals(k.Email, address, StringComparison.OrdinalIgnoreCase)) is { } byMail && ByUser(byMail.UserId) is { } s2)
                return (s2, "account");
            if (students.FirstOrDefault(s => string.Equals(s.Email, address, StringComparison.OrdinalIgnoreCase)) is { } s3) return (s3, "email");
        }

        static bool IsId(TeamsStudent s, string? v)
        {
            if (string.IsNullOrWhiteSpace(v)) return false;
            var c = Compact(v);
            return c.Length >= 3 && ((s.RegistrationNumber is { } reg && Compact(reg) == c) || Compact(s.Username) == c);
        }
        foreach (var address in addresses)
            if (students.Where(s => IsId(s, Local(address))).ToList() is [var s4]) return (s4, "studentId");
        if (students.Where(s => IsId(s, a.Name)).ToList() is [var s5]) return (s5, "studentId");

        if (!string.IsNullOrWhiteSpace(a.Name))
        {
            var key = NameKey(a.Name);
            // "Ali Khan (Guest)" / "Ali Khan (External)" are the same person.
            var plain = key.EndsWith(')') && key.LastIndexOf(" (", StringComparison.Ordinal) is > 0 and var at ? key[..at] : key;
            if (students.Where(s => NameKey(s.Name) == key || NameKey(s.Name) == plain).ToList() is [var s6]) return (s6, "name");
        }
        return (null, null);
    }
}
