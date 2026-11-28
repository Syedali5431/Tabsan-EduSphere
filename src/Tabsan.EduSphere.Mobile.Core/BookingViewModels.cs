using System.Collections.ObjectModel;

namespace Tabsan.EduSphere.Mobile.Core;

// Bookings in the app: parents book parent–teacher interviews for each child; students book office hours.

public sealed class BookingItem
{
    public Guid Id { get; set; }
    public Guid SlotId { get; set; }
    public Guid ScheduleId { get; set; }
    public Guid StudentProfileId { get; set; }
    public string Student { get; set; } = "";
    public string? Note { get; set; }
    public DateTime StartsAt { get; set; }
    public DateTime EndsAt { get; set; }
    public string Title { get; set; } = "";
    public string Course { get; set; } = "";
    public string? Location { get; set; }
    public string? MeetingLink { get; set; }
    public string Organiser { get; set; } = "";
    public bool CanCancel { get; set; }

    /// <summary>"Thu 4 Dec 15:00 · Ms Khan".</summary>
    public string When => $"{HomeViewModel.ShortDate(StartsAt, DateTime.UtcNow)} · {Organiser}";
    /// <summary>"English · Room 12" or "English · online".</summary>
    public string Where => Course + (Location is not null ? " · " + Location : MeetingLink is not null ? " · " + AppText.Get("Online") : "");
    public string ForWhom => string.Format(AppText.Get("ForChild"), Student);
}

public sealed class BookableStudent
{
    public Guid StudentProfileId { get; set; }
    public string Name { get; set; } = "";
    public BookingItem? Booking { get; set; }
}

public sealed class OpenSchedule
{
    public Guid Id { get; set; }
    public string Course { get; set; } = "";
    public string Title { get; set; } = "";
    public string? Details { get; set; }
    public string Organiser { get; set; } = "";
    public int FreeSlots { get; set; }
    public DateTime? NextFree { get; set; }
    public List<BookableStudent> For { get; set; } = [];

    public string Subtitle => $"{Course} · {Organiser}";
    /// <summary>"3 free times · next Thu 4 Dec 15:00" or "Booked for Ali".</summary>
    public string State
    {
        get
        {
            var booked = For.Where(f => f.Booking is not null).Select(f => f.Name).ToList();
            var free = string.Format(AppText.Get("FreeTimes"), FreeSlots) + (NextFree is { } n ? $" · {AppText.Get("Next")} {HomeViewModel.ShortDate(n, DateTime.UtcNow)}" : "");
            return booked.Count == 0 ? free : string.Format(AppText.Get("BookedFor"), string.Join(", ", booked)) + " · " + free;
        }
    }
}

public sealed class OpenBookings
{
    public List<OpenSchedule> Schedules { get; set; } = [];
    public List<BookingItem> MyBookings { get; set; } = [];
}

public sealed class BookingSlotItem
{
    public Guid Id { get; set; }
    public DateTime StartsAt { get; set; }
    public DateTime EndsAt { get; set; }
    public bool Free { get; set; }
    public bool Bookable { get; set; }
    public BookingItem? Booking { get; set; }

    public string When => HomeViewModel.ShortDate(StartsAt, DateTime.UtcNow) + " – " + EndsAt.ToLocalTime().ToString("HH:mm");
}

public sealed class BookingScheduleDetail
{
    public Guid Id { get; set; }
    public string Course { get; set; } = "";
    public string Title { get; set; } = "";
    public string? Details { get; set; }
    public string? Location { get; set; }
    public string? MeetingLink { get; set; }
    public string Organiser { get; set; } = "";
    public List<BookingSlotItem> Slots { get; set; } = [];
    public List<BookableStudent> For { get; set; } = [];
}

/// <summary>What the student or parent can book, and their upcoming bookings (which they can cancel).</summary>
public sealed class BookingsViewModel : PageViewModel
{
    private readonly EduSphereClient _client;

    public BookingsViewModel(EduSphereClient client)
    {
        _client = client;
        LoadCommand = new AsyncCommand(LoadAsync);
        CancelCommand = new AsyncCommand(b => b is BookingItem item ? CancelAsync(item) : Task.CompletedTask);
    }

    public ObservableCollection<OpenSchedule> Schedules { get; } = [];
    public ObservableCollection<BookingItem> MyBookings { get; } = [];
    public AsyncCommand LoadCommand { get; }
    public AsyncCommand CancelCommand { get; }

    public Task LoadAsync() => RunAsync(async () =>
    {
        var open = await _client.GetOpenBookingsAsync() ?? new OpenBookings();
        Replace(Schedules, open.Schedules);
        Replace(MyBookings, open.MyBookings);
    });

    public async Task CancelAsync(BookingItem booking)
    {
        if (await RunAsync(() => _client.CancelBookingAsync(booking.Id)))
        {
            Notice = AppText.Get("BookingCancelled");
            await LoadAsync();
        }
    }

    private static void Replace<T>(ObservableCollection<T> target, IEnumerable<T> items)
    {
        target.Clear();
        foreach (var i in items) target.Add(i);
    }
}

/// <summary>One teacher's times: choose the child (parents with more than one in the class) and a free time.</summary>
public sealed class BookingScheduleViewModel : PageViewModel
{
    private readonly EduSphereClient _client;
    private BookingScheduleDetail? _schedule;
    private BookableStudent? _child;
    private string _note = "";

    public BookingScheduleViewModel(EduSphereClient client)
    {
        _client = client;
        BookCommand = new AsyncCommand(s => s is BookingSlotItem slot ? BookAsync(slot) : Task.CompletedTask);
    }

    public BookingScheduleDetail? Schedule { get => _schedule; private set { if (Set(ref _schedule, value)) { OnPropertyChanged(nameof(Header)); OnPropertyChanged(nameof(ChoosesChild)); } } }
    public ObservableCollection<BookingSlotItem> FreeSlots { get; } = [];
    public ObservableCollection<BookableStudent> Children { get; } = [];
    public BookableStudent? Child { get => _child; set { if (Set(ref _child, value)) OnPropertyChanged(nameof(CurrentBooking)); } }
    public string Note { get => _note; set => Set(ref _note, value); }
    public AsyncCommand BookCommand { get; }

    /// <summary>A parent with more than one child in the class chooses whom the time is for.</summary>
    public bool ChoosesChild => Children.Count > 1;
    public string Header => Schedule is null ? "" : $"{Schedule.Course} · {Schedule.Organiser}" + (Schedule.Location is null ? "" : " · " + Schedule.Location);
    /// <summary>"Your time: Thu 4 Dec 15:00" for the chosen child.</summary>
    public string? CurrentBooking => Child?.Booking is { } b ? $"{AppText.Get("YourTime")} {HomeViewModel.ShortDate(b.StartsAt, DateTime.UtcNow)}" : null;

    public Task LoadAsync(Guid id) => RunAsync(async () => Show(await _client.GetBookingScheduleAsync(id)));

    public async Task BookAsync(BookingSlotItem slot)
    {
        if (Schedule is null) return;
        if (Child is null && Children.Count > 0) { Error = AppText.Get("ChooseChild"); return; }
        var id = Schedule.Id;
        if (await RunAsync(() => _client.BookSlotAsync(slot.Id, Child?.StudentProfileId, string.IsNullOrWhiteSpace(Note) ? null : Note.Trim())))
        {
            Note = "";
            await RunAsync(async () => Show(await _client.GetBookingScheduleAsync(id)));
            Notice = AppText.Get("Booked");
        }
    }

    private void Show(BookingScheduleDetail? schedule)
    {
        var chosen = Child?.StudentProfileId;
        Schedule = schedule;
        FreeSlots.Clear();
        Children.Clear();
        if (schedule is null) return;
        foreach (var s in schedule.Slots.Where(s => s.Bookable)) FreeSlots.Add(s);
        foreach (var c in schedule.For) Children.Add(c);
        Child = Children.FirstOrDefault(c => c.StudentProfileId == chosen) ?? Children.FirstOrDefault();
        OnPropertyChanged(nameof(ChoosesChild));
        OnPropertyChanged(nameof(CurrentBooking));
    }
}

/// <summary>Teachers: a quick pastoral note about a student in the class (praise, a concern or a note), shared with the family or not.</summary>
public sealed class PastoralNoteViewModel : PageViewModel
{
    public static readonly string[] Tones = ["Positive", "Concern", "Neutral"];

    private readonly EduSphereClient _client;
    private RosterStudent? _student;
    private string _tone = "Positive";
    private string _summary = "";
    private string _details = "";
    private bool _share;

    public PastoralNoteViewModel(EduSphereClient client)
    {
        _client = client;
        SendCommand = new AsyncCommand(SendAsync);
    }

    public Guid OfferingId { get; set; }
    public System.Collections.ObjectModel.ObservableCollection<RosterStudent> Students { get; } = [];
    public RosterStudent? Student { get => _student; set => Set(ref _student, value); }
    /// <summary>"Positive" (praise), "Concern" or "Neutral".</summary>
    public string Tone { get => _tone; set => Set(ref _tone, Tones.Contains(value) ? value : "Neutral"); }
    public string Summary { get => _summary; set => Set(ref _summary, value); }
    public string Details { get => _details; set => Set(ref _details, value); }
    /// <summary>The student and their family see the note (praise is often shared).</summary>
    public bool ShareWithFamily { get => _share; set => Set(ref _share, value); }
    public AsyncCommand SendCommand { get; }

    public static string ToneWord(string tone) => AppText.Get(tone switch { "Positive" => "Praise", "Concern" => "Concern", _ => "NoteWord" });

    public Task LoadAsync(Guid offeringId) => RunAsync(async () =>
    {
        OfferingId = offeringId;
        Students.Clear();
        foreach (var s in (await _client.GetRosterAsync(offeringId)).OrderBy(s => s.StudentName, StringComparer.CurrentCultureIgnoreCase)) Students.Add(s);
    });

    public async Task SendAsync()
    {
        if (Student is null) { Error = AppText.Get("ChooseStudent"); return; }
        if (string.IsNullOrWhiteSpace(Summary)) { Error = AppText.Get("WriteWhatHappened"); return; }
        var kind = Tone == "Concern" ? "Behaviour" : "General";
        if (await RunAsync(() => _client.WritePastoralNoteAsync(OfferingId, Student.StudentProfileId, Tone, kind, Summary.Trim(),
                string.IsNullOrWhiteSpace(Details) ? null : Details.Trim(), ShareWithFamily)))
        {
            Notice = AppText.Get("NoteSaved");
            Summary = "";
            Details = "";
        }
    }
}

/// <summary>A student's house and points (a parent gets one per child).</summary>
public sealed class MyHouseItem
{
    public Guid StudentProfileId { get; set; }
    public string Student { get; set; } = "";
    public string? House { get; set; }
    public string? Colour { get; set; }
    public int HousePoints { get; set; }
    public int MyPoints { get; set; }
    public int Rank { get; set; }

    /// <summary>"Ali · Red house: 120 points (place 2) · Ali's points: 15".</summary>
    public string Line(bool parent) => House is null ? "" : (parent ? Student + " · " : "")
        + string.Format(AppText.Get("HouseLine"), House, HousePoints, Rank) + " · " + string.Format(AppText.Get(parent ? "ChildPoints" : "YourPoints"), MyPoints, Student);
}
