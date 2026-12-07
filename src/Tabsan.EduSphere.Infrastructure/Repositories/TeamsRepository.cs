using Microsoft.EntityFrameworkCore;
using Tabsan.EduSphere.Domain.Academic;
using Tabsan.EduSphere.Domain.Attendance;
using Tabsan.EduSphere.Domain.Enums;
using Tabsan.EduSphere.Domain.Interfaces;
using Tabsan.EduSphere.Domain.LiveClasses;
using Tabsan.EduSphere.Domain.Teams;
using Tabsan.EduSphere.Infrastructure.Persistence;

namespace Tabsan.EduSphere.Infrastructure.Repositories;

/// <summary>Microsoft Teams link: settings, account matches, channel links, meeting imports and saved messages.</summary>
public sealed class TeamsRepository : ITeamsRepository
{
    private readonly ApplicationDbContext _db;

    public TeamsRepository(ApplicationDbContext db) => _db = db;

    public Task<TeamsSetting?> GetSettingAsync(Guid? tenantId, CancellationToken ct = default)
        => _db.TeamsSettings.FirstOrDefaultAsync(s => s.TenantId == tenantId, ct);

    public void Add(TeamsSetting setting) => _db.TeamsSettings.Add(setting);

    public async Task<IReadOnlyList<TeamsStudent>> GetStudentsAsync(Guid offeringId, CancellationToken ct = default)
        => await (from e in _db.Enrollments.AsNoTracking()
                  join sp in _db.StudentProfiles.IgnoreQueryFilters() on e.StudentProfileId equals sp.Id
                  join u in _db.Users.IgnoreQueryFilters() on sp.UserId equals u.Id
                  where e.CourseOfferingId == offeringId && e.Status == EnrollmentStatus.Active
                  select new TeamsStudent(sp.Id, u.Id, u.FullName ?? u.Username, u.Email, u.Username, sp.RegistrationNumber)).Distinct().ToListAsync(ct);

    public async Task<IReadOnlyList<TeamsKnownAccount>> GetKnownAccountsAsync(IReadOnlyCollection<Guid> userIds, CancellationToken ct = default)
    {
        if (userIds.Count == 0) return [];
        var sso = await _db.ExternalLogins.IgnoreQueryFilters().AsNoTracking()
            .Where(l => userIds.Contains(l.UserId) && l.Provider == SsoProvider.Microsoft)
            .Select(l => new TeamsKnownAccount(l.UserId, l.ExternalSubjectId, l.Email)).ToListAsync(ct);
        var matched = await _db.TeamsAccountLinks.AsNoTracking().Where(l => userIds.Contains(l.UserId))
            .Select(l => new TeamsKnownAccount(l.UserId, l.MicrosoftUserId, l.MicrosoftEmail)).ToListAsync(ct);
        // Matches added in this unit of work (not yet saved) count too.
        var pending = _db.ChangeTracker.Entries<TeamsAccountLink>().Where(e => e.State == EntityState.Added && userIds.Contains(e.Entity.UserId))
            .Select(e => new TeamsKnownAccount(e.Entity.UserId, e.Entity.MicrosoftUserId, e.Entity.MicrosoftEmail));
        return [.. matched, .. pending.Where(p => !matched.Contains(p)), .. sso];
    }

    public async Task<(string? Email, string? Username)> GetUserContactAsync(Guid userId, CancellationToken ct = default)
    {
        var u = await _db.Users.IgnoreQueryFilters().AsNoTracking().Where(x => x.Id == userId).Select(x => new { x.Email, x.Username }).FirstOrDefaultAsync(ct);
        return (u?.Email, u?.Username);
    }

    public async Task<IReadOnlyList<TeamsAccountLink>> GetAccountLinksAsync(Guid? tenantId, string? microsoftUserId, string? email, CancellationToken ct = default)
    {
        var id = microsoftUserId?.ToLowerInvariant();
        var mail = email?.ToLowerInvariant();
        return await _db.TeamsAccountLinks.Where(l => l.TenantId == tenantId
            && ((id != null && l.MicrosoftUserId == id) || (mail != null && l.MicrosoftEmail == mail))).ToListAsync(ct);
    }

    public void Add(TeamsAccountLink link) => _db.TeamsAccountLinks.Add(link);
    public void Remove(TeamsAccountLink link) => _db.TeamsAccountLinks.Remove(link);

    public Task<TeamsMeetingImport?> GetImportAsync(Guid liveSessionId, CancellationToken ct = default)
        => _db.TeamsMeetingImports.FirstOrDefaultAsync(i => i.LiveSessionId == liveSessionId, ct);

    public async Task<IReadOnlyList<TeamsMeetingImport>> GetImportsAsync(IReadOnlyCollection<Guid> liveSessionIds, CancellationToken ct = default)
        => liveSessionIds.Count == 0 ? [] : await _db.TeamsMeetingImports.Where(i => liveSessionIds.Contains(i.LiveSessionId)).ToListAsync(ct);

    public void Add(TeamsMeetingImport import) => _db.TeamsMeetingImports.Add(import);

    public async Task<IReadOnlyList<LiveSession>> GetTeamsSessionsEndedAsync(DateTime endedAfter, DateTime endedBefore, CancellationToken ct = default)
        => await _db.LiveSessions.Where(s => s.Status == LiveSessionStatus.Scheduled
                && (s.Provider == ConferenceProviderType.MicrosoftTeams || (s.JoinUrl != null && s.JoinUrl.Contains("teams.")))
                && s.StartsAt.AddMinutes(s.DurationMinutes) >= endedAfter && s.StartsAt.AddMinutes(s.DurationMinutes) <= endedBefore)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<TeamsChannelLink>> GetChannelLinksAsync(Guid offeringId, CancellationToken ct = default)
        => await _db.TeamsChannelLinks.Where(l => l.CourseOfferingId == offeringId).OrderBy(l => l.CreatedAt).ToListAsync(ct);

    public Task<TeamsChannelLink?> GetChannelLinkAsync(Guid id, CancellationToken ct = default)
        => _db.TeamsChannelLinks.FirstOrDefaultAsync(l => l.Id == id, ct);

    public async Task<IReadOnlyList<TeamsChannelLink>> GetChannelLinksDueAsync(DateTime syncedBefore, CancellationToken ct = default)
        => await _db.TeamsChannelLinks.Where(l => l.IsEnabled && (l.LastTriedAt == null || l.LastTriedAt < syncedBefore))
            .OrderBy(l => l.LastTriedAt).Take(50).ToListAsync(ct);

    public void Add(TeamsChannelLink link) => _db.TeamsChannelLinks.Add(link);
    public void Remove(TeamsChannelLink link) => _db.TeamsChannelLinks.Remove(link);

    public async Task<IReadOnlyDictionary<string, TeamsChatMessage>> GetMessagesAsync(string threadId, IReadOnlyCollection<string> externalIds, CancellationToken ct = default)
        => externalIds.Count == 0
            ? new Dictionary<string, TeamsChatMessage>()
            : await _db.TeamsChatMessages.Where(m => m.ThreadId == threadId && externalIds.Contains(m.ExternalMessageId)).ToDictionaryAsync(m => m.ExternalMessageId, ct);

    public void Add(TeamsChatMessage message) => _db.TeamsChatMessages.Add(message);

    public Task<TeamsChatMessage?> GetMessageAsync(Guid id, CancellationToken ct = default)
        => _db.TeamsChatMessages.FirstOrDefaultAsync(m => m.Id == id, ct);

    public async Task<(IReadOnlyList<TeamsChatMessage> Items, int Total)> SearchMessagesAsync(Guid offeringId, Guid? liveSessionId, Guid? channelLinkId,
        string? search, bool includeHidden, int skip, int take, CancellationToken ct = default)
    {
        var q = _db.TeamsChatMessages.AsNoTracking().Where(m => m.CourseOfferingId == offeringId && !m.IsDeleted);
        if (!includeHidden) q = q.Where(m => !m.IsHidden);
        if (liveSessionId is { } sid) q = q.Where(m => m.LiveSessionId == sid);
        if (channelLinkId is { } cid) q = q.Where(m => m.ChannelLinkId == cid);
        q = search is null ? q.Where(m => m.ReplyToId == null) : q.Where(m => m.Body.Contains(search) || m.SenderName.Contains(search));
        var total = await q.CountAsync(ct);
        if (take <= 0) return ([], total);
        var items = await q.OrderByDescending(m => m.SentAt).Skip(skip).Take(take).ToListAsync(ct);
        return (items, total);
    }

    public async Task<IReadOnlyList<TeamsChatMessage>> GetRepliesAsync(Guid offeringId, IReadOnlyCollection<string> replyToIds, bool includeHidden, CancellationToken ct = default)
        => replyToIds.Count == 0 ? [] : await _db.TeamsChatMessages.AsNoTracking()
            .Where(m => m.CourseOfferingId == offeringId && m.ReplyToId != null && replyToIds.Contains(m.ReplyToId) && !m.IsDeleted && (includeHidden || !m.IsHidden))
            .OrderBy(m => m.SentAt).Take(2000).ToListAsync(ct);

    public async Task<IReadOnlyDictionary<Guid, int>> CountMessagesBySessionAsync(Guid offeringId, CancellationToken ct = default)
        => await _db.TeamsChatMessages.AsNoTracking().Where(m => m.CourseOfferingId == offeringId && m.LiveSessionId != null && !m.IsDeleted)
            .GroupBy(m => m.LiveSessionId!.Value).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count, ct);

    public async Task<IReadOnlyList<AttendanceRecord>> GetAttendanceRecordsAsync(Guid offeringId, DateTime date, CancellationToken ct = default)
    {
        var day = date.Date;
        return await _db.AttendanceRecords.Where(r => r.CourseOfferingId == offeringId && r.Date == day).ToListAsync(ct);
    }

    public Task<int> SaveChangesAsync(CancellationToken ct = default) => _db.SaveChangesAsync(ct);
}
