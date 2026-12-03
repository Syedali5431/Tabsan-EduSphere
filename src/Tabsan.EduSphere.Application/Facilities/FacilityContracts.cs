using Tabsan.EduSphere.Domain.Facilities;

namespace Tabsan.EduSphere.Application.Facilities;

// ── What people send ─────────────────────────────────────────────────────────

/// <param name="Kind">"Room" or "Equipment" (kept from when it was added).</param>
/// <param name="RoomId">One of the timetable's rooms; null for a place that is not in the timetable.</param>
public sealed record SaveResourceRequest(string? Kind, Guid? RoomId, Guid? CampusId, string? Name, string? Details, int Quantity, bool NeedsApproval, bool IsActive = true);

/// <summary>Adds every room of the timetable that cannot be booked yet.</summary>
public sealed record AddTimetableRoomsRequest(Guid? CampusId, bool NeedsApproval);

/// <param name="RepeatUntil">Also every week on the same day until then.</param>
/// <param name="SkipTaken">With <paramref name="RepeatUntil"/>: leave out the weeks in which it is taken, instead of refusing.</param>
public sealed record BookResourceRequest(Guid ResourceId, DateOnly Date, TimeOnly Start, TimeOnly End, int Quantity, string? Purpose, DateOnly? RepeatUntil = null, bool SkipTaken = false);

public sealed record DecideResourceBookingRequest(bool Approve, string? Note);
/// <param name="Following">Also the later bookings made together with it.</param>
public sealed record CancelResourceBookingRequest(string? Note, bool Following);

// ── What they get ────────────────────────────────────────────────────────────

public sealed record ResourceDto(Guid Id, string Kind, string Name, string? Details, int Quantity, int? Seats, bool NeedsApproval, bool IsActive, Guid? CampusId, string? Campus,
    Guid? RoomId, bool CanManage);

/// <summary>What is on in a room, or who has equipment: a lesson of the timetable or a booking.</summary>
/// <param name="Kind">"Lesson" or "Booking".</param>
/// <param name="Waiting">A booking that waits for approval (the time is held).</param>
public sealed record ResourceUseDto(string Kind, TimeOnly Start, TimeOnly End, string Title, string? Who, int Quantity, bool Waiting, Guid? BookingId, bool Mine);

public sealed record ResourceDayDto(ResourceDto Resource, IReadOnlyList<ResourceUseDto> Uses);

public sealed record FacilityDayDto(DateOnly Date, IReadOnlyList<ResourceDayDto> Resources, bool CanManage);

public sealed record ResourceBookingDto(Guid Id, Guid ResourceId, string Resource, string Kind, DateOnly Date, TimeOnly Start, TimeOnly End, int Quantity, string Purpose,
    string Status, string By, bool Mine, string? DecisionNote, bool Repeats, bool CanCancel);

/// <param name="Skipped">The weeks left out because it was taken.</param>
public sealed record BookedDto(IReadOnlyList<ResourceBookingDto> Bookings, IReadOnlyList<DateOnly> Skipped);

public sealed record FacilityCampusDto(Guid Id, string Name);
/// <summary>A room of the timetable that cannot be booked yet.</summary>
public sealed record TimetableRoomDto(Guid RoomId, string Name, int? Seats, Guid? CampusId, string? Campus);
public sealed record FacilityManageDto(IReadOnlyList<ResourceDto> Resources, IReadOnlyList<TimetableRoomDto> OtherRooms, IReadOnlyList<FacilityCampusDto> Campuses, bool WholeSchool);

// ── What the store answers ───────────────────────────────────────────────────

/// <summary>A lesson of a published timetable on a day of the week, while its semester runs.</summary>
public sealed record RoomLesson(Guid RoomId, int DayOfWeek, TimeOnly Start, TimeOnly End, string Subject, string? Teacher, DateOnly From, DateOnly To);

public interface IFacilityStore
{
    /// <param name="tenantId">Null = every school.</param>
    Task<List<BookableResource>> ResourcesAsync(Guid? tenantId, CancellationToken ct = default);
    Task<BookableResource?> ResourceAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<TimetableRoomDto>> TimetableRoomsAsync(Guid? tenantId, CancellationToken ct = default);
    Task<IReadOnlyList<FacilityCampusDto>> CampusesAsync(Guid? tenantId, CancellationToken ct = default);
    Task<IReadOnlyDictionary<Guid, int?>> SeatsAsync(IReadOnlyCollection<Guid> roomIds, CancellationToken ct = default);
    Task<IReadOnlyList<RoomLesson>> LessonsAsync(IReadOnlyCollection<Guid> roomIds, CancellationToken ct = default);
    /// <summary>Bookings that hold their resource (requested or booked) between two days.</summary>
    Task<List<ResourceBooking>> HeldAsync(IReadOnlyCollection<Guid> resourceIds, DateOnly from, DateOnly to, CancellationToken ct = default);
    Task<ResourceBooking?> BookingAsync(Guid id, CancellationToken ct = default);
    Task<List<ResourceBooking>> SeriesAsync(Guid seriesId, CancellationToken ct = default);
    /// <summary>A person's bookings from a day on.</summary>
    Task<List<ResourceBooking>> OfUserAsync(Guid userId, DateOnly from, CancellationToken ct = default);
    Task<List<ResourceBooking>> WaitingAsync(IReadOnlyCollection<Guid> resourceIds, DateOnly from, CancellationToken ct = default);
    Task<IReadOnlyDictionary<Guid, string>> NamesAsync(IReadOnlyCollection<Guid> userIds, CancellationToken ct = default);
    /// <summary>The admins of a school who look after a campus (all of them when it is null).</summary>
    Task<IReadOnlyList<Guid>> AdminsAsync(Guid? tenantId, Guid? campusId, CancellationToken ct = default);
    void Add(object entity);
    void Remove(object entity);
    Task SaveAsync(CancellationToken ct = default);
    /// <summary>Runs an action while nobody else books the resource, and keeps what it saved.</summary>
    Task<T> AloneAsync<T>(Guid resourceId, Func<Task<T>> action, CancellationToken ct = default);
}
