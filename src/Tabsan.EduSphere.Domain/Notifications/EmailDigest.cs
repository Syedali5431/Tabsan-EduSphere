using Tabsan.EduSphere.Domain.Common;

namespace Tabsan.EduSphere.Domain.Notifications;

/// <summary>Plan M19.6: how often a person gets an email summary of their notifications.</summary>
public enum DigestFrequency
{
    Off = 0,
    Daily = 1,
    Weekly = 2
}

/// <summary>
/// Plan M19.6: one person's email summary ("digest") of the notifications they have not read yet.
/// The summary goes out at a local hour (in the person's own time zone), every day or on one day of the week,
/// and only when there is something new. While it is on, single notification emails are not sent to the person
/// unless they ask for both.
/// </summary>
public class EmailDigestSetting : BaseEntity
{
    public const int MaxTimeZoneLength = 64;
    public const int MaxErrorLength = 300;

    public Guid UserId { get; private set; }
    public DigestFrequency Frequency { get; private set; }

    /// <summary>The day a weekly summary goes out.</summary>
    public DayOfWeek WeeklyDay { get; private set; } = DayOfWeek.Friday;

    /// <summary>The hour (0–23, the person's own time) the summary goes out.</summary>
    public int LocalHour { get; private set; } = 17;

    /// <summary>The person's time zone (IANA or Windows id); UTC when unknown.</summary>
    public string TimeZoneId { get; private set; } = "UTC";

    /// <summary>True: single notification emails still come as well as the summary.</summary>
    public bool AlsoSingleEmails { get; private set; }

    /// <summary>When the next summary is due (UTC); null while off.</summary>
    public DateTime? NextDueAt { get; private set; }

    /// <summary>Notifications received up to this time (UTC) were already in a summary (or before it was turned on).</summary>
    public DateTime CoveredUpTo { get; private set; }

    public DateTime? LastSentAt { get; private set; }
    public int LastSentCount { get; private set; }
    public string? LastError { get; private set; }

    private EmailDigestSetting() { }

    public EmailDigestSetting(Guid userId, DateTime now)
    {
        if (userId == Guid.Empty) throw new ArgumentException("A person is required.", nameof(userId));
        UserId = userId;
        CoveredUpTo = now;
    }

    /// <summary>Changes the setting. Turning it on (or changing when) works out the next time it is due; notifications from before it was turned on are left out.</summary>
    public void Change(DigestFrequency frequency, DayOfWeek weeklyDay, int localHour, string? timeZoneId, bool alsoSingleEmails, DateTime now)
    {
        if (!Enum.IsDefined(frequency)) throw new ArgumentException("Choose how often.", nameof(frequency));
        if (!Enum.IsDefined(weeklyDay)) throw new ArgumentException("Choose a day.", nameof(weeklyDay));
        if (localHour is < 0 or > 23) throw new ArgumentException("Choose an hour from 0 to 23.", nameof(localHour));
        var wasOff = Frequency == DigestFrequency.Off;
        Frequency = frequency;
        WeeklyDay = weeklyDay;
        LocalHour = localHour;
        var zoneId = Zone(timeZoneId).Id;
        TimeZoneId = zoneId.Length <= MaxTimeZoneLength ? zoneId : "UTC";
        AlsoSingleEmails = alsoSingleEmails;
        if (frequency == DigestFrequency.Off) NextDueAt = null;
        else
        {
            if (wasOff) CoveredUpTo = now;
            NextDueAt = NextAfter(now);
        }
        Touch();
    }

    public bool IsOn => Frequency != DigestFrequency.Off;

    /// <summary>True when single notification emails should not be sent to this person.</summary>
    public bool ReplacesSingleEmails => IsOn && !AlsoSingleEmails;

    public bool IsDue(DateTime now) => IsOn && NextDueAt is { } due && due <= now;

    /// <summary>A summary went out (count &gt; 0) or there was nothing new (count 0): everything up to <paramref name="upTo"/> is covered.</summary>
    public void Sent(int count, DateTime upTo, DateTime now)
    {
        CoveredUpTo = upTo;
        if (count > 0)
        {
            LastSentAt = now;
            LastSentCount = count;
        }
        LastError = null;
        NextDueAt = IsOn ? NextAfter(now) : null;
        Touch();
    }

    /// <summary>The email could not be sent: kept for the next time (the same notifications are tried again).</summary>
    public void Failed(string error, DateTime now)
    {
        var text = string.IsNullOrWhiteSpace(error) ? "The email could not be sent." : error.Trim();
        LastError = text.Length > MaxErrorLength ? text[..MaxErrorLength] : text;
        NextDueAt = IsOn ? NextAfter(now) : null;
        Touch();
    }

    /// <summary>The next time (UTC) after <paramref name="now"/> the summary is due: the chosen hour in the person's time zone, every day or on the chosen day.</summary>
    public DateTime NextAfter(DateTime now)
    {
        var zone = Zone(TimeZoneId);
        var utcNow = DateTime.SpecifyKind(now, DateTimeKind.Utc);
        var local = TimeZoneInfo.ConvertTimeFromUtc(utcNow, zone);
        for (var day = 0; day <= 8; day++)
        {
            var date = local.Date.AddDays(day);
            if (Frequency == DigestFrequency.Weekly && date.DayOfWeek != WeeklyDay) continue;
            var candidate = date.AddHours(LocalHour);
            if (zone.IsInvalidTime(candidate)) candidate = candidate.AddHours(1); // the clocks went forward over this hour
            var utc = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(candidate, DateTimeKind.Unspecified), zone);
            if (utc > utcNow) return utc;
        }
        return utcNow.AddDays(1);
    }

    /// <summary>The time zone with this id (IANA or Windows); UTC when unknown or empty.</summary>
    public static TimeZoneInfo Zone(string? id)
    {
        if (string.IsNullOrWhiteSpace(id)) return TimeZoneInfo.Utc;
        return TimeZoneInfo.TryFindSystemTimeZoneById(id.Trim(), out var zone) ? zone : TimeZoneInfo.Utc;
    }
}
