using Microsoft.EntityFrameworkCore;
using Tabsan.EduSphere.Application.Notifications;
using Tabsan.EduSphere.Domain.Notifications;
using Tabsan.EduSphere.Infrastructure.Persistence;

namespace Tabsan.EduSphere.Infrastructure.Notifications;

/// <summary>Plan M19.6: email summaries in the database (see <see cref="EmailDigestService"/>).</summary>
public sealed class EmailDigestStore(ApplicationDbContext db) : IEmailDigestStore
{
    public Task<EmailDigestSetting?> GetAsync(Guid userId, CancellationToken ct = default)
        => db.EmailDigestSettings.FirstOrDefaultAsync(s => s.UserId == userId, ct);

    public Task<List<EmailDigestSetting>> DueAsync(DateTime now, int take, CancellationToken ct = default)
        => db.EmailDigestSettings
            .Where(s => s.Frequency != DigestFrequency.Off && s.NextDueAt != null && s.NextDueAt <= now)
            .OrderBy(s => s.NextDueAt)
            .Take(take)
            .ToListAsync(ct);

    public Task<DigestPerson?> PersonAsync(Guid userId, CancellationToken ct = default)
        => db.Users.IgnoreQueryFilters().AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new DigestPerson(u.Id, u.Email, u.FullName ?? u.Username, u.IsActive))
            .FirstOrDefaultAsync(ct);

    private IQueryable<NotificationRecipient> Unread(Guid userId, DateTime after, DateTime upTo)
        => db.NotificationRecipients.IgnoreQueryFilters().AsNoTracking()
            .Where(r => r.RecipientUserId == userId && !r.IsRead
                        && r.Notification.IsActive && r.Notification.CreatedAt > after && r.Notification.CreatedAt <= upTo);

    public Task<List<DigestItem>> UnreadAsync(Guid userId, DateTime after, DateTime upTo, int take, CancellationToken ct = default)
        => Unread(userId, after, upTo)
            .OrderByDescending(r => r.Notification.CreatedAt)
            .Take(take)
            .Select(r => new DigestItem(r.NotificationId, r.Notification.Title, r.Notification.Body, r.Notification.Type, r.Notification.CreatedAt))
            .ToListAsync(ct);

    public Task<int> CountUnreadAsync(Guid userId, DateTime after, DateTime upTo, CancellationToken ct = default)
        => Unread(userId, after, upTo).CountAsync(ct);

    public async Task<IReadOnlySet<Guid>> ReplacingSingleEmailsAsync(IReadOnlyCollection<Guid> userIds, CancellationToken ct = default)
    {
        var ids = userIds.Distinct().ToList();
        if (ids.Count == 0) return new HashSet<Guid>();
        var found = new HashSet<Guid>();
        foreach (var chunk in ids.Chunk(1000))
        {
            var rows = await db.EmailDigestSettings.AsNoTracking()
                .Where(s => chunk.Contains(s.UserId) && s.Frequency != DigestFrequency.Off && !s.AlsoSingleEmails)
                .Select(s => s.UserId)
                .ToListAsync(ct);
            found.UnionWith(rows);
        }
        return found;
    }

    public void Add(EmailDigestSetting setting) => db.EmailDigestSettings.Add(setting);

    public Task SaveAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}
