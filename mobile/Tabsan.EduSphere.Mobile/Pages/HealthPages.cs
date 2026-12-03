using Tabsan.EduSphere.Mobile.Core;

namespace Tabsan.EduSphere.Mobile.Pages;

// Parents: a child's medical details (and adding to them), and excursions (consent and payment in one step).

/// <summary>A child's medical details: conditions and allergies, medicines, the family doctor and sick-bay visits.</summary>
public sealed class MedicalPage : ContentPage
{
	private readonly MedicalViewModel _vm;

	public MedicalPage(MedicalViewModel vm, EduSphereClient client)
	{
		_vm = vm;
		BindingContext = vm;
		Title = Ui.T("MedicalDetails");

		var conditions = new VerticalStackLayout { Spacing = 8 };
		BindableLayout.SetItemsSource(conditions, vm.Conditions);
		BindableLayout.SetEmptyView(conditions, Ui.Empty(Ui.T("NoneRecorded"), vm));
		BindableLayout.SetItemTemplate(conditions, new DataTemplate(() =>
		{
			var name = Ui.Title();
			name.SetBinding(Label.TextProperty, nameof(MedicalConditionItem.Name));
			var sub = Ui.Small();
			sub.SetBinding(Label.TextProperty, nameof(MedicalConditionItem.Subtitle));
			var details = Ui.Body();
			details.SetBinding(Label.TextProperty, nameof(MedicalConditionItem.Details));
			return Ui.Card(Ui.Lines(name, sub, details), padding: 12);
		}));

		var medicines = new VerticalStackLayout { Spacing = 8 };
		BindableLayout.SetItemsSource(medicines, vm.Medications);
		BindableLayout.SetEmptyView(medicines, Ui.Empty(Ui.T("NoneRecorded"), vm));
		BindableLayout.SetItemTemplate(medicines, new DataTemplate(() =>
		{
			var name = Ui.Title();
			name.SetBinding(Label.TextProperty, nameof(MedicationItem.Name));
			var sub = Ui.Small();
			sub.SetBinding(Label.TextProperty, nameof(MedicationItem.Subtitle));
			var how = Ui.Body();
			how.SetBinding(Label.TextProperty, nameof(MedicationItem.Instructions));
			return Ui.Card(Ui.Lines(name, sub, how), padding: 12);
		}));

		var visits = new VerticalStackLayout { Spacing = 8 };
		BindableLayout.SetItemsSource(visits, vm.Visits);
		BindableLayout.SetEmptyView(visits, Ui.Empty(Ui.T("NoVisits"), vm));
		BindableLayout.SetItemTemplate(visits, new DataTemplate(() =>
		{
			var when = Ui.Title(size: 14);
			when.SetBinding(Label.TextProperty, nameof(SickBayVisitItem.When));
			var what = Ui.Body();
			what.SetBinding(Label.TextProperty, nameof(SickBayVisitItem.Summary));
			return Ui.Card(Ui.Lines(when, what), padding: 12);
		}));

		var add = Ui.Primary(Ui.T("AddMedical"));
		add.AutomationId = "medical-add";
		add.Clicked += async (_, _) => await Navigation.PushAsync(new AddMedicalPage(new AddMedicalViewModel(client, vm.StudentProfileId)));

		var doctor = new Entry { Placeholder = Ui.T("FamilyDoctor"), MaxLength = 200 };
		doctor.SetBinding(Entry.TextProperty, nameof(MedicalViewModel.DoctorName));
		var phone = new Entry { Placeholder = Ui.T("DoctorPhone"), MaxLength = 40, Keyboard = Keyboard.Telephone };
		phone.SetBinding(Entry.TextProperty, nameof(MedicalViewModel.DoctorPhone));
		var notes = new Editor { Placeholder = Ui.T("AnythingElseSchool"), AutoSize = EditorAutoSizeOption.TextChanges, MinimumHeightRequest = 70, MaxLength = 2000 };
		notes.SetBinding(Editor.TextProperty, nameof(MedicalViewModel.Notes));
		var save = Ui.Secondary(Ui.T("Save"));
		save.AutomationId = "medical-save-doctor";
		save.Clicked += async (_, _) => await vm.SaveDoctorAsync();

		var page = Ui.Page(Title, vm,
			Ui.Title(vm.Student, 18),
			Ui.Small(Ui.T("MedicalIntro")),
			add,
			Ui.Heading(Ui.T("ConditionsAndAllergies")), conditions,
			Ui.Heading(Ui.T("Medicines")), medicines,
			Ui.Heading(Ui.T("FamilyDoctor")), Ui.Field(doctor), Ui.Field(phone), Ui.Field(notes), save,
			Ui.Heading(Ui.T("SickBayVisits")), visits);
		Content = page.Content;
		Ui.ApplyDirection(this);
	}

	protected override async void OnAppearing()
	{
		base.OnAppearing();
		await _vm.LoadAsync();
	}
}

/// <summary>A parent adds a condition, an allergy or a medicine; the school checks it.</summary>
public sealed class AddMedicalPage : ContentPage
{
	public AddMedicalPage(AddMedicalViewModel vm)
	{
		BindingContext = vm;
		Title = Ui.T("AddMedical");
		var kinds = AddMedicalViewModel.Kinds.ToList();
		var kind = new Picker { Title = Ui.T("WhatIsIt"), ItemsSource = kinds.Select(AddMedicalViewModel.KindText).ToList(), SelectedIndex = 0, AutomationId = "medical-kind" };
		var severities = AddMedicalViewModel.Severities.ToList();
		var severity = new Picker { Title = Ui.T("HowSerious"), ItemsSource = severities.Select(MedicalViewModel.SeverityText).ToList(), SelectedIndex = 1, AutomationId = "medical-severity" };
		severity.SelectedIndexChanged += (_, _) => { if (severity.SelectedIndex >= 0) vm.Severity = severities[severity.SelectedIndex]; };
		var name = new Entry { Placeholder = Ui.T("MedicalName"), MaxLength = 200, AutomationId = "medical-name" };
		name.SetBinding(Entry.TextProperty, nameof(AddMedicalViewModel.Name));
		var details = new Entry { MaxLength = 1000, AutomationId = "medical-details" };
		details.SetBinding(Entry.TextProperty, nameof(AddMedicalViewModel.Details));
		var todo = new Editor { AutoSize = EditorAutoSizeOption.TextChanges, MinimumHeightRequest = 80, MaxLength = 2000, AutomationId = "medical-todo" };
		todo.SetBinding(Editor.TextProperty, nameof(AddMedicalViewModel.WhatToDo));
		var held = new CheckBox { AutomationId = "medical-held" };
		held.SetBinding(CheckBox.IsCheckedProperty, nameof(AddMedicalViewModel.HeldAtSchool));
		var hasExpiry = new CheckBox { AutomationId = "medical-has-expiry" };
		hasExpiry.SetBinding(CheckBox.IsCheckedProperty, nameof(AddMedicalViewModel.HasExpiry));
		var expiry = new DatePicker { MinimumDate = DateTime.Today.AddYears(-1), MaximumDate = DateTime.Today.AddYears(10), AutomationId = "medical-expiry" };
		expiry.SetBinding(DatePicker.DateProperty, nameof(AddMedicalViewModel.ExpiresOn));
		var expiryField = Ui.Field(expiry);
		expiryField.SetBinding(IsVisibleProperty, nameof(AddMedicalViewModel.HasExpiry));
		var medicineOnly = new VerticalStackLayout
		{
			Spacing = 8,
			Children =
			{
				MedicalTicks.Tick(held, Ui.T("SchoolKeepsSupply")),
				MedicalTicks.Tick(hasExpiry, Ui.T("HasExpiryDate")),
				expiryField
			}
		};
		var severityField = Ui.Field(severity);
		void Shape()
		{
			var medicine = vm.IsMedicine;
			medicineOnly.IsVisible = medicine;
			severityField.IsVisible = !medicine;
			details.Placeholder = Ui.T(medicine ? "Dose" : "SignsToWatch");
			todo.Placeholder = Ui.T(medicine ? "WhenAndHow" : "WhatStaffShouldDo");
		}
		kind.SelectedIndexChanged += (_, _) => { if (kind.SelectedIndex >= 0) vm.Kind = kinds[kind.SelectedIndex]; Shape(); };
		Shape();
		var save = Ui.Primary(Ui.T("SendToSchool"));
		save.AutomationId = "medical-send";
		save.Clicked += async (_, _) =>
		{
			await vm.SaveAsync();
			if (vm.Saved) { await Task.Delay(1200); await Navigation.PopAsync(); }
		};
		Content = Ui.Page(Title, vm, Ui.Small(Ui.T("SchoolChecksIt")), Ui.Field(kind), Ui.Field(name), severityField, Ui.Field(details), Ui.Field(todo), medicineOnly, save).Content;
		Ui.ApplyDirection(this);
	}
}

/// <summary>The family's excursions: waiting for an answer first.</summary>
public sealed class ExcursionsPage : ContentPage
{
	private readonly ExcursionsViewModel _vm;

	public ExcursionsPage(ExcursionsViewModel vm, EduSphereClient client)
	{
		_vm = vm;
		BindingContext = vm;
		Title = Ui.T("Excursions");
		var list = new CollectionView
		{
			ItemsSource = vm.Items,
			SelectionMode = SelectionMode.Single,
			Header = new ContentView { HeightRequest = 8 },
			Footer = new ContentView { HeightRequest = 16 },
			EmptyView = new ContentView { Padding = 16, Content = Ui.Empty(Ui.T("NoExcursions"), vm) },
			ItemTemplate = new DataTemplate(() =>
			{
				var title = Ui.Title();
				title.SetBinding(Label.TextProperty, nameof(FamilyExcursionItem.Title));
				var when = Ui.Small();
				when.SetBinding(Label.TextProperty, new MultiBinding { Bindings = { new Binding(nameof(FamilyExcursionItem.When)), new Binding(nameof(FamilyExcursionItem.ForWhom)) }, StringFormat = "{0} · {1}" });
				var cost = Ui.Small();
				cost.SetBinding(Label.TextProperty, nameof(FamilyExcursionItem.CostText));
				var state = Ui.Body();
				state.SetBinding(Label.TextProperty, nameof(FamilyExcursionItem.State));
				state.FontAttributes = FontAttributes.Bold;
				return new ContentView { Padding = new Thickness(16, 6, 16, 0), Content = Ui.Card(Ui.Row(null, Ui.Lines(title, when, cost, state), Ui.Chevron()), padding: 12) };
			})
		};
		list.SelectionChanged += async (_, e) =>
		{
			if (e.CurrentSelection.FirstOrDefault() is not FamilyExcursionItem item) return;
			list.SelectedItem = null;
			await Navigation.PushAsync(new ExcursionAnswerPage(new ExcursionAnswerViewModel(client, item)));
		};
		var refresh = new RefreshView { Content = list, Command = vm.LoadCommand };
		refresh.SetBinding(RefreshView.IsRefreshingProperty, nameof(PageViewModel.IsBusy));
		Content = Ui.ListLayout(vm, new ContentView { Padding = new Thickness(16, 0), Content = Ui.Notice() }, refresh);
		Ui.ApplyDirection(this);
	}

	protected override async void OnAppearing()
	{
		base.OnAppearing();
		await _vm.LoadAsync();
	}
}

/// <summary>One excursion for one child: the details, then going or not, signature, medical details and payment in one step.</summary>
public sealed class ExcursionAnswerPage : ContentPage
{
	public ExcursionAnswerPage(ExcursionAnswerViewModel vm)
	{
		BindingContext = vm;
		var x = vm.Item;
		Title = x.Title;
		var facts = new List<string> { x.When + (x.Location is null ? "" : " · " + x.Location), x.ForWhom, x.CostText };
		if (x.PaymentDueAt is { } due) facts.Add(string.Format(Ui.T("PaymentDueOn"), due.ToString("d MMM yyyy")));
		var about = new List<View> { Ui.Title(x.Title, 18), Ui.Small(string.Join("\n", facts)), Ui.Heading(Ui.T("WhatTheyWillLearn")), Ui.Body(x.Purpose) };
		if (x.Transport is not null) { about.Add(Ui.Heading(Ui.T("Transport"))); about.Add(Ui.Body(x.Transport)); }
		if (x.Supervision is not null) { about.Add(Ui.Heading(Ui.T("Supervision"))); about.Add(Ui.Body(x.Supervision)); }
		about.Add(Ui.Heading(Ui.T("State")));
		about.Add(Ui.Body(x.State));

		if (!x.CanAnswer)
		{
			Content = Ui.Page(Title, vm, about.ToArray()).Content;
			Ui.ApplyDirection(this);
			return;
		}

		var going = new RadioButton { Content = Ui.T("YesTheyCanGo"), GroupName = "going", IsChecked = vm.Going, AutomationId = "excursion-going" };
		var notGoing = new RadioButton { Content = Ui.T("NoTheyWontGo"), GroupName = "going", IsChecked = !vm.Going, AutomationId = "excursion-not-going" };
		going.CheckedChanged += (_, e) => { if (e.Value) vm.Going = true; };
		notGoing.CheckedChanged += (_, e) => { if (e.Value) vm.Going = false; };

		var consent = Ui.Card(Ui.Body(x.ConsentText), padding: 12);
		var name = new Entry { Placeholder = Ui.T("TypeFullNameToSign"), MaxLength = 200, AutomationId = "excursion-name" };
		name.SetBinding(Entry.TextProperty, nameof(ExcursionAnswerViewModel.SignedName));
		var medical = new CheckBox { AutomationId = "excursion-medical" };
		medical.SetBinding(CheckBox.IsCheckedProperty, nameof(ExcursionAnswerViewModel.MedicalConfirmed));
		var consentPart = new VerticalStackLayout
		{
			Spacing = 8,
			Children =
			{
				Ui.Heading(Ui.T("YouAgreeTo")), consent, Ui.Field(name),
				MedicalTicks.Tick(medical, Ui.T("MedicalUpToDate"))
			}
		};
		consentPart.SetBinding(IsVisibleProperty, nameof(ExcursionAnswerViewModel.Going));

		var transfer = new RadioButton { Content = Ui.T("PayByTransfer"), GroupName = "pay", IsChecked = vm.ByTransfer, AutomationId = "excursion-transfer" };
		var office = new RadioButton { Content = Ui.T("PayAtOffice"), GroupName = "pay", IsChecked = !vm.ByTransfer, AutomationId = "excursion-office" };
		var reference = new Entry { Placeholder = Ui.T("TransferReference"), MaxLength = 100, AutomationId = "excursion-reference" };
		reference.SetBinding(Entry.TextProperty, nameof(ExcursionAnswerViewModel.Reference));
		var referenceField = Ui.Field(reference);
		transfer.CheckedChanged += (_, e) => { if (e.Value) { vm.ByTransfer = true; referenceField.IsVisible = true; } };
		office.CheckedChanged += (_, e) => { if (e.Value) { vm.ByTransfer = false; referenceField.IsVisible = false; } };
		referenceField.IsVisible = vm.ByTransfer;
		var payPart = new VerticalStackLayout { Spacing = 8, Children = { Ui.Heading(string.Format(Ui.T("HowWillYouPay"), x.CostText)), Ui.Small(x.PaymentInstructions ?? ""), transfer, office, referenceField } };
		payPart.SetBinding(IsVisibleProperty, nameof(ExcursionAnswerViewModel.ShowsPayment));

		var note = new Editor { Placeholder = Ui.T("NoteForSchool"), AutoSize = EditorAutoSizeOption.TextChanges, MinimumHeightRequest = 70, MaxLength = 500, AutomationId = "excursion-note" };
		note.SetBinding(Editor.TextProperty, nameof(ExcursionAnswerViewModel.Note));
		var send = Ui.Primary(Ui.T("SendAnswer"));
		send.AutomationId = "excursion-send";
		send.Clicked += async (_, _) =>
		{
			await vm.SendAsync();
			if (vm.Sent) { await Task.Delay(1200); await Navigation.PopAsync(); }
		};
		about.AddRange([Ui.Heading(Ui.T("WillYourChildGo")), going, notGoing, consentPart, payPart, Ui.Field(note), send]);
		Content = Ui.Page(Title, vm, about.ToArray()).Content;
		Ui.ApplyDirection(this);
	}

}

internal static class MedicalTicks
{
	/// <summary>A tick box with its words; tapping the words ticks the box too.</summary>
	public static View Tick(CheckBox box, string text)
	{
		var label = new Label { Text = text, VerticalOptions = LayoutOptions.Center };
		var tap = new TapGestureRecognizer();
		tap.Tapped += (_, _) => box.IsChecked = !box.IsChecked;
		label.GestureRecognizers.Add(tap);
		var grid = new Grid { ColumnSpacing = 4, ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) } };
		grid.Add(box, 0);
		grid.Add(label, 1);
		return grid;
	}
}
