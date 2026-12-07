using Tabsan.EduSphere.Domain.Community;

namespace Tabsan.EduSphere.Application.Community;

/// <summary>Who is booking or organising.</summary>
public sealed record BookingActor(Guid UserId, string Role, Guid? TenantId)
{
    public bool IsStaff => Role is "SuperAdmin" or "Admin" or "Faculty";
}

/// <summary>A course that bookings belong to.</summary>
public sealed record BookingCourse(Guid OfferingId, string Course, Guid? TenantId, Guid DepartmentId, Guid? TeacherUserId);

/// <summary>A student someone may book for: the student themself, or a parent's child.</summary>
public sealed record BookingChild(Guid StudentProfileId, Guid UserId, string Name);

public sealed record SaveBookingScheduleRequest(Guid OfferingId, string? Title, string? Details, string? Audience, string? Location, string? MeetingLink,
    DateTime? ClosesAt, bool IsOpen = true);

public sealed record AddBookingSlotsRequest(DateTime From, DateTime Until, int Minutes, int GapMinutes);

public sealed record BookSlotRequest(Guid? StudentProfileId, string? Note);

public sealed record BookingScheduleSummaryDto(Guid Id, Guid OfferingId, string Course, string Title, string Audience, bool IsOpen, DateTime? ClosesAt,
    int Slots, int Booked, DateTime? FirstStart, DateTime? LastEnd);

public sealed record BookingDto(Guid Id, Guid SlotId, Guid ScheduleId, Guid StudentProfileId, string Student, string BookedBy, string? Note, DateTime BookedAt,
    DateTime StartsAt, DateTime EndsAt, string Title, string Course, string? Location, string? MeetingLink, string Organiser, bool CanCancel);

/// <summary>A time: free or not; staff see who booked it, others only their own booking.</summary>
public sealed record BookingSlotDto(Guid Id, DateTime StartsAt, DateTime EndsAt, bool Free, bool Bookable, BookingDto? Booking);

public sealed record BookableStudentDto(Guid StudentProfileId, string Name, BookingDto? Booking);

public sealed record BookingScheduleDto(Guid Id, Guid OfferingId, string Course, string Title, string? Details, string Audience, string? Location,
    string? MeetingLink, DateTime? ClosesAt, bool IsOpen, string Organiser, bool CanManage, IReadOnlyList<BookingSlotDto> Slots, IReadOnlyList<BookableStudentDto> For);

public sealed record OpenScheduleDto(Guid Id, Guid OfferingId, string Course, string Title, string? Details, string Audience, string Organiser, DateTime? ClosesAt,
    int FreeSlots, DateTime? NextFree, IReadOnlyList<BookableStudentDto> For);

/// <summary>What a student or parent can book now, and their upcoming bookings.</summary>
public sealed record OpenBookingsDto(IReadOnlyList<OpenScheduleDto> Schedules, IReadOnlyList<BookingDto> MyBookings);

/// <summary>Reads and keeps bookings (Infrastructure: the database). Reads by id are tracked.</summary>
public interface IBookingStore
{
    Task<BookingCourse?> CourseAsync(Guid offeringId, CancellationToken ct = default);
    Task<IReadOnlyDictionary<Guid, BookingCourse>> CoursesAsync(IReadOnlyCollection<Guid> offeringIds, CancellationToken ct = default);
    Task<IReadOnlyList<Guid>> DepartmentsOfAsync(Guid userId, string role, CancellationToken ct = default);

    /// <summary>Students the user books for: a student themself; a parent's actively linked children.</summary>
    Task<IReadOnlyList<BookingChild>> StudentsForAsync(Guid userId, string role, CancellationToken ct = default);

    /// <summary>Each student's actively enrolled courses.</summary>
    Task<IReadOnlyDictionary<Guid, IReadOnlySet<Guid>>> EnrolmentsAsync(IReadOnlyCollection<Guid> studentProfileIds, CancellationToken ct = default);

    Task<IReadOnlyList<Guid>> ParentsOfAsync(Guid studentProfileId, CancellationToken ct = default);
    Task<Guid?> UserOfStudentAsync(Guid studentProfileId, CancellationToken ct = default);

    Task<IReadOnlyList<BookingSchedule>> SchedulesAsync(IReadOnlyCollection<Guid> offeringIds, CancellationToken ct = default);
    Task<BookingSchedule?> ScheduleAsync(Guid id, CancellationToken ct = default);
    Task<List<BookingSlot>> SlotsAsync(IReadOnlyCollection<Guid> scheduleIds, CancellationToken ct = default);
    Task<BookingSlot?> SlotAsync(Guid id, CancellationToken ct = default);
    Task<List<SlotBooking>> ActiveBookingsAsync(IReadOnlyCollection<Guid> scheduleIds, CancellationToken ct = default);
    Task<SlotBooking?> BookingAsync(Guid id, CancellationToken ct = default);

    /// <summary>Active bookings for these students of times that end after <paramref name="from"/>.</summary>
    Task<IReadOnlyList<SlotBooking>> UpcomingForStudentsAsync(IReadOnlyCollection<Guid> studentProfileIds, DateTime from, CancellationToken ct = default);

    /// <summary>Active bookings whose times start between <paramref name="from"/> and <paramref name="until"/> and were not reminded.</summary>
    Task<IReadOnlyList<SlotBooking>> ToRemindAsync(DateTime from, DateTime until, CancellationToken ct = default);

    Task<IReadOnlyDictionary<Guid, string>> NamesAsync(IReadOnlyCollection<Guid> userIds, CancellationToken ct = default);
    Task<IReadOnlyDictionary<Guid, string>> StudentNamesAsync(IReadOnlyCollection<Guid> studentProfileIds, CancellationToken ct = default);

    void Add(object entity);
    void Remove(object entity);
    Task SaveAsync(CancellationToken ct = default);

    /// <summary>Saves; false when someone else just booked the same time (or the student already has one).</summary>
    Task<bool> TrySaveBookingAsync(CancellationToken ct = default);
}
