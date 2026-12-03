namespace Tabsan.EduSphere.Mobile.Core;

/// <summary>Plan M19.6: the person's email summary as the API returns it.</summary>
public sealed class EmailSummaryItem
{
    public bool Available { get; set; }
    public string Frequency { get; set; } = "Off";
    public int WeeklyDay { get; set; } = 5;
    public int LocalHour { get; set; } = 17;
    public string TimeZoneId { get; set; } = "UTC";
    public bool AlsoSingleEmails { get; set; }
    public DateTime? NextDueAt { get; set; }
    public DateTime? LastSentAt { get; set; }
    public int LastSentCount { get; set; }
    public string? LastError { get; set; }
    public bool HasEmail { get; set; }
    public string? EmailHint { get; set; }
    public int Waiting { get; set; }
}

/// <summary>
/// Plan M19.6: the email summary in the app (Settings › Email summary): off, daily or weekly, the day and hour
/// (the phone's time zone), and whether single notification emails still come.
/// </summary>
public sealed class EmailSummaryViewModel : PageViewModel
{
    public static readonly string[] Frequencies = ["Off", "Daily", "Weekly"];

    private readonly EduSphereClient _client;
    private readonly string _timeZone;
    private string _frequency = "Off";
    private int _weeklyDay = 5;
    private int _localHour = 17;
    private bool _alsoSingle;
    private EmailSummaryItem? _current;

    public EmailSummaryViewModel(EduSphereClient client, string? timeZone = null)
    {
        _client = client;
        _timeZone = string.IsNullOrWhiteSpace(timeZone) ? TimeZoneInfo.Local.Id : timeZone;
        LoadCommand = new AsyncCommand(LoadAsync);
        SaveCommand = new AsyncCommand(SaveAsync);
    }

    public AsyncCommand LoadCommand { get; }
    public AsyncCommand SaveCommand { get; }

    public EmailSummaryItem? Current { get => _current; private set { if (Set(ref _current, value)) Changed(); } }
    public string Frequency { get => _frequency; set { if (Set(ref _frequency, Frequencies.Contains(value) ? value : "Off")) Changed(); } }
    public int WeeklyDay { get => _weeklyDay; set => Set(ref _weeklyDay, Math.Clamp(value, 0, 6)); }
    public int LocalHour { get => _localHour; set => Set(ref _localHour, Math.Clamp(value, 0, 23)); }
    public bool AlsoSingleEmails { get => _alsoSingle; set => Set(ref _alsoSingle, value); }

    public bool IsOn => Frequency != "Off";
    public bool IsWeekly => Frequency == "Weekly";
    public bool CanChange => Current is { Available: true, HasEmail: true };
    public string TimeZone => _timeZone;

    /// <summary>Why it cannot be changed, or where it goes and what is waiting.</summary>
    public string StatusText
    {
        get
        {
            if (Current is null) return "";
            if (!Current.Available) return AppText.Get("SummaryNotAvailable");
            if (!Current.HasEmail) return AppText.Get("SummaryNoEmail");
            var text = string.Format(AppText.Get("SummarySentTo"), Current.EmailHint ?? "");
            if (Current.Frequency != "Off" && Current.NextDueAt is { } next)
                text += " " + string.Format(AppText.Get("SummaryNext"), DateTime.SpecifyKind(next, DateTimeKind.Utc).ToLocalTime().ToString("ddd d MMM, HH:mm"));
            if (Current.Frequency != "Off" && !string.Equals(Current.TimeZoneId, _timeZone, StringComparison.OrdinalIgnoreCase))
                text += " " + string.Format(AppText.Get("SummaryOtherZone"), Current.TimeZoneId);
            text += " " + string.Format(AppText.Get("SummaryWaiting"), Current.Waiting);
            if (!string.IsNullOrWhiteSpace(Current.LastError)) text += " " + AppText.Get("SummaryFailed");
            return text;
        }
    }

    public static string FrequencyText(string frequency) => AppText.Get("Summary" + frequency);

    public static string DayText(int day) => AppText.Get(((DayOfWeek)day).ToString());

    public Task LoadAsync() => RunAsync(async () =>
    {
        var item = await _client.GetEmailSummaryAsync();
        if (item is null) return;
        Apply(item);
    });

    public async Task SaveAsync()
    {
        EmailSummaryItem? saved = null;
        var ok = await RunAsync(async () => saved = await _client.SaveEmailSummaryAsync(Frequency, WeeklyDay, LocalHour, _timeZone, AlsoSingleEmails));
        if (ok && saved is not null)
        {
            Apply(saved);
            Notice = AppText.Get(saved.Frequency == "Off" ? "SummaryOff" : "SummarySaved");
        }
    }

    private void Apply(EmailSummaryItem item)
    {
        Frequency = item.Frequency;
        WeeklyDay = item.WeeklyDay;
        LocalHour = item.LocalHour;
        AlsoSingleEmails = item.AlsoSingleEmails;
        Current = item;
    }

    private void Changed()
    {
        OnPropertyChanged(nameof(IsOn));
        OnPropertyChanged(nameof(IsWeekly));
        OnPropertyChanged(nameof(CanChange));
        OnPropertyChanged(nameof(StatusText));
    }
}
