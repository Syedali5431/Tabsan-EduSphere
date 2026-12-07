using System.Globalization;
using Tabsan.EduSphere.Domain.Insights;

namespace Tabsan.EduSphere.Application.Insights;

/// <summary>A marked piece of work (an assignment or a quiz) as a percentage, and when it was marked.</summary>
public sealed record GradedWork(DateTime At, decimal Percent);

/// <summary>What is known about one student in one course.</summary>
/// <param name="AttendanceSessions">Classes taken (excused absences left out).</param>
/// <param name="AttendedSessions">Classes attended (present or late).</param>
/// <param name="AssignmentsDue">Published assignments whose due date (or the student's own extension) has passed.</param>
/// <param name="AssignmentsMissing">Of those, the ones not handed in (or marked missing).</param>
/// <param name="AssignmentsHandedIn">Assignments handed in.</param>
/// <param name="AssignmentsLate">Of those, the ones handed in late.</param>
/// <param name="Grades">Marked work, oldest first or in any order.</param>
/// <param name="LastActiveAt">The last sign-in or course activity (null when there has been none).</param>
/// <param name="CourseStartedAt">When the course (its term) began.</param>
public sealed record RiskSignals(
    int AttendanceSessions,
    int AttendedSessions,
    int AssignmentsDue,
    int AssignmentsMissing,
    int AssignmentsHandedIn,
    int AssignmentsLate,
    IReadOnlyList<GradedWork> Grades,
    DateTime? LastActiveAt,
    DateTime CourseStartedAt);

/// <summary>One reason a student is at risk: its points, and the sentence that explains it (a template and its values).</summary>
public sealed record RiskReason(string Key, int Points, string Text, IReadOnlyList<string> Args)
{
    public string Explain() => string.Format(CultureInfo.InvariantCulture, Text, Args.Cast<object>().ToArray());
}

public sealed record RiskAssessment(int Score, RiskLevel Level, IReadOnlyList<RiskReason> Reasons, decimal? AttendancePercent,
    decimal? AverageGrade, int? DaysInactive);

/// <summary>Where the levels start (out of 100 points).</summary>
public sealed class RiskModelOptions
{
    public const string Section = "AtRisk";
    public int HighScore { get; set; } = 50;
    public int MediumScore { get; set; } = 25;
    /// <summary>How often every current course is checked (and teachers told about newly high-risk students).</summary>
    public int CheckEveryHours { get; set; } = 6;
    public bool Enabled { get; set; } = true;
}

/// <summary>
/// The early-warning model: an open, explainable points score (like the "students at risk" insights of other learning
/// platforms) from six indicators. Every point a student gets comes with the sentence that explains it.
/// <list type="bullet">
/// <item>Attendance (from 3 classes): under 60% → 30, under 75% → 20, under 85% → 8.</item>
/// <item>Missing work: half or more of what is due → 30, a quarter or more → 20, any → 10.</item>
/// <item>Marks (from 2 marked pieces): average under 40% → 25, under 50% → 18, under 60% → 8.</item>
/// <item>Falling marks (from 4 marked pieces): the latest two average 15 points or more below the earlier ones → 10.</item>
/// <item>Inactivity (once the course has run a week): never active or 21+ days → 20, 14+ days → 12, 7+ days → 5.</item>
/// <item>Late work (from 2 handed in): half or more late → 5.</item>
/// </list>
/// </summary>
public static class RiskModel
{
    public static RiskAssessment Assess(RiskSignals s, DateTime now, RiskModelOptions? options = null)
    {
        options ??= new RiskModelOptions();
        var reasons = new List<RiskReason>();
        static string N(decimal d) => Math.Round(d, 0, MidpointRounding.AwayFromZero).ToString("0", CultureInfo.InvariantCulture);
        static string I(int i) => i.ToString(CultureInfo.InvariantCulture);

        decimal? attendance = null;
        if (s.AttendanceSessions > 0) attendance = Math.Round(100m * s.AttendedSessions / s.AttendanceSessions, 1);
        if (s.AttendanceSessions >= 3 && attendance is { } rate)
        {
            var points = rate < 60 ? 30 : rate < 75 ? 20 : rate < 85 ? 8 : 0;
            if (points > 0) reasons.Add(new("attendance", points, "Attended {0}% of classes ({1} of {2})", [N(rate), I(s.AttendedSessions), I(s.AttendanceSessions)]));
        }

        if (s.AssignmentsDue > 0 && s.AssignmentsMissing > 0)
        {
            var share = (decimal)s.AssignmentsMissing / s.AssignmentsDue;
            var points = share >= 0.5m ? 30 : share >= 0.25m ? 20 : 10;
            reasons.Add(new("missing", points, "{0} of {1} assignments due have not been handed in", [I(s.AssignmentsMissing), I(s.AssignmentsDue)]));
        }

        decimal? average = null;
        var grades = s.Grades.OrderBy(g => g.At).ToList();
        if (grades.Count > 0) average = Math.Round(grades.Average(g => g.Percent), 1);
        if (grades.Count >= 2 && average is { } avg)
        {
            var points = avg < 40 ? 25 : avg < 50 ? 18 : avg < 60 ? 8 : 0;
            if (points > 0) reasons.Add(new("marks", points, "Average mark {0}% across {1} marked pieces of work", [N(avg), I(grades.Count)]));
        }
        if (grades.Count >= 4)
        {
            var earlier = grades.Take(grades.Count - 2).Average(g => g.Percent);
            var recent = grades.Skip(grades.Count - 2).Average(g => g.Percent);
            if (earlier - recent >= 15) reasons.Add(new("falling", 10, "Marks fell from {0}% to {1}% in the latest work", [N(earlier), N(recent)]));
        }

        int? inactive = null;
        var running = (now - s.CourseStartedAt).TotalDays;
        if (running >= 7)
        {
            if (s.LastActiveAt is null)
                reasons.Add(new("inactive", 20, "Has not signed in or taken part in the course yet", []));
            else
            {
                var since = s.LastActiveAt.Value > s.CourseStartedAt ? s.LastActiveAt.Value : s.CourseStartedAt;
                inactive = Math.Max(0, (int)Math.Floor((now - since).TotalDays));
                var points = inactive >= 21 ? 20 : inactive >= 14 ? 12 : inactive >= 7 ? 5 : 0;
                if (points > 0) reasons.Add(new("inactive", points, "No sign-in or course activity for {0} days", [I(inactive.Value)]));
            }
        }
        else if (s.LastActiveAt is { } last) inactive = Math.Max(0, (int)Math.Floor((now - last).TotalDays));

        if (s.AssignmentsHandedIn >= 2 && s.AssignmentsLate * 2 >= s.AssignmentsHandedIn && s.AssignmentsLate > 0)
            reasons.Add(new("late", 5, "{0} of {1} assignments were handed in late", [I(s.AssignmentsLate), I(s.AssignmentsHandedIn)]));

        var score = Math.Min(100, reasons.Sum(r => r.Points));
        var level = score >= options.HighScore ? RiskLevel.High : score >= options.MediumScore ? RiskLevel.Medium : RiskLevel.Low;
        return new RiskAssessment(score, level, reasons.OrderByDescending(r => r.Points).ToList(), attendance, average, inactive);
    }
}
