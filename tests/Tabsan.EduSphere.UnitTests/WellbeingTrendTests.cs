using Tabsan.EduSphere.Application.Pastoral;

namespace Tabsan.EduSphere.UnitTests;

/// <summary>The week-by-week wellbeing trend on the pastoral overview.</summary>
public class WellbeingTrendTests
{
    [Fact]
    public void Weeks_StartOnMonday_WithAverageCountAndLowOnes()
    {
        var monday = new DateTime(2026, 11, 16, 0, 0, 0, DateTimeKind.Utc);
        var checkIns = new (DateTime, int)[]
        {
            (monday.AddHours(9), 4), (monday.AddDays(2).AddHours(9), 2), (monday.AddDays(6).AddHours(20), 5), // week of 16 Nov
            (monday.AddDays(7).AddHours(8), 1), (monday.AddDays(8).AddHours(8), 1),                          // week of 23 Nov
            (monday.AddDays(-30), 3), (monday.AddDays(9), 9)                                                 // outside the period / not a mood
        };
        var trend = PastoralService.MoodTrend(checkIns, monday.AddDays(-1), monday.AddDays(14));
        Assert.Equal(2, trend.Count);
        Assert.Equal((monday, 3.7m, 3, 1), (trend[0].WeekStart, trend[0].AverageMood, trend[0].CheckIns, trend[0].Low));
        Assert.Equal((monday.AddDays(7), 1.0m, 2, 2), (trend[1].WeekStart, trend[1].AverageMood, trend[1].CheckIns, trend[1].Low));
        Assert.Empty(PastoralService.MoodTrend([], monday, monday.AddDays(7)));
    }
}
