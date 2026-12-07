using Tabsan.EduSphere.Domain.Common;

namespace Tabsan.EduSphere.Domain.Facilities;

// Plan M19.10: rooms and equipment staff can book, next to the timetable's lessons.

public enum ResourceKind : byte
{
    Room = 0,
    Equipment = 1
}

public enum ResourceBookingStatus : byte
{
    /// <summary>Waits for an admin; the time is already held.</summary>
    Requested = 0,
    Booked = 1,
    Declined = 2,
    Cancelled = 3
}

/// <summary>A room (usually one of the timetable's rooms) or a kind of equipment (with how many there are) that staff can book.</summary>
public class BookableResource : BaseEntity
{
    public const int MaxNameLength = 120;
    public const int MaxDetailsLength = 500;

    public Guid? TenantId { get; private set; }
    /// <summary>The campus it is on; null = the whole school.</summary>
    public Guid? CampusId { get; private set; }
    public ResourceKind Kind { get; private set; }
    /// <summary>The timetable's room: its lessons are shown and cannot be booked over.</summary>
    public Guid? RoomId { get; private set; }
    public string Name { get; private set; } = default!;
    public string? Details { get; private set; }
    /// <summary>How many there are (1 for a room).</summary>
    public int Quantity { get; private set; } = 1;
    public bool NeedsApproval { get; private set; }
    public bool IsActive { get; private set; } = true;

    private BookableResource() { }

    public BookableResource(Guid? tenantId, Guid? campusId, ResourceKind kind, Guid? roomId, string? name, string? details, int quantity, bool needsApproval)
    {
        TenantId = tenantId;
        CampusId = campusId;
        Kind = kind;
        RoomId = kind == ResourceKind.Room ? roomId : null;
        Edit(name, details, quantity, needsApproval, true);
    }

    public void Edit(string? name, string? details, int quantity, bool needsApproval, bool isActive)
    {
        if (Kind == ResourceKind.Room) quantity = 1;
        if (quantity is < 1 or > 10000) throw new ArgumentException("The number must be 1 to 10000.");
        Name = DomainText.Required(name, MaxNameLength, "The name");
        Details = DomainText.Optional(details, MaxDetailsLength, "The details");
        Quantity = quantity;
        NeedsApproval = needsApproval;
        IsActive = isActive;
        Touch();
    }
}

/// <summary>A booking on one day. Times are the school's own, as in the timetable.</summary>
public class ResourceBooking : BaseEntity
{
    public const int MaxPurposeLength = 200;
    public const int MaxNoteLength = 500;

    public Guid ResourceId { get; private set; }
    public Guid ByUserId { get; private set; }
    public DateOnly Date { get; private set; }
    public TimeOnly StartTime { get; private set; }
    public TimeOnly EndTime { get; private set; }
    public int Quantity { get; private set; }
    public string Purpose { get; private set; } = default!;
    /// <summary>The same for the bookings made together (every week).</summary>
    public Guid? SeriesId { get; private set; }
    public ResourceBookingStatus Status { get; private set; }
    public Guid? DecidedByUserId { get; private set; }
    public string? DecisionNote { get; private set; }

    private ResourceBooking() { }

    public ResourceBooking(Guid resourceId, Guid byUserId, DateOnly date, TimeOnly start, TimeOnly end, int quantity, string? purpose, Guid? seriesId, bool needsApproval)
    {
        if (end <= start) throw new ArgumentException("The end must be after the start.");
        if (quantity < 1) throw new ArgumentException("Book at least one.");
        ResourceId = resourceId;
        ByUserId = byUserId;
        Date = date;
        StartTime = start;
        EndTime = end;
        Quantity = quantity;
        Purpose = DomainText.Required(purpose, MaxPurposeLength, "What it is for");
        SeriesId = seriesId;
        Status = needsApproval ? ResourceBookingStatus.Requested : ResourceBookingStatus.Booked;
    }

    /// <summary>Whether it holds the room or equipment.</summary>
    public bool Holds => Status is ResourceBookingStatus.Requested or ResourceBookingStatus.Booked;

    public bool Overlaps(TimeOnly start, TimeOnly end) => StartTime < end && start < EndTime;

    public void Decide(bool approve, string? note, Guid byUserId)
    {
        if (Status != ResourceBookingStatus.Requested) throw new InvalidOperationException("This booking is not waiting for approval.");
        Status = approve ? ResourceBookingStatus.Booked : ResourceBookingStatus.Declined;
        DecisionNote = DomainText.Optional(note, MaxNoteLength, "The note");
        DecidedByUserId = byUserId;
        Touch();
    }

    public void Cancel(string? note, Guid byUserId)
    {
        if (!Holds) throw new InvalidOperationException("This booking has already been cancelled or declined.");
        Status = ResourceBookingStatus.Cancelled;
        DecisionNote = DomainText.Optional(note, MaxNoteLength, "The note");
        DecidedByUserId = byUserId;
        Touch();
    }
}
