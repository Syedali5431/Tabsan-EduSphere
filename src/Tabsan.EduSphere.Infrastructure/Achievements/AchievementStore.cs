using Microsoft.EntityFrameworkCore;
using Tabsan.EduSphere.Application.Achievements;
using Tabsan.EduSphere.Application.Lms;
using Tabsan.EduSphere.Domain.Academic;
using Tabsan.EduSphere.Domain.Achievements;
using Tabsan.EduSphere.Domain.Lms;
using Tabsan.EduSphere.Infrastructure.Persistence;

namespace Tabsan.EduSphere.Infrastructure.Achievements;

/// <summary>Badges, awards and portfolios in the database (see <see cref="AchievementService"/>).</summary>
public sealed class AchievementStore(ApplicationDbContext db) : IAchievementStore
{
    public Task<Guid?> TenantOfAsync(Guid userId, CancellationToken ct = default)
        => db.Users.IgnoreQueryFilters().AsNoTracking().Where(u => u.Id == userId).Select(u => u.TenantId).FirstOrDefaultAsync(ct);

    public async Task<string> SchoolNameAsync(Guid? tenantId, CancellationToken ct = default)
        => tenantId is { } id ? await db.Tenants.IgnoreQueryFilters().AsNoTracking().Where(t => t.Id == id).Select(t => t.Name).FirstOrDefaultAsync(ct) ?? "EduSphere" : "EduSphere";

    public Task<AchievementOffering?> OfferingAsync(Guid offeringId, CancellationToken ct = default)
        => db.CourseOfferings.AsNoTracking().Where(o => o.Id == offeringId)
            .Select(o => new AchievementOffering(o.Id, o.Course.Code, o.Course.Title, o.Semester.Name, o.TenantId, o.Course.DepartmentId, o.FacultyUserId))
            .FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<Guid>> DepartmentsOfAsync(Guid userId, string role, CancellationToken ct = default)
    {
        if (role == "Admin")
            return await db.AdminDepartmentAssignments.AsNoTracking().Where(a => a.AdminUserId == userId && a.RemovedAt == null).Select(a => a.DepartmentId).ToListAsync(ct);
        if (role == "Faculty")
            return await db.FacultyDepartmentAssignments.AsNoTracking().Where(a => a.FacultyUserId == userId && a.RemovedAt == null).Select(a => a.DepartmentId).ToListAsync(ct);
        return [];
    }

    public async Task<IReadOnlyList<AchievementStudent>> RosterAsync(Guid offeringId, CancellationToken ct = default)
    {
        var rows = await (from e in db.Enrollments.AsNoTracking()
                          join p in db.StudentProfiles.AsNoTracking() on e.StudentProfileId equals p.Id
                          join u in db.Users.AsNoTracking() on p.UserId equals u.Id
                          where e.CourseOfferingId == offeringId && e.Status == EnrollmentStatus.Active
                          select new { u.Id, ProfileId = p.Id, Name = u.FullName ?? u.Username, p.RegistrationNumber }).ToListAsync(ct);
        return rows.OrderBy(r => r.Name).Select(r => new AchievementStudent(r.Id, r.ProfileId, r.Name, r.RegistrationNumber)).ToList();
    }

    public async Task<IReadOnlyList<AchievementStudent>> StudentsAsync(Guid? tenantId, string? search, int limit, CancellationToken ct = default)
    {
        var term = (search ?? "").Trim();
        var rows = await (from p in db.StudentProfiles.AsNoTracking()
                          join u in db.Users.AsNoTracking() on p.UserId equals u.Id
                          where u.IsActive && u.TenantId == tenantId
                                && (term == "" || (u.FullName ?? u.Username).Contains(term) || p.RegistrationNumber.Contains(term))
                          orderby u.FullName ?? u.Username
                          select new { u.Id, ProfileId = p.Id, Name = u.FullName ?? u.Username, p.RegistrationNumber }).Take(limit).ToListAsync(ct);
        return rows.Select(r => new AchievementStudent(r.Id, r.ProfileId, r.Name, r.RegistrationNumber)).ToList();
    }

    public async Task<Guid?> UserOfStudentAsync(Guid studentProfileId, CancellationToken ct = default)
        => await db.StudentProfiles.AsNoTracking().Where(s => s.Id == studentProfileId).Select(s => (Guid?)s.UserId).FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyDictionary<Guid, string>> NamesAsync(IReadOnlyCollection<Guid> userIds, CancellationToken ct = default)
    {
        var ids = userIds.ToList();
        return ids.Count == 0 ? new Dictionary<Guid, string>()
            : await db.Users.IgnoreQueryFilters().AsNoTracking().Where(u => ids.Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => u.FullName ?? u.Username, ct);
    }

    public async Task<IReadOnlyList<BadgeModuleDto>> ModulesAsync(Guid offeringId, CancellationToken ct = default)
        => await db.CourseContentModules.AsNoTracking().Where(m => m.OfferingId == offeringId).OrderBy(m => m.WeekNumber).ThenBy(m => m.CreatedAt)
            .Select(m => new BadgeModuleDto(m.Id, m.Title)).ToListAsync(ct);

    public async Task<IReadOnlyDictionary<Guid, string>> CourseNamesAsync(IReadOnlyCollection<Guid> offeringIds, CancellationToken ct = default)
    {
        var ids = offeringIds.ToList();
        return ids.Count == 0 ? new Dictionary<Guid, string>()
            : await db.CourseOfferings.AsNoTracking().Where(o => ids.Contains(o.Id)).Select(o => new { o.Id, Name = o.Course.Code + " — " + o.Course.Title })
                .ToDictionaryAsync(o => o.Id, o => o.Name, ct);
    }

    public async Task<IReadOnlyList<Badge>> BadgesAsync(Guid? tenantId, Guid? offeringId, CancellationToken ct = default)
        => await db.Badges.AsNoTracking()
            .Where(b => offeringId != null ? b.OfferingId == offeringId || (b.OfferingId == null && b.TenantId == tenantId && b.IsActive) : b.OfferingId == null && b.TenantId == tenantId)
            .OrderByDescending(b => b.IsActive).ThenBy(b => b.OfferingId == null).ThenBy(b => b.Name).ToListAsync(ct);

    public async Task<IReadOnlyList<Badge>> AutomaticBadgesAsync(Guid offeringId, CancellationToken ct = default)
        => await db.Badges.AsNoTracking().Where(b => b.OfferingId == offeringId && b.IsActive && b.Rule != BadgeRule.Manual).ToListAsync(ct);

    public Task<Badge?> BadgeAsync(Guid badgeId, CancellationToken ct = default) => db.Badges.FirstOrDefaultAsync(b => b.Id == badgeId, ct);

    public async Task<IReadOnlyDictionary<Guid, Badge>> BadgesByIdAsync(IReadOnlyCollection<Guid> badgeIds, CancellationToken ct = default)
    {
        var ids = badgeIds.ToList();
        return ids.Count == 0 ? new Dictionary<Guid, Badge>() : await db.Badges.AsNoTracking().Where(b => ids.Contains(b.Id)).ToDictionaryAsync(b => b.Id, ct);
    }

    public async Task<IReadOnlyDictionary<Guid, int>> AwardCountsAsync(IReadOnlyCollection<Guid> badgeIds, CancellationToken ct = default)
    {
        var ids = badgeIds.ToList();
        return ids.Count == 0 ? new Dictionary<Guid, int>()
            : await db.BadgeAwards.AsNoTracking().Where(a => ids.Contains(a.BadgeId) && a.RevokedAt == null).GroupBy(a => a.BadgeId)
                .Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(g => g.Key, g => g.Count, ct);
    }

    public async Task<IReadOnlyList<BadgeAward>> AwardsOfBadgeAsync(Guid badgeId, CancellationToken ct = default)
        => await db.BadgeAwards.AsNoTracking().Where(a => a.BadgeId == badgeId).ToListAsync(ct);

    public async Task<IReadOnlyList<BadgeAward>> AwardsOfUserAsync(Guid userId, CancellationToken ct = default)
        => await db.BadgeAwards.AsNoTracking().Where(a => a.UserId == userId).ToListAsync(ct);

    public Task<BadgeAward?> AwardAsync(Guid awardId, CancellationToken ct = default) => db.BadgeAwards.FirstOrDefaultAsync(a => a.Id == awardId, ct);

    public Task<BadgeAward?> AwardByCodeAsync(string code, CancellationToken ct = default)
        => db.BadgeAwards.AsNoTracking().FirstOrDefaultAsync(a => a.VerificationCode == code, ct);

    public async Task<IReadOnlyList<Portfolio>> PortfoliosOfAsync(Guid userId, CancellationToken ct = default)
        => await db.Portfolios.AsNoTracking().Where(p => p.OwnerUserId == userId).ToListAsync(ct);

    public Task<Portfolio?> PortfolioAsync(Guid portfolioId, CancellationToken ct = default) => db.Portfolios.FirstOrDefaultAsync(p => p.Id == portfolioId, ct);

    public Task<Portfolio?> PortfolioByCodeAsync(string code, CancellationToken ct = default)
        => db.Portfolios.AsNoTracking().FirstOrDefaultAsync(p => p.ShareCode == code, ct);

    public Task<List<PortfolioEntry>> EntriesAsync(Guid portfolioId, CancellationToken ct = default)
        => db.PortfolioEntries.Where(e => e.PortfolioId == portfolioId).ToListAsync(ct);

    public async Task<IReadOnlyDictionary<Guid, int>> EntryCountsAsync(IReadOnlyCollection<Guid> portfolioIds, CancellationToken ct = default)
    {
        var ids = portfolioIds.ToList();
        return ids.Count == 0 ? new Dictionary<Guid, int>()
            : await db.PortfolioEntries.AsNoTracking().Where(e => ids.Contains(e.PortfolioId)).GroupBy(e => e.PortfolioId)
                .Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(g => g.Key, g => g.Count, ct);
    }

    public Task<PortfolioEntry?> EntryAsync(Guid entryId, CancellationToken ct = default) => db.PortfolioEntries.FirstOrDefaultAsync(e => e.Id == entryId, ct);

    public async Task<IReadOnlyList<Portfolio>> SharedPortfoliosAsync(Guid? tenantId, bool everySchool, string? search, int limit, CancellationToken ct = default)
    {
        var term = (search ?? "").Trim();
        return await db.Portfolios.AsNoTracking()
            .Where(p => p.Visibility != PortfolioVisibility.Private && (everySchool || p.TenantId == tenantId)
                        && (term == "" || p.Title.Contains(term) || db.Users.Any(u => u.Id == p.OwnerUserId && (u.FullName ?? u.Username).Contains(term))))
            .OrderByDescending(p => p.UpdatedAt ?? p.CreatedAt).Take(limit).ToListAsync(ct);
    }

    // The filters come before the DTO is made: the database cannot sort or filter by the properties of a record's constructor.
    private IQueryable<PortfolioWorkDto> Work(Guid? userId, List<Guid>? submissionIds)
        => from s in db.AssignmentSubmissions.AsNoTracking()
           join p in db.StudentProfiles.AsNoTracking() on s.StudentProfileId equals p.Id
           join a in db.Assignments.AsNoTracking() on s.AssignmentId equals a.Id
           join o in db.CourseOfferings.AsNoTracking() on a.CourseOfferingId equals o.Id
           where (userId == null || p.UserId == userId) && (submissionIds == null || submissionIds.Contains(s.Id))
           orderby s.SubmittedAt descending
           select new PortfolioWorkDto(s.Id, p.UserId, a.Title, o.Course.Code + " — " + o.Course.Title, s.SubmittedAt, s.TextContent, s.FileUrl, s.MarksAwarded, a.MaxMarks);

    public async Task<IReadOnlyList<PortfolioWorkDto>> WorkOfAsync(Guid userId, CancellationToken ct = default)
        => await Work(userId, null).Take(200).ToListAsync(ct);

    public async Task<IReadOnlyDictionary<Guid, PortfolioWorkDto>> WorkAsync(IReadOnlyCollection<Guid> submissionIds, CancellationToken ct = default)
    {
        var ids = submissionIds.ToList();
        return ids.Count == 0 ? new Dictionary<Guid, PortfolioWorkDto>() : await Work(null, ids).ToDictionaryAsync(w => w.SubmissionId, ct);
    }

    public async Task<IReadOnlyDictionary<Guid, EditorImage>> FilesAsync(IReadOnlyCollection<Guid> fileIds, CancellationToken ct = default)
    {
        var ids = fileIds.ToList();
        return ids.Count == 0 ? new Dictionary<Guid, EditorImage>() : await db.EditorImages.AsNoTracking().Where(i => ids.Contains(i.Id)).ToDictionaryAsync(i => i.Id, ct);
    }

    public void Add(Badge badge) => db.Badges.Add(badge);
    public void Add(BadgeAward award) => db.BadgeAwards.Add(award);
    public void Add(Portfolio portfolio) => db.Portfolios.Add(portfolio);
    public void Add(PortfolioEntry entry) => db.PortfolioEntries.Add(entry);
    public void Remove(Portfolio portfolio) => db.Portfolios.Remove(portfolio);
    public void Remove(PortfolioEntry entry) => db.PortfolioEntries.Remove(entry);
    public Task SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}
