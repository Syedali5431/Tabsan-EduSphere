using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Tabsan.EduSphere.Application.Interfaces;
using Tabsan.EduSphere.Application.LiveClasses;
using Tabsan.EduSphere.Domain.Attendance;
using Tabsan.EduSphere.Domain.Auditing;
using Tabsan.EduSphere.Domain.Interfaces;
using Tabsan.EduSphere.Domain.LiveClasses;
using Tabsan.EduSphere.Domain.Teams;

namespace Tabsan.EduSphere.Application.Teams;

/// <summary>
/// Microsoft Teams link. After a class held in Teams, reads who attended (Microsoft Graph, or the attendance file a teacher
/// uploads), matches each person to an enrolled student — by linked Microsoft account, email, student ID or name — and
/// records their minutes so attendance is marked against the student's record. Unmatched people are listed for the
/// teacher to match once (remembered for later classes). Also saves the class's meeting chat and the messages of Teams
/// channels linked to a course, so teachers and students can read and search them in EduSphere.
/// </summary>
public sealed class TeamsService : ILiveMeetingImporter
{
    public const string ConnectFirst = "Microsoft Teams is not connected for this school. An administrator can connect it in Microsoft Teams settings; until then, upload the attendance file from Teams.";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly ITeamsRepository _repo;
    private readonly ILiveClassRepository _live;
    private readonly ITeamsGraph _graph;
    private readonly IEncryptionService _encryption;
    private readonly IAuditService _audit;
    private readonly ILogger<TeamsService> _logger;

    public TeamsService(ITeamsRepository repo, ILiveClassRepository live, ITeamsGraph graph, IEncryptionService encryption, IAuditService audit,
        ILogger<TeamsService>? logger = null)
    {
        _repo = repo;
        _live = live;
        _graph = graph;
        _encryption = encryption;
        _audit = audit;
        _logger = logger ?? NullLogger<TeamsService>.Instance;
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Connection settings
    // ═════════════════════════════════════════════════════════════════════════

    private sealed record Connection(TeamsCredentials? Credentials, bool SaveMeetingChats, bool SyncChannels, bool FromLiveClasses);

    /// <summary>The school's own settings, else the installation default, else the live-class Teams connection.</summary>
    private async Task<Connection> ConnectionAsync(Guid? tenantId, CancellationToken ct)
    {
        var s = (tenantId is not null ? await _repo.GetSettingAsync(tenantId, ct) : null) ?? await _repo.GetSettingAsync(null, ct);
        if (s is not null)
            return new Connection(s.IsEnabled && s.IsComplete ? new TeamsCredentials(s.DirectoryTenantId!, s.ClientId!, _encryption.Decrypt(s.SecretEncrypted!)) : null,
                s.SaveMeetingChats, s.SyncChannels, false);
        var c = (tenantId is not null ? await _live.GetSettingAsync(tenantId, ct) : null) ?? await _live.GetSettingAsync(null, ct);
        if (c is { Provider: ConferenceProviderType.MicrosoftTeams, IsEnabled: true, AccountId: not null, ClientId: not null, SecretEncrypted: not null })
            return new Connection(new TeamsCredentials(c.AccountId, c.ClientId, _encryption.Decrypt(c.SecretEncrypted)), true, true, true);
        return new Connection(null, true, true, false);
    }

    public async Task<TeamsSettingsDto> GetSettingsAsync(Guid? tenantId, CancellationToken ct = default)
    {
        var own = await _repo.GetSettingAsync(tenantId, ct);
        var s = own ?? (tenantId is not null ? await _repo.GetSettingAsync(null, ct) : null);
        var connection = await ConnectionAsync(tenantId, ct);
        return s is null
            ? new TeamsSettingsDto(tenantId, connection.FromLiveClasses, null, null, false, true, true, connection.FromLiveClasses, true, connection.FromLiveClasses)
            : new TeamsSettingsDto(tenantId, s.IsEnabled, s.DirectoryTenantId, s.ClientId, s.SecretEncrypted is not null, s.SaveMeetingChats, s.SyncChannels,
                s.IsComplete, own is null, false);
    }

    public async Task<LiveResult<TeamsSettingsDto>> SaveSettingsAsync(Guid? tenantId, SaveTeamsSettingsRequest r, Guid actor, CancellationToken ct = default)
    {
        var setting = await _repo.GetSettingAsync(tenantId, ct);
        var isNew = setting is null;
        setting ??= new TeamsSetting(tenantId);
        try { setting.Configure(r.IsEnabled, r.DirectoryTenantId, r.ClientId, r.SaveMeetingChats, r.SyncChannels); }
        catch (ArgumentException ex) { return LiveResult<TeamsSettingsDto>.Fail(400, ex.Plain()); }
        if (!string.IsNullOrWhiteSpace(r.Secret)) setting.SetEncryptedSecret(_encryption.Encrypt(r.Secret.Trim()));
        if (r.IsEnabled && !setting.IsComplete)
            return LiveResult<TeamsSettingsDto>.Fail(400, "Enter the Microsoft Entra tenant id, the application (client) id and the client secret.");
        if (isNew) _repo.Add(setting);
        await _repo.SaveChangesAsync(ct);
        await _audit.LogAsync(new AuditLog("TeamsSettingsSaved", "TeamsSetting", setting.Id.ToString(), actorUserId: actor,
            newValuesJson: JsonSerializer.Serialize(new { tenantId, r.IsEnabled, r.SaveMeetingChats, r.SyncChannels })), ct);
        return LiveResult<TeamsSettingsDto>.Success(await GetSettingsAsync(tenantId, ct));
    }

    public async Task<LiveResult<string>> TestAsync(Guid? tenantId, CancellationToken ct = default)
    {
        var connection = await ConnectionAsync(tenantId, ct);
        if (connection.Credentials is null) return LiveResult<string>.Fail(400, "Turn the connection on and enter the Microsoft Entra details first.");
        try
        {
            await _graph.TestAsync(connection.Credentials, ct);
            return LiveResult<string>.Success("Connected to Microsoft Teams.");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return LiveResult<string>.Fail(502, $"Microsoft did not accept the connection: {ex.Message}");
        }
    }

    // ═════════════════════════════════════════════════════════════════════════
    // A class's Teams meeting
    // ═════════════════════════════════════════════════════════════════════════

    private static bool IsTeams(LiveSession s) => s.Provider == ConferenceProviderType.MicrosoftTeams || TeamsLinks.IsMeetingLink(s.JoinUrl);

    private static IReadOnlyList<TeamsAttendeeRowDto> Rows(TeamsMeetingImport? import)
    {
        if (string.IsNullOrWhiteSpace(import?.AttendeesJson)) return [];
        try { return JsonSerializer.Deserialize<List<TeamsAttendeeRowDto>>(import.AttendeesJson, Json) ?? []; }
        catch (JsonException) { return []; }
    }

    public async Task<TeamsSessionDto?> SessionAsync(Guid sessionId, CancellationToken ct = default)
    {
        var s = await _live.GetSessionAsync(sessionId, ct);
        if (s is null) return null;
        var o = await _live.GetOfferingAsync(s.CourseOfferingId, ct);
        var import = await _repo.GetImportAsync(s.Id, ct);
        var counts = await _repo.CountMessagesBySessionAsync(s.CourseOfferingId, ct);
        var students = (await _repo.GetStudentsAsync(s.CourseOfferingId, ct)).OrderBy(x => x.Name)
            .Select(x => new TeamsStudentOptionDto(x.StudentProfileId, x.Name, x.RegistrationNumber)).ToList();
        var connected = (await ConnectionAsync(o?.TenantId, ct)).Credentials is not null;
        return new TeamsSessionDto(s.Id, s.CourseOfferingId, s.Title, s.StartsAt, IsTeams(s), connected, import?.AttendanceImportedAt is null ? null : import.Source,
            import?.AttendanceImportedAt, import?.ChatImportedAt, counts.GetValueOrDefault(s.Id), import?.LastError, Rows(import), students);
    }

    /// <summary>Reads the class's attendance and chat from Teams now; marks made from the class are corrected.</summary>
    public async Task<LiveResult<TeamsImportResultDto>> ImportAsync(Guid sessionId, Guid? actor, DateTime now, CancellationToken ct = default)
    {
        var s = await _live.GetSessionAsync(sessionId, ct);
        if (s is null) return LiveResult<TeamsImportResultDto>.Fail(404, "Live class not found.");
        if (!IsTeams(s)) return LiveResult<TeamsImportResultDto>.Fail(400, "This class's link is not a Microsoft Teams meeting link.");
        if (now < s.StartsAt) return LiveResult<TeamsImportResultDto>.Fail(409, "The class has not started yet.");
        var result = await ImportCoreAsync(s, actor, now, updateMarks: true, ct);
        if (result is null) return LiveResult<TeamsImportResultDto>.Fail(409, ConnectFirst);
        if (actor is not null)
            await _audit.LogAsync(new AuditLog("TeamsMeetingRead", "LiveSession", s.Id.ToString(), actorUserId: actor,
                newValuesJson: JsonSerializer.Serialize(new { result.Attendees, result.Matched, result.Messages, result.MarksUpdated })), ct);
        return LiveResult<TeamsImportResultDto>.Success(result);
    }

    /// <summary>
    /// Before a class's attendance is marked: reads the Teams attendance so students who joined from the Teams link count.
    /// True when Teams reported people (the conferencing service's own report is then not needed).
    /// </summary>
    public async Task<bool> ImportBeforeMarkingAsync(LiveSession session, DateTime now, CancellationToken ct = default)
    {
        if (!IsTeams(session)) return false;
        var result = await ImportCoreAsync(session, null, now, updateMarks: false, ct, chats: false);
        return result is { Attendees: > 0 };
    }

    /// <summary>Null when Teams is not connected for the class's school.</summary>
    private async Task<TeamsImportResultDto?> ImportCoreAsync(LiveSession s, Guid? actor, DateTime now, bool updateMarks, CancellationToken ct, bool chats = true)
    {
        var o = await _live.GetOfferingAsync(s.CourseOfferingId, ct);
        if (o is null) return null;
        var connection = await ConnectionAsync(o.TenantId, ct);
        if (connection.Credentials is not { } creds) return null;

        var link = TeamsLinks.ParseMeetingLink(s.JoinUrl);
        var import = await _repo.GetImportAsync(s.Id, ct);
        if (import is null) { import = new TeamsMeetingImport(s.Id); _repo.Add(import); }
        var problems = new List<string>();

        // Find the meeting: the organiser in the link, one found before, the live-class organiser, then the teacher.
        TeamsMeetingInfo? meeting = null;
        string? organizer = null;
        if (link is not null || s.ExternalMeetingId is not null)
        {
            var conference = (o.TenantId is not null ? await _live.GetSettingAsync(o.TenantId, ct) : null) ?? await _live.GetSettingAsync(null, ct);
            var teacher = await _repo.GetUserContactAsync(s.CreatedByUserId, ct);
            var teacherAccounts = await _repo.GetKnownAccountsAsync([s.CreatedByUserId], ct);
            var candidates = new[] { link?.OrganizerId, import.OrganizerId, conference?.Provider == ConferenceProviderType.MicrosoftTeams ? conference.OrganizerUserId : null }
                .Concat(teacherAccounts.Select(a => a.MicrosoftUserId)).Concat(teacherAccounts.Select(a => a.Email)).Append(teacher.Email)
                .Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x!).Distinct(StringComparer.OrdinalIgnoreCase).Take(6).ToList();
            var meetingLink = link ?? new TeamsMeetingLink(s.JoinUrl ?? string.Empty, null, null, null, null);
            var directId = s.Provider == ConferenceProviderType.MicrosoftTeams ? s.ExternalMeetingId : null;
            foreach (var candidate in candidates)
            {
                try
                {
                    meeting = await _graph.FindMeetingAsync(creds, candidate, meetingLink, directId, ct);
                    if (meeting is not null) { organizer = candidate; break; }
                }
                catch (TeamsGraphException ex) when (ex.Status is 403 or 401)
                {
                    problems.Add(ex.Message);
                    break;
                }
                catch (Exception ex) when (ex is not OperationCanceledException) { _logger.LogDebug(ex, "Teams meeting lookup as {Organizer} failed.", candidate); }
            }
            if (meeting is null && problems.Count == 0)
                problems.Add("The meeting was not found in Teams. Check that the class's link is the Teams meeting link and that the teacher (or the meeting's organiser) has the same email in Teams.");
        }
        import.SetMeeting(organizer, meeting?.MeetingId, meeting?.ChatThreadId ?? link?.ChatThreadId);

        var students = await _repo.GetStudentsAsync(s.CourseOfferingId, ct);
        IReadOnlyList<TeamsAttendeeRowDto> rows = Rows(import);
        var result = new TeamsImportResultDto(0, 0, 0, 0, null);
        if (meeting is not null && organizer is not null)
        {
            try
            {
                var attendees = await _graph.AttendanceAsync(creds, organizer, meeting.MeetingId, s.StartsAt.AddMinutes(-30), s.EndsAt.AddMinutes(120), ct);
                if (attendees.Count == 0) problems.Add("Teams has no attendance report for this class yet. Reports appear a few minutes after the meeting ends.");
                else
                {
                    var (rowsNow, matched, marks) = await ApplyAttendanceAsync(s, students, attendees, "Teams", import, actor, now, updateMarks, ct);
                    rows = rowsNow;
                    result = result with { Attendees = attendees.Count, Matched = matched, MarksUpdated = marks };
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException) { problems.Add(ex.Message); }
        }

        if (chats && connection.SaveMeetingChats && import.ChatThreadId is { } thread)
        {
            try
            {
                var messages = await _graph.ChatMessagesAsync(creds, thread, s.StartsAt.AddHours(-1), s.EndsAt.AddHours(12), ct);
                var senders = rows.Where(r => r.StudentProfileId is not null && !r.Key.Contains('@') && !r.Key.StartsWith("name:", StringComparison.Ordinal))
                    .Select(r => (r.Key, students.FirstOrDefault(x => x.StudentProfileId == r.StudentProfileId)?.UserId)).Where(x => x.UserId is not null)
                    .GroupBy(x => x.Key).ToDictionary(g => g.Key, g => g.First().UserId!.Value, StringComparer.OrdinalIgnoreCase);
                result = result with { Messages = await SaveMessagesAsync(s.CourseOfferingId, s.Id, null, thread, messages, students, senders, ct) };
                import.ChatRead(now);
            }
            catch (Exception ex) when (ex is not OperationCanceledException) { problems.Add(ex.Message); }
        }

        var warning = problems.Count == 0 ? null : string.Join(" ", problems.Distinct());
        import.Tried(now, warning);
        await _repo.SaveChangesAsync(ct);
        return result with { Warning = warning };
    }

    /// <summary>Records each matched student's minutes for the class; returns the report rows, how many matched and marks corrected.</summary>
    private async Task<(IReadOnlyList<TeamsAttendeeRowDto> Rows, int Matched, int MarksUpdated)> ApplyAttendanceAsync(LiveSession s, IReadOnlyList<TeamsStudent> students,
        IReadOnlyList<TeamsAttendee> attendees, string source, TeamsMeetingImport import, Guid? actor, DateTime now, bool updateMarks, CancellationToken ct)
    {
        var known = await _repo.GetKnownAccountsAsync(students.Select(x => x.UserId).Distinct().ToList(), ct);
        var rows = new List<TeamsAttendeeRowDto>();
        var totals = new Dictionary<Guid, (TeamsStudent Student, int Seconds, DateTime? First)>();
        foreach (var a in attendees)
        {
            var (st, how) = TeamsMatcher.Match(a, students, known);
            rows.Add(new TeamsAttendeeRowDto(TeamsMatcher.KeyOf(a), a.Name, a.Email ?? a.SignInName, (int)Math.Round(a.Seconds / 60.0), a.FirstJoin, a.Role,
                st?.StudentProfileId, st?.Name, st?.RegistrationNumber, how));
            if (st is null) continue;
            var t = totals.GetValueOrDefault(st.StudentProfileId, (st, 0, null));
            totals[st.StudentProfileId] = (st, t.Seconds + a.Seconds, t.First is null || (a.FirstJoin is not null && a.FirstJoin < t.First) ? a.FirstJoin ?? t.First : t.First);
        }

        var joins = (await _live.GetAttendanceAsync(s.Id, ct)).Where(j => j.StudentProfileId is not null).ToDictionary(j => j.StudentProfileId!.Value);
        foreach (var (spId, t) in totals)
        {
            if (!joins.TryGetValue(spId, out var j))
            {
                j = new LiveSessionAttendance(s.Id, t.Student.UserId, spId, t.First is { } f && f >= s.StartsAt.AddHours(-2) && f <= s.EndsAt.AddHours(2) ? f : s.StartsAt);
                _live.Add(j);
                joins[spId] = j;
            }
            j.SetMinutes((int)Math.Round(t.Seconds / 60.0));
        }
        var ordered = rows.OrderBy(r => r.StudentProfileId is null ? 0 : 1).ThenBy(r => r.StudentName ?? r.Name).ToList();
        import.AttendanceRead(now, source, attendees.Count, totals.Count, JsonSerializer.Serialize(ordered, Json));
        var marks = updateMarks && s.AttendanceTakenAt is not null ? await CorrectMarksAsync(s, students, joins, actor, ct) : 0;
        return (ordered, totals.Count, marks);
    }

    private static bool IsPresent(LiveSession s, LiveSessionAttendance? join)
        => join is not null && (s.MinimumMinutes == 0 || join.Minutes is null || join.Minutes >= s.MinimumMinutes);

    /// <summary>Corrects the marks this class made (Present/Absent with the class's remark); marks teachers entered themselves are kept.</summary>
    private async Task<int> CorrectMarksAsync(LiveSession s, IReadOnlyList<TeamsStudent> students, IReadOnlyDictionary<Guid, LiveSessionAttendance> joins,
        Guid? actor, CancellationToken ct)
    {
        var prefix = $"Live class “{s.Title}”";
        var enrolled = students.Select(x => x.StudentProfileId).ToHashSet();
        var updated = 0;
        foreach (var r in await _repo.GetAttendanceRecordsAsync(s.CourseOfferingId, s.StartsAt.Date, ct))
        {
            if (!enrolled.Contains(r.StudentProfileId) || r.Remarks is null || !r.Remarks.StartsWith(prefix, StringComparison.Ordinal)) continue;
            if (r.Status is not (AttendanceStatus.Present or AttendanceStatus.Absent)) continue;
            joins.TryGetValue(r.StudentProfileId, out var j);
            var present = IsPresent(s, j);
            var status = present ? AttendanceStatus.Present : AttendanceStatus.Absent;
            if (r.Status == status) continue;
            r.Correct(status, actor ?? s.CreatedByUserId,
                present ? $"{prefix}: joined{(j!.Minutes is { } m ? $", {m} min" : "")} (Teams)" : $"{prefix}: did not join");
            updated++;
        }
        return updated;
    }

    /// <summary>Uses the attendance file downloaded from Teams (no Microsoft connection needed).</summary>
    public async Task<LiveResult<TeamsImportResultDto>> ImportFileAsync(Guid sessionId, byte[] file, Guid actor, DateTime now, CancellationToken ct = default)
    {
        var s = await _live.GetSessionAsync(sessionId, ct);
        if (s is null) return LiveResult<TeamsImportResultDto>.Fail(404, "Live class not found.");
        if (s.Status == LiveSessionStatus.Cancelled) return LiveResult<TeamsImportResultDto>.Fail(409, "This class was cancelled.");
        if (file.Length == 0 || file.Length > TeamsAttendanceFile.MaxBytes) return LiveResult<TeamsImportResultDto>.Fail(400, "Choose the attendance file from Teams (up to 5 MB).");
        IReadOnlyList<TeamsAttendee> attendees;
        try { attendees = TeamsAttendanceFile.Parse(file); }
        catch (FormatException ex) { return LiveResult<TeamsImportResultDto>.Fail(400, ex.Message); }
        if (attendees.Count == 0) return LiveResult<TeamsImportResultDto>.Fail(400, "The file lists nobody.");

        var import = await _repo.GetImportAsync(s.Id, ct);
        if (import is null) { import = new TeamsMeetingImport(s.Id); _repo.Add(import); }
        var students = await _repo.GetStudentsAsync(s.CourseOfferingId, ct);
        var (_, matched, marks) = await ApplyAttendanceAsync(s, students, attendees, "File", import, actor, now, updateMarks: true, ct);
        await _repo.SaveChangesAsync(ct);
        await _audit.LogAsync(new AuditLog("TeamsAttendanceFile", "LiveSession", s.Id.ToString(), actorUserId: actor,
            newValuesJson: JsonSerializer.Serialize(new { attendees = attendees.Count, matched, marks })), ct);
        return LiveResult<TeamsImportResultDto>.Success(new TeamsImportResultDto(attendees.Count, matched, 0, marks, null));
    }

    /// <summary>A teacher says who an unmatched Teams participant is; remembered for later classes.</summary>
    public async Task<LiveResult<TeamsImportResultDto>> MatchAsync(Guid sessionId, MatchTeamsAttendeeRequest r, Guid actor, DateTime now, CancellationToken ct = default)
    {
        var s = await _live.GetSessionAsync(sessionId, ct);
        if (s is null) return LiveResult<TeamsImportResultDto>.Fail(404, "Live class not found.");
        var import = await _repo.GetImportAsync(s.Id, ct);
        var rows = Rows(import).ToList();
        var row = rows.FirstOrDefault(x => string.Equals(x.Key, r.Key, StringComparison.OrdinalIgnoreCase));
        if (import is null || row is null) return LiveResult<TeamsImportResultDto>.Fail(404, "That person is not in this class's Teams report.");
        var students = await _repo.GetStudentsAsync(s.CourseOfferingId, ct);
        var st = students.FirstOrDefault(x => x.StudentProfileId == r.StudentProfileId);
        if (st is null) return LiveResult<TeamsImportResultDto>.Fail(400, "Choose a student enrolled in this course.");
        if (row.Key.StartsWith("name:", StringComparison.Ordinal))
            return LiveResult<TeamsImportResultDto>.Fail(400, "Teams gave no account or email for this person, so they cannot be remembered. Mark their attendance by hand.");

        var o = await _live.GetOfferingAsync(s.CourseOfferingId, ct);
        var isAddress = row.Key.Contains('@');
        var microsoftId = isAddress ? null : row.Key;
        var email = isAddress ? row.Key : row.Email;
        foreach (var old in await _repo.GetAccountLinksAsync(o?.TenantId, microsoftId, email, ct)) _repo.Remove(old);
        _repo.Add(new TeamsAccountLink(o?.TenantId, st.UserId, microsoftId, email, row.Name, actor));

        // Apply the match to this class straight away.
        var attendees = rows.Select(x => new TeamsAttendee(x.Key.Contains('@') || x.Key.StartsWith("name:", StringComparison.Ordinal) ? null : x.Key,
            x.Email, null, x.Name, x.Minutes * 60, x.FirstJoin, x.Role)).ToList();
        await _repo.SaveChangesAsync(ct);
        var (_, matched, marks) = await ApplyAttendanceAsync(s, students, attendees, import.Source, import, actor, now, updateMarks: true, ct);
        await _repo.SaveChangesAsync(ct);
        await _audit.LogAsync(new AuditLog("TeamsAccountMatched", "User", st.UserId.ToString(), actorUserId: actor,
            newValuesJson: JsonSerializer.Serialize(new { session = s.Id, row.Name })), ct);
        return LiveResult<TeamsImportResultDto>.Success(new TeamsImportResultDto(attendees.Count, matched, 0, marks, null));
    }

    /// <summary>Adds a class that was held in Teams (not scheduled in EduSphere) so its attendance and chat can be read.</summary>
    public async Task<LiveResult<Guid>> AddTeamsMeetingAsync(Guid offeringId, AddTeamsMeetingRequest r, Guid actor, DateTime now, CancellationToken ct = default)
    {
        if (await _live.GetOfferingAsync(offeringId, ct) is null) return LiveResult<Guid>.Fail(404, "Course not found.");
        var link = TeamsLinks.ParseMeetingLink(r.Url);
        if (link is null) return LiveResult<Guid>.Fail(400, "Paste the Teams meeting link (it starts with https://teams.microsoft.com/).");
        if (r.StartsAt > now) return LiveResult<Guid>.Fail(400, "Add classes that have already started. Schedule future classes as usual.");
        if (r.StartsAt < now.AddDays(-60)) return LiveResult<Guid>.Fail(400, "Teams keeps attendance reports for about 60 days; choose a more recent class.");
        LiveSession s;
        try
        {
            s = new LiveSession(offeringId, r.Title, null, ConferenceProviderType.ExternalLink, r.StartsAt, r.DurationMinutes, r.MarkAttendance, r.MinimumMinutes,
                null, actor, Password(), Password());
        }
        catch (ArgumentException ex) { return LiveResult<Guid>.Fail(400, ex.Plain()); }
        s.SetMeeting(null, link.JoinUrl, null);
        _live.Add(s);
        await _live.SaveChangesAsync(ct);
        await _audit.LogAsync(new AuditLog("TeamsMeetingAdded", "LiveSession", s.Id.ToString(), actorUserId: actor), ct);
        return LiveResult<Guid>.Success(s.Id, 201);
    }

    private static string Password() => Convert.ToHexString(RandomNumberGenerator.GetBytes(12)).ToLowerInvariant();

    // ═════════════════════════════════════════════════════════════════════════
    // Messages
    // ═════════════════════════════════════════════════════════════════════════

    private async Task<int> SaveMessagesAsync(Guid offeringId, Guid? sessionId, Guid? channelLinkId, string threadId, IReadOnlyList<TeamsMessage> messages,
        IReadOnlyList<TeamsStudent> students, IReadOnlyDictionary<string, Guid> senders, CancellationToken ct)
    {
        var wanted = messages.Where(m => !m.IsSystem && !string.IsNullOrWhiteSpace(m.Id)).GroupBy(m => m.Id).Select(g => g.Last()).ToList();
        if (wanted.Count == 0) return 0;
        var known = await _repo.GetKnownAccountsAsync(students.Select(x => x.UserId).ToList(), ct);
        var added = 0;
        foreach (var batch in wanted.Chunk(200))
        {
            var existing = await _repo.GetMessagesAsync(threadId, batch.Select(m => m.Id).ToList(), ct);
            foreach (var m in batch)
            {
                if (!existing.TryGetValue(m.Id, out var saved))
                {
                    if (m.Deleted) continue;
                    saved = new TeamsChatMessage(offeringId, sessionId, channelLinkId, threadId, m.Id, m.ReplyToId);
                    _repo.Add(saved);
                    added++;
                }
                Guid? user = m.SenderId is { } sid
                    ? senders.TryGetValue(sid, out var u) ? u : known.FirstOrDefault(k => string.Equals(k.MicrosoftUserId, sid, StringComparison.OrdinalIgnoreCase))?.UserId
                    : null;
                var attachments = m.Attachments.Take(20).Select(a => new TeamsAttachmentDto(Short(a.Name, 200) ?? "File", SafeUrl(a.Url))).ToList();
                saved.SetContent(m.SenderId, m.SenderName, user, m.SentAt, m.EditedAt, m.Body, attachments.Count == 0 ? null : JsonSerializer.Serialize(attachments, Json), m.Deleted);
            }
        }
        await _repo.SaveChangesAsync(ct);
        return added;
    }

    private static string? Short(string? v, int max) => string.IsNullOrWhiteSpace(v) ? null : v.Length > max ? v[..max] : v;

    private static string? SafeUrl(string? url)
        => Uri.TryCreate(url, UriKind.Absolute, out var u) && u.Scheme == Uri.UriSchemeHttps && url!.Length <= 1000 ? url : null;

    public async Task<IReadOnlyList<TeamsChannelDto>> ChannelsAsync(Guid offeringId, CancellationToken ct = default)
    {
        var links = await _repo.GetChannelLinksAsync(offeringId, ct);
        var result = new List<TeamsChannelDto>();
        foreach (var l in links)
        {
            var (_, total) = await _repo.SearchMessagesAsync(offeringId, null, l.Id, null, true, 0, 0, ct);
            result.Add(new TeamsChannelDto(l.Id, l.ChannelName, l.TeamId, l.ChannelId, l.IsEnabled, l.LastSyncedAt, l.LastError, total));
        }
        return result;
    }

    public async Task<LiveResult<TeamsChannelDto>> AddChannelAsync(Guid offeringId, AddTeamsChannelRequest r, Guid actor, DateTime now, CancellationToken ct = default)
    {
        var o = await _live.GetOfferingAsync(offeringId, ct);
        if (o is null) return LiveResult<TeamsChannelDto>.Fail(404, "Course not found.");
        var channel = TeamsLinks.ParseChannelLink(r.Url);
        if (channel is null) return LiveResult<TeamsChannelDto>.Fail(400, "Paste the channel's link (in Teams: … next to the channel → Get link to channel).");
        if ((await _repo.GetChannelLinksAsync(offeringId, ct)).Any(l => l.ChannelId == channel.ChannelId))
            return LiveResult<TeamsChannelDto>.Fail(409, "That channel is already linked to this course.");
        var link = new TeamsChannelLink(offeringId, channel.TeamId, channel.ChannelId, channel.Name, actor);
        _repo.Add(link);
        await _repo.SaveChangesAsync(ct);
        await _audit.LogAsync(new AuditLog("TeamsChannelLinked", "TeamsChannelLink", link.Id.ToString(), actorUserId: actor,
            newValuesJson: JsonSerializer.Serialize(new { offeringId, channel.Name })), ct);
        var synced = await SyncChannelAsync(link, o.TenantId, now, ct);
        return LiveResult<TeamsChannelDto>.Success(new TeamsChannelDto(link.Id, link.ChannelName, link.TeamId, link.ChannelId, link.IsEnabled, link.LastSyncedAt,
            link.LastError, synced), 201);
    }

    public async Task<LiveResult<bool>> RemoveChannelAsync(Guid linkId, Guid actor, CancellationToken ct = default)
    {
        var link = await _repo.GetChannelLinkAsync(linkId, ct);
        if (link is null) return LiveResult<bool>.Fail(404, "Channel link not found.");
        _repo.Remove(link);
        await _repo.SaveChangesAsync(ct);
        await _audit.LogAsync(new AuditLog("TeamsChannelUnlinked", "TeamsChannelLink", link.Id.ToString(), actorUserId: actor), ct);
        return LiveResult<bool>.Success(true);
    }

    public async Task<LiveResult<int>> SyncChannelNowAsync(Guid linkId, DateTime now, CancellationToken ct = default)
    {
        var link = await _repo.GetChannelLinkAsync(linkId, ct);
        if (link is null) return LiveResult<int>.Fail(404, "Channel link not found.");
        var o = await _live.GetOfferingAsync(link.CourseOfferingId, ct);
        if ((await ConnectionAsync(o?.TenantId, ct)).Credentials is null) return LiveResult<int>.Fail(409, "Microsoft Teams is not connected for this school. An administrator can connect it in Microsoft Teams settings.");
        var added = await SyncChannelAsync(link, o?.TenantId, now, ct);
        return link.LastError is { } error ? LiveResult<int>.Fail(502, error) : LiveResult<int>.Success(added);
    }

    /// <summary>Copies new and changed channel messages; returns how many new messages were saved (0 when not connected).</summary>
    private async Task<int> SyncChannelAsync(TeamsChannelLink link, Guid? tenantId, DateTime now, CancellationToken ct)
    {
        var connection = await ConnectionAsync(tenantId, ct);
        if (connection.Credentials is not { } creds) return 0;
        try
        {
            var name = link.ChannelName is null ? await _graph.ChannelNameAsync(creds, link.TeamId, link.ChannelId, ct) : null;
            var messages = await _graph.ChannelMessagesAsync(creds, link.TeamId, link.ChannelId, link.LastSyncedAt?.AddHours(-1), ct);
            var students = await _repo.GetStudentsAsync(link.CourseOfferingId, ct);
            var added = await SaveMessagesAsync(link.CourseOfferingId, null, link.Id, link.ChannelId, messages, students, new Dictionary<string, Guid>(), ct);
            link.Synced(now, name, null);
            await _repo.SaveChangesAsync(ct);
            return added;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Reading Teams channel {Id} failed.", link.Id);
            link.Synced(now, null, ex.Message);
            await _repo.SaveChangesAsync(ct);
            return 0;
        }
    }

    public async Task<TeamsArchiveDto?> ArchiveAsync(Guid offeringId, Guid? sessionId, Guid? channelLinkId, string? search, int page, bool isStaff,
        CancellationToken ct = default)
    {
        var o = await _live.GetOfferingAsync(offeringId, ct);
        if (o is null) return null;
        const int pageSize = 30;
        page = Math.Max(1, page);
        search = string.IsNullOrWhiteSpace(search) ? null : search.Trim()[..Math.Min(search.Trim().Length, 100)];
        var (items, total) = await _repo.SearchMessagesAsync(offeringId, sessionId, channelLinkId, search, isStaff, (page - 1) * pageSize, pageSize, ct);
        var replies = search is null && items.Count > 0
            ? await _repo.GetRepliesAsync(offeringId, items.Select(m => m.ExternalMessageId).ToList(), isStaff, ct)
            : [];
        var sessions = (await _live.GetSessionsAsync(offeringId, ct)).ToDictionary(s => s.Id);
        var channels = await ChannelsAsync(offeringId, ct);
        var channelNames = channels.ToDictionary(c => c.Id, c => c.Name ?? "Teams channel");
        var studentUsers = (await _repo.GetStudentsAsync(offeringId, ct)).Select(x => x.UserId).ToHashSet();

        TeamsMessageDto Map(TeamsChatMessage m, IReadOnlyList<TeamsMessageDto> children)
        {
            List<TeamsAttachmentDto> attachments = [];
            if (m.AttachmentsJson is not null)
                try { attachments = JsonSerializer.Deserialize<List<TeamsAttachmentDto>>(m.AttachmentsJson, Json) ?? []; } catch (JsonException) { }
            var where = m.LiveSessionId is { } sid && sessions.TryGetValue(sid, out var s) ? s.Title
                : m.ChannelLinkId is { } cid && channelNames.TryGetValue(cid, out var c) ? c : null;
            return new TeamsMessageDto(m.Id, where, m.LiveSessionId, m.ChannelLinkId, m.SenderName, m.SenderUserId is { } u && studentUsers.Contains(u), m.SentAt,
                m.EditedAt, m.Body, m.IsDeleted, m.IsHidden, attachments, children);
        }

        var byParent = replies.GroupBy(r => (r.ThreadId, r.ReplyToId!)).ToDictionary(g => g.Key, g => g.OrderBy(r => r.SentAt).Select(r => Map(r, [])).ToList());
        var messages = items.Select(m => Map(m, byParent.GetValueOrDefault((m.ThreadId, m.ExternalMessageId)) ?? [])).ToList();
        var counts = await _repo.CountMessagesBySessionAsync(offeringId, ct);
        var archiveSessions = counts.Where(c => sessions.ContainsKey(c.Key)).Select(c => sessions[c.Key])
            .OrderByDescending(s => s.StartsAt).Select(s => new TeamsArchiveSessionDto(s.Id, s.Title, s.StartsAt, counts[s.Id])).ToList();
        var connected = (await ConnectionAsync(o.TenantId, ct)).Credentials is not null;
        return new TeamsArchiveDto(offeringId, $"{o.CourseCode} {o.CourseTitle}", connected, channels, archiveSessions, messages, total, page, pageSize, search is not null);
    }

    public async Task<LiveResult<bool>> HideMessageAsync(Guid messageId, bool hidden, Guid actor, CancellationToken ct = default)
    {
        var m = await _repo.GetMessageAsync(messageId, ct);
        if (m is null) return LiveResult<bool>.Fail(404, "Message not found.");
        m.SetHidden(hidden);
        await _repo.SaveChangesAsync(ct);
        await _audit.LogAsync(new AuditLog(hidden ? "TeamsMessageHidden" : "TeamsMessageShown", "TeamsChatMessage", m.Id.ToString(), actorUserId: actor), ct);
        return LiveResult<bool>.Success(hidden);
    }

    /// <summary>The course a saved message, channel link or class belongs to (for access checks).</summary>
    public async Task<Guid?> OfferingOfMessageAsync(Guid messageId, CancellationToken ct = default) => (await _repo.GetMessageAsync(messageId, ct))?.CourseOfferingId;
    public async Task<Guid?> OfferingOfChannelAsync(Guid linkId, CancellationToken ct = default) => (await _repo.GetChannelLinkAsync(linkId, ct))?.CourseOfferingId;

    // ═════════════════════════════════════════════════════════════════════════
    // Worker
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// After Teams classes (15 minutes to 6 hours after the end, at most hourly): reads attendance and chat. Every hour:
    /// copies linked channels. Does nothing for schools without a Teams connection.
    /// </summary>
    public async Task<(int Classes, int Channels)> RunAsync(DateTime now, CancellationToken ct = default)
    {
        var classes = 0;
        var sessions = await _repo.GetTeamsSessionsEndedAsync(now.AddHours(-6), now.AddMinutes(-15), ct);
        var imports = (await _repo.GetImportsAsync(sessions.Select(s => s.Id).ToList(), ct)).ToDictionary(i => i.LiveSessionId);
        foreach (var s in sessions.Where(IsTeams))
        {
            var import = imports.GetValueOrDefault(s.Id);
            if (import?.LastTriedAt is { } tried && tried > now.AddMinutes(-55)) continue;
            // Stop once the attendance is in and the chat was read at least two hours after the class.
            if (import is { AttendanceImportedAt: not null, ChatImportedAt: { } chat } && chat > s.EndsAt.AddHours(2)) continue;
            try { if (await ImportCoreAsync(s, null, now, updateMarks: true, ct) is not null) classes++; }
            catch (Exception ex) when (ex is not OperationCanceledException) { _logger.LogWarning(ex, "Reading Teams class {Id} failed.", s.Id); }
        }

        var channels = 0;
        foreach (var link in await _repo.GetChannelLinksDueAsync(now.AddHours(-1), ct))
        {
            var o = await _live.GetOfferingAsync(link.CourseOfferingId, ct);
            if (o is null) continue;
            var connection = await ConnectionAsync(o.TenantId, ct);
            if (connection.Credentials is null || !connection.SyncChannels) continue;
            await SyncChannelAsync(link, o.TenantId, now, ct);
            channels++;
        }
        return (classes, channels);
    }
}
