using Tabsan.EduSphere.Domain.Community;

namespace Tabsan.EduSphere.UnitTests;

/// <summary>Bookings: planning times, what can be booked, and booking notes.</summary>
public class BookingTests
{
    private static readonly DateTime Start = new(2026, 12, 3, 15, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Plan_MakesEqualTimesWithBreaks()
    {
        var times = BookingSlot.Plan(Start, Start.AddHours(1), 10, 5);
        Assert.Equal(4, times.Count); // 15:00, 15:15, 15:30, 15:45 (15:45–15:55 fits; 16:00 does not)
        Assert.Equal((Start.AddMinutes(45), Start.AddMinutes(55)), times[^1]);
        Assert.Throws<ArgumentException>(() => BookingSlot.Plan(Start, Start, 10, 0));
        Assert.Throws<ArgumentException>(() => BookingSlot.Plan(Start, Start.AddMinutes(5), 10, 0)); // none fits
        Assert.Throws<ArgumentException>(() => BookingSlot.Plan(Start, Start.AddHours(2), 3, 0)); // too short
        Assert.Throws<ArgumentException>(() => BookingSlot.Plan(Start, Start.AddDays(2), 10, 0)); // too many at once
        Assert.True(new BookingSlot(Guid.NewGuid(), Start, Start.AddMinutes(10)).Overlaps(Start.AddMinutes(5), Start.AddMinutes(20)));
        Assert.False(new BookingSlot(Guid.NewGuid(), Start, Start.AddMinutes(10)).Overlaps(Start.AddMinutes(10), Start.AddMinutes(20)));
    }

    [Fact]
    public void Schedules_CloseAndCheckTheirLink()
    {
        var s = new BookingSchedule(Guid.NewGuid(), Guid.NewGuid(), "Interviews", BookingAudience.Families);
        Assert.True(s.Bookable(Start, Start.AddHours(-1)));
        Assert.False(s.Bookable(Start, Start.AddMinutes(1))); // started
        s.Update("Interviews", null, BookingAudience.Families, "Room 12", "https://meet.example/x", Start.AddDays(-1), true);
        Assert.False(s.Bookable(Start, Start.AddDays(-2).AddHours(25))); // after the booking deadline
        Assert.True(s.Bookable(Start, Start.AddDays(-2)));
        s.Update("Interviews", null, BookingAudience.Families, null, null, null, false);
        Assert.False(s.Bookable(Start, Start.AddDays(-2)));
        Assert.Throws<ArgumentException>(() => s.Update("Interviews", null, BookingAudience.Families, null, "javascript:alert(1)", null, true));
        Assert.Throws<ArgumentException>(() => s.Update(" ", null, BookingAudience.Families, null, null, null, true));
        Assert.Throws<ArgumentException>(() => new SlotBooking(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), new string('x', 301), Start));
        var booking = new SlotBooking(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "  ", Start);
        Assert.Null(booking.Note);
        booking.Cancel(Guid.NewGuid(), Start);
        Assert.False(booking.IsActive);
    }
}
