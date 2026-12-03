using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Tabsan.EduSphere.Application.Community;
using Tabsan.EduSphere.Domain.Academic;
using Tabsan.EduSphere.Domain.Community;
using Tabsan.EduSphere.Infrastructure.Persistence;

namespace Tabsan.EduSphere.Infrastructure.Community;

/// <summary>Bookings in the database (see <see cref="BookingService"/>).</summary>
public sealed class BookingStore(ApplicationDbContext db) : IBookingStore
{
    private static IQueryable<BookingCourse> Project(IQueryable<CourseOffering> q)
        => q.Select(o => new BookingCourse(o.Id, o.Course.Code + " — " + o.Course.Title, o.TenantId, o.Course.DepartmentId, o.FacultyUserId));

    public Task<BookingCourse?> CourseAsync(Guid offeringId, CancellationToken ct = default)
        => Project(db.CourseOfferings.AsNoTracking().Where(o => o.Id == offeringId)).FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyDictionary<Guid, BookingCourse>> CoursesAsync(IReadOnlyCollection<Guid> offeringIds, CancellationToken ct = default)
    {
        var ids = offeringIds.ToList();
        if (ids.Count == 0) return new Dictionary<Guid, BookingCourse>();
        return (await Project(db.CourseOfferings.AsNoTracking().Where(o => ids.Contains(o.Id))).ToListAsync(ct)).ToDictionary(c => c.OfferingId);
    }

    public async Task<IReadOnlyList<Guid>> DepartmentsOfAsync(Guid userId, string role, CancellationToken ct = default)
    {
        if (role == "Admin")
            return await db.AdminDepartmentAssignments.AsNoTracking().Where(a => a.AdminUserId == userId && a.RemovedAt == null).Select(a => a.DepartmentId).ToListAsync(ct);
        if (role == "Faculty")
            return await db.FacultyDepartmentAssignments.AsNoTracking().Where(a => a.FacultyUserId == userId && a.RemovedAt == null).Select(a => a.DepartmentId).ToListAsync(ct);
        return [];
    }

    public async Task<IReadOnlyList<BookingChild>> StudentsForAsync(Guid userId, string role, CancellationToken ct = default)
    {
        if (role == "Student")
            return await (from p in db.StudentProfiles.AsNoTracking()
                          where p.UserId == userId
                          join u in db.Users.AsNoTracking() on p.UserId equals u.Id
                          select new BookingChild(p.Id, u.Id, u.FullName ?? u.Username)).ToListAsync(ct);
        if (role == "Parent")
            return (await (from l in db.ParentStudentLinks.AsNoTracking()
                           where l.ParentUserId == userId && l.IsActive
                           join p in db.StudentProfiles.AsNoTracking() on l.StudentProfileId equals p.Id
                           join u in db.Users.IgnoreQueryFilters().AsNoTracking() on p.UserId equals u.Id
                           select new BookingChild(p.Id, u.Id, u.FullName ?? u.Username)).ToListAsync(ct)).DistinctBy(c => c.StudentProfileId).ToList();
        return [];
    }

    public async Task<IReadOnlyDictionary<Guid, IReadOnlySet<Guid>>> EnrolmentsAsync(IReadOnlyCollection<Guid> studentProfileIds, CancellationToken ct = default)
    {
        var ids = studentProfileIds.ToList();
        if (ids.Count == 0) return new Dictionary<Guid, IReadOnlySet<Guid>>();
        var rows = await db.Enrollments.AsNoTracking().Where(e => ids.Contains(e.StudentProfileId) && e.Status == EnrollmentStatus.Active)
            .Select(e => new { e.StudentProfileId, e.CourseOfferingId }).ToListAsync(ct);
        return rows.GroupBy(r => r.StudentProfileId).ToDictionary(g => g.Key, g => (IReadOnlySet<Guid>)g.Select(r => r.CourseOfferingId).ToHashSet());
    }

    public async Task<IReadOnlyList<Guid>> ParentsOfAsync(Guid studentProfileId, CancellationToken ct = default)
        => await db.ParentStudentLinks.AsNoTracking().Where(l => l.StudentProfileId == studentProfileId && l.IsActive).Select(l => l.ParentUserId).Distinct().ToListAsync(ct);

    public Task<Guid?> UserOfStudentAsync(Guid studentProfileId, CancellationToken ct = default)
        => db.StudentProfiles.AsNoTracking().Where(p => p.Id == studentProfileId).Select(p => (Guid?)p.UserId).FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<BookingSchedule>> SchedulesAsync(IReadOnlyCollection<Guid> offeringIds, CancellationToken ct = default)
    {
        var ids = offeringIds.ToList();
        return ids.Count == 0 ? [] : await db.BookingSchedules.AsNoTracking().Where(s => ids.Contains(s.OfferingId)).ToListAsync(ct);
    }

    public Task<BookingSchedule?> ScheduleAsync(Guid id, CancellationToken ct = default) => db.BookingSchedules.FirstOrDefaultAsync(s => s.Id == id, ct);

    public Task<List<BookingSlot>> SlotsAsync(IReadOnlyCollection<Guid> scheduleIds, CancellationToken ct = default)
    {
        var ids = scheduleIds.ToList();
        return ids.Count == 0 ? Task.FromResult(new List<BookingSlot>()) : db.BookingSlots.Where(s => ids.Contains(s.ScheduleId)).ToListAsync(ct);
    }

    public Task<BookingSlot?> SlotAsync(Guid id, CancellationToken ct = default) => db.BookingSlots.FirstOrDefaultAsync(s => s.Id == id, ct);

    public Task<List<SlotBooking>> ActiveBookingsAsync(IReadOnlyCollection<Guid> scheduleIds, CancellationToken ct = default)
    {
        var ids = scheduleIds.ToList();
        return ids.Count == 0 ? Task.FromResult(new List<SlotBooking>()) : db.SlotBookings.Where(b => ids.Contains(b.ScheduleId) && b.CancelledAt == null).ToListAsync(ct);
    }

    public Task<SlotBooking?> BookingAsync(Guid id, CancellationToken ct = default) => db.SlotBookings.FirstOrDefaultAsync(b => b.Id == id, ct);

    public async Task<IReadOnlyList<SlotBooking>> UpcomingForStudentsAsync(IReadOnlyCollection<Guid> studentProfileIds, DateTime after, CancellationToken ct = default)
    {
        var ids = studentProfileIds.ToList();
        if (ids.Count == 0) return [];
        return await (from b in db.SlotBookings
                      where ids.Contains(b.StudentProfileId) && b.CancelledAt == null
                      join s in db.BookingSlots on b.SlotId equals s.Id
                      where s.EndsAt > after
                      select b).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<SlotBooking>> ToRemindAsync(DateTime after, DateTime until, CancellationToken ct = default)
        => await (from b in db.SlotBookings
                  where b.CancelledAt == null && b.RemindedAt == null
                  join s in db.BookingSlots on b.SlotId equals s.Id
                  where s.StartsAt > after && s.StartsAt <= until
                  select b).Take(200).ToListAsync(ct);

    public async Task<IReadOnlyDictionary<Guid, string>> NamesAsync(IReadOnlyCollection<Guid> userIds, CancellationToken ct = default)
    {
        var ids = userIds.ToList();
        if (ids.Count == 0) return new Dictionary<Guid, string>();
        var rows = await db.Users.IgnoreQueryFilters().AsNoTracking().Where(u => ids.Contains(u.Id)).Select(u => new { u.Id, Name = u.FullName ?? u.Username }).ToListAsync(ct);
        return rows.ToDictionary(r => r.Id, r => r.Name);
    }

    public async Task<IReadOnlyDictionary<Guid, string>> StudentNamesAsync(IReadOnlyCollection<Guid> studentProfileIds, CancellationToken ct = default)
    {
        var ids = studentProfileIds.ToList();
        if (ids.Count == 0) return new Dictionary<Guid, string>();
        var rows = await (from p in db.StudentProfiles.AsNoTracking()
                          where ids.Contains(p.Id)
                          join u in db.Users.IgnoreQueryFilters().AsNoTracking() on p.UserId equals u.Id
                          select new { p.Id, Name = u.FullName ?? u.Username }).ToListAsync(ct);
        return rows.ToDictionary(r => r.Id, r => r.Name);
    }

    public void Add(object entity) => db.Add(entity);
    public void Remove(object entity) => db.Remove(entity);
    public Task SaveAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);

    public async Task<bool> TrySaveBookingAsync(CancellationToken ct = default)
    {
        try
        {
            await db.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            // Someone booked the same time a moment earlier: forget this attempt.
            foreach (var entry in db.ChangeTracker.Entries<SlotBooking>().Where(e => e.State is EntityState.Added or EntityState.Modified).ToList())
                entry.State = entry.State == EntityState.Added ? EntityState.Detached : EntityState.Unchanged;
            return false;
        }
    }
}
