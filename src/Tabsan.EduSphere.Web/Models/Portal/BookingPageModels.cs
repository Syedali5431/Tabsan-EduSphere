using Tabsan.EduSphere.Application.Community;

namespace Tabsan.EduSphere.Web.Models.Portal;

/// <summary>Bookings: staff see a course's sets of times; students see what they can book and their bookings.</summary>
public sealed class BookingsPageModel
{
    public bool IsConnected { get; set; }
    public string? Message { get; set; }
    public bool IsStaff { get; set; }
    public List<LookupItem> Offerings { get; set; } = [];
    public Guid? OfferingId { get; set; }
    public List<BookingScheduleSummaryDto> Schedules { get; set; } = [];
    public OpenBookingsDto? Open { get; set; }
}

/// <summary>One set of times: staff manage it and see who booked; students book a free time.</summary>
public sealed class BookingSchedulePageModel
{
    public bool IsConnected { get; set; }
    public string? Message { get; set; }
    public BookingScheduleDto? Schedule { get; set; }
}

/// <summary>House points: the board, the student's own house, and (staff) a class to give points to.</summary>
public sealed class HousePointsPageModel
{
    public bool IsConnected { get; set; }
    public string? Message { get; set; }
    public bool IsStudent { get; set; }
    public Tabsan.EduSphere.Application.Pastoral.HouseBoardDto? Board { get; set; }
    public Tabsan.EduSphere.Application.Pastoral.MyHouseDto? Mine { get; set; }
    public List<LookupItem> Offerings { get; set; } = [];
    public Guid? OfferingId { get; set; }
    public List<EnrollmentRosterItem> Roster { get; set; } = [];
}
