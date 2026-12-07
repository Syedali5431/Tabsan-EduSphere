using Tabsan.EduSphere.Mobile.Core;

namespace Tabsan.EduSphere.Mobile.Pages;

/// <summary>Plan M20.1: school reports — a list at the top of Results, and the page of one report.</summary>
internal static class SchoolReportViews
{
	/// <summary>The reports (nothing at all without any); a tap opens one.</summary>
	public static View List(SchoolReportsViewModel vm, EduSphereClient client)
	{
		var list = new VerticalStackLayout { Spacing = 0, BindingContext = vm };
		BindableLayout.SetItemsSource(list, vm.Reports);
		BindableLayout.SetItemTemplate(list, new DataTemplate(() =>
		{
			var name = Ui.Title();
			name.SetBinding(Label.TextProperty, nameof(SchoolReportItem.Name));
			var line = Ui.Small();
			line.SetBinding(Label.TextProperty, nameof(SchoolReportItem.Line));
			var isNew = Ui.Chip(Ui.T("New"), Ui.Accent);
			isNew.SetBinding(VisualElement.IsVisibleProperty, nameof(SchoolReportItem.IsNew));
			isNew.VerticalOptions = LayoutOptions.Center;
			var card = Ui.Card(Ui.Row(null, Ui.Lines(name, line), new HorizontalStackLayout { Spacing = 8, Children = { isNew, Ui.Chevron() } }));
			card.AutomationId = "school-report";
			var tap = new TapGestureRecognizer();
			tap.Tapped += async (s, _) => { if ((s as BindableObject)?.BindingContext is SchoolReportItem r) await Shell.Current.Navigation.PushAsync(new SchoolReportPage(new SchoolReportViewModel(client, r))); };
			card.GestureRecognizers.Add(tap);
			return card;
		}));
		var section = new VerticalStackLayout { Spacing = 4, BindingContext = vm, Children = { Ui.Heading(Ui.T("SchoolReports")), list } };
		section.SetBinding(VisualElement.IsVisibleProperty, nameof(SchoolReportsViewModel.Any));
		return new VerticalStackLayout { Children = { Ui.Status(vm), section } };
	}
}

public sealed class SchoolReportPage : ContentPage
{
	private readonly SchoolReportViewModel _vm;
	private readonly VerticalStackLayout _body = new() { Spacing = 12 };

	public SchoolReportPage(SchoolReportViewModel vm)
	{
		_vm = vm;
		BindingContext = vm;
		Title = vm.Item.Name;
		Content = Ui.Page(Title, vm, _body).Content;
		Ui.ApplyDirection(this);
	}

	private void Render()
	{
		_body.Clear();
		if (_vm.Report is not { } r) return;
		var top = new VerticalStackLayout { Spacing = 4, Children = { Ui.Title(r.Student, 18), Ui.Small($"{r.ClassName} · {r.School}"), Ui.Small(r.Period) } };
		_body.Add(Ui.Card(top));
		var stats = new List<View>();
		if (r.Average is { } average) stats.Add(Ui.Stat(Ui.T("Average"), ReportText.Number(average) + "%" + (r.Grade is null ? "" : " " + r.Grade), Ui.PercentColor(average)));
		if (r.Attendance is { } a)
		{
			stats.Add(Ui.Stat(Ui.T("Attendance"), ReportText.Number(a.Percent) + "%", Ui.PercentColor(a.Percent)));
			stats.Add(Ui.Stat(Ui.T("DaysAway"), a.DaysAbsent.ToString(), Ui.Sky));
		}
		if (stats.Count > 0) _body.Add(Ui.Stats([.. stats]));
		if (r.GeneralComment is not null)
		{
			var general = new VerticalStackLayout { Spacing = 6, Children = { Ui.Title(Ui.T("GeneralComment")), Ui.Body(r.GeneralComment) } };
			if (r.GeneralBy is not null) general.Add(Ui.Small(r.GeneralBy));
			_body.Add(Ui.Card(general));
		}
		foreach (var s in r.Subjects) _body.Add(Subject(s));
		if (r.Message is not null) _body.Add(Ui.Card(Ui.Body(r.Message)));
		var pdf = Ui.Primary(Ui.T("OpenPdf"));
		pdf.AutomationId = "report-pdf";
		pdf.Clicked += async (_, _) => await OpenPdfAsync();
		_body.Add(pdf);
	}

	private static Border Subject(SchoolReportSubject s)
	{
		var percent = new Label { Text = s.Percent is { } p ? ReportText.Number(p) + "%" + (s.Grade is null ? "" : " " + s.Grade) : "", FontSize = 17, FontFamily = "OpenSansSemibold", TextColor = Ui.PercentColor(s.Percent), VerticalOptions = LayoutOptions.Center };
		var lines = new VerticalStackLayout { Spacing = 6, Children = { Ui.Row(null, s.Teacher is null ? Ui.Lines(Ui.Title(s.Course)) : Ui.Lines(Ui.Title(s.Course), Ui.Small(s.Teacher)), percent) } };
		if (s.Marks.Count > 0) lines.Add(Ui.Small(s.MarksLine));
		if (s.RatingsLine.Length > 0) lines.Add(Ui.Body(s.RatingsLine));
		foreach (var o in s.Outcomes) lines.Add(Ui.Small(o.Line));
		if (s.Comment is not null) lines.Add(Ui.Body(s.Comment));
		return Ui.Card(lines);
	}

	/// <summary>Kept in the app's cache and opened with the phone's PDF reader, from where it can be printed or shared.</summary>
	private async Task OpenPdfAsync()
	{
		if (await _vm.PdfAsync() is not { } file) return;
		try
		{
			var path = Path.Combine(FileSystem.CacheDirectory, file.Name);
			await File.WriteAllBytesAsync(path, file.Content);
			if (!await Launcher.Default.OpenAsync(new OpenFileRequest(file.Name, new ReadOnlyFile(path, "application/pdf"))))
				await Share.Default.RequestAsync(new ShareFileRequest(file.Name, new ShareFile(path, "application/pdf")));
		}
		catch (Exception ex) when (ex is IOException or FeatureNotSupportedException or InvalidOperationException) { await DisplayAlert(Title, Ui.T("NoPdfReader"), "OK"); }
	}

	protected override async void OnAppearing()
	{
		base.OnAppearing();
		if (_vm.Report is not null) return;
		await _vm.LoadAsync();
		Render();
	}
}
