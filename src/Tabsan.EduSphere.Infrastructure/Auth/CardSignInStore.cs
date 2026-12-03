using Microsoft.EntityFrameworkCore;
using Tabsan.EduSphere.Application.Auth;
using Tabsan.EduSphere.Domain.Academic;
using Tabsan.EduSphere.Domain.Identity;
using Tabsan.EduSphere.Infrastructure.Persistence;

namespace Tabsan.EduSphere.Infrastructure.Auth;

/// <summary>Plan M19.14: sign-in cards in the database (see <see cref="CardSignInService"/>).</summary>
public sealed class CardSignInStore(ApplicationDbContext db) : ICardSignInStore
{
    public async Task<IReadOnlyList<CardOffering>> OfferingsAsync(Guid? teacherUserId, IReadOnlyCollection<Guid>? departmentIds, CancellationToken ct = default)
    {
        var q = db.CourseOfferings.AsNoTracking().Where(o => o.IsOpen || !o.Semester.IsClosed);
        if (teacherUserId is { } t) q = q.Where(o => o.FacultyUserId == t);
        if (departmentIds is not null)
        {
            var ids = departmentIds.ToList();
            q = q.Where(o => ids.Contains(o.Course.DepartmentId));
        }
        return await Offerings(q.OrderBy(o => o.Semester.Name).ThenBy(o => o.Course.Code)).Take(2000).ToListAsync(ct);
    }

    public Task<CardOffering?> OfferingAsync(Guid id, CancellationToken ct = default) => Offerings(db.CourseOfferings.AsNoTracking().Where(o => o.Id == id)).FirstOrDefaultAsync(ct);

    private static IQueryable<CardOffering> Offerings(IQueryable<CourseOffering> q)
        => q.Select(o => new CardOffering(o.Id, o.Course.Code + " — " + o.Course.Title, o.FacultyUserId, o.Course.DepartmentId, o.TenantId));

    public async Task<IReadOnlyList<CardPerson>> StudentsAsync(IReadOnlyCollection<Guid> offeringIds, CancellationToken ct = default)
    {
        var ids = offeringIds.ToList();
        return ids.Count == 0 ? [] : await (from e in db.Enrollments.AsNoTracking()
                                            join p in db.StudentProfiles.AsNoTracking() on e.StudentProfileId equals p.Id
                                            join u in db.Users.AsNoTracking() on p.UserId equals u.Id
                                            where ids.Contains(e.CourseOfferingId) && e.Status == EnrollmentStatus.Active && u.IsActive && u.Role.Name == "Student"
                                            select new CardPerson(e.CourseOfferingId, p.Id, u.Id, u.FullName ?? u.Username, p.RegistrationNumber, u.MfaIsEnabled)).Distinct().ToListAsync(ct);
    }

    public async Task<List<SignInCard>> CardsAsync(IReadOnlyCollection<Guid> userIds, CancellationToken ct = default)
    {
        var ids = userIds.ToList();
        return ids.Count == 0 ? [] : await db.SignInCards.Where(c => ids.Contains(c.UserId) && !c.OneTime && c.RevokedAt == null).ToListAsync(ct);
    }

    public Task<List<SignInCard>> OneTimeAsync(Guid userId, CancellationToken ct = default)
        => db.SignInCards.Where(c => c.UserId == userId && c.OneTime && c.RevokedAt == null && c.TimesUsed == 0).ToListAsync(ct);

    public Task<SignInCard?> ByHashAsync(string codeHash, CancellationToken ct = default) => db.SignInCards.FirstOrDefaultAsync(c => c.CodeHash == codeHash, ct);

    public async Task<List<CardSignInWindow>> WindowsAsync(IReadOnlyCollection<Guid> offeringIds, CancellationToken ct = default)
    {
        var ids = offeringIds.ToList();
        return ids.Count == 0 ? [] : await db.CardSignInWindows.Where(w => ids.Contains(w.CourseOfferingId)).ToListAsync(ct);
    }

    public Task<bool> OpenForAsync(Guid userId, DateTime now, CancellationToken ct = default)
        => (from e in db.Enrollments.AsNoTracking()
            join p in db.StudentProfiles.AsNoTracking() on e.StudentProfileId equals p.Id
            join w in db.CardSignInWindows.AsNoTracking() on e.CourseOfferingId equals w.CourseOfferingId
            where p.UserId == userId && e.Status == EnrollmentStatus.Active && w.OpenUntil > now
            select w.Id).AnyAsync(ct);

    public async Task<IReadOnlyList<Guid>> ParentsAsync(Guid studentProfileId, CancellationToken ct = default)
        => await db.ParentStudentLinks.AsNoTracking().Where(l => l.StudentProfileId == studentProfileId && l.IsActive).Select(l => l.ParentUserId).Distinct().ToListAsync(ct);

    public void Add(object entity) => db.Add(entity);
    public Task SaveAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}
