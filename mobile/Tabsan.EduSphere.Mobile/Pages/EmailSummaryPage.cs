using Tabsan.EduSphere.Mobile.Core;

namespace Tabsan.EduSphere.Mobile.Pages;

/// <summary>Plan M19.6: Settings › Email summary — off, daily or weekly, the day and the hour (the phone's time zone).</summary>
public sealed class EmailSummaryPage : ContentPage
{
	private readonly EmailSummaryViewModel _vm;

	public EmailSummaryPage(EmailSummaryViewModel vm)
	{
		_vm = vm;
		BindingContext = vm;
		Title = Ui.T("EmailSummary");

		var frequencies = EmailSummaryViewModel.Frequencies.ToList();
		var frequency = new Picker { Title = Ui.T("HowOften"), ItemsSource = frequencies.Select(EmailSummaryViewModel.FrequencyText).ToList(), AutomationId = "summary-frequency" };
		frequency.SelectedIndexChanged += (_, _) => { if (frequency.SelectedIndex >= 0) vm.Frequency = frequencies[frequency.SelectedIndex]; };
		var day = new Picker { Title = Ui.T("SummaryDay"), ItemsSource = Enumerable.Range(0, 7).Select(EmailSummaryViewModel.DayText).ToList(), AutomationId = "summary-day" };
		day.SelectedIndexChanged += (_, _) => { if (day.SelectedIndex >= 0) vm.WeeklyDay = day.SelectedIndex; };
		var hour = new Picker { Title = Ui.T("SummaryHour"), ItemsSource = Enumerable.Range(0, 24).Select(h => $"{h:00}:00").ToList(), AutomationId = "summary-hour" };
		hour.SelectedIndexChanged += (_, _) => { if (hour.SelectedIndex >= 0) vm.LocalHour = hour.SelectedIndex; };
		var single = new CheckBox { AutomationId = "summary-single" };
		single.SetBinding(CheckBox.IsCheckedProperty, nameof(EmailSummaryViewModel.AlsoSingleEmails));

		var dayField = Ui.Field(day);
		dayField.SetBinding(IsVisibleProperty, nameof(EmailSummaryViewModel.IsWeekly));
		var hourField = Ui.Field(hour);
		hourField.SetBinding(IsVisibleProperty, nameof(EmailSummaryViewModel.IsOn));
		var singleTick = MedicalTicks.Tick(single, Ui.T("AlsoSingleEmails"));
		singleTick.SetBinding(IsVisibleProperty, nameof(EmailSummaryViewModel.IsOn));

		var status = Ui.Small();
		status.SetBinding(Label.TextProperty, nameof(EmailSummaryViewModel.StatusText));
		var zone = Ui.Small(string.Format(Ui.T("SummaryTimeZone"), vm.TimeZone));
		zone.FontSize = 12;

		var save = Ui.Primary(Ui.T("Save"));
		save.AutomationId = "summary-save";
		save.Command = vm.SaveCommand;

		var form = new VerticalStackLayout { Spacing = 10, Children = { Ui.Field(frequency), dayField, hourField, singleTick, zone, save } };
		form.SetBinding(IsVisibleProperty, nameof(EmailSummaryViewModel.CanChange));
		var card = Ui.Card(new VerticalStackLayout { Spacing = 10, Children = { Ui.Small(Ui.T("SummaryIntro")), status, form } }, padding: 16);

		// Put the pickers on the saved values once they are loaded.
		vm.PropertyChanged += (_, e) =>
		{
			if (e.PropertyName != nameof(EmailSummaryViewModel.Current)) return;
			frequency.SelectedIndex = Math.Max(0, frequencies.IndexOf(vm.Frequency));
			day.SelectedIndex = vm.WeeklyDay;
			hour.SelectedIndex = vm.LocalHour;
		};

		Content = Ui.Page(Title, vm, card).Content;
		Ui.ApplyDirection(this);
	}

	protected override async void OnAppearing()
	{
		base.OnAppearing();
		await _vm.LoadAsync();
	}
}
