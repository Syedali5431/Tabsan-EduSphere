using System.Collections.ObjectModel;
using System.Globalization;

namespace Tabsan.EduSphere.Mobile.Core;

// Plan M19.9: next year's classes in the app — students and parents name friends (parents also students to keep their child
// apart from) while the school asks, and see the class once it is published.

public sealed class MyClassRequestItem
{
    public Guid Id { get; set; }
    public string Other { get; set; } = "";
    /// <summary>Together or Apart.</summary>
    public string Kind { get; set; } = "";
    public string? Note { get; set; }

    public bool IsApart => Kind == "Apart";
    public string Line => $"{AppText.Get(IsApart ? "KeepApart" : "KeepTogether")}: {Other}";
}

public sealed class FamilyClassPlanItem
{
    public Guid PlanId { get; set; }
    public Guid StudentProfileId { get; set; }
    public string Student { get; set; } = "";
    public string Name { get; set; } = "";
    public string ToLevel { get; set; } = "";
    public bool Open { get; set; }
    public DateTime? Until { get; set; }
    public int FriendsEach { get; set; }
    /// <summary>How many students a parent may ask to keep their child apart from (0 for students).</summary>
    public int ApartEach { get; set; }
    public List<MyClassRequestItem> Requests { get; set; } = [];
    public string? ClassName { get; set; }
    public string? Teacher { get; set; }

    public int FriendsLeft => Open ? Math.Max(0, FriendsEach - Requests.Count(r => !r.IsApart)) : 0;
    public int ApartLeft => Open ? Math.Max(0, ApartEach - Requests.Count(r => r.IsApart)) : 0;
    /// <summary>The school asks and the person has not named anybody yet.</summary>
    public bool Waiting => Open && Requests.Count == 0;

    public string Status => ClassName is not null ? string.Format(AppText.Get("ClassIs"), ClassName) + (Teacher is null ? "" : " · " + Teacher)
        : Open ? string.Format(AppText.Get("NameFriendsUntil"), FriendsEach, Until?.ToString("d MMMM", CultureInfo.CurrentCulture) ?? "")
        : AppText.Get("ClassRequestsClosed");
}

public sealed class FamilyClassesViewModel : PageViewModel
{
    private readonly EduSphereClient _client;

    public FamilyClassesViewModel(EduSphereClient client)
    {
        _client = client;
        LoadCommand = new AsyncCommand(LoadAsync);
    }

    public bool IsParent => _client.Session?.Role == "Parent";
    public ObservableCollection<FamilyClassPlanItem> Items { get; } = [];
    public AsyncCommand LoadCommand { get; }

    public Task LoadAsync() => RunAsync(RefreshAsync);

    private async Task RefreshAsync()
    {
        var plans = await _client.GetFamilyClassPlansAsync();
        Items.Clear();
        foreach (var p in plans) Items.Add(p);
    }

    /// <summary>Names a student to be with (or, for parents, to be kept apart from); true when it was sent.</summary>
    public async Task<bool> AddAsync(FamilyClassPlanItem plan, string? name, bool apart, string? note)
    {
        var n = (name ?? "").Trim();
        if (n.Length < 3) { Error = AppText.Get("TypeFullName"); return false; }
        if ((apart ? plan.ApartLeft : plan.FriendsLeft) == 0) { Error = string.Format(AppText.Get("NoMoreNames"), apart ? plan.ApartEach : plan.FriendsEach); return false; }
        var sent = await RunAsync(async () =>
        {
            await _client.AddClassRequestAsync(plan.PlanId, plan.StudentProfileId, n, apart, string.IsNullOrWhiteSpace(note) ? null : note.Trim());
            await RefreshAsync();
        });
        if (sent) Notice = AppText.Get("Saved");
        return sent;
    }

    public Task<bool> RemoveAsync(FamilyClassPlanItem plan, MyClassRequestItem request) => RunAsync(async () =>
    {
        await _client.RemoveClassRequestAsync(plan.PlanId, request.Id);
        await RefreshAsync();
    });
}
