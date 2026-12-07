using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Tabsan.EduSphere.Mobile.Core;

/// <summary>Where the app keeps its session (the MAUI app uses the platform's secure storage).</summary>
public interface ISecureStore
{
    Task<string?> GetAsync(string key);
    Task SetAsync(string key, string value);
    void Remove(string key);
}

/// <summary>Outcome of a sign-in attempt.</summary>
public enum SignInStatus { Success, MfaRequired, InvalidMfaCode, SsoRequired, InvalidCredentials, Blocked, UpdateRequired, Failed, PasswordChangeRequired }

public sealed record SignInResult(SignInStatus Status, string? Message = null, Session? Session = null);

/// <summary>An API call that failed with a message for the user.</summary>
public sealed class ApiException(HttpStatusCode status, string message) : Exception(message)
{
    public HttpStatusCode Status { get; } = status;
}

/// <summary>A PKCE pair (RFC 7636): the app keeps the verifier, the portal only sees the challenge.</summary>
public sealed record Pkce(string Verifier, string Challenge)
{
    public static Pkce Create()
    {
        var verifier = Base64Url(RandomNumberGenerator.GetBytes(32));
        return new Pkce(verifier, Base64Url(SHA256.HashData(Encoding.ASCII.GetBytes(verifier))));
    }

    public static string Base64Url(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}

/// <summary>
/// Plan M12 — the app's API client. Adds the token, the app's language (Accept-Language) and version (X-App-Version),
/// refreshes the token once when it has expired (concurrent calls share one refresh), and turns error answers into
/// <see cref="ApiException"/> with the API's (translated) message.
/// </summary>
public sealed class EduSphereClient
{
    private const string SessionKey = "edusphere.session";
    private const string ServerKey = "edusphere.server";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>How long a server check waits for each address (an unreachable local address otherwise hangs for the full time-out).</summary>
    public static TimeSpan ServerCheckTimeout { get; set; } = TimeSpan.FromSeconds(10);

    private readonly HttpClient _http;
    private readonly ISecureStore _store;
    private readonly AppSettings _settings;
    private readonly SemaphoreSlim _refreshLock = new(1, 1);
    private Session? _session;
    private string? _server;

    public EduSphereClient(HttpClient http, ISecureStore store, AppSettings settings)
    {
        _http = http;
        _store = store;
        _settings = settings;
        _server = settings.ApiBase.Length > 0 ? settings.ApiBase : null;
    }

    /// <summary>The app's language ("en", "ur", "ar"); sent with every call so answers come translated.</summary>
    public string Language { get; set; } = "en";

    public Session? Session => _session;

    public bool IsSignedIn => _session is not null;

    /// <summary>The institute's server the app talks to (no trailing slash); null until one is chosen in the standard build.</summary>
    public string? Server => _server;

    public bool HasServer => _server is not null;

    /// <summary>People may switch to another institute's server (not on a build locked to its institution).</summary>
    public bool CanChangeServer => _settings.CanChangeServer;

    /// <summary>Raised when the session ends (expired refresh token, sign-out) so the app shows the sign-in page.</summary>
    public event EventHandler? SignedOut;

    /// <summary>Restores the server chosen on this device and the saved session (start-up).</summary>
    public async Task<bool> RestoreAsync()
    {
        if (CanChangeServer && await _store.GetAsync(ServerKey) is { Length: > 0 } saved) _server = saved;
        if (_server is null) return false;
        var raw = await _store.GetAsync(SessionKey);
        if (string.IsNullOrEmpty(raw)) return false;
        try { _session = JsonSerializer.Deserialize<Session>(raw, Json); }
        catch (JsonException) { _session = null; }
        return _session is not null;
    }

    // ── the institute's server ─────────────────────────────────────────────────────────────────

    /// <summary>
    /// Checks a typed server address (see <see cref="ServerAddress.Parse"/>): the first address whose app configuration
    /// answers like EduSphere's wins. Nothing is saved; <see cref="UseServerAsync"/> does that.
    /// </summary>
    public async Task<ServerCheck> CheckServerAsync(string? address, CancellationToken ct = default)
    {
        var (candidates, invalid) = ServerAddress.Parse(address);
        if (invalid is not null) return new ServerCheck(null, null, AppText.Get(invalid));
        string? error = null;
        var notEduSphere = false;
        foreach (var candidate in candidates)
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(ServerCheckTimeout);
            var shown = ServerAddress.Display(candidate);
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(candidate + "/api/v1/mobile/config"));
                Headers(request);
                using var response = await TransportAsync(request, timeout.Token);
                var body = await response.Content.ReadAsStringAsync(timeout.Token);
                if (response.StatusCode == (HttpStatusCode)426) return new ServerCheck(null, null, AppText.Get("UpdateRequired"));
                if (response.IsSuccessStatusCode && ReadConfig(body) is { } config) return new ServerCheck(candidate, config, null);
                notEduSphere = true;
            }
            catch (TaskCanceledException) when (!ct.IsCancellationRequested) { error = string.Format(AppText.Get("ServerUnreachable"), shown); }
            catch (HttpRequestException ex)
            {
                error = string.Format(AppText.Get(IsCertificateProblem(ex) ? "ServerCertificate" : "ServerUnreachable"), shown);
            }
        }
        // A server that answered but is not EduSphere says more than an address tried in vain over the other scheme.
        return new ServerCheck(null, null, notEduSphere ? AppText.Get("NotEduSphere") : error ?? AppText.Get("NotEduSphere"));
    }

    /// <summary>Switches to a checked server and keeps it on the device; the session of another server (its tokens) is forgotten.</summary>
    public async Task UseServerAsync(string server)
    {
        if (!CanChangeServer) throw new InvalidOperationException("This build is locked to its institution's server.");
        var chosen = server.Trim().TrimEnd('/');
        if (!string.Equals(chosen, _server, StringComparison.OrdinalIgnoreCase))
        {
            _session = null;
            _store.Remove(SessionKey);
        }
        _server = chosen;
        await _store.SetAsync(ServerKey, chosen);
    }

    /// <summary>The app configuration, when the answer is one (an EduSphere API always sends these fields).</summary>
    private static MobileConfig? ReadConfig(string body)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.ValueKind != JsonValueKind.Object) return null;
            var known = doc.RootElement.EnumerateObject().Any(p => p.Name.Equals("institutionName", StringComparison.OrdinalIgnoreCase)
                                                                    || p.Name.Equals("minimumVersion", StringComparison.OrdinalIgnoreCase));
            return known ? doc.RootElement.Deserialize<MobileConfig>(Json) : null;
        }
        catch (JsonException) { return null; }
    }

    /// <summary>An https server whose certificate the phone does not trust (self-signed, expired, wrong name).</summary>
    private static bool IsCertificateProblem(Exception ex)
    {
        for (var e = (Exception?)ex; e is not null; e = e.InnerException)
        {
            if (e is System.Security.Authentication.AuthenticationException
                || e is WebException { Status: WebExceptionStatus.TrustFailure or WebExceptionStatus.SecureChannelFailure })
                return true;
            if (e.Message.Contains("certificate", StringComparison.OrdinalIgnoreCase) || e.Message.Contains("trust anchor", StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    // ── sign-in ────────────────────────────────────────────────────────────────────────────────

    public Task<MobileConfig?> GetConfigAsync(string? tenant = null, CancellationToken ct = default)
        => SendAsync<MobileConfig>(HttpMethod.Get, "api/v1/mobile/config" + (string.IsNullOrWhiteSpace(tenant) ? "" : "?tenant=" + Uri.EscapeDataString(tenant)), null, anonymous: true, ct);

    /// <summary>
    /// Username and password (and the authenticator code when the account has one). <paramref name="demoRole"/>: demo
    /// installations only, the role whose account the shared demo sign-in opens (<see cref="MobileConfig.DemoRoles"/>).
    /// </summary>
    public async Task<SignInResult> SignInAsync(string username, string password, string? mfaCode = null, CancellationToken ct = default,
        string? demoRole = null)
    {
        using var request = Request(HttpMethod.Post, "api/v1/auth/login", new
        {
            username,
            password,
            mfaCode = string.IsNullOrWhiteSpace(mfaCode) ? null : mfaCode.Trim(),
            demoRole = string.IsNullOrWhiteSpace(demoRole) ? null : demoRole
        }, anonymous: true);
        using var response = await TransportAsync(request, ct);
        var body = await response.Content.ReadAsStringAsync(ct);
        if (response.IsSuccessStatusCode)
        {
            // Imported accounts start with a temporary password (their username): the portal makes them change it first,
            // so the app does too, and keeps the session on the device only after the change.
            var mustChange = JsonSerializer.Deserialize<LoginApiResponse>(body, Json)?.MustChangePassword == true;
            var session = await SaveSessionAsync(body, persist: !mustChange);
            return new SignInResult(mustChange && session is not null ? SignInStatus.PasswordChangeRequired : SignInStatus.Success, Session: session);
        }
        var (error, message) = ReadError(body);
        return (response.StatusCode, error) switch
        {
            (HttpStatusCode.BadRequest, "MFA_CODE_REQUIRED") => new SignInResult(SignInStatus.MfaRequired, message),
            (HttpStatusCode.Unauthorized, "INVALID_MFA_CODE") => new SignInResult(SignInStatus.InvalidMfaCode, message),
            (HttpStatusCode.Forbidden, "SSO_REQUIRED") => new SignInResult(SignInStatus.SsoRequired, message),
            (HttpStatusCode.Unauthorized, _) => new SignInResult(SignInStatus.InvalidCredentials, message),
            ((HttpStatusCode)423, _) or (HttpStatusCode.Forbidden, _) => new SignInResult(SignInStatus.Blocked, message),
            ((HttpStatusCode)426, _) => new SignInResult(SignInStatus.UpdateRequired, message),
            _ => new SignInResult(SignInStatus.Failed, message)
        };
    }

    /// <summary>Plan M19.14: a student signs in with the code of their card (or a code for right now).</summary>
    public async Task<SignInResult> SignInWithCardAsync(string code, string? deviceInfo = null, CancellationToken ct = default)
    {
        using var request = Request(HttpMethod.Post, "api/v1/auth/card", new { code, deviceInfo }, anonymous: true);
        using var response = await TransportAsync(request, ct);
        var body = await response.Content.ReadAsStringAsync(ct);
        return response.IsSuccessStatusCode ? new SignInResult(SignInStatus.Success, Session: await SaveSessionAsync(body)) : new SignInResult(SignInStatus.Failed, ReadError(body).Message);
    }

    /// <summary>
    /// The portal page that runs single sign-on for the app in the system browser. The portal returns
    /// <c>{AppRedirectUri}?code=…</c>; the app then calls <see cref="CompleteSingleSignOnAsync"/> with the same PKCE pair.
    /// </summary>
    public static string SingleSignOnUrl(string portalBaseUrl, string provider, Pkce pkce, string? tenant = null)
        => $"{portalBaseUrl.TrimEnd('/')}/Login/Sso/{Uri.EscapeDataString(provider)}?appChallenge={pkce.Challenge}"
           + (string.IsNullOrWhiteSpace(tenant) ? "" : "&tenant=" + Uri.EscapeDataString(tenant));

    /// <summary>Redeems the one-time code from the portal's redirect (with the verifier only this app knows).</summary>
    public async Task<SignInResult> CompleteSingleSignOnAsync(Uri callback, Pkce pkce, string? deviceInfo = null, CancellationToken ct = default)
    {
        var code = Query(callback, "code");
        if (string.IsNullOrEmpty(code)) return new SignInResult(SignInStatus.Failed, Query(callback, "error") ?? "Single sign-on was cancelled.");
        using var request = Request(HttpMethod.Post, "api/v1/mobile/handoff/redeem", new { code, codeVerifier = pkce.Verifier, deviceInfo }, anonymous: true);
        using var response = await TransportAsync(request, ct);
        var body = await response.Content.ReadAsStringAsync(ct);
        return response.IsSuccessStatusCode
            ? new SignInResult(SignInStatus.Success, Session: await SaveSessionAsync(body))
            : new SignInResult(response.StatusCode == HttpStatusCode.Forbidden ? SignInStatus.Blocked : SignInStatus.Failed, ReadError(body).Message);
    }

    /// <summary>Signs out: stops push to this phone, ends the session on the server and forgets it on the device.</summary>
    public async Task SignOutAsync(string? pushToken = null, CancellationToken ct = default)
    {
        if (_session is { } s)
        {
            try
            {
                if (!string.IsNullOrEmpty(pushToken))
                    await SendAsync<object>(HttpMethod.Post, "api/v1/mobile/devices/unregister", new { platform = _settings.Platform, token = pushToken }, false, ct);
                await SendAsync<object>(HttpMethod.Post, "api/v1/auth/logout", new { refreshToken = s.RefreshToken }, false, ct);
            }
            catch (Exception ex) when (ex is HttpRequestException or ApiException or TaskCanceledException) { /* offline: the session expires on its own */ }
        }
        await ForgetSessionAsync();
    }

    /// <summary>Sets the user's own password in place of the temporary one (the API checks its password policy).</summary>
    public Task ChangeTemporaryPasswordAsync(string currentPassword, string newPassword, CancellationToken ct = default)
        => SendAsync<object>(HttpMethod.Post, "api/v1/auth/force-change-password", new { currentPassword, newPassword }, false, ct);

    private async Task<Session?> SaveSessionAsync(string body, bool persist = true)
    {
        var login = JsonSerializer.Deserialize<LoginApiResponse>(body, Json);
        if (login is null || string.IsNullOrEmpty(login.AccessToken)) return null;
        _session = new Session(login.AccessToken, login.RefreshToken, login.AccessTokenExpiry, login.Role, login.UserId, login.Username);
        if (persist) await _store.SetAsync(SessionKey, JsonSerializer.Serialize(_session, Json));
        return _session;
    }

    private Task ForgetSessionAsync()
    {
        _session = null;
        _store.Remove(SessionKey);
        SignedOut?.Invoke(this, EventArgs.Empty);
        return Task.CompletedTask;
    }

    private async Task<bool> RefreshAsync(string staleAccessToken, CancellationToken ct)
    {
        await _refreshLock.WaitAsync(ct);
        try
        {
            if (_session is null) return false;
            if (_session.AccessToken != staleAccessToken) return true; // another call already refreshed
            using var request = Request(HttpMethod.Post, "api/v1/auth/refresh", new { refreshToken = _session.RefreshToken }, anonymous: true);
            using var response = await TransportAsync(request, ct);
            if (!response.IsSuccessStatusCode)
            {
                await ForgetSessionAsync();
                return false;
            }
            var body = await response.Content.ReadAsStringAsync(ct);
            var login = JsonSerializer.Deserialize<LoginApiResponse>(body, Json);
            if (login is null || string.IsNullOrEmpty(login.AccessToken)) return false;
            _session = _session with
            {
                AccessToken = login.AccessToken,
                RefreshToken = string.IsNullOrEmpty(login.RefreshToken) ? _session.RefreshToken : login.RefreshToken,
                AccessTokenExpiry = login.AccessTokenExpiry
            };
            await _store.SetAsync(SessionKey, JsonSerializer.Serialize(_session, Json));
            return true;
        }
        finally { _refreshLock.Release(); }
    }

    // ── data ───────────────────────────────────────────────────────────────────────────────────

    /// <summary>The home screen; "today's classes" are for the phone's day (timetables hold the school's local times).</summary>
    public Task<HomeData?> GetHomeAsync(DayOfWeek? today = null, CancellationToken ct = default)
        => GetAsync<HomeData>($"api/v1/mobile/home?day={(int)(today ?? DateTime.Now.DayOfWeek)}", ct);
    /// <summary>The week's classes (own, or a linked child's for parents).</summary>
    public async Task<List<ClassSlot>> GetTimetableAsync(Guid? childProfileId = null, CancellationToken ct = default)
        => await GetAsync<List<ClassSlot>>("api/v1/mobile/timetable" + Child(childProfileId), ct) ?? [];

    /// <summary>Courses studied or taught, with class and campus (own, or a linked child's for parents).</summary>
    public async Task<List<CourseSummary>> GetCoursesAsync(Guid? childProfileId = null, CancellationToken ct = default)
        => await GetAsync<List<CourseSummary>>("api/v1/mobile/courses" + Child(childProfileId), ct) ?? [];

    public Task<CourseDetail?> GetCourseAsync(Guid offeringId, Guid? childProfileId = null, CancellationToken ct = default)
        => GetAsync<CourseDetail>($"api/v1/mobile/courses/{offeringId}" + Child(childProfileId), ct);

    /// <summary>Homework of all courses, soonest due first (own, a child's for parents; teachers: with what is left to grade).</summary>
    public async Task<List<HomeworkItem>> GetHomeworkAsync(Guid? childProfileId = null, CancellationToken ct = default)
        => await GetAsync<List<HomeworkItem>>("api/v1/mobile/homework" + Child(childProfileId), ct) ?? [];

    /// <summary>
    /// The calendar between two UTC times: homework due dates and quiz closing times (with the student's own dates), live
    /// classes and key dates — own, a teacher's courses, or a parent's children (one child, or all without one).
    /// </summary>
    public async Task<List<CalendarEntry>> GetCalendarAsync(DateTime fromUtc, DateTime toUtc, Guid? childProfileId = null, CancellationToken ct = default)
    {
        var path = $"api/v1/calendar/events?from={fromUtc:yyyy-MM-ddTHH:mm:ssZ}&to={toUtc:yyyy-MM-ddTHH:mm:ssZ}"
                   + (childProfileId is { } child ? $"&studentProfileId={child}" : "");
        return (await GetAsync<CalendarEvents>(path, ct))?.Events ?? [];
    }

    /// <summary>The person's private calendar link, created when they have none.</summary>
    public async Task<CalendarFeed?> GetOrCreateCalendarFeedAsync(CancellationToken ct = default)
        => await GetAsync<CalendarFeed>("api/v1/calendar/feed", ct)
           ?? await SendAsync<CalendarFeed>(HttpMethod.Post, "api/v1/calendar/feed", null, false, ct);

    /// <summary>The link a phone's calendar subscribes to (webcal:// on the server's own address).</summary>
    public string? CalendarFeedUrl(CalendarFeed feed, bool webcal = true)
    {
        if (_server is null || string.IsNullOrWhiteSpace(feed.Path)) return null;
        var url = _server.TrimEnd('/') + feed.Path;
        return webcal ? "webcal://" + url[(url.IndexOf("://", StringComparison.Ordinal) + 3)..] : url;
    }

    /// <summary>
    /// The address that adds the calendar on this phone: on Android, Google Calendar's "add by URL" page (Android's calendar
    /// cannot subscribe by itself; the Google account then brings the calendar to the phone); webcal:// elsewhere (iPhone).
    /// </summary>
    public string? CalendarSubscribeUrl(CalendarFeed feed)
    {
        if (CalendarFeedUrl(feed) is not { } webcal) return null;
        return string.Equals(_settings.Platform, "android", StringComparison.OrdinalIgnoreCase)
            ? "https://calendar.google.com/calendar/render?cid=" + Uri.EscapeDataString(webcal)
            : webcal;
    }

    // ── messages ──

    /// <summary>The people the user may write to (their role decides; ?search narrows).</summary>
    public async Task<List<MessageContact>> GetMessageContactsAsync(string? search = null, CancellationToken ct = default)
        => await GetAsync<List<MessageContact>>("api/v1/messages/contacts" + (string.IsNullOrWhiteSpace(search) ? "" : "?search=" + Uri.EscapeDataString(search.Trim())), ct) ?? [];

    /// <summary>The inbox (or the archived conversations), newest first.</summary>
    public async Task<List<ConversationSummary>> GetConversationsAsync(bool archived = false, CancellationToken ct = default)
        => await GetAsync<List<ConversationSummary>>($"api/v1/messages/conversations?archived={(archived ? "true" : "false")}", ct) ?? [];

    /// <summary>A conversation with its latest messages (the server marks it read).</summary>
    public Task<ConversationDetail?> GetConversationAsync(Guid id, CancellationToken ct = default)
        => GetAsync<ConversationDetail>($"api/v1/messages/conversations/{id}", ct);

    /// <summary>Sends a new message; each student or parent written to gets a conversation of their own.</summary>
    /// <param name="groupIds">Staff (Plan M19.11): also everybody of these groups.</param>
    /// <param name="email">Staff: also the whole text by email.</param>
    public async Task<List<Guid>> StartConversationAsync(IReadOnlyCollection<Guid> recipientIds, string subject, string body, CancellationToken ct = default,
        IReadOnlyCollection<Guid>? groupIds = null, bool email = false, bool sms = false)
        => (await SendAsync<StartedConversations>(HttpMethod.Post, "api/v1/messages/conversations", new { recipientIds, subject, body, groupIds, email, sms }, false, ct))?.ConversationIds ?? [];

    /// <summary>Plan M19.11: a staff member's message templates and groups.</summary>
    public Task<MessageTools?> GetMessageToolsAsync(CancellationToken ct = default) => GetAsync<MessageTools>("api/v1/messages/tools", ct);

    // ── Rooms and equipment (Plan M19.10) ──

    public async Task<FacilityDayItem> GetFacilityDayAsync(DateOnly date, CancellationToken ct = default)
        => await GetAsync<FacilityDayItem>($"api/v1/facilities/day?date={date.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)}", ct) ?? new();

    public async Task<List<RoomBookingItem>> GetMyRoomBookingsAsync(CancellationToken ct = default) => await GetAsync<List<RoomBookingItem>>("api/v1/facilities/bookings/mine", ct) ?? [];

    public Task BookRoomAsync(Guid resourceId, DateOnly date, TimeOnly start, TimeOnly end, int quantity, string purpose, CancellationToken ct = default)
        => SendAsync<object>(HttpMethod.Post, "api/v1/facilities/bookings", new { resourceId, date, start, end, quantity, purpose }, false, ct);

    public Task CancelRoomBookingAsync(Guid id, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, $"api/v1/facilities/bookings/{id}/cancel", new { following = false }, false, ct);

    // ── Sports (Plan M19.12) ──

    public async Task<SportsOverview> GetSportsAsync(CancellationToken ct = default) => await GetAsync<SportsOverview>("api/v1/sports", ct) ?? new();
    public Task<TeamDetail?> GetTeamAsync(Guid id, CancellationToken ct = default) => GetAsync<TeamDetail>($"api/v1/sports/teams/{id}", ct);

    public Task<TeamDetail?> ReplyFixtureAsync(Guid fixtureId, Guid studentProfileId, bool coming, string? note, CancellationToken ct = default)
        => SendAsync<TeamDetail>(HttpMethod.Post, $"api/v1/sports/fixtures/{fixtureId}/reply", new { studentProfileId, coming, note }, false, ct);

    public Task<TeamDetail?> RecordFixtureAsync(Guid fixtureId, int? ourScore, int? theirScore, string? report, CancellationToken ct = default)
        => SendAsync<TeamDetail>(HttpMethod.Post, $"api/v1/sports/fixtures/{fixtureId}/result", new { ourScore, theirScore, report, tell = true }, false, ct);

    public async Task<List<SportRoundItem>> GetMySportRoundsAsync(CancellationToken ct = default) => await GetAsync<List<SportRoundItem>>("api/v1/sports/choices/mine", ct) ?? [];

    public async Task<List<SportRoundItem>> ChooseSportsAsync(Guid roundId, Guid studentProfileId, IReadOnlyList<Guid> optionIds, CancellationToken ct = default)
        => await SendAsync<List<SportRoundItem>>(HttpMethod.Post, $"api/v1/sports/choices/{roundId}/choose", new { studentProfileId, optionIds }, false, ct) ?? [];

    // ── The notebook (Plan M19.13) ──

    public async Task<NotebookData> GetNotebookAsync(Guid? offeringId = null, string? search = null, CancellationToken ct = default)
    {
        var q = string.Join('&', new[] { offeringId is { } o ? $"offeringId={o}" : null, string.IsNullOrWhiteSpace(search) ? null : "search=" + Uri.EscapeDataString(search.Trim()) }.Where(x => x is not null));
        return await GetAsync<NotebookData>("api/v1/notebook" + (q.Length == 0 ? "" : "?" + q), ct) ?? new();
    }

    public Task SaveNoteAsync(Guid? id, Guid? courseOfferingId, string? title, string? body, bool isPinned, DateTime? lastSeen, CancellationToken ct = default)
        => SendAsync<object>(id is null ? HttpMethod.Post : HttpMethod.Put, id is null ? "api/v1/notebook" : $"api/v1/notebook/{id}", new { courseOfferingId, title, body, isPinned, lastSeen }, false, ct);

    public Task DeleteNoteAsync(Guid id, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Delete, $"api/v1/notebook/{id}", null, false, ct);

    public Task SendMessageAsync(Guid conversationId, string body, CancellationToken ct = default)
        => SendAsync<object>(HttpMethod.Post, $"api/v1/messages/conversations/{conversationId}/messages", new { body }, false, ct);

    /// <param name="reason">Bullying, Inappropriate, SafetyConcern, Spam or Other.</param>
    public Task ReportMessageAsync(Guid conversationId, Guid messageId, string reason, string? note = null, CancellationToken ct = default)
        => SendAsync<object>(HttpMethod.Post, $"api/v1/messages/conversations/{conversationId}/messages/{messageId}/report", new { reason, note }, false, ct);

    public Task ArchiveConversationAsync(Guid conversationId, bool archive = true, CancellationToken ct = default)
        => SendAsync<object>(HttpMethod.Post, $"api/v1/messages/conversations/{conversationId}/{(archive ? "archive" : "unarchive")}", null, false, ct);

    /// <summary>How many conversations have messages not read yet.</summary>
    public async Task<int> GetUnreadConversationsAsync(CancellationToken ct = default)
        => (await GetAsync<UnreadMessages>("api/v1/messages/unread", ct))?.Conversations ?? 0;

    // ── school news, events and forms ──

    /// <summary>News for the person (a parent: for any of their children), pinned first, then newest.</summary>
    public async Task<List<NewsItem>> GetNewsAsync(CancellationToken ct = default)
        => await GetAsync<List<NewsItem>>("api/v1/community/news", ct) ?? [];

    /// <summary>A news post (the server marks it read).</summary>
    /// <summary>Comments on a news post that allows comments.</summary>
    public Task<NewsCommentItem?> CommentOnNewsAsync(Guid postId, string body, CancellationToken ct = default)
        => SendAsync<NewsCommentItem>(HttpMethod.Post, $"api/v1/community/news/{postId}/comments", new { body }, false, ct);

    public Task RemoveNewsCommentAsync(Guid commentId, CancellationToken ct = default)
        => SendAsync<object>(HttpMethod.Delete, $"api/v1/community/news/comments/{commentId}", null, false, ct);

    /// <summary>A picture uploaded to the school (news pictures), or null.</summary>
    public async Task<byte[]?> GetSchoolPictureAsync(Guid id, CancellationToken ct = default)
    {
        using var response = await SendRawAsync(() => Task.FromResult(Request(HttpMethod.Get, $"api/v1/editor/images/{id}", null, anonymous: false)), ct);
        return response.IsSuccessStatusCode ? await response.Content.ReadAsByteArrayAsync(ct) : null;
    }

    public Task<NewsPostDetail?> GetNewsPostAsync(Guid id, CancellationToken ct = default)
        => GetAsync<NewsPostDetail>($"api/v1/community/news/{id}", ct);

    /// <summary>Events from yesterday to four months ahead, with the person's reply.</summary>
    public async Task<List<SchoolEventItem>> GetSchoolEventsAsync(CancellationToken ct = default)
        => await GetAsync<List<SchoolEventItem>>("api/v1/community/events", ct) ?? [];

    /// <summary>"Going", "NotGoing" or "Maybe", with guests; the event as it now stands.</summary>
    public Task<SchoolEventItem?> ReplyToEventAsync(Guid id, string answer, int guests, string? note = null, CancellationToken ct = default)
        => SendAsync<SchoolEventItem>(HttpMethod.Post, $"api/v1/community/events/{id}/reply", new { answer, guests, note }, false, ct);

    /// <summary>Starts (or resumes) a quiz attempt; the access code when the quiz has one.</summary>
    public Task<QuizAttemptStart?> StartQuizAsync(Guid quizId, string? accessCode, CancellationToken ct = default)
        => SendAsync<QuizAttemptStart>(HttpMethod.Post, $"api/v1/quiz/{quizId}/start", new { accessCode }, false, ct);

    public Task<QuizPaper?> GetQuizPaperAsync(Guid attemptId, CancellationToken ct = default) => GetAsync<QuizPaper>($"api/v1/quiz/attempt/{attemptId}/paper", ct);

    /// <summary>Saves answers without submitting.</summary>
    public Task SaveQuizAnswersAsync(Guid attemptId, IReadOnlyList<object> answers, CancellationToken ct = default)
        => SendAsync<object>(HttpMethod.Post, $"api/v1/quiz/attempt/{attemptId}/answers", new { answers }, false, ct);

    /// <summary>Submits the attempt with its answers; the result as far as the quiz shows it.</summary>
    public Task<QuizResult?> SubmitQuizAsync(Guid attemptId, IReadOnlyList<object> answers, CancellationToken ct = default)
        => SendAsync<QuizResult>(HttpMethod.Post, "api/v1/quiz/attempt/submit", new { attemptId, answers }, false, ct);

    /// <summary>The student's (or each child's) house and house points.</summary>
    public async Task<List<MyHouseItem>> GetMyHousesAsync(CancellationToken ct = default) => await GetAsync<List<MyHouseItem>>("api/v1/house-points/mine", ct) ?? [];

    /// <summary>Absences a parent was told about (their children's) or a student's own, from the last 60 days.</summary>
    public async Task<List<AbsenceNoticeItem>> GetAbsencesAsync(CancellationToken ct = default)
        => await GetAsync<List<AbsenceNoticeItem>>("api/v1/absences/mine", ct) ?? [];

    /// <summary>A parent explains an absence: Illness, MedicalAppointment, FamilyReasons, ReligiousOrCulturalDay, Travel or Other (with a note).</summary>
    public Task<AbsenceNoticeItem?> ExplainAbsenceAsync(Guid id, string reason, string? note, CancellationToken ct = default)
        => SendAsync<AbsenceNoticeItem>(HttpMethod.Post, $"api/v1/absences/{id}/explain", new { reason, note }, false, ct);

    // ── Medical details (parents: their children's) ─────────────────────────────────────────

    public Task<MedicalRecordItem?> GetMedicalRecordAsync(Guid studentProfileId, CancellationToken ct = default)
        => GetAsync<MedicalRecordItem>($"api/v1/medical/students/{studentProfileId}", ct);

    /// <summary>The family doctor and anything else the school should know.</summary>
    public Task<MedicalRecordItem?> SaveMedicalProfileAsync(Guid studentProfileId, string? doctorName, string? doctorPhone, string? notes, CancellationToken ct = default)
        => SendAsync<MedicalRecordItem>(HttpMethod.Put, $"api/v1/medical/students/{studentProfileId}/profile", new { doctorName, doctorPhone, notes }, false, ct);

    /// <summary>A parent adds a condition or allergy (kind Condition/Allergy; severity Mild, Moderate, Severe, LifeThreatening).</summary>
    public Task<MedicalRecordItem?> AddMedicalConditionAsync(Guid studentProfileId, string kind, string name, string severity, string? symptoms, string? carePlan, CancellationToken ct = default)
        => SendAsync<MedicalRecordItem>(HttpMethod.Post, $"api/v1/medical/students/{studentProfileId}/conditions", new { kind, name, severity, symptoms, carePlan }, false, ct);

    public Task<MedicalRecordItem?> AddMedicationAsync(Guid studentProfileId, string name, string? dosage, string? instructions, bool heldAtSchool, DateTime? expiresOn, CancellationToken ct = default)
        => SendAsync<MedicalRecordItem>(HttpMethod.Post, $"api/v1/medical/students/{studentProfileId}/medications", new { name, dosage, instructions, heldAtSchool, expiresOn }, false, ct);

    // ── AI rules (Plan M19.8) ──

    /// <summary>A student's course: whether the AI assistant is on, and the items that differ.</summary>
    public Task<AiCourseRule?> GetMyAiRulesAsync(Guid offeringId, CancellationToken ct = default)
        => GetAsync<AiCourseRule>($"api/v1/ai/courses/{offeringId}/mine", ct);

    // ── Polls (Plan M19.7) ─────────────────────────────────────────────────────────────────

    /// <summary>Polls for the person; only one course's or one news post's when given.</summary>
    /// <summary>Plan M19.9: the student's (or each child's) class plans: friends to name, or the published class.</summary>
    public async Task<List<FamilyClassPlanItem>> GetFamilyClassPlansAsync(CancellationToken ct = default)
        => await GetAsync<List<FamilyClassPlanItem>>("api/v1/class-plans/family", ct) ?? [];

    public Task AddClassRequestAsync(Guid planId, Guid studentProfileId, string otherName, bool apart, string? note, CancellationToken ct = default)
        => SendAsync<object>(HttpMethod.Post, $"api/v1/class-plans/{planId}/requests", new { studentProfileId, otherName, kind = apart ? "Apart" : "Together", note, must = false }, false, ct);

    public Task RemoveClassRequestAsync(Guid planId, Guid requestId, CancellationToken ct = default)
        => SendAsync<object>(HttpMethod.Delete, $"api/v1/class-plans/{planId}/requests/{requestId}", null, false, ct);

    public async Task<List<PollItem>> GetPollsAsync(Guid? offeringId = null, Guid? newsPostId = null, CancellationToken ct = default)
        => await GetAsync<List<PollItem>>("api/v1/polls" + (offeringId is { } o ? $"?offeringId={o}" : newsPostId is { } n ? $"?newsPostId={n}" : ""), ct) ?? [];

    public Task<PollItem?> VotePollAsync(Guid pollId, IReadOnlyCollection<Guid> optionIds, CancellationToken ct = default)
        => SendAsync<PollItem>(HttpMethod.Post, $"api/v1/polls/{pollId}/vote", new { optionIds }, false, ct);

    // ── Email summary (Plan M19.6) ─────────────────────────────────────────────────────────

    public Task<EmailSummaryItem?> GetEmailSummaryAsync(CancellationToken ct = default)
        => GetAsync<EmailSummaryItem>("api/v1/email-digest", ct);

    public Task<EmailSummaryItem?> SaveEmailSummaryAsync(string frequency, int weeklyDay, int localHour, string? timeZoneId, bool alsoSingleEmails, CancellationToken ct = default)
        => SendAsync<EmailSummaryItem>(HttpMethod.Put, "api/v1/email-digest", new { frequency, weeklyDay, localHour, timeZoneId, alsoSingleEmails }, false, ct);

    // ── Excursions (parents) ────────────────────────────────────────────────────────────────

    public async Task<List<FamilyExcursionItem>> GetFamilyExcursionsAsync(CancellationToken ct = default)
        => await GetAsync<List<FamilyExcursionItem>>("api/v1/excursions/family", ct) ?? [];

    /// <summary>Consent (or not) with the payment in the same step: payMethod BankTransfer (with the reference) or AtOffice.</summary>
    public Task<FamilyExcursionItem?> AnswerExcursionAsync(Guid excursionId, Guid studentProfileId, bool consent, string? signedName, string? note, bool medicalConfirmed,
        string? payMethod, string? reference, CancellationToken ct = default)
        => SendAsync<FamilyExcursionItem>(HttpMethod.Post, $"api/v1/excursions/{excursionId}/answer",
            new { studentProfileId, consent, signedName, note, medicalConfirmed, payMethod, reference }, false, ct);

    /// <summary>Teachers: writes a pastoral note about a student in their class (praise, a concern or a note).</summary>
    public Task WritePastoralNoteAsync(Guid offeringId, Guid studentProfileId, string tone, string kind, string summary, string? details, bool shareWithFamily, CancellationToken ct = default)
        => SendAsync<object>(HttpMethod.Post, "api/v1/pastoral/records", new
        {
            studentProfileIds = new[] { studentProfileId }, courseOfferingId = offeringId, kind, tone, severity = "Low", summary, details,
            confidential = false, shareWithStudent = shareWithFamily, shareWithParents = shareWithFamily
        }, false, ct);

    /// <summary>Interviews and appointments the student or parent can book, and their upcoming bookings.</summary>
    public Task<OpenBookings?> GetOpenBookingsAsync(CancellationToken ct = default) => GetAsync<OpenBookings>("api/v1/bookings/open", ct);

    public Task<BookingScheduleDetail?> GetBookingScheduleAsync(Guid id, CancellationToken ct = default) => GetAsync<BookingScheduleDetail>($"api/v1/bookings/schedules/{id}", ct);

    /// <summary>Books a time (a parent says which child); an earlier booking in the same set moves.</summary>
    public Task<BookingItem?> BookSlotAsync(Guid slotId, Guid? studentProfileId, string? note, CancellationToken ct = default)
        => SendAsync<BookingItem>(HttpMethod.Post, $"api/v1/bookings/slots/{slotId}/book", new { studentProfileId, note }, false, ct);

    public Task CancelBookingAsync(Guid bookingId, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, $"api/v1/bookings/{bookingId}/cancel", null, false, ct);

    /// <summary>Open forms for the person (a parent: one per child each form is for).</summary>
    public async Task<List<FormToFillItem>> GetFormsToFillAsync(CancellationToken ct = default)
        => await GetAsync<List<FormToFillItem>>("api/v1/community/forms", ct) ?? [];

    public Task<FormDetail?> GetFormAsync(Guid id, Guid? studentProfileId = null, CancellationToken ct = default)
        => GetAsync<FormDetail>($"api/v1/community/forms/{id}" + (studentProfileId is { } s ? $"?studentProfileId={s}" : ""), ct);

    /// <summary>Sends the answers (a parent's for one child); the form with the saved answers.</summary>
    public Task<FormDetail?> SubmitFormAsync(Guid id, Guid? studentProfileId, IReadOnlyDictionary<Guid, string?> answers, CancellationToken ct = default)
        => SendAsync<FormDetail>(HttpMethod.Post, $"api/v1/community/forms/{id}/responses", new { studentProfileId, answers }, false, ct);

    /// <summary>Students: their check-ins and the notes and plans the school shared with them.</summary>
    public Task<MyWellbeing?> GetMyWellbeingAsync(CancellationToken ct = default) => GetAsync<MyWellbeing>("api/v1/pastoral/mine", ct);

    /// <summary>A student says how they are (1 very low … 5 great); a second answer within six hours changes the first.</summary>
    public Task<CheckInItem?> CheckInAsync(int mood, string? note, bool wantsToTalk, CancellationToken ct = default)
        => SendAsync<CheckInItem>(HttpMethod.Post, "api/v1/pastoral/check-ins", new { mood, note, wantsToTalk }, false, ct);

    /// <summary>Parents: for each child, the notes and plans the school shared with the family.</summary>
    public async Task<List<FamilyWellbeing>> GetFamilyWellbeingAsync(CancellationToken ct = default)
        => await GetAsync<List<FamilyWellbeing>>("api/v1/pastoral/family", ct) ?? [];

    /// <summary>Day-by-day attendance, newest first (own, or a linked child's for parents), optionally of one course.</summary>
    public async Task<List<AttendanceDay>> GetAttendanceDaysAsync(Guid? childProfileId = null, Guid? offeringId = null, CancellationToken ct = default)
    {
        var query = new List<string>();
        if (childProfileId is { } child) query.Add($"studentProfileId={child}");
        if (offeringId is { } offering) query.Add($"offeringId={offering}");
        return await GetAsync<List<AttendanceDay>>("api/v1/mobile/attendance/records" + (query.Count == 0 ? "" : "?" + string.Join("&", query)), ct) ?? [];
    }

    /// <summary>Institutes and campuses the user works in (teachers, admins, SuperAdmins).</summary>
    public async Task<List<ScopeItem>> GetScopesAsync(CancellationToken ct = default) => await GetAsync<List<ScopeItem>>("api/v1/mobile/scopes", ct) ?? [];

    /// <summary>Admins: a campus at a glance (all their campuses without one); <paramref name="today"/> is the phone's date.</summary>
    public Task<CampusSummary?> GetCampusSummaryAsync(Guid? campusId, DateTime today, CancellationToken ct = default)
        => GetAsync<CampusSummary>($"api/v1/mobile/campus-summary?date={today:yyyy-MM-dd}" + (campusId is { } c ? $"&campusId={c}" : ""), ct);

    /// <summary>Changes the signed-in user's password (current one first; the API checks its password rules).</summary>
    public Task ChangePasswordAsync(string currentPassword, string newPassword, CancellationToken ct = default)
        => SendAsync<object>(HttpMethod.Put, "api/v1/auth/change-password", new { currentPassword, newPassword }, false, ct);
    public async Task<List<ChildSummary>> GetChildrenAsync(CancellationToken ct = default) => await GetAsync<List<ChildSummary>>("api/v1/mobile/children", ct) ?? [];
    /// <summary>Published results (own, or a linked child's for parents).</summary>
    public async Task<List<ResultItem>> GetResultsAsync(Guid? childProfileId = null, CancellationToken ct = default)
        => await GetAsync<List<ResultItem>>("api/v1/mobile/results" + Child(childProfileId), ct) ?? [];

    /// <summary>Attendance per course (own, or a linked child's for parents).</summary>
    public async Task<List<AttendanceCourse>> GetAttendanceAsync(Guid? childProfileId = null, CancellationToken ct = default)
        => await GetAsync<List<AttendanceCourse>>("api/v1/mobile/attendance" + Child(childProfileId), ct) ?? [];

    /// <summary>Report cards, newest first (own, or a linked child's for parents), without the school reports, which have their own page.</summary>
    public async Task<List<ReportCard>> GetReportCardsAsync(Guid? childProfileId = null, CancellationToken ct = default)
        => await GetAsync<List<ReportCard>>("api/v1/mobile/report-cards?schoolReports=false" + Child(childProfileId).Replace('?', '&'), ct) ?? [];

    /// <summary>Plan M20.1: published school reports, newest first (own, or a linked child's for parents).</summary>
    public async Task<List<SchoolReportItem>> GetSchoolReportsAsync(Guid? childProfileId = null, CancellationToken ct = default)
        => await GetAsync<List<SchoolReportItem>>("api/v1/school-reports/mine" + Child(childProfileId), ct) ?? [];

    public Task<SchoolReportDetail?> GetSchoolReportAsync(Guid roundId, Guid studentProfileId, CancellationToken ct = default)
        => GetAsync<SchoolReportDetail>($"api/v1/school-reports/{roundId}/students/{studentProfileId}", ct);

    public async Task<byte[]> GetSchoolReportPdfAsync(Guid roundId, Guid studentProfileId, CancellationToken ct = default)
    {
        using var response = await SendRawAsync(() => Task.FromResult(Request(HttpMethod.Get, $"api/v1/school-reports/{roundId}/students/{studentProfileId}/pdf", null, false)), ct);
        return await response.Content.ReadAsByteArrayAsync(ct);
    }

    private static string Child(Guid? id) => id is { } v ? $"?studentProfileId={v}" : "";

    /// <summary>A linked child's course announcements (the parent-portal route needs a tenant scope that parent accounts lack).</summary>
    public async Task<List<AnnouncementItem>> GetChildAnnouncementsAsync(Guid studentProfileId, CancellationToken ct = default)
        => await GetAsync<List<AnnouncementItem>>("api/v1/mobile/announcements" + Child(studentProfileId), ct) ?? [];
    public async Task<List<NotificationItem>> GetNotificationsAsync(int page = 0, int pageSize = 20, CancellationToken ct = default)
        => await GetAsync<List<NotificationItem>>($"api/v1/notification/inbox?page={page}&pageSize={pageSize}", ct) ?? [];
    public Task MarkNotificationReadAsync(Guid id, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, $"api/v1/notification/{id}/read", null, false, ct);
    public Task MarkAllNotificationsReadAsync(CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, "api/v1/notification/read-all", null, false, ct);

    /// <summary>Hands in an assignment: text and/or files (photos from the camera, documents) and/or a Google or Microsoft document link.</summary>
    public async Task SubmitAssignmentAsync(Guid assignmentId, string? text, IReadOnlyList<UploadFile> files, CancellationToken ct = default, string? documentUrl = null)
    {
        async Task<HttpRequestMessage> Build()
        {
            var form = new MultipartFormDataContent();
            if (!string.IsNullOrWhiteSpace(text)) form.Add(new StringContent(text), "textContent");
            if (!string.IsNullOrWhiteSpace(documentUrl)) form.Add(new StringContent(documentUrl.Trim()), "documentUrl");
            foreach (var file in files)
            {
                var content = new StreamContent(await file.Open());
                content.Headers.ContentType = MediaTypeHeaderValue.Parse(string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType);
                form.Add(content, "files", file.FileName);
            }
            var request = Request(HttpMethod.Post, $"api/v1/assignment/{assignmentId}/submissions", null, anonymous: false);
            request.Content = form;
            return request;
        }
        using var _ = await SendRawAsync(Build, ct);
    }

    // Teachers
    public async Task<List<RosterStudent>> GetRosterAsync(Guid offeringId, CancellationToken ct = default)
        => await GetAsync<List<RosterStudent>>($"api/v1/enrollment/roster/{offeringId}", ct) ?? [];

    /// <summary>Marks a whole class for one day (1 present, 2 absent, 3 late, 4 excused).</summary>
    public Task TakeAttendanceAsync(Guid offeringId, DateTime date, IEnumerable<(Guid StudentProfileId, int Status)> marks, CancellationToken ct = default)
        => SendAsync<object>(HttpMethod.Post, "api/v1/attendance/bulk",
            new { courseOfferingId = offeringId, date = date.Date, entries = marks.Select(m => new { studentProfileId = m.StudentProfileId, status = m.Status }) }, false, ct);

    public async Task<List<SubmissionItem>> GetSubmissionsAsync(Guid assignmentId, CancellationToken ct = default)
        => await GetAsync<List<SubmissionItem>>($"api/v1/assignment/{assignmentId}/submissions", ct) ?? [];

    public Task GradeAsync(Guid submissionId, decimal? marks, string? feedback, CancellationToken ct = default)
        => SendAsync<object>(HttpMethod.Put, $"api/v1/assignment/submissions/{submissionId}/grade", new { marksAwarded = marks, feedback }, false, ct);

    public Task PostAnnouncementAsync(Guid offeringId, string title, string body, CancellationToken ct = default)
        => SendAsync<object>(HttpMethod.Post, "api/v1/announcement", new { offeringId, authorId = _session?.UserId ?? Guid.Empty, title, body }, false, ct);

    // Course discussions — how teachers and students message each other (the portal's Discussion pages)
    public async Task<List<DiscussionThread>> GetDiscussionsAsync(Guid offeringId, CancellationToken ct = default)
        => await GetAsync<List<DiscussionThread>>($"api/v1/discussion/{offeringId}/threads", ct) ?? [];

    public Task<DiscussionThread?> GetDiscussionAsync(Guid threadId, CancellationToken ct = default)
        => GetAsync<DiscussionThread>($"api/v1/discussion/thread/{threadId}", ct);

    /// <summary>Starts a discussion; the first message is its first reply (as in the portal).</summary>
    public async Task<DiscussionThread?> StartDiscussionAsync(Guid offeringId, string title, string message, CancellationToken ct = default)
    {
        var thread = await SendAsync<DiscussionThread>(HttpMethod.Post, "api/v1/discussion/thread", new { offeringId, authorId = Guid.Empty, title }, false, ct);
        if (thread is not null && !string.IsNullOrWhiteSpace(message)) await ReplyAsync(thread.Id, message, ct);
        return thread;
    }

    public Task ReplyAsync(Guid threadId, string body, CancellationToken ct = default)
        => SendAsync<object>(HttpMethod.Post, "api/v1/discussion/reply", new { threadId, authorId = Guid.Empty, body }, false, ct);

    // Device and crash reports
    public Task RegisterDeviceAsync(string token, string? deviceModel, CancellationToken ct = default)
        => SendAsync<object>(HttpMethod.Post, "api/v1/mobile/devices",
            new { platform = _settings.Platform, token, appVersion = _settings.AppVersion, deviceModel, language = Language }, false, ct);

    public Task ReportCrashAsync(CrashReport report, CancellationToken ct = default)
        => SendAsync<object>(HttpMethod.Post, "api/v1/mobile/crash-reports", report, false, ct);

    // ── plumbing ───────────────────────────────────────────────────────────────────────────────

    private Task<T?> GetAsync<T>(string path, CancellationToken ct) => SendAsync<T>(HttpMethod.Get, path, null, false, ct);

    private async Task<T?> SendAsync<T>(HttpMethod method, string path, object? body, bool anonymous, CancellationToken ct)
    {
        using var response = await SendRawAsync(() => Task.FromResult(Request(method, path, body, anonymous)), ct, anonymous);
        if (response.StatusCode == HttpStatusCode.NoContent || typeof(T) == typeof(object)) return default;
        var text = await response.Content.ReadAsStringAsync(ct);
        return string.IsNullOrWhiteSpace(text) ? default : JsonSerializer.Deserialize<T>(text, Json);
    }

    private async Task<HttpResponseMessage> SendRawAsync(Func<Task<HttpRequestMessage>> build, CancellationToken ct, bool anonymous = false)
    {
        if (!anonymous && _session is null) throw new ApiException(HttpStatusCode.Unauthorized, "Sign in first.");
        var token = _session?.AccessToken;
        using (var first = await build())
        {
            var response = await TransportAsync(first, ct);
            if (response.StatusCode != HttpStatusCode.Unauthorized || anonymous || token is null) return await Check(response, ct);
            response.Dispose();
        }
        if (!await RefreshAsync(token, ct)) throw new ApiException(HttpStatusCode.Unauthorized, "Your session has ended. Please sign in again.");
        using var retry = await build();
        return await Check(await TransportAsync(retry, ct), ct);
    }

    /// <summary>
    /// Every call goes through here. Android's HTTP handler reports a cancelled or broken request as
    /// <see cref="WebException"/> ("Canceled") or <see cref="IOException"/> instead of the usual .NET types, and the screens,
    /// the shell and sign-out only catch <see cref="HttpRequestException"/> / <see cref="TaskCanceledException"/>, so an
    /// unmapped one crashed the app (leaving a screen while it loads, a time-out, a dropped connection). The body is read
    /// inside SendAsync (ResponseContentRead), so a failure while reading it lands here too.
    /// </summary>
    private async Task<HttpResponseMessage> TransportAsync(HttpRequestMessage request, CancellationToken ct)
    {
        try
        {
            return await _http.SendAsync(request, ct);
        }
        catch (Exception ex) when (ex is WebException or IOException)
        {
            if (ct.IsCancellationRequested || ex is WebException { Status: WebExceptionStatus.RequestCanceled })
                throw new TaskCanceledException(ex.Message, ex, ct);
            throw new HttpRequestException(ex.Message, ex);
        }
    }

    private static async Task<HttpResponseMessage> Check(HttpResponseMessage response, CancellationToken ct)
    {
        if (response.IsSuccessStatusCode) return response;
        var message = ReadError(await response.Content.ReadAsStringAsync(ct)).Message
                      ?? (response.StatusCode == (HttpStatusCode)426 ? "Please update the app." : $"The request failed ({(int)response.StatusCode}).");
        var status = response.StatusCode;
        response.Dispose();
        throw new ApiException(status, message);
    }

    private HttpRequestMessage Request(HttpMethod method, string path, object? body, bool anonymous)
    {
        // Absolute addresses (not HttpClient.BaseAddress, which cannot change after the first call): the server can be switched.
        if (_server is null) throw new ApiException(HttpStatusCode.ServiceUnavailable, AppText.Get("EnterServer"));
        var request = new HttpRequestMessage(method, new Uri(_server + "/" + path.TrimStart('/')));
        if (!anonymous && _session is not null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _session.AccessToken);
        Headers(request);
        if (body is not null) request.Content = JsonContent.Create(body, options: Json);
        return request;
    }

    private void Headers(HttpRequestMessage request)
    {
        request.Headers.AcceptLanguage.ParseAdd(string.IsNullOrWhiteSpace(Language) ? "en" : Language);
        request.Headers.TryAddWithoutValidation("X-App-Version", _settings.AppVersion);
    }

    private static (string? Error, string? Message) ReadError(string body)
    {
        if (string.IsNullOrWhiteSpace(body)) return (null, null);
        try
        {
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.ValueKind != JsonValueKind.Object) return (null, null);
            string? Get(string name) => doc.RootElement.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
            var message = Get("message") ?? Get("detail");
            if (message is null && doc.RootElement.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Object)
                message = errors.EnumerateObject().SelectMany(e => e.Value.EnumerateArray()).Select(e => e.GetString()).FirstOrDefault(m => !string.IsNullOrWhiteSpace(m));
            return (Get("error"), message ?? Get("title"));
        }
        catch (JsonException) { return (null, null); }
    }

    private static string? Query(Uri uri, string name)
    {
        foreach (var part in uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var pair = part.Split('=', 2);
            if (pair.Length == 2 && pair[0] == name) return Uri.UnescapeDataString(pair[1]);
        }
        return null;
    }
}
