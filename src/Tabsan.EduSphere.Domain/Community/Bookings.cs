using Tabsan.EduSphere.Domain.Common;

namespace Tabsan.EduSphere.Domain.Community;

// Bookings: a teacher publishes times for a course (parent–teacher interviews for families, or office hours for students),
// and each family or student books one of them.

/// <summary>Who books the times.</summary>
public enum BookingAudience
{
    /// <summary>Parents book for their child (parent–teacher interviews).</summary>
    Families = 1,

    /// <summary>Students book for themselves (office hours, conferences).</summary>
    Students = 2
}

/// <summary>A set of times a teacher offers for a course.</summary>
public class BookingSchedule : BaseEntity
{
    public const int MaxTitleLength = 120;
    public const int MaxDetailsLength = 1000;

    public Guid OfferingId { get; private set; }
    public Guid OrganiserUserId { get; private set; }
    public string Title { get; private set; } = default!;
    public string? Details { get; private set; }
    public BookingAudience Audience { get; private set; }
    public string? Location { get; private set; }
    /// <summary>A video meeting link for online appointments (https).</summary>
    public string? MeetingLink { get; private set; }
    /// <summary>Booking stops at this time (null = until each time starts).</summary>
    public DateTime? ClosesAt { get; private set; }
    public bool IsOpen { get; private set; } = true;

    private BookingSchedule() { }

    public BookingSchedule(Guid offeringId, Guid organiserUserId, string title, BookingAudience audience)
    {
        OfferingId = offeringId;
        OrganiserUserId = organiserUserId;
        Update(title, null, audience, null, null, null, true);
    }

    public void Update(string? title, string? details, BookingAudience audience, string? location, string? meetingLink, DateTime? closesAt, bool isOpen)
    {
        var t = (title ?? "").Trim();
        if (t.Length == 0 || t.Length > MaxTitleLength) throw new ArgumentException($"Give the bookings a title (up to {MaxTitleLength} characters).", nameof(title));
        var d = (details ?? "").Trim();
        if (d.Length > MaxDetailsLength) throw new ArgumentException($"Keep the details to {MaxDetailsLength} characters.", nameof(details));
        if (!Enum.IsDefined(audience)) throw new ArgumentException("Choose who books the times.", nameof(audience));
        var l = (location ?? "").Trim();
        if (l.Length > 200) throw new ArgumentException("Keep the place to 200 characters.", nameof(location));
        var link = (meetingLink ?? "").Trim();
        if (link.Length > 0 && (link.Length > 500 || !Uri.TryCreate(link, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps))
            throw new ArgumentException("The meeting link must be an https address.", nameof(meetingLink));
        Title = t;
        Details = d.Length == 0 ? null : d;
        Audience = audience;
        Location = l.Length == 0 ? null : l;
        MeetingLink = link.Length == 0 ? null : link;
        ClosesAt = closesAt is { } c ? DateTime.SpecifyKind(c, DateTimeKind.Utc) : null;
        IsOpen = isOpen;
        Touch();
    }

    /// <summary>Whether a time starting at <paramref name="startsAt"/> can still be booked at <paramref name="now"/>.</summary>
    public bool Bookable(DateTime startsAt, DateTime now) => IsOpen && startsAt > now && (ClosesAt is null || now < ClosesAt);
}

/// <summary>One time that can be booked once.</summary>
public class BookingSlot : BaseEntity
{
    public const int MaxMinutes = 240;

    public Guid ScheduleId { get; private set; }
    public DateTime StartsAt { get; private set; }
    public DateTime EndsAt { get; private set; }

    private BookingSlot() { }

    public BookingSlot(Guid scheduleId, DateTime startsAt, DateTime endsAt)
    {
        if (endsAt <= startsAt) throw new ArgumentException("A time must end after it starts.");
        if ((endsAt - startsAt).TotalMinutes > MaxMinutes) throw new ArgumentException("A time can be up to 4 hours long.");
        ScheduleId = scheduleId;
        StartsAt = DateTime.SpecifyKind(startsAt, DateTimeKind.Utc);
        EndsAt = DateTime.SpecifyKind(endsAt, DateTimeKind.Utc);
    }

    public bool Overlaps(DateTime start, DateTime end) => start < EndsAt && StartsAt < end;

    /// <summary>
    /// Times of <paramref name="minutes"/> each from <paramref name="from"/> until <paramref name="until"/>, with
    /// <paramref name="gapMinutes"/> between them (at most <paramref name="max"/>).
    /// </summary>
    public static IReadOnlyList<(DateTime Start, DateTime End)> Plan(DateTime from, DateTime until, int minutes, int gapMinutes, int max = 60)
    {
        if (minutes is < 5 or > MaxMinutes) throw new ArgumentException("Each time must be 5 minutes to 4 hours long.", nameof(minutes));
        if (gapMinutes is < 0 or > 120) throw new ArgumentException("The break between times can be up to 2 hours.", nameof(gapMinutes));
        if (until <= from) throw new ArgumentException("The last time must end after the first one starts.", nameof(until));
        var times = new List<(DateTime, DateTime)>();
        for (var start = from; start.AddMinutes(minutes) <= until; start = start.AddMinutes(minutes + gapMinutes))
        {
            if (times.Count == max) throw new ArgumentException($"Add up to {max} times at once.", nameof(until));
            times.Add((start, start.AddMinutes(minutes)));
        }
        if (times.Count == 0) throw new ArgumentException("No time fits between the start and the end.", nameof(until));
        return times;
    }
}

/// <summary>A booked time: who it is for (the student), who booked it (the student or a parent) and a note.</summary>
public class SlotBooking : BaseEntity
{
    public const int MaxNoteLength = 300;

    public Guid SlotId { get; private set; }
    public Guid ScheduleId { get; private set; }
    public Guid StudentProfileId { get; private set; }
    public Guid BookedByUserId { get; private set; }
    public string? Note { get; private set; }
    public DateTime BookedAt { get; private set; }
    public DateTime? CancelledAt { get; private set; }
    public Guid? CancelledByUserId { get; private set; }
    public DateTime? RemindedAt { get; private set; }

    private SlotBooking() { }

    public SlotBooking(Guid slotId, Guid scheduleId, Guid studentProfileId, Guid bookedByUserId, string? note, DateTime now)
    {
        var n = (note ?? "").Trim();
        if (n.Length > MaxNoteLength) throw new ArgumentException($"Keep the note to {MaxNoteLength} characters.", nameof(note));
        SlotId = slotId;
        ScheduleId = scheduleId;
        StudentProfileId = studentProfileId;
        BookedByUserId = bookedByUserId;
        Note = n.Length == 0 ? null : n;
        BookedAt = now;
    }

    public bool IsActive => CancelledAt is null;

    public void Cancel(Guid byUserId, DateTime now)
    {
        if (CancelledAt is not null) return;
        CancelledAt = now;
        CancelledByUserId = byUserId;
        Touch();
    }

    public void MarkReminded(DateTime now) { RemindedAt = now; Touch(); }
}
