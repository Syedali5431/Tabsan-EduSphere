using Tabsan.EduSphere.Mobile.Core;

namespace Tabsan.EduSphere.Mobile.Pages;

/// <summary>Plan M19.10: staff see a day's rooms or equipment with what is on, book, and cancel their bookings.</summary>
public sealed class RoomsPage : ContentPage
{
	private readonly RoomsViewModel _vm;
	private readonly VerticalStackLayout _list = new() { Spacing = 10 };
	private bool _mine;

	public RoomsPage(RoomsViewModel vm)
	{
		_vm = vm;
		BindingContext = vm;
		Title = Ui.T("RoomsEquipment");
		var date = new DatePicker { Date = vm.Date, MinimumDate = DateTime.Today, Format = "ddd d MMM yyyy", AutomationId = "rooms-date" };
		date.DateSelected += async (_, e) => { if (vm.Date != e.NewDate) { vm.Date = e.NewDate; await ReloadAsync(); } };
		var kind = new Picker { ItemsSource = new List<string> { Ui.T("Rooms"), Ui.T("Equipment"), Ui.T("MyBookingsTitle") }, SelectedIndex = 0, AutomationId = "rooms-kind" };
		kind.SelectedIndexChanged += (_, _) => { vm.Equipment = kind.SelectedIndex == 1; _mine = kind.SelectedIndex == 2; Render(); };
		var bar = new Grid { ColumnSpacing = 8, ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star) } };
		bar.Add(Ui.Field(date), 0);
		bar.Add(Ui.Field(kind), 1);
		Content = Ui.Page(Title, vm, bar, _list).Content;
		Ui.ApplyDirection(this);
	}

	private async Task ReloadAsync() { await _vm.LoadAsync(); Render(); }

	private void Render()
	{
		_list.Clear();
		if (_mine)
		{
			if (_vm.Mine.Count == 0) _list.Add(Ui.Small(Ui.T("NoRoomBookings")));
			foreach (var b in _vm.Mine)
			{
				var lines = Ui.Lines(Ui.Title(b.Title), Ui.Small(b.When), Ui.Small(b.StatusText));
				if (b.CanCancel)
				{
					var cancel = Ui.Secondary(Ui.T("CancelBooking"));
					cancel.AutomationId = "room-cancel";
					cancel.Clicked += async (_, _) =>
					{
						if (await DisplayAlert(b.Title, Ui.T("CancelBookingAsk"), Ui.T("CancelBooking"), Ui.T("Back")) && await _vm.CancelAsync(b)) Render();
					};
					lines.Add(cancel);
				}
				_list.Add(Ui.Card(lines));
			}
			return;
		}
		if (_vm.Shown.Count == 0) _list.Add(Ui.Small(Ui.T("NothingToBook")));
		foreach (var r in _vm.Shown)
		{
			var uses = Ui.Small(r.Today);
			if (r.Uses.Count == 0) uses.TextColor = Ui.Good;
			var book = Ui.Secondary(Ui.T("Book"));
			book.AutomationId = "room-book";
			book.VerticalOptions = LayoutOptions.Center;
			book.Clicked += async (_, _) => await Navigation.PushAsync(new BookRoomPage(_vm, r));
			_list.Add(Ui.Card(Ui.Row(null, Ui.Lines(Ui.Title(r.Resource.Name), Ui.Small(r.Resource.About), uses), book)));
		}
	}

	protected override async void OnAppearing()
	{
		base.OnAppearing();
		await ReloadAsync();
	}
}

public sealed class BookRoomPage : ContentPage
{
	public BookRoomPage(RoomsViewModel vm, RoomDayItem item)
	{
		BindingContext = vm;
		Title = item.Resource.Name;
		var purpose = new Entry { Placeholder = Ui.T("WhatFor"), MaxLength = 200, AutomationId = "room-purpose" };
		var start = new TimePicker { Time = new TimeSpan(14, 0, 0), Format = "HH:mm", AutomationId = "room-start" };
		var end = new TimePicker { Time = new TimeSpan(15, 0, 0), Format = "HH:mm", AutomationId = "room-end" };
		var quantity = new Entry { Text = "1", Keyboard = Keyboard.Numeric, AutomationId = "room-quantity" };
		var times = new Grid { ColumnSpacing = 8, ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star) } };
		times.Add(Ui.Lines(Ui.Small(Ui.T("FromTime")), Ui.Field(start)), 0);
		times.Add(Ui.Lines(Ui.Small(Ui.T("ToTime")), Ui.Field(end)), 1);
		var book = Ui.Primary(Ui.T("Book"));
		book.AutomationId = "room-save";
		book.Clicked += async (_, _) =>
		{
			if (await vm.BookAsync(item.Resource, start.Time, end.Time, int.TryParse(quantity.Text, out var q) ? q : 1, purpose.Text)) await Navigation.PopAsync();
		};
		var form = new VerticalStackLayout { Spacing = 10, Children = { Ui.Small(vm.Date.ToString("dddd d MMMM yyyy")), Ui.Field(purpose), times } };
		if (item.Resource.IsEquipment) form.Add(Ui.Lines(Ui.Small(Ui.T("HowMany") + " (" + item.Resource.About + ")"), Ui.Field(quantity)));
		if (item.Resource.NeedsApproval && !item.Resource.CanManage) form.Add(Ui.Small(Ui.T("BookingNeedsApproval")));
		form.Add(book);
		Content = Ui.Page(Title, vm, Ui.Card(form, padding: 16), Ui.Heading(Ui.T("OnThatDay")), Ui.Small(item.Today)).Content;
		Ui.ApplyDirection(this);
	}
}

/// <summary>Plan M19.12: choosing a sport, the teams, and the school's matches and results.</summary>
public sealed class SportsPage : ContentPage
{
	private readonly SportsViewModel _vm;
	private readonly EduSphereClient _client;
	private readonly VerticalStackLayout _list = new() { Spacing = 10 };

	public SportsPage(SportsViewModel vm, EduSphereClient client)
	{
		(_vm, _client) = (vm, client);
		BindingContext = vm;
		Title = Ui.T("Sports");
		Content = Ui.Page(Title, vm, _list).Content;
		Ui.ApplyDirection(this);
	}

	private void Render()
	{
		_list.Clear();
		foreach (var r in _vm.Rounds) _list.Add(Round(r));
		var o = _vm.Overview;
		_list.Add(Ui.Heading(Ui.T("ComingUp")));
		if (o.Upcoming.Count == 0) _list.Add(Ui.Small(Ui.T("NothingPlanned")));
		foreach (var f in o.Upcoming.Take(10)) _list.Add(Open(Ui.Card(Ui.Row(null, Ui.Lines(Ui.Title($"{f.Team} {f.What}"), Ui.Small(f.When)), f.Waiting(DateTime.UtcNow) ? Ui.Chip(Ui.T("AreYouComing"), Ui.Warn) : Ui.Chevron())), f.TeamId));
		if (o.Results.Count > 0) _list.Add(Ui.Heading(Ui.T("Results")));
		foreach (var f in o.Results.Take(10)) _list.Add(Open(Ui.Card(Ui.Row(null, Ui.Lines(Ui.Title($"{f.Team} {f.What}"), Ui.Small(f.When)), f.Result is { } x ? Ui.Chip(x, SportsCards.Color(f)) : Ui.Chevron())), f.TeamId));
		_list.Add(Ui.Heading(Ui.T("Teams")));
		if (o.Teams.Count == 0) _list.Add(Ui.Small(Ui.T("NoTeams")));
		foreach (var t in o.Teams.Where(t => t.IsActive))
		{
			var lines = Ui.Lines(Ui.Title(t.Name), Ui.Small(t.Line));
			if (t.Record is { } record) lines.Add(Ui.Small(record));
			_list.Add(Open(Ui.Card(Ui.Row(null, lines, t.Mine ? Ui.Chip(Ui.T("YourTeam"), Ui.Accent) : Ui.Chevron())), t.Id));
		}
	}

	private Border Open(Border card, Guid team)
	{
		var tap = new TapGestureRecognizer();
		tap.Tapped += async (_, _) => await Navigation.PushAsync(new TeamPage(new TeamViewModel(_client, team)));
		card.GestureRecognizers.Add(tap);
		card.AutomationId = "sport-card";
		return card;
	}

	private View Round(SportRoundItem r)
	{
		var lines = new VerticalStackLayout { Spacing = 8, Children = { Ui.Title(_vm.IsParent ? $"{r.Name} · {r.Student}" : r.Name, 17) } };
		if (!string.IsNullOrWhiteSpace(r.Details)) lines.Add(Ui.Small(r.Details));
		var status = Ui.Body(r.Status);
		if (r.Given is not null) { status.FontSize = 18; status.FontAttributes = FontAttributes.Bold; }
		lines.Add(status);
		if (!r.TakesChoices) return Ui.Card(lines, padding: 14);
		var pickers = new List<Picker>();
		var names = new List<string> { "—" };
		names.AddRange(r.Options.Select(x => x.Name));
		for (var i = 0; i < r.ChoicesEach; i++)
		{
			var chosen = i < r.Chosen.Count ? r.Options.FindIndex(x => x.Id == r.Chosen[i]) + 1 : 0;
			var picker = new Picker { Title = string.Format(Ui.T("ChoiceNumber"), i + 1), ItemsSource = names, SelectedIndex = chosen, AutomationId = "sport-choice" };
			pickers.Add(picker);
			lines.Add(Ui.Small(string.Format(Ui.T("ChoiceNumber"), i + 1)));
			lines.Add(Ui.Field(picker));
		}
		var save = Ui.Primary(Ui.T("SaveChoices"));
		save.AutomationId = "sport-save";
		save.Clicked += async (_, _) => { if (await _vm.ChooseAsync(r, pickers.Select(p => p.SelectedIndex > 0 ? (Guid?)r.Options[p.SelectedIndex - 1].Id : null).ToList())) Render(); };
		lines.Add(save);
		foreach (var x in r.Options.Where(x => x.Details is not null || x.Places is not null)) lines.Add(Ui.Small("• " + x.Line));
		return Ui.Card(lines, padding: 14);
	}

	protected override async void OnAppearing()
	{
		base.OnAppearing();
		await _vm.LoadAsync();
		Render();
	}
}

internal static class SportsCards
{
	public static Color Color(FixtureItem f) => f.Status == "Cancelled" ? Ui.Bad : f.Outcome switch { "Won" => Ui.Good, "Lost" => Ui.Bad, _ => Ui.Sky };
}

/// <summary>A team: its fixtures (saying who is coming), results (a coach enters them) and, for its families, the members.</summary>
public sealed class TeamPage : ContentPage
{
	private readonly TeamViewModel _vm;
	private readonly VerticalStackLayout _list = new() { Spacing = 10 };

	public TeamPage(TeamViewModel vm)
	{
		_vm = vm;
		BindingContext = vm;
		Title = Ui.T("Sports");
		Content = Ui.Page(Title, vm, _list).Content;
		Ui.ApplyDirection(this);
	}

	private void Render()
	{
		_list.Clear();
		if (_vm.Detail is not { } d) return;
		Title = d.Team.Name;
		var now = DateTime.UtcNow;
		_list.Add(Ui.Banner(new VerticalStackLayout { Spacing = 4, Children = { Ui.OnBanner(d.Team.Name, 20, bold: true), Ui.OnBanner(d.Team.Line, 13, opacity: 0.85), Ui.OnBanner(d.Team.Record, 13, opacity: 0.85) } }));
		if (!string.IsNullOrWhiteSpace(d.Details)) _list.Add(Ui.Body(d.Details));
		_list.Add(Ui.Heading(Ui.T("ComingUp")));
		if (_vm.Coming(now).Count == 0) _list.Add(Ui.Small(Ui.T("NothingPlanned")));
		foreach (var f in _vm.Coming(now)) _list.Add(Card(f, d, now));
		if (_vm.Past(now).Count > 0) _list.Add(Ui.Heading(Ui.T("Results")));
		foreach (var f in _vm.Past(now)) _list.Add(Card(f, d, now));
		if (d.Insider)
		{
			_list.Add(Ui.Heading($"{Ui.T("Team")} ({d.Members.Count})"));
			_list.Add(Ui.Card(Ui.Lines(d.Members.Select(m => (View)Ui.Body(m.Line)).ToArray())));
		}
	}

	private View Card(FixtureItem f, TeamDetail d, DateTime now)
	{
		var lines = new VerticalStackLayout { Spacing = 6, Children = { Ui.Row(null, Ui.Lines(Ui.Title(f.What, 16), Ui.Small(f.When)), f.Result is { } r ? Ui.Chip(r, SportsCards.Color(f)) : null) } };
		if (!string.IsNullOrWhiteSpace(f.Notes)) lines.Add(Ui.Small(f.Notes));
		if (!string.IsNullOrWhiteSpace(f.Report)) lines.Add(Ui.Body(f.Report));
		if (f.WhoComes is { } comes) lines.Add(Ui.Small(comes));
		if (f.TakesAnswers(now))
			foreach (var a in f.MyAnswers)
			{
				var question = a.Coming is null ? Ui.T("AreYouComing") : Ui.T(a.Coming.Value ? "ComingYes" : "ComingNo");
				lines.Add(Ui.Small(_vm.IsParent ? $"{a.Student}: {question}" : question));
				var note = new Entry { Placeholder = Ui.T("NoteOptional"), Text = a.Note, MaxLength = 300, AutomationId = "fixture-note" };
				lines.Add(Ui.Field(note));
				var buttons = new Grid { ColumnSpacing = 8, ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star) } };
				foreach (var (key, coming, column) in new[] { ("ComingYes", true, 0), ("ComingNo", false, 1) })
				{
					var b = a.Coming == coming ? Ui.Primary(Ui.T(key)) : Ui.Secondary(Ui.T(key));
					b.AutomationId = coming ? "fixture-yes" : "fixture-no";
					b.Clicked += async (_, _) => { if (await _vm.ReplyAsync(f, a, coming, note.Text)) Render(); };
					buttons.Add(b, column);
				}
				lines.Add(buttons);
			}
		if (d.CanCoach && f.Status == "Planned" && f.StartsAt <= now)
		{
			var us = new Entry { Placeholder = Ui.T("Us"), Keyboard = Keyboard.Numeric, AutomationId = "score-us" };
			var them = new Entry { Placeholder = Ui.T("Them"), Keyboard = Keyboard.Numeric, AutomationId = "score-them" };
			var report = new Editor { Placeholder = Ui.T("ReportOptional"), AutoSize = EditorAutoSizeOption.TextChanges, MaxLength = 4000 };
			var scores = new Grid { ColumnSpacing = 8, ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star) } };
			scores.Add(Ui.Field(us), 0);
			scores.Add(Ui.Field(them), 1);
			var save = Ui.Primary(Ui.T("SaveResult"));
			save.AutomationId = "score-save";
			save.Clicked += async (_, _) => { if (await _vm.RecordAsync(f, us.Text, them.Text, report.Text)) Render(); };
			lines.Add(scores);
			lines.Add(Ui.Field(report));
			lines.Add(save);
		}
		return Ui.Card(lines, padding: 14);
	}

	protected override async void OnAppearing()
	{
		base.OnAppearing();
		await _vm.LoadAsync();
		Render();
	}
}

/// <summary>Plan M19.13: a student's notes (all, or one course's).</summary>
public sealed class NotebookPage : ContentPage
{
	private readonly NotebookViewModel _vm;

	public NotebookPage(NotebookViewModel vm, EduSphereClient client)
	{
		_vm = vm;
		BindingContext = vm;
		Title = Ui.T("MyNotebook");
		var search = new Entry { Placeholder = Ui.T("SearchNotes"), ReturnType = ReturnType.Search, ReturnCommand = vm.LoadCommand, AutomationId = "note-search" };
		search.SetBinding(Entry.TextProperty, nameof(NotebookViewModel.Search));
		var add = Ui.Primary(Ui.T("NewNote"));
		add.AutomationId = "note-new";
		add.Clicked += async (_, _) => await Navigation.PushAsync(new NotePage(new NoteViewModel(client, null, vm.Courses, vm.OfferingId)));
		var list = new VerticalStackLayout { Spacing = 8 };
		BindableLayout.SetItemsSource(list, vm.Notes);
		BindableLayout.SetItemTemplate(list, new DataTemplate(() =>
		{
			var title = Ui.Title();
			title.SetBinding(Label.TextProperty, nameof(NoteItem.Heading));
			var line = Ui.Small();
			line.SetBinding(Label.TextProperty, nameof(NoteItem.Line));
			var body = Ui.Body();
			body.MaxLines = 3;
			body.LineBreakMode = LineBreakMode.TailTruncation;
			body.SetBinding(Label.TextProperty, nameof(NoteItem.Body));
			var card = Ui.Card(Ui.Lines(title, line, body));
			var tap = new TapGestureRecognizer();
			tap.Tapped += async (_, _) => { if (card.BindingContext is NoteItem n) await Navigation.PushAsync(new NotePage(new NoteViewModel(client, n, vm.Courses, null))); };
			card.GestureRecognizers.Add(tap);
			return card;
		}));
		Content = Ui.Page(Title, vm, Ui.Small(Ui.T("OnlyYouSeeNotes")), add, Ui.Field(search), list).Content;
		Ui.ApplyDirection(this);
	}

	protected override async void OnAppearing()
	{
		base.OnAppearing();
		await _vm.LoadAsync();
	}
}

public sealed class NotePage : ContentPage
{
	public NotePage(NoteViewModel vm)
	{
		BindingContext = vm;
		Title = Ui.T(vm.Note is null ? "NewNote" : "Note");
		var title = new Entry { Placeholder = Ui.T("TitleOptional"), MaxLength = 150, AutomationId = "note-title" };
		title.SetBinding(Entry.TextProperty, nameof(NoteViewModel.Title));
		var body = new Editor { Placeholder = Ui.T("WriteNote"), AutoSize = EditorAutoSizeOption.TextChanges, MinimumHeightRequest = 180, MaxLength = 20000, AutomationId = "note-body" };
		body.SetBinding(Editor.TextProperty, nameof(NoteViewModel.Body));
		var course = new Picker { ItemsSource = vm.CourseNames, SelectedIndex = vm.CourseIndex, AutomationId = "note-course" };
		course.SelectedIndexChanged += (_, _) => vm.CourseIndex = course.SelectedIndex;
		var pin = new CheckBox { IsChecked = vm.IsPinned };
		pin.CheckedChanged += (_, e) => vm.IsPinned = e.Value;
		var save = Ui.Primary(Ui.T("Save"));
		save.AutomationId = "note-save";
		save.Clicked += async (_, _) => { if (await vm.SaveAsync()) await Navigation.PopAsync(); };
		var form = new VerticalStackLayout { Spacing = 10, Children = { Ui.Field(title), Ui.Field(body), Ui.Field(course), MedicalTicks.Tick(pin, Ui.T("KeepAtTop")), save } };
		if (vm.Note is not null)
		{
			var delete = Ui.Danger(Ui.T("DeleteNote"));
			delete.AutomationId = "note-delete";
			delete.Clicked += async (_, _) => { if (await DisplayAlert(vm.Note.Title, Ui.T("DeleteNoteAsk"), Ui.T("DeleteNote"), Ui.T("Back")) && await vm.DeleteAsync()) await Navigation.PopAsync(); };
			form.Add(delete);
		}
		Content = Ui.Page(Title, vm, Ui.Card(form, padding: 16)).Content;
		Ui.ApplyDirection(this);
	}
}
