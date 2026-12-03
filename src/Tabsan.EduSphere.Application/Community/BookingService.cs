using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Tabsan.EduSphere.Application.Interfaces;
using Tabsan.EduSphere.Application.Lms.Activities;
using Tabsan.EduSphere.Domain.Community;
using Tabsan.EduSphere.Domain.Notifications;

namespace Tabsan.EduSphere.Application.Community;

/// <summary>
/// Bookings (parent–teacher interviews and office hours): a teacher publishes times for a course; parents book one for
/// each child in it (families) or students book one for themselves (students). Booking again moves the booking; either
/// side can cancel before the time; both are told, and the booker is reminded the day before.
/// </summary>
public sealed class BookingService
{
    private readonly IBookingStore _store;
    private readonly INotificationService? _notifications;
    private readonly ILogger<BookingService> _logger;

    public BookingService(IBookingStore store, INotificationService? notifications = null, ILogger<BookingService>? logger = null)
    {
        _store = store;
        _notifications = notifications;
        _logger = logger ?? NullLogger<BookingService>.Instance;
    }

    private async Task<bool> CanManageAsync(BookingActor actor, BookingCourse c, CancellationToken ct)
    {
        if (actor.Role == "SuperAdmin") return actor.TenantId is null || actor.TenantId == c.TenantId;
        if (actor.TenantId is { } t && c.TenantId is { } ct2 && t != ct2) return false;
        if (actor.Role == "Faculty" && c.TeacherUserId == actor.UserId) return true;
        return actor.Role is "Admin" or "Faculty" && (await _store.DepartmentsOfAsync(actor.UserId, actor.Role, ct)).Contains(c.DepartmentId);
    }

    private static bool BooksFor(BookingActor actor, BookingSchedule s) => (s.Audience, actor.Role) is (BookingAudience.Families, "Parent") or (BookingAudience.Students, "Student");

    private static string When(DateTime start) => start.ToString("ddd d MMM yyyy, HH:mm") + " UTC";

    // ═════════════════════════════════════════════════════════════════════════
    // Teachers: schedules and times
    // ═════════════════════════════════════════════════════════════════════════

    public async Task<ActivityResult<IReadOnlyList<BookingScheduleSummaryDto>>> CourseSchedulesAsync(BookingActor actor, Guid offeringId, CancellationToken ct = default)
    {
        var course = await _store.CourseAsync(offeringId, ct);
        if (course is null) return ActivityResult<IReadOnlyList<BookingScheduleSummaryDto>>.NotFound("Course not found.");
        if (!actor.IsStaff || !await CanManageAsync(actor, course, ct)) return ActivityResult<IReadOnlyList<BookingScheduleSummaryDto>>.Forbidden("You cannot change this course.");
        var schedules = await _store.SchedulesAsync([offeringId], ct);
        var ids = schedules.Select(s => s.Id).ToList();
        var slots = (await _store.SlotsAsync(ids, ct)).ToLookup(s => s.ScheduleId);
        var booked = (await _store.ActiveBookingsAsync(ids, ct)).ToLookup(b => b.ScheduleId);
        return ActivityResult<IReadOnlyList<BookingScheduleSummaryDto>>.Success(schedules.Select(s =>
        {
            var times = slots[s.Id].ToList();
            return new BookingScheduleSummaryDto(s.Id, s.OfferingId, course.Course, s.Title, s.Audience.ToString(), s.IsOpen, s.ClosesAt, times.Count, booked[s.Id].Count(),
                times.Count == 0 ? null : times.Min(t => t.StartsAt), times.Count == 0 ? null : times.Max(t => t.EndsAt));
        }).OrderByDescending(s => s.FirstStart ?? DateTime.MaxValue).ToList());
    }

    public async Task<ActivityResult<BookingScheduleDto>> SaveScheduleAsync(BookingActor actor, Guid? id, SaveBookingScheduleRequest request, DateTime now, CancellationToken ct = default)
    {
        BookingSchedule? schedule = null;
        if (id is { } existing)
        {
            schedule = await _store.ScheduleAsync(existing, ct);
            if (schedule is null) return ActivityResult<BookingScheduleDto>.NotFound("Bookings not found.");
        }
        var course = await _store.CourseAsync(schedule?.OfferingId ?? request.OfferingId, ct);
        if (course is null) return ActivityResult<BookingScheduleDto>.NotFound("Course not found.");
        if (!actor.IsStaff || !await CanManageAsync(actor, course, ct)) return ActivityResult<BookingScheduleDto>.Forbidden("You cannot change this course.");
        if (!Enum.TryParse<BookingAudience>(request.Audience, true, out var audience) || !Enum.IsDefined(audience))
            return ActivityResult<BookingScheduleDto>.Invalid("Choose who books the times.");
        try
        {
            if (schedule is null)
            {
                schedule = new BookingSchedule(course.OfferingId, actor.UserId, request.Title ?? "", audience);
                _store.Add(schedule);
            }
            schedule.Update(request.Title, request.Details, audience, request.Location, request.MeetingLink, request.ClosesAt, request.IsOpen);
        }
        catch (ArgumentException ex) { return ActivityResult<BookingScheduleDto>.Invalid(ex.Plain()); }
        await _store.SaveAsync(ct);
        return await ScheduleAsync(actor, schedule.Id, now, ct) is { Ok: true } dto ? ActivityResult<BookingScheduleDto>.Success(dto.Value!, id is null ? 201 : 200) : throw new InvalidOperationException();
    }

    /// <summary>Adds times of the same length between two moments (times that overlap ones already there are left out).</summary>
    public async Task<ActivityResult<int>> AddSlotsAsync(BookingActor actor, Guid scheduleId, AddBookingSlotsRequest request, DateTime now, CancellationToken ct = default)
    {
        var (schedule, _, error) = await ManagedAsync<int>(actor, scheduleId, ct);
        if (schedule is null) return error!;
        var from = DateTime.SpecifyKind(request.From, DateTimeKind.Utc);
        var until = DateTime.SpecifyKind(request.Until, DateTimeKind.Utc);
        if (from < now) return ActivityResult<int>.Invalid("The first time must be in the future.");
        IReadOnlyList<(DateTime Start, DateTime End)> plan;
        try { plan = BookingSlot.Plan(from, until, request.Minutes, request.GapMinutes); }
        catch (ArgumentException ex) { return ActivityResult<int>.Invalid(ex.Plain()); }
        var existing = await _store.SlotsAsync([scheduleId], ct);
        if (existing.Count + plan.Count > 300) return ActivityResult<int>.Invalid("A set of bookings can have up to 300 times.");
        var added = 0;
        foreach (var (start, end) in plan)
        {
            if (existing.Any(s => s.Overlaps(start, end))) continue;
            var slot = new BookingSlot(scheduleId, start, end);
            _store.Add(slot);
            existing.Add(slot);
            added++;
        }
        await _store.SaveAsync(ct);
        return ActivityResult<int>.Success(added);
    }

    /// <summary>Removes a time; a booking of it is cancelled and its booker told.</summary>
    public async Task<ActivityResult<bool>> RemoveSlotAsync(BookingActor actor, Guid slotId, DateTime now, CancellationToken ct = default)
    {
        var slot = await _store.SlotAsync(slotId, ct);
        if (slot is null) return ActivityResult<bool>.NotFound("That time is not there.");
        var (schedule, course, error) = await ManagedAsync<bool>(actor, slot.ScheduleId, ct);
        if (schedule is null) return error!;
        var booking = (await _store.ActiveBookingsAsync([schedule.Id], ct)).FirstOrDefault(b => b.SlotId == slotId);
        if (booking is not null)
        {
            booking.Cancel(actor.UserId, now);
            await TellBookerAsync(booking, $"Cancelled: {schedule.Title}", $"Your time on {When(slot.StartsAt)} ({course!.Course}) was cancelled by the school. Please book another.", ct);
        }
        _store.Remove(slot);
        await _store.SaveAsync(ct);
        return ActivityResult<bool>.Success(true);
    }

    public async Task<ActivityResult<bool>> DeleteScheduleAsync(BookingActor actor, Guid scheduleId, DateTime now, CancellationToken ct = default)
    {
        var (schedule, course, error) = await ManagedAsync<bool>(actor, scheduleId, ct);
        if (schedule is null) return error!;
        var slots = await _store.SlotsAsync([scheduleId], ct);
        foreach (var booking in await _store.ActiveBookingsAsync([scheduleId], ct))
        {
            booking.Cancel(actor.UserId, now);
            if (slots.FirstOrDefault(s => s.Id == booking.SlotId) is { } slot && slot.StartsAt > now)
                await TellBookerAsync(booking, $"Cancelled: {schedule.Title}", $"Your time on {When(slot.StartsAt)} ({course!.Course}) was cancelled by the school.", ct);
        }
        foreach (var slot in slots) _store.Remove(slot);
        _store.Remove(schedule);
        await _store.SaveAsync(ct);
        return ActivityResult<bool>.Success(true);
    }

    private async Task<(BookingSchedule? Schedule, BookingCourse? Course, ActivityResult<T>? Error)> ManagedAsync<T>(BookingActor actor, Guid scheduleId, CancellationToken ct)
    {
        var schedule = await _store.ScheduleAsync(scheduleId, ct);
        if (schedule is null) return (null, null, ActivityResult<T>.NotFound("Bookings not found."));
        var course = await _store.CourseAsync(schedule.OfferingId, ct);
        if (course is null || !actor.IsStaff || !await CanManageAsync(actor, course, ct)) return (null, null, ActivityResult<T>.Forbidden("You cannot change this course."));
        return (schedule, course, null);
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Everyone: a schedule's times
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>A schedule's times. Staff who run the course see who booked; students and parents who may book see free times and their own bookings.</summary>
    public async Task<ActivityResult<BookingScheduleDto>> ScheduleAsync(BookingActor actor, Guid scheduleId, DateTime now, CancellationToken ct = default)
    {
        var schedule = await _store.ScheduleAsync(scheduleId, ct);
        if (schedule is null) return ActivityResult<BookingScheduleDto>.NotFound("Bookings not found.");
        var course = await _store.CourseAsync(schedule.OfferingId, ct);
        if (course is null) return ActivityResult<BookingScheduleDto>.NotFound("Bookings not found.");
        var manage = actor.IsStaff && await CanManageAsync(actor, course, ct);
        var forWhom = manage ? [] : await EligibleAsync(actor, schedule, ct);
        if (!manage && forWhom.Count == 0) return ActivityResult<BookingScheduleDto>.NotFound("Bookings not found.");

        var slots = (await _store.SlotsAsync([scheduleId], ct)).OrderBy(s => s.StartsAt).ToList();
        var bookings = await _store.ActiveBookingsAsync([scheduleId], ct);
        var names = await NamesForAsync(bookings, [schedule], ct);
        var mine = forWhom.Select(c => c.StudentProfileId).ToHashSet();
        var bySlot = bookings.ToDictionary(b => b.SlotId);
        BookingDto Dto(SlotBooking b) => ToDto(b, slots.First(s => s.Id == b.SlotId), schedule, course, names, CanCancel(actor, b, slots.First(s => s.Id == b.SlotId), manage, now));
        var slotDtos = slots
            .Where(s => manage || s.EndsAt > now)
            .Select(s =>
            {
                bySlot.TryGetValue(s.Id, out var b);
                var visible = b is not null && (manage || mine.Contains(b.StudentProfileId)) ? Dto(b) : null;
                return new BookingSlotDto(s.Id, s.StartsAt, s.EndsAt, b is null, b is null && (manage ? s.StartsAt > now : schedule.Bookable(s.StartsAt, now)), visible);
            })
            .Where(s => manage || s.Bookable || s.Booking is not null)
            .ToList();
        var forDtos = forWhom.Select(c => new BookableStudentDto(c.StudentProfileId, c.Name,
            bookings.FirstOrDefault(b => b.StudentProfileId == c.StudentProfileId) is { } b ? Dto(b) : null)).ToList();
        return ActivityResult<BookingScheduleDto>.Success(new BookingScheduleDto(schedule.Id, schedule.OfferingId, course.Course, schedule.Title, schedule.Details,
            schedule.Audience.ToString(), schedule.Location, schedule.MeetingLink, schedule.ClosesAt, schedule.IsOpen,
            names.Users.GetValueOrDefault(schedule.OrganiserUserId, "Teacher"), manage, slotDtos, forDtos));
    }

    /// <summary>The students the actor may book for in this schedule (enrolled in its course, and the right audience).</summary>
    private async Task<IReadOnlyList<BookingChild>> EligibleAsync(BookingActor actor, BookingSchedule schedule, CancellationToken ct)
    {
        if (!BooksFor(actor, schedule)) return [];
        var students = await _store.StudentsForAsync(actor.UserId, actor.Role, ct);
        var enrolments = await _store.EnrolmentsAsync(students.Select(s => s.StudentProfileId).ToList(), ct);
        return students.Where(s => enrolments.TryGetValue(s.StudentProfileId, out var o) && o.Contains(schedule.OfferingId)).ToList();
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Students and parents: what they can book, booking and cancelling
    // ═════════════════════════════════════════════════════════════════════════

    public async Task<ActivityResult<OpenBookingsDto>> OpenAsync(BookingActor actor, DateTime now, CancellationToken ct = default)
    {
        if (actor.Role is not ("Student" or "Parent")) return ActivityResult<OpenBookingsDto>.Forbidden("Bookings are made by students and parents.");
        var audience = actor.Role == "Parent" ? BookingAudience.Families : BookingAudience.Students;
        var students = await _store.StudentsForAsync(actor.UserId, actor.Role, ct);
        var enrolments = await _store.EnrolmentsAsync(students.Select(s => s.StudentProfileId).ToList(), ct);
        var offeringIds = enrolments.Values.SelectMany(o => o).Distinct().ToList();
        var schedules = (await _store.SchedulesAsync(offeringIds, ct)).Where(s => s.Audience == audience && s.IsOpen).ToList();
        var upcoming = await _store.UpcomingForStudentsAsync(students.Select(s => s.StudentProfileId).ToList(), now, ct);
        var allScheduleIds = schedules.Select(s => s.Id).Concat(upcoming.Select(b => b.ScheduleId)).Distinct().ToList();
        var allSchedules = schedules.ToDictionary(s => s.Id);
        foreach (var id in allScheduleIds.Where(id => !allSchedules.ContainsKey(id)))
            if (await _store.ScheduleAsync(id, ct) is { } extra) allSchedules[id] = extra;
        var slots = (await _store.SlotsAsync(allScheduleIds, ct)).ToDictionary(s => s.Id);
        var active = await _store.ActiveBookingsAsync(schedules.Select(s => s.Id).ToList(), ct);
        var courses = await _store.CoursesAsync(allSchedules.Values.Select(s => s.OfferingId).Distinct().ToList(), ct);
        var names = await NamesForAsync(upcoming, allSchedules.Values.ToList(), ct);
        BookingDto Dto(SlotBooking b) => ToDto(b, slots[b.SlotId], allSchedules[b.ScheduleId], courses[allSchedules[b.ScheduleId].OfferingId], names,
            CanCancel(actor, b, slots[b.SlotId], false, now));

        var taken = active.Select(b => b.SlotId).ToHashSet();
        var open = new List<OpenScheduleDto>();
        foreach (var s in schedules)
        {
            var free = slots.Values.Where(t => t.ScheduleId == s.Id && !taken.Contains(t.Id) && s.Bookable(t.StartsAt, now)).OrderBy(t => t.StartsAt).ToList();
            var forWhom = students.Where(c => enrolments.TryGetValue(c.StudentProfileId, out var o) && o.Contains(s.OfferingId))
                .Select(c => new BookableStudentDto(c.StudentProfileId, c.Name, upcoming.FirstOrDefault(b => b.ScheduleId == s.Id && b.StudentProfileId == c.StudentProfileId) is { } b ? Dto(b) : null))
                .ToList();
            if (free.Count == 0 && forWhom.All(f => f.Booking is null)) continue;
            open.Add(new OpenScheduleDto(s.Id, s.OfferingId, courses[s.OfferingId].Course, s.Title, s.Details, s.Audience.ToString(),
                names.Users.GetValueOrDefault(s.OrganiserUserId, "Teacher"), s.ClosesAt, free.Count, free.FirstOrDefault()?.StartsAt, forWhom));
        }
        var mine = upcoming.Where(b => allSchedules.ContainsKey(b.ScheduleId) && slots.ContainsKey(b.SlotId)).OrderBy(b => slots[b.SlotId].StartsAt).Select(Dto).ToList();
        return ActivityResult<OpenBookingsDto>.Success(new OpenBookingsDto(open.OrderBy(o => o.NextFree ?? DateTime.MaxValue).ToList(), mine));
    }

    /// <summary>Books a time for a student (a parent says which child; staff may book for any student of the course). An earlier booking in the same schedule moves.</summary>
    public async Task<ActivityResult<BookingDto>> BookAsync(BookingActor actor, Guid slotId, BookSlotRequest request, DateTime now, CancellationToken ct = default)
    {
        var slot = await _store.SlotAsync(slotId, ct);
        if (slot is null) return ActivityResult<BookingDto>.NotFound("That time is not there.");
        var schedule = await _store.ScheduleAsync(slot.ScheduleId, ct);
        var course = schedule is null ? null : await _store.CourseAsync(schedule.OfferingId, ct);
        if (schedule is null || course is null) return ActivityResult<BookingDto>.NotFound("That time is not there.");
        var manage = actor.IsStaff && await CanManageAsync(actor, course, ct);

        Guid studentId;
        if (manage)
        {
            if (request.StudentProfileId is not { } chosen) return ActivityResult<BookingDto>.Invalid("Choose the student the time is for.");
            var enrolled = await _store.EnrolmentsAsync([chosen], ct);
            if (!enrolled.TryGetValue(chosen, out var o) || !o.Contains(schedule.OfferingId)) return ActivityResult<BookingDto>.Invalid("That student is not in this course.");
            studentId = chosen;
            if (slot.StartsAt <= now) return ActivityResult<BookingDto>.Invalid("That time has passed.");
        }
        else
        {
            var eligible = await EligibleAsync(actor, schedule, ct);
            if (eligible.Count == 0) return ActivityResult<BookingDto>.NotFound("That time is not there.");
            var child = request.StudentProfileId is { } wanted ? eligible.FirstOrDefault(c => c.StudentProfileId == wanted) : eligible.Count == 1 ? eligible[0] : null;
            if (child is null) return ActivityResult<BookingDto>.Invalid(request.StudentProfileId is null ? "Choose which child the time is for." : "You cannot book for that student.");
            studentId = child.StudentProfileId;
            if (!schedule.Bookable(slot.StartsAt, now)) return ActivityResult<BookingDto>.Invalid("This time can no longer be booked.");
        }

        var active = await _store.ActiveBookingsAsync([schedule.Id], ct);
        if (active.Any(b => b.SlotId == slotId)) return ActivityResult<BookingDto>.Conflict("That time was just booked. Choose another.");
        var previous = active.FirstOrDefault(b => b.StudentProfileId == studentId);
        previous?.Cancel(actor.UserId, now);
        SlotBooking booking;
        try { booking = new SlotBooking(slotId, schedule.Id, studentId, actor.UserId, request.Note, now); }
        catch (ArgumentException ex) { return ActivityResult<BookingDto>.Invalid(ex.Plain()); }
        _store.Add(booking);
        if (!await _store.TrySaveBookingAsync(ct)) return ActivityResult<BookingDto>.Conflict("That time was just booked. Choose another.");

        var names = await NamesForAsync([booking], [schedule], ct);
        if (!manage && schedule.OrganiserUserId != actor.UserId)
            await NotifyAsync(previous is null ? $"Booked: {schedule.Title}" : $"Booking moved: {schedule.Title}",
                $"{names.Users.GetValueOrDefault(actor.UserId, "Someone")} booked {When(slot.StartsAt)} for {names.Students.GetValueOrDefault(studentId, "a student")} ({course.Course}).",
                [schedule.OrganiserUserId], ct);
        if (manage) await TellBookerAsync(booking, $"Booked for you: {schedule.Title}", $"The school booked {When(slot.StartsAt)} ({course.Course}).", ct, includeStudent: true);
        return ActivityResult<BookingDto>.Success(ToDto(booking, slot, schedule, course, names, CanCancel(actor, booking, slot, manage, now)), 201);
    }

    public async Task<ActivityResult<bool>> CancelAsync(BookingActor actor, Guid bookingId, DateTime now, CancellationToken ct = default)
    {
        var booking = await _store.BookingAsync(bookingId, ct);
        if (booking is null || !booking.IsActive) return ActivityResult<bool>.NotFound("Booking not found.");
        var slot = await _store.SlotAsync(booking.SlotId, ct);
        var schedule = await _store.ScheduleAsync(booking.ScheduleId, ct);
        var course = schedule is null ? null : await _store.CourseAsync(schedule.OfferingId, ct);
        if (slot is null || schedule is null || course is null) return ActivityResult<bool>.NotFound("Booking not found.");
        var manage = actor.IsStaff && await CanManageAsync(actor, course, ct);
        var own = !manage && booking.BookedByUserId == actor.UserId
                  || (!manage && (await _store.StudentsForAsync(actor.UserId, actor.Role, ct)).Any(s => s.StudentProfileId == booking.StudentProfileId));
        if (!manage && !own) return ActivityResult<bool>.NotFound("Booking not found.");
        if (!manage && IsStudent(actor) && booking.BookedByUserId != actor.UserId)
            return ActivityResult<bool>.Forbidden("Your family booked this time; ask them (or the teacher) to cancel it.");
        if (!CanCancel(actor, booking, slot, manage, now)) return ActivityResult<bool>.Invalid("This time has started, so it cannot be cancelled.");
        booking.Cancel(actor.UserId, now);
        await _store.SaveAsync(ct);
        var names = await NamesForAsync([booking], [schedule], ct);
        if (manage) await TellBookerAsync(booking, $"Cancelled: {schedule.Title}", $"Your time on {When(slot.StartsAt)} ({course.Course}) was cancelled by the school. Please book another.", ct);
        else if (schedule.OrganiserUserId != actor.UserId)
            await NotifyAsync($"Booking cancelled: {schedule.Title}",
                $"{names.Users.GetValueOrDefault(actor.UserId, "Someone")} cancelled {When(slot.StartsAt)} for {names.Students.GetValueOrDefault(booking.StudentProfileId, "a student")} ({course.Course}).",
                [schedule.OrganiserUserId], ct);
        return ActivityResult<bool>.Success(true);
    }

    /// <summary>Reminds bookers (and the teacher) of times in the next day, once each. Returns how many were reminded.</summary>
    public async Task<int> RemindDueAsync(DateTime now, CancellationToken ct = default)
    {
        var due = await _store.ToRemindAsync(now, now.AddHours(24), ct);
        foreach (var booking in due)
        {
            var slot = await _store.SlotAsync(booking.SlotId, ct);
            var schedule = await _store.ScheduleAsync(booking.ScheduleId, ct);
            var course = schedule is null ? null : await _store.CourseAsync(schedule.OfferingId, ct);
            booking.MarkReminded(now);
            if (slot is null || schedule is null || course is null) continue;
            var place = schedule.Location ?? (schedule.MeetingLink is null ? null : "online");
            await TellBookerAsync(booking, $"Reminder: {schedule.Title}", $"{When(slot.StartsAt)} ({course.Course}){(place is null ? "" : " · " + place)}.", ct);
        }
        if (due.Count > 0) await _store.SaveAsync(ct);
        return due.Count;
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Helpers
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>Before the time starts: staff who run the course, the person who booked it, or a parent of the student — but a
    /// student cannot call off a meeting their family booked.</summary>
    private static bool CanCancel(BookingActor actor, SlotBooking b, BookingSlot slot, bool manage, DateTime now)
        => b.IsActive && slot.StartsAt > now && (manage || !IsStudent(actor) || b.BookedByUserId == actor.UserId);

    private static bool IsStudent(BookingActor actor) => string.Equals(actor.Role, "Student", StringComparison.OrdinalIgnoreCase);

    private sealed record Names(IReadOnlyDictionary<Guid, string> Users, IReadOnlyDictionary<Guid, string> Students);

    private async Task<Names> NamesForAsync(IReadOnlyCollection<SlotBooking> bookings, IReadOnlyCollection<BookingSchedule> schedules, CancellationToken ct)
        => new(await _store.NamesAsync(bookings.Select(b => b.BookedByUserId).Concat(schedules.Select(s => s.OrganiserUserId)).Distinct().ToList(), ct),
            await _store.StudentNamesAsync(bookings.Select(b => b.StudentProfileId).Distinct().ToList(), ct));

    private static BookingDto ToDto(SlotBooking b, BookingSlot slot, BookingSchedule s, BookingCourse course, Names names, bool canCancel)
        => new(b.Id, b.SlotId, b.ScheduleId, b.StudentProfileId, names.Students.GetValueOrDefault(b.StudentProfileId, "Student"),
            names.Users.GetValueOrDefault(b.BookedByUserId, "Someone"), b.Note, b.BookedAt, slot.StartsAt, slot.EndsAt, s.Title, course.Course, s.Location, s.MeetingLink,
            names.Users.GetValueOrDefault(s.OrganiserUserId, "Teacher"), canCancel);

    /// <summary>Tells the person who booked (and, for a student's own time or when asked, the student).</summary>
    private async Task TellBookerAsync(SlotBooking booking, string title, string body, CancellationToken ct, bool includeStudent = false)
    {
        var to = new List<Guid> { booking.BookedByUserId };
        if (includeStudent)
        {
            if (await _store.UserOfStudentAsync(booking.StudentProfileId, ct) is { } student) to.Add(student);
            to.AddRange(await _store.ParentsOfAsync(booking.StudentProfileId, ct));
        }
        await NotifyAsync(title, body, to.Distinct().ToList(), ct);
    }

    private async Task NotifyAsync(string title, string body, IReadOnlyList<Guid> to, CancellationToken ct)
    {
        if (_notifications is null || to.Count == 0) return;
        try { await _notifications.SendSystemAsync(title, body, NotificationType.Bookings, to, ct); }
        catch (Exception ex) when (ex is not OperationCanceledException) { _logger.LogWarning(ex, "Booking notification failed."); }
    }
}
