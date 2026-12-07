using Microsoft.EntityFrameworkCore;
using Tabsan.EduSphere.Application.AiTools;
using Tabsan.EduSphere.Domain.Academic;
using Tabsan.EduSphere.Domain.AiChat;
using Tabsan.EduSphere.Domain.Lms;
using Tabsan.EduSphere.Domain.Quizzes;
using Tabsan.EduSphere.Infrastructure.Persistence;

namespace Tabsan.EduSphere.Infrastructure.AiTools;

/// <summary>Plan M19.8: AI rules and the AI use log in the database (see <see cref="AiGovernanceService"/>).</summary>
public sealed class AiGovernanceStore(ApplicationDbContext db) : IAiGovernanceStore
{
    /// <summary>As the quiz pages: answers a few seconds after the deadline are still taken.</summary>
    private static readonly TimeSpan Grace = TimeSpan.FromSeconds(30);

    public async Task<AiPlace?> PlaceAsync(string kind, Guid id, CancellationToken ct = default)
    {
        switch (kind.ToLowerInvariant())
        {
            case "course":
                return await db.CourseOfferings.AsNoTracking().Where(o => o.Id == id).Select(o => new AiPlace(AiPlaceKind.Course, o.Id, o.Id, o.Course.Title)).FirstOrDefaultAsync(ct);
            case "assignment":
                return await db.Assignments.AsNoTracking().Where(a => a.Id == id).Select(a => new AiPlace(AiPlaceKind.Assignment, a.Id, a.CourseOfferingId, a.Title)).FirstOrDefaultAsync(ct);
            case "quiz":
                return await db.Quizzes.AsNoTracking().Where(q => q.Id == id).Select(q => new AiPlace(AiPlaceKind.Quiz, q.Id, q.CourseOfferingId, q.Title)).FirstOrDefaultAsync(ct);
            case "activity":
                return await db.CourseActivities.AsNoTracking().Where(a => a.Id == id).Select(a => new AiPlace(AiPlaceKind.Activity, a.Id, a.OfferingId, a.Title)).FirstOrDefaultAsync(ct);
            case "quizattempt":
                var quizId = await db.QuizAttempts.AsNoTracking().Where(a => a.Id == id).Select(a => (Guid?)a.QuizId).FirstOrDefaultAsync(ct);
                return quizId is { } quiz ? await PlaceAsync("quiz", quiz, ct) : null;
            case "moduleitem":
                var item = await db.ModuleItems.AsNoTracking().Where(i => i.Id == id).Select(i => new { i.ItemType, i.TargetId, i.OfferingId }).FirstOrDefaultAsync(ct);
                if (item is null) return null;
                var target = item.ItemType switch { ModuleItemType.Assignment => "assignment", ModuleItemType.Quiz => "quiz", ModuleItemType.Activity => "activity", _ => null };
                return (target is not null && item.TargetId is { } t ? await PlaceAsync(target, t, ct) : null) ?? await PlaceAsync("course", item.OfferingId, ct);
            default:
                return null;
        }
    }

    public async Task<IReadOnlyList<AiPlace>> ItemsAsync(Guid offeringId, CancellationToken ct = default)
    {
        var items = new List<AiPlace>();
        items.AddRange(await db.Assignments.AsNoTracking().Where(a => a.CourseOfferingId == offeringId).OrderBy(a => a.Title)
            .Select(a => new AiPlace(AiPlaceKind.Assignment, a.Id, offeringId, a.Title)).ToListAsync(ct));
        items.AddRange(await db.Quizzes.AsNoTracking().Where(q => q.CourseOfferingId == offeringId).OrderBy(q => q.Title)
            .Select(q => new AiPlace(AiPlaceKind.Quiz, q.Id, offeringId, q.Title)).ToListAsync(ct));
        items.AddRange(await db.CourseActivities.AsNoTracking().Where(a => a.OfferingId == offeringId).OrderBy(a => a.Title)
            .Select(a => new AiPlace(AiPlaceKind.Activity, a.Id, offeringId, a.Title)).ToListAsync(ct));
        return items;
    }

    public Task<List<AiRule>> RulesAsync(IReadOnlyCollection<Guid> offeringIds, CancellationToken ct = default)
    {
        var ids = offeringIds.ToList();
        return db.AiRules.Where(r => ids.Contains(r.CourseOfferingId)).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<AiPlace>> OpenQuizzesAsync(Guid studentProfileId, DateTime now, CancellationToken ct = default)
    {
        var until = now - Grace;
        return await db.QuizAttempts.AsNoTracking()
            .Where(a => a.StudentProfileId == studentProfileId && a.Status == AttemptStatus.InProgress && (a.DeadlineAt == null || a.DeadlineAt >= until)
                        && db.Enrollments.Any(e => e.CourseOfferingId == a.Quiz.CourseOfferingId && e.StudentProfileId == studentProfileId && e.Status == EnrollmentStatus.Active))
            .Select(a => new AiPlace(AiPlaceKind.Quiz, a.QuizId, a.Quiz.CourseOfferingId, a.Quiz.Title))
            .ToListAsync(ct);
    }

    public async Task<AiPerson> PersonAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await db.Users.IgnoreQueryFilters().AsNoTracking().Where(u => u.Id == userId).Select(u => new { u.TenantId, u.DepartmentId }).FirstOrDefaultAsync(ct);
        var department = await db.StudentProfiles.AsNoTracking().Where(p => p.UserId == userId).Select(p => (Guid?)p.DepartmentId).FirstOrDefaultAsync(ct)
            ?? user?.DepartmentId
            ?? await db.FacultyDepartmentAssignments.AsNoTracking().Where(a => a.FacultyUserId == userId && a.RemovedAt == null).Select(a => (Guid?)a.DepartmentId).FirstOrDefaultAsync(ct);
        return new AiPerson(user?.TenantId, department);
    }

    private IQueryable<AiUse> Filtered(AiUseFilter f)
    {
        var q = db.AiUses.AsNoTracking().Where(u => u.At >= f.Since);
        if (f.TenantId is { } tenant) q = q.Where(u => u.TenantId == tenant);
        if (f.DepartmentIds is { } departments)
        {
            var ids = departments.ToList();
            q = q.Where(u => u.DepartmentId == null || ids.Contains(u.DepartmentId.Value));
        }
        if (f.OfferingId is { } offering) q = q.Where(u => u.CourseOfferingId == offering);
        if (f.StudentsOrUserId is { } self) q = q.Where(u => u.Role == "Student" || u.UserId == self);
        if (f.Feature is { } feature) q = q.Where(u => u.Feature == feature);
        if (f.Outcome is { } outcome) q = q.Where(u => u.Outcome == outcome);
        return q;
    }

    public async Task<AiUseTotals> TotalsAsync(AiUseFilter filter, CancellationToken ct = default)
    {
        var q = Filtered(filter);
        var by = await q.GroupBy(u => u.Outcome).Select(g => new { g.Key, N = g.Count(), Tokens = g.Sum(u => (long)u.Tokens) }).ToListAsync(ct);
        int Of(AiOutcome o) => by.FirstOrDefault(x => x.Key == o)?.N ?? 0;
        return new AiUseTotals(by.Sum(x => x.N), Of(AiOutcome.Answered), Of(AiOutcome.Refused), Of(AiOutcome.Failed),
            await q.Select(u => u.UserId).Distinct().CountAsync(ct), by.Sum(x => x.Tokens));
    }

    public async Task<IReadOnlyList<AiUseRowDto>> UsesAsync(AiUseFilter filter, int skip, int take, CancellationToken ct = default)
    {
        var uses = await Filtered(filter).OrderByDescending(u => u.At).ThenBy(u => u.Id).Skip(skip).Take(take).ToListAsync(ct);
        if (uses.Count == 0) return [];
        var userIds = uses.Select(u => u.UserId).Distinct().ToList();
        var names = await db.Users.IgnoreQueryFilters().AsNoTracking().Where(u => userIds.Contains(u.Id))
            .Select(u => new { u.Id, Name = u.FullName ?? u.Username }).ToDictionaryAsync(u => u.Id, u => u.Name, ct);
        var offeringIds = uses.Select(u => u.CourseOfferingId).OfType<Guid>().Distinct().ToList();
        var courses = await db.CourseOfferings.IgnoreQueryFilters().AsNoTracking().Where(o => offeringIds.Contains(o.Id))
            .Select(o => new { o.Id, Name = o.Course.Code + " — " + o.Course.Title }).ToDictionaryAsync(o => o.Id, o => o.Name, ct);
        List<Guid> Of(AiPlaceKind kind) => uses.Where(u => u.Kind == kind).Select(u => u.TargetId).OfType<Guid>().Distinct().ToList();
        var titles = new Dictionary<Guid, string>();
        var assignments = Of(AiPlaceKind.Assignment);
        foreach (var x in await db.Assignments.IgnoreQueryFilters().AsNoTracking().Where(a => assignments.Contains(a.Id)).Select(a => new { a.Id, a.Title }).ToListAsync(ct)) titles[x.Id] = x.Title;
        var quizzes = Of(AiPlaceKind.Quiz);
        foreach (var x in await db.Quizzes.IgnoreQueryFilters().AsNoTracking().Where(a => quizzes.Contains(a.Id)).Select(a => new { a.Id, a.Title }).ToListAsync(ct)) titles[x.Id] = x.Title;
        var activities = Of(AiPlaceKind.Activity);
        foreach (var x in await db.CourseActivities.IgnoreQueryFilters().AsNoTracking().Where(a => activities.Contains(a.Id)).Select(a => new { a.Id, a.Title }).ToListAsync(ct)) titles[x.Id] = x.Title;
        return uses.Select(u => new AiUseRowDto(u.At, names.GetValueOrDefault(u.UserId) ?? "", u.Role, u.Feature.ToString(), u.Outcome.ToString(),
            u.CourseOfferingId is { } o ? courses.GetValueOrDefault(o) : null,
            u.Kind is not null and not AiPlaceKind.Course && u.TargetId is { } t ? titles.GetValueOrDefault(t) : null,
            u.Kind?.ToString(), u.Tokens)).ToList();
    }

    public void Add(AiRule rule) => db.AiRules.Add(rule);
    public void Add(AiUse use) => db.AiUses.Add(use);
    public void Remove(AiRule rule) => db.AiRules.Remove(rule);
    public Task SaveAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}
