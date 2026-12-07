using Tabsan.EduSphere.Mobile.Core;

namespace Tabsan.EduSphere.Mobile.Pages;

/// <summary>Plan M19.9: next year's classes — naming friends while the school asks, and the class once it is published.</summary>
public sealed class FamilyClassesPage : ContentPage
{
	private readonly FamilyClassesViewModel _vm;
	private readonly VerticalStackLayout _list = new() { Spacing = 12 };

	public FamilyClassesPage(FamilyClassesViewModel vm)
	{
		_vm = vm;
		BindingContext = vm;
		Title = Ui.T("NextYearsClass");
		Content = Ui.Page(Title, vm, _list).Content;
		Ui.ApplyDirection(this);
	}

	private void Render()
	{
		_list.Clear();
		if (_vm.Items.Count == 0) _list.Add(Ui.Small(Ui.T("NoClassPlans")));
		foreach (var p in _vm.Items) _list.Add(Card(p));
	}

	private View Card(FamilyClassPlanItem p)
	{
		var lines = new VerticalStackLayout { Spacing = 8 };
		lines.Add(Ui.Title(_vm.IsParent ? p.Student : p.Name, 17));
		if (_vm.IsParent) lines.Add(Ui.Small(p.Name));
		var status = Ui.Body(p.Status);
		if (p.ClassName is not null) { status.FontSize = 18; status.FontAttributes = FontAttributes.Bold; }
		lines.Add(status);
		if (p.ClassName is not null) return Ui.Card(lines, padding: 14);

		foreach (var r in p.Requests)
		{
			var row = new Grid { ColumnSpacing = 8, ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
			var text = Ui.Body(r.Line + (r.Note is null ? "" : "\n" + r.Note));
			text.VerticalOptions = LayoutOptions.Center;
			row.Add(text, 0);
			if (p.Open)
			{
				var remove = Ui.Secondary(Ui.T("Remove"));
				remove.AutomationId = "class-remove";
				remove.Clicked += async (_, _) => { if (await _vm.RemoveAsync(p, r)) Render(); };
				row.Add(remove, 1);
			}
			lines.Add(row);
		}

		if (p.FriendsLeft + p.ApartLeft > 0)
		{
			var name = new Entry { Placeholder = Ui.T("FirstAndLastName"), MaxLength = 120, AutomationId = "class-name", IsTextPredictionEnabled = false };
			var kinds = new Picker { ItemsSource = new List<string> { Ui.T("KeepTogether"), Ui.T("KeepApart") }, SelectedIndex = p.FriendsLeft > 0 ? 0 : 1, AutomationId = "class-kind" };
			var note = new Entry { Placeholder = Ui.T("WhyForSchool"), MaxLength = 500, AutomationId = "class-note" };
			// Students only name friends.
			if (_vm.IsParent) lines.Add(Ui.Field(kinds));
			lines.Add(Ui.Field(name));
			if (_vm.IsParent) lines.Add(Ui.Field(note));
			var add = Ui.Primary(Ui.T(_vm.IsParent ? "SendToSchool" : "AddFriend"));
			add.AutomationId = "class-add";
			add.Clicked += async (_, _) => { if (await _vm.AddAsync(p, name.Text, _vm.IsParent && kinds.SelectedIndex == 1, _vm.IsParent ? note.Text : null)) Render(); };
			lines.Add(add);
		}
		if (p.Open) lines.Add(Ui.Small(Ui.T(_vm.IsParent ? "ClassPrivateParent" : "ClassPrivateStudent")));
		return Ui.Card(lines, padding: 14);
	}

	protected override async void OnAppearing()
	{
		base.OnAppearing();
		await _vm.LoadAsync();
		Render();
	}
}
