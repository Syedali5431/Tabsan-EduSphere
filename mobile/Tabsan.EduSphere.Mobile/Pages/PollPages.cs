using Tabsan.EduSphere.Mobile.Core;

namespace Tabsan.EduSphere.Mobile.Pages;

/// <summary>Plan M19.7: polls — all of the person's, one course's (Course › Polls) or one news post's.</summary>
public sealed class PollsPage : ContentPage
{
	private readonly PollsViewModel _vm;
	private readonly VerticalStackLayout _list = new() { Spacing = 10 };

	public PollsPage(PollsViewModel vm, string? title = null)
	{
		_vm = vm;
		BindingContext = vm;
		Title = title ?? Ui.T("Polls");
		Content = Ui.Page(Title, vm, _list).Content;
		Ui.ApplyDirection(this);
	}

	private void Render()
	{
		_list.Clear();
		if (_vm.Items.Count == 0) _list.Add(Ui.Small(Ui.T("NoPolls")));
		foreach (var p in _vm.Items) _list.Add(PollCards.Card(p, _vm, Render));
	}

	protected override async void OnAppearing()
	{
		base.OnAppearing();
		await _vm.LoadAsync();
		Render();
	}
}

/// <summary>One poll as a card: its answers to tick and Vote (or Change my vote), and the results when the person may see them.</summary>
internal static class PollCards
{
	public static View Card(PollItem p, PollsViewModel vm, Action changed)
	{
		var lines = new VerticalStackLayout { Spacing = 6 };
		lines.Add(Ui.Title("📊 " + p.Question, 16));
		var meta = Ui.Small(p.Line);
		meta.FontSize = 12;
		lines.Add(meta);
		if (!string.IsNullOrWhiteSpace(p.Description)) lines.Add(Ui.Body(p.Description!));

		if (p.CanVote && p.TakesVotes)
		{
			var boxes = new List<(CheckBox Box, Guid Id)>();
			foreach (var o in p.Options)
			{
				var box = new CheckBox { IsChecked = o.Mine, AutomationId = "poll-option" };
				box.CheckedChanged += (_, e) =>
				{
					// One answer: ticking one unticks the others.
					if (!p.AllowMultiple && e.Value) foreach (var other in boxes.Where(b => b.Box != box)) other.Box.IsChecked = false;
				};
				boxes.Add((box, o.Id));
				lines.Add(MedicalTicks.Tick(box, o.Text));
			}
			var vote = Ui.Primary(Ui.T(p.Voted ? "ChangeMyVote" : "Vote"));
			vote.AutomationId = "poll-vote";
			vote.Clicked += async (_, _) =>
			{
				if (await vm.VoteAsync(p, boxes.Where(b => b.Box.IsChecked).Select(b => b.Id).ToList()) is not null) changed();
			};
			lines.Add(vote);
		}

		if (p.ShowsResults)
		{
			foreach (var o in p.Options)
			{
				var label = Ui.Small($"{o.Text}{(o.Mine ? " ✓" : "")} — {o.Votes ?? 0} ({o.Percent ?? 0}%)");
				if (o.Mine) label.TextColor = Ui.Accent;
				lines.Add(label);
				lines.Add(new ProgressBar { Progress = (o.Percent ?? 0) / 100.0, ProgressColor = o.Mine ? Ui.Accent : Ui.Sky });
			}
			lines.Add(Ui.Small(string.Format(Ui.T("PollVoters"), p.Voters ?? 0)));
		}
		else if (p.HiddenResultsText is { } hidden)
		{
			lines.Add(Ui.Small(hidden));
		}
		else if (p.Voted)
		{
			lines.Add(Ui.Small(Ui.T("YouVoted")));
		}
		return Ui.Card(lines, padding: 14);
	}
}
