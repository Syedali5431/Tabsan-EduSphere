using Microsoft.EntityFrameworkCore;
using Tabsan.EduSphere.Application.Facilities;
using Tabsan.EduSphere.Domain.Facilities;
using Tabsan.EduSphere.Infrastructure.Persistence;

namespace Tabsan.EduSphere.Infrastructure.Facilities;

/// <summary>Plan M19.10: rooms, equipment and their bookings in the database (see <see cref="FacilityService"/>).</summary>
public sealed class FacilityStore(ApplicationDbContext db) : IFacilityStore
{
    public Task<List<BookableResource>> ResourcesAsync(Guid? tenantId, CancellationToken ct = default)
        => db.BookableResources.Where(r => tenantId == null || r.TenantId == tenantId).OrderBy(r => r.Kind).ThenBy(r => r.Name).Take(5000).ToListAsync(ct);

    public Task<BookableResource?> ResourceAsync(Guid id, CancellationToken ct = default) => db.BookableResources.FirstOrDefaultAsync(r => r.Id == id, ct);

    public async Task<IReadOnlyList<TimetableRoomDto>> TimetableRoomsAsync(Guid? tenantId, CancellationToken ct = default)
    {
        var rooms = await (from r in db.Rooms.AsNoTracking()
                  join b in db.Buildings.AsNoTracking() on r.BuildingId equals b.Id
                  join c in db.Campuses.AsNoTracking() on (r.CampusId ?? b.CampusId) equals (Guid?)c.Id into campuses
                  from c in campuses.DefaultIfEmpty()
                  where r.IsActive && b.IsActive && (tenantId == null || (r.TenantId ?? b.TenantId) == tenantId)
                  orderby c.Name, b.Name, r.Number
                  select new { r.Id, r.Number, r.BuildingId, Building = b.Name, r.Capacity, CampusId = r.CampusId ?? b.CampusId, Campus = c == null ? null : c.Name }).ToListAsync(ct);
        // The building is named where the campus has more than one.
        var several = rooms.GroupBy(r => r.CampusId).Where(g => g.Select(r => r.BuildingId).Distinct().Count() > 1).Select(g => g.Key).ToHashSet();
        return rooms.Select(r => new TimetableRoomDto(r.Id, several.Contains(r.CampusId) ? $"{r.Number} ({r.Building})" : r.Number, r.Capacity, r.CampusId, r.Campus)).ToList();
    }

    public async Task<IReadOnlyList<FacilityCampusDto>> CampusesAsync(Guid? tenantId, CancellationToken ct = default)
        => await db.Campuses.AsNoTracking().Where(c => c.IsActive && (tenantId == null || c.TenantId == tenantId)).OrderBy(c => c.Name)
            .Select(c => new FacilityCampusDto(c.Id, c.Name)).ToListAsync(ct);

    public async Task<IReadOnlyDictionary<Guid, int?>> SeatsAsync(IReadOnlyCollection<Guid> roomIds, CancellationToken ct = default)
    {
        var ids = roomIds.ToList();
        return ids.Count == 0 ? new Dictionary<Guid, int?>() : await db.Rooms.IgnoreQueryFilters().AsNoTracking().Where(r => ids.Contains(r.Id)).ToDictionaryAsync(r => r.Id, r => r.Capacity, ct);
    }

    public async Task<IReadOnlyList<RoomLesson>> LessonsAsync(IReadOnlyCollection<Guid> roomIds, CancellationToken ct = default)
    {
        var ids = roomIds.ToList();
        var rows = await db.TimetableEntries.AsNoTracking()
            .Where(e => e.RoomId != null && ids.Contains(e.RoomId.Value) && e.Timetable.IsPublished && !e.Timetable.Semester.IsClosed)
            .Select(e => new
            {
                Room = e.RoomId!.Value, e.DayOfWeek, e.StartTime, e.EndTime, e.SubjectName, e.FacultyName, Effective = e.Timetable.EffectiveDate,
                e.Timetable.Semester.StartDate, e.Timetable.Semester.EndDate
            }).ToListAsync(ct);
        return rows.Select(r => new RoomLesson(r.Room, r.DayOfWeek, r.StartTime, r.EndTime, r.SubjectName, r.FacultyName,
            DateOnly.FromDateTime(r.Effective > r.StartDate ? r.Effective : r.StartDate), DateOnly.FromDateTime(r.EndDate))).ToList();
    }

    public async Task<List<ResourceBooking>> HeldAsync(IReadOnlyCollection<Guid> resourceIds, DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        var ids = resourceIds.ToList();
        return ids.Count == 0 ? [] : await db.ResourceBookings
            .Where(b => ids.Contains(b.ResourceId) && b.Date >= from && b.Date <= to && (b.Status == ResourceBookingStatus.Requested || b.Status == ResourceBookingStatus.Booked))
            .OrderBy(b => b.Date).ThenBy(b => b.StartTime).ToListAsync(ct);
    }

    public Task<ResourceBooking?> BookingAsync(Guid id, CancellationToken ct = default) => db.ResourceBookings.FirstOrDefaultAsync(b => b.Id == id, ct);

    public Task<List<ResourceBooking>> SeriesAsync(Guid seriesId, CancellationToken ct = default)
        => db.ResourceBookings.Where(b => b.SeriesId == seriesId).OrderBy(b => b.Date).ToListAsync(ct);

    public Task<List<ResourceBooking>> OfUserAsync(Guid userId, DateOnly from, CancellationToken ct = default)
        => db.ResourceBookings.AsNoTracking().Where(b => b.ByUserId == userId && b.Date >= from).OrderBy(b => b.Date).ThenBy(b => b.StartTime).Take(300).ToListAsync(ct);

    public async Task<List<ResourceBooking>> WaitingAsync(IReadOnlyCollection<Guid> resourceIds, DateOnly from, CancellationToken ct = default)
    {
        var ids = resourceIds.ToList();
        return await db.ResourceBookings.AsNoTracking().Where(b => ids.Contains(b.ResourceId) && b.Date >= from && b.Status == ResourceBookingStatus.Requested)
            .OrderBy(b => b.Date).ThenBy(b => b.StartTime).Take(300).ToListAsync(ct);
    }

    public async Task<IReadOnlyDictionary<Guid, string>> NamesAsync(IReadOnlyCollection<Guid> userIds, CancellationToken ct = default)
    {
        var ids = userIds.ToList();
        return ids.Count == 0 ? new Dictionary<Guid, string>() : await db.Users.IgnoreQueryFilters().AsNoTracking().Where(u => ids.Contains(u.Id))
            .Select(u => new { u.Id, Name = u.FullName ?? u.Username }).ToDictionaryAsync(u => u.Id, u => u.Name, ct);
    }

    public async Task<IReadOnlyList<Guid>> AdminsAsync(Guid? tenantId, Guid? campusId, CancellationToken ct = default)
    {
        if (tenantId is null) return [];
        var admins = await db.Users.AsNoTracking().Where(u => u.IsActive && u.Role.Name == "Admin" && u.TenantId == tenantId)
            .Select(u => new { u.Id, u.CampusId, Campuses = db.AdminDepartmentAssignments.Where(a => a.AdminUserId == u.Id && a.RemovedAt == null).Join(db.Departments, a => a.DepartmentId, d => d.Id, (a, d) => d.CampusId).ToList() })
            .ToListAsync(ct);
        // As CommunityStore.MemberAsync: an admin looks after the campuses of their departments, else their own.
        return admins.Where(a => campusId is null || a.Campuses.Contains(campusId) || (a.Campuses.All(c => c is null) && (a.CampusId is null || a.CampusId == campusId))).Select(a => a.Id).ToList();
    }

    public void Add(object entity) => db.Add(entity);
    public void Remove(object entity) => db.Remove(entity);
    public Task SaveAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);

    public Task<T> AloneAsync<T>(Guid resourceId, Func<Task<T>> action, CancellationToken ct = default)
        => db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            db.ChangeTracker.Clear(); // a retry starts again
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            // Holds the resource's row until the booking is saved: a second booking of it waits here.
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE bookable_resources SET UpdatedAt = UpdatedAt WHERE Id = {resourceId}", ct);
            var result = await action();
            await tx.CommitAsync(ct);
            return result;
        });
}
