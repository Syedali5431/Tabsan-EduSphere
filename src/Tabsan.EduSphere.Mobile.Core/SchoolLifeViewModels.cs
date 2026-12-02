using System.Collections.ObjectModel;
using System.Globalization;

namespace Tabsan.EduSphere.Mobile.Core;

// Plan M19.10–M19.14 in the app: rooms and equipment (staff), message templates and groups (staff), sports (everybody) and the
// notebook (students). Signing in with a card is in SignInViewModel.

// ── Rooms and equipment ──────────────────────────────────────────────────────

public sealed class BookableItem
{
    public Guid Id { get; set; }
    /// <summary>Room or Equipment.</summary>
    public string Kind { get; set; } = "";
    public string Name { get; set; } = "";
    public string? Details { get; set; }
    public int Quantity { get; set; } = 1;
    public int? Seats { get; set; }
    public bool NeedsApproval { get; set; }
    public bool CanManage { get; set; }
    public string? Campus { get; set; }

    public bool IsEquipment => Kind == "Equipment";
    public string About => string.Join(" · ", new[] { IsEquipment ? string.Format(AppText.Get("InAll"), Quantity) : Seats is { } s ? string.Format(AppText.Get("SeatsCount"), s) : null, Campus, Details }.Where(x => !string.IsNullOrWhiteSpace(x)));
}

public sealed class RoomUse
{
    /// <summary>Lesson or Booking.</summary>
    public string Kind { get; set; } = "";
    public TimeOnly Start { get; set; }
    public TimeOnly End { get; set; }
    public string Title { get; set; } = "";
    public string? Who { get; set; }
    public int Quantity { get; set; } = 1;
    public bool Mine { get; set; }

    public string Line(bool equipment) => $"{Clock(Start)}–{Clock(End)} {(equipment ? $"{Quantity}× " : "")}{Title}{(string.IsNullOrWhiteSpace(Who) ? "" : " · " + Who)}";
    public static string Clock(TimeOnly t) => t.ToString("HH:mm", CultureInfo.InvariantCulture);
}

public sealed class RoomDayItem
{
    public BookableItem Resource { get; set; } = new();
    public List<RoomUse> Uses { get; set; } = [];

    /// <summary>What is on that day, or that it is free.</summary>
    public string Today => Uses.Count == 0 ? AppText.Get("FreeAllDay") : string.Join("\n", Uses.Select(u => u.Line(Resource.IsEquipment)));
}

public sealed class FacilityDayItem
{
    public List<RoomDayItem> Resources { get; set; } = [];
}

public sealed class RoomBookingItem
{
    public Guid Id { get; set; }
    public string Resource { get; set; } = "";
    public string Kind { get; set; } = "";
    public DateOnly Date { get; set; }
    public TimeOnly Start { get; set; }
    public TimeOnly End { get; set; }
    public int Quantity { get; set; } = 1;
    public string Purpose { get; set; } = "";
    public string Status { get; set; } = "";
    public string? DecisionNote { get; set; }
    public bool CanCancel { get; set; }

    public string Title => Kind == "Equipment" ? $"{Resource} × {Quantity}" : Resource;
    public string When => $"{Date.ToString("ddd d MMM", CultureInfo.CurrentCulture)} · {RoomUse.Clock(Start)}–{RoomUse.Clock(End)} · {Purpose}";
    public string StatusText => AppText.Get(Status switch { "Requested" => "WaitingApproval", "Booked" => "BookedState", "Declined" => "DeclinedState", _ => "CancelledState" }) + (string.IsNullOrWhiteSpace(DecisionNote) ? "" : " · " + DecisionNote);
}

public sealed class RoomsViewModel : PageViewModel
{
    private readonly EduSphereClient _client;
    private List<RoomDayItem> _all = [];
    private DateTime _date = DateTime.Today;
    private bool _equipment;

    public RoomsViewModel(EduSphereClient client) => _client = client;

    public DateTime Date { get => _date; set => Set(ref _date, value); }
    /// <summary>Equipment instead of rooms.</summary>
    public bool Equipment { get => _equipment; set => Set(ref _equipment, value); }
    public IReadOnlyList<RoomDayItem> Shown => _all.Where(r => r.Resource.IsEquipment == Equipment).ToList();
    public IReadOnlyList<RoomBookingItem> Mine { get; private set; } = [];

    public Task LoadAsync() => RunAsync(RefreshAsync);

    private async Task RefreshAsync()
    {
        _all = (await _client.GetFacilityDayAsync(DateOnly.FromDateTime(Date))).Resources;
        Mine = await _client.GetMyRoomBookingsAsync();
    }

    /// <summary>Books a room or equipment on the day in view; true when it worked.</summary>
    public async Task<bool> BookAsync(BookableItem item, TimeSpan start, TimeSpan end, int quantity, string? purpose)
    {
        if (string.IsNullOrWhiteSpace(purpose)) { Error = AppText.Get("SayWhatFor"); return false; }
        if (end <= start) { Error = AppText.Get("EndAfterStart"); return false; }
        var done = await RunAsync(async () =>
        {
            await _client.BookRoomAsync(item.Id, DateOnly.FromDateTime(Date), TimeOnly.FromTimeSpan(start), TimeOnly.FromTimeSpan(end), Math.Max(1, quantity), purpose.Trim());
            await RefreshAsync();
        });
        if (done) Notice = AppText.Get(item.NeedsApproval && !item.CanManage ? "BookingSentForApproval" : "BookedState");
        return done;
    }

    public async Task<bool> CancelAsync(RoomBookingItem booking)
    {
        var done = await RunAsync(async () => { await _client.CancelRoomBookingAsync(booking.Id); await RefreshAsync(); });
        if (done) Notice = AppText.Get("CancelledState");
        return done;
    }
}

// ── Message templates and groups ─────────────────────────────────────────────

public sealed class MessageTemplateItem
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string Subject { get; set; } = "";
    public string Body { get; set; } = "";
}

public sealed class MessageGroupItem
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public int People { get; set; }
    public string Label => $"{Name} ({People})";
}

public sealed class MessageTools
{
    public List<MessageTemplateItem> Templates { get; set; } = [];
    public List<MessageGroupItem> Groups { get; set; } = [];
    public bool Email { get; set; }
    public bool Sms { get; set; }
}

// ── Sports ───────────────────────────────────────────────────────────────────

public sealed class FixtureAnswerItem
{
    public Guid StudentProfileId { get; set; }
    public string Student { get; set; } = "";
    public bool? Coming { get; set; }
    public string? Note { get; set; }
}

public sealed class FixtureItem
{
    public Guid Id { get; set; }
    public Guid TeamId { get; set; }
    public string Team { get; set; } = "";
    public string Kind { get; set; } = "";
    public string? Title { get; set; }
    public bool IsHome { get; set; }
    public DateTime StartsAt { get; set; }
    public DateTime EndsAt { get; set; }
    public string? Place { get; set; }
    public string? Notes { get; set; }
    public bool AsksWhoIsComing { get; set; }
    public string Status { get; set; } = "";
    public string? CancelReason { get; set; }
    public int? OurScore { get; set; }
    public int? TheirScore { get; set; }
    public string? Outcome { get; set; }
    public string? Report { get; set; }
    public int? Coming { get; set; }
    public int? NotComing { get; set; }
    public int? NoAnswer { get; set; }
    public List<FixtureAnswerItem> MyAnswers { get; set; } = [];

    /// <summary>"v City School" or "Training".</summary>
    public string What => Kind == "Match" ? $"{AppText.Get("Versus")} {Title}" : Title ?? AppText.Get("Training");
    public string When
    {
        get
        {
            var start = DateTime.SpecifyKind(StartsAt, DateTimeKind.Utc).ToLocalTime();
            var end = DateTime.SpecifyKind(EndsAt, DateTimeKind.Utc).ToLocalTime();
            return string.Join(" · ", new[] { $"{start.ToString("ddd d MMM HH:mm", CultureInfo.CurrentCulture)}–{end:HH:mm}", Kind == "Match" ? AppText.Get(IsHome ? "HomeGround" : "AwayGround") : null, Place }.Where(x => !string.IsNullOrWhiteSpace(x)));
        }
    }
    public string? Result => Status == "Cancelled" ? AppText.Get("CancelledState") + (string.IsNullOrWhiteSpace(CancelReason) ? "" : ": " + CancelReason)
        : Outcome is null ? null : $"{AppText.Get(Outcome)} {OurScore}–{TheirScore}";
    public string? WhoComes => Coming is null || Status != "Planned" ? null : string.Format(AppText.Get("WhoComes"), Coming, NotComing, NoAnswer);
    public bool TakesAnswers(DateTime now) => AsksWhoIsComing && Status == "Planned" && StartsAt > now && MyAnswers.Count > 0;
    public bool Waiting(DateTime now) => TakesAnswers(now) && MyAnswers.Any(a => a.Coming is null);
}

public sealed class TeamItem
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string Sport { get; set; } = "";
    public string? Season { get; set; }
    public string? Campus { get; set; }
    public string? Coach { get; set; }
    public bool IsActive { get; set; } = true;
    public bool Mine { get; set; }
    public int Won { get; set; }
    public int Drawn { get; set; }
    public int Lost { get; set; }

    public string Line => string.Join(" · ", new[] { Sport, Season, Campus, Coach }.Where(x => !string.IsNullOrWhiteSpace(x)));
    public string? Record => Won + Drawn + Lost == 0 ? null : $"{AppText.Get("Won")} {Won} · {AppText.Get("Drawn")} {Drawn} · {AppText.Get("Lost")} {Lost}";
}

public sealed class TeamMemberItem
{
    public string Name { get; set; } = "";
    public string ClassName { get; set; } = "";
    public string? Position { get; set; }
    public bool IsCaptain { get; set; }
    public string Line => string.Join(" · ", new[] { Name, ClassName, Position, IsCaptain ? AppText.Get("Captain") : null }.Where(x => !string.IsNullOrWhiteSpace(x)));
}

public sealed class TeamDetail
{
    public TeamItem Team { get; set; } = new();
    public string? Details { get; set; }
    public bool CanCoach { get; set; }
    public bool Insider { get; set; }
    public List<TeamMemberItem> Members { get; set; } = [];
    public List<FixtureItem> Fixtures { get; set; } = [];
}

public sealed class SportsOverview
{
    public List<TeamItem> Teams { get; set; } = [];
    public List<FixtureItem> Upcoming { get; set; } = [];
    public List<FixtureItem> Results { get; set; } = [];
}

public sealed class SportOptionItem
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string? Details { get; set; }
    public int? Places { get; set; }
    public string Line => string.Join(" · ", new[] { Name, Details, Places is { } p ? string.Format(AppText.Get("PlacesCount"), p) : null }.Where(x => !string.IsNullOrWhiteSpace(x)));
}

public sealed class SportRoundItem
{
    public Guid RoundId { get; set; }
    public Guid StudentProfileId { get; set; }
    public string Student { get; set; } = "";
    public string Name { get; set; } = "";
    public string? Details { get; set; }
    public int ChoicesEach { get; set; }
    public DateTime ClosesAt { get; set; }
    public bool TakesChoices { get; set; }
    public bool Published { get; set; }
    public List<SportOptionItem> Options { get; set; } = [];
    public List<Guid> Chosen { get; set; } = [];
    public string? Given { get; set; }

    public bool Waiting => TakesChoices && Chosen.Count == 0;
    public string Status => Published ? Given is null ? AppText.Get("NoSportYet") : string.Format(AppText.Get("SportIs"), Given)
        : TakesChoices ? string.Format(AppText.Get("ChooseSportsUntil"), ChoicesEach, DateTime.SpecifyKind(ClosesAt, DateTimeKind.Utc).ToLocalTime().ToString("d MMMM HH:mm", CultureInfo.CurrentCulture))
        : AppText.Get("SportsClosed");
}

public sealed class SportsViewModel : PageViewModel
{
    private readonly EduSphereClient _client;
    public SportsViewModel(EduSphereClient client) => _client = client;

    public bool IsParent => _client.Session?.Role == "Parent";
    public SportsOverview Overview { get; private set; } = new();
    public IReadOnlyList<SportRoundItem> Rounds { get; private set; } = [];

    public Task LoadAsync() => RunAsync(async () =>
    {
        Overview = await _client.GetSportsAsync();
        Rounds = _client.Session?.Role is "Student" or "Parent" ? await _client.GetMySportRoundsAsync() : [];
    });

    /// <summary>Sends the choices, best first; true when they were kept.</summary>
    public async Task<bool> ChooseAsync(SportRoundItem round, IReadOnlyList<Guid?> choices)
    {
        var chosen = choices.Where(c => c is not null).Select(c => c!.Value).Distinct().ToList();
        if (chosen.Count == 0) { Error = AppText.Get("ChooseASport"); return false; }
        var done = await RunAsync(async () => Rounds = await _client.ChooseSportsAsync(round.RoundId, round.StudentProfileId, chosen));
        if (done) Notice = AppText.Get("Saved");
        return done;
    }
}

public sealed class TeamViewModel : PageViewModel
{
    private readonly EduSphereClient _client;
    private readonly Guid _id;

    public TeamViewModel(EduSphereClient client, Guid id) => (_client, _id) = (client, id);

    public bool IsParent => _client.Session?.Role == "Parent";
    public TeamDetail? Detail { get; private set; }
    public IReadOnlyList<FixtureItem> Coming(DateTime now) => (Detail?.Fixtures ?? []).Where(f => f.Status == "Planned" && f.EndsAt >= now).OrderBy(f => f.StartsAt).ToList();
    public IReadOnlyList<FixtureItem> Past(DateTime now) => (Detail?.Fixtures ?? []).Except(Coming(now)).OrderByDescending(f => f.StartsAt).ToList();

    public Task LoadAsync() => RunAsync(async () => Detail = await _client.GetTeamAsync(_id));

    public async Task<bool> ReplyAsync(FixtureItem fixture, FixtureAnswerItem who, bool coming, string? note)
    {
        var done = await RunAsync(async () => Detail = await _client.ReplyFixtureAsync(fixture.Id, who.StudentProfileId, coming, string.IsNullOrWhiteSpace(note) ? null : note.Trim()) ?? Detail);
        if (done) Notice = AppText.Get("Saved");
        return done;
    }

    /// <summary>A coach enters the score of a match that has started.</summary>
    public async Task<bool> RecordAsync(FixtureItem fixture, string? us, string? them, string? report)
    {
        int? Score(string? s) => int.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out var n) ? n : null;
        var (a, b) = (Score(us), Score(them));
        if ((a is null || b is null) && string.IsNullOrWhiteSpace(report)) { Error = AppText.Get("EnterScore"); return false; }
        var done = await RunAsync(async () => Detail = await _client.RecordFixtureAsync(fixture.Id, a, b, string.IsNullOrWhiteSpace(report) ? null : report.Trim()) ?? Detail);
        if (done) Notice = AppText.Get("Saved");
        return done;
    }
}

// ── The notebook ─────────────────────────────────────────────────────────────

public sealed class NoteItem
{
    public Guid Id { get; set; }
    public Guid? CourseOfferingId { get; set; }
    public string? Course { get; set; }
    public string Title { get; set; } = "";
    public string Body { get; set; } = "";
    public string? PageTitle { get; set; }
    public bool IsPinned { get; set; }
    public DateTime UpdatedAt { get; set; }

    public string Heading => (IsPinned ? "📌 " : "") + Title;
    public string Line => string.Join(" · ", new[] { Course ?? AppText.Get("NoCourse"), PageTitle, HomeViewModel.ShortDate(UpdatedAt, DateTime.UtcNow) }.Where(x => !string.IsNullOrWhiteSpace(x)));
}

public sealed class NotebookCourse
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public int Notes { get; set; }
}

public sealed class NotebookData
{
    public List<NoteItem> Notes { get; set; } = [];
    public List<NotebookCourse> Courses { get; set; } = [];
    public int Total { get; set; }
}

/// <summary>A student's notes: all of them, or one course's.</summary>
public sealed class NotebookViewModel : PageViewModel
{
    private readonly EduSphereClient _client;
    private string _search = "";

    public NotebookViewModel(EduSphereClient client, Guid? offeringId = null)
    {
        _client = client;
        OfferingId = offeringId;
        LoadCommand = new AsyncCommand(LoadAsync);
    }

    public Guid? OfferingId { get; }
    public string Search { get => _search; set => Set(ref _search, value); }
    public ObservableCollection<NoteItem> Notes { get; } = [];
    public List<NotebookCourse> Courses { get; private set; } = [];
    public AsyncCommand LoadCommand { get; }

    public Task LoadAsync() => RunAsync(async () =>
    {
        var data = await _client.GetNotebookAsync(OfferingId, Search);
        Courses = data.Courses;
        Notes.Clear();
        foreach (var n in data.Notes) Notes.Add(n);
    });
}

/// <summary>One note: new, changed or deleted.</summary>
public sealed class NoteViewModel : PageViewModel
{
    private readonly EduSphereClient _client;
    private string _title = "", _body = "";
    private bool _isPinned;
    private int _courseIndex;

    public NoteViewModel(EduSphereClient client, NoteItem? note, IReadOnlyList<NotebookCourse> courses, Guid? offeringId)
    {
        _client = client;
        Note = note;
        Courses = courses;
        (_title, _body, _isPinned) = (note?.Title ?? "", note?.Body ?? "", note?.IsPinned ?? false);
        var course = note is null ? offeringId : note.CourseOfferingId;
        _courseIndex = course is { } c ? courses.ToList().FindIndex(x => x.Id == c) + 1 : 0;
    }

    public NoteItem? Note { get; }
    public IReadOnlyList<NotebookCourse> Courses { get; }
    /// <summary>"No course" first.</summary>
    public List<string> CourseNames => [AppText.Get("NoCourse"), .. Courses.Select(c => c.Name)];
    public int CourseIndex { get => _courseIndex; set => Set(ref _courseIndex, value); }
    public string Title { get => _title; set => Set(ref _title, value); }
    public string Body { get => _body; set => Set(ref _body, value); }
    public bool IsPinned { get => _isPinned; set => Set(ref _isPinned, value); }

    public async Task<bool> SaveAsync()
    {
        if (string.IsNullOrWhiteSpace(Body) && string.IsNullOrWhiteSpace(Title)) { Error = AppText.Get("WriteNote"); return false; }
        Guid? course = CourseIndex > 0 && CourseIndex <= Courses.Count ? Courses[CourseIndex - 1].Id : null;
        return await RunAsync(() => _client.SaveNoteAsync(Note?.Id, course, Title.Trim(), Body, IsPinned, Note?.UpdatedAt));
    }

    public Task<bool> DeleteAsync() => Note is null ? Task.FromResult(true) : RunAsync(() => _client.DeleteNoteAsync(Note.Id));
}
