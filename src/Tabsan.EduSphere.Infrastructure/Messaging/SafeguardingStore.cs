using Microsoft.EntityFrameworkCore;
using Tabsan.EduSphere.Application.Messaging;
using Tabsan.EduSphere.Domain.Messaging;
using Tabsan.EduSphere.Infrastructure.Persistence;

namespace Tabsan.EduSphere.Infrastructure.Messaging;

/// <summary>Message reports, paused messaging and each school's message settings (see <see cref="MessageSafeguardingService"/>).</summary>
public sealed class SafeguardingStore(ApplicationDbContext db) : ISafeguardingStore
{
    public Task<Guid?> TenantOfAsync(Guid userId, CancellationToken ct = default)
        => db.Users.IgnoreQueryFilters().AsNoTracking().Where(u => u.Id == userId).Select(u => u.TenantId).FirstOrDefaultAsync(ct);

    public Task<MessagingSettings?> SettingsAsync(Guid? tenantId, CancellationToken ct = default)
        => db.MessagingSettings.FirstOrDefaultAsync(s => s.TenantId == tenantId, ct);

    public Task<MessagingPause?> ActivePauseAsync(Guid userId, DateTime now, CancellationToken ct = default)
        => db.MessagingPauses.AsNoTracking().Where(p => p.UserId == userId && p.LiftedAt == null && p.Until > now)
            .OrderByDescending(p => p.Until).FirstOrDefaultAsync(ct);

    public Task<MessagingPause?> PauseAsync(Guid pauseId, CancellationToken ct = default)
        => db.MessagingPauses.FirstOrDefaultAsync(p => p.Id == pauseId, ct);

    public async Task<IReadOnlyList<MessagingPause>> ActivePausesAsync(Guid? tenantId, bool everySchool, DateTime now, CancellationToken ct = default)
        => await db.MessagingPauses.AsNoTracking()
            .Where(p => p.LiftedAt == null && p.Until > now
                        && (everySchool || db.Users.IgnoreQueryFilters().Any(u => u.Id == p.UserId && u.TenantId == tenantId)))
            .OrderBy(p => p.Until).ToListAsync(ct);

    public Task<ConversationMessage?> MessageAsync(Guid messageId, CancellationToken ct = default)
        => db.ConversationMessages.FirstOrDefaultAsync(m => m.Id == messageId, ct);

    public async Task<IReadOnlyDictionary<Guid, ConversationMessage>> MessagesAsync(IReadOnlyCollection<Guid> messageIds, CancellationToken ct = default)
    {
        var ids = messageIds.ToList();
        return ids.Count == 0 ? new Dictionary<Guid, ConversationMessage>()
            : await db.ConversationMessages.AsNoTracking().Where(m => ids.Contains(m.Id)).ToDictionaryAsync(m => m.Id, ct);
    }

    public async Task<IReadOnlyDictionary<Guid, string>> SubjectsAsync(IReadOnlyCollection<Guid> conversationIds, CancellationToken ct = default)
    {
        var ids = conversationIds.ToList();
        return ids.Count == 0 ? new Dictionary<Guid, string>()
            : await db.Conversations.AsNoTracking().Where(c => ids.Contains(c.Id)).ToDictionaryAsync(c => c.Id, c => c.Subject, ct);
    }

    public async Task<IReadOnlyList<ConversationMessage>> AroundAsync(Guid conversationId, DateTime at, int before, int after, CancellationToken ct = default)
    {
        var earlier = await db.ConversationMessages.AsNoTracking().Where(m => m.ConversationId == conversationId && m.CreatedAt <= at)
            .OrderByDescending(m => m.CreatedAt).Take(before + 1).ToListAsync(ct);
        var later = await db.ConversationMessages.AsNoTracking().Where(m => m.ConversationId == conversationId && m.CreatedAt > at)
            .OrderBy(m => m.CreatedAt).Take(after).ToListAsync(ct);
        return earlier.OrderBy(m => m.CreatedAt).Concat(later).ToList();
    }

    public Task<bool> HasOpenReportAsync(Guid messageId, Guid reportedByUserId, CancellationToken ct = default)
        => db.MessageReports.AnyAsync(r => r.MessageId == messageId && r.ReportedByUserId == reportedByUserId && r.Status == MessageReportStatus.Open, ct);

    public Task<MessageReport?> ReportAsync(Guid reportId, CancellationToken ct = default)
        => db.MessageReports.FirstOrDefaultAsync(r => r.Id == reportId, ct);

    public async Task<IReadOnlyList<MessageReport>> ReportsOfMessageAsync(Guid messageId, CancellationToken ct = default)
        => await db.MessageReports.Where(r => r.MessageId == messageId).ToListAsync(ct);

    public async Task<IReadOnlyList<MessageReport>> ReportsOfConversationAsync(Guid conversationId, CancellationToken ct = default)
        => await db.MessageReports.AsNoTracking().Where(r => r.ConversationId == conversationId).ToListAsync(ct);

    public Task<int> ReportsAboutSenderAsync(Guid senderUserId, CancellationToken ct = default)
        => db.MessageReports.AsNoTracking().Where(r => r.SenderUserId == senderUserId).Select(r => r.MessageId).Distinct().CountAsync(ct);

    public async Task<IReadOnlyList<MessageReport>> ReportsAsync(Guid? tenantId, bool everySchool, MessageReportStatus status, int skip, int take, CancellationToken ct = default)
        => await db.MessageReports.AsNoTracking()
            .Where(r => r.Status == status && (everySchool || r.TenantId == tenantId))
            .OrderByDescending(r => status == MessageReportStatus.Closed ? r.ReviewedAt : (DateTime?)r.CreatedAt)
            .Skip(skip).Take(take).ToListAsync(ct);

    public Task<int> OpenCountAsync(Guid? tenantId, bool everySchool, CancellationToken ct = default)
        => db.MessageReports.AsNoTracking().CountAsync(r => r.Status == MessageReportStatus.Open && (everySchool || r.TenantId == tenantId), ct);

    public async Task<IReadOnlyList<Guid>> ReviewersAsync(Guid? tenantId, CancellationToken ct = default)
        => await db.Users.AsNoTracking().Where(u => u.IsActive && u.Role.Name == "Admin" && u.TenantId == tenantId).Select(u => u.Id).ToListAsync(ct);

    public void Add(MessageReport report) => db.MessageReports.Add(report);
    public void Add(MessagingPause pause) => db.MessagingPauses.Add(pause);
    public void Add(MessagingSettings settings) => db.MessagingSettings.Add(settings);
    public Task SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}
