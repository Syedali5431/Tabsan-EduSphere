using System.Collections.ObjectModel;
using System.Globalization;

namespace Tabsan.EduSphere.Mobile.Core;

// Parents in the app: each child's medical details (what the school knows, adding a condition, allergy or medicine, the
// family doctor, sick-bay visits) and excursions (consent and payment in one step).

public sealed class MedicalConditionItem
{
    public Guid Id { get; set; }
    /// <summary>Condition or Allergy.</summary>
    public string Kind { get; set; } = "";
    public string Name { get; set; } = "";
    /// <summary>Mild, Moderate, Severe or LifeThreatening.</summary>
    public string Severity { get; set; } = "";
    public string? Symptoms { get; set; }
    public string? CarePlan { get; set; }
    public string? Notes { get; set; }
    public bool FromParent { get; set; }
    public bool Checked { get; set; }

    /// <summary>"Allergy · Severe" (+ " · not checked by the school yet").</summary>
    public string Subtitle => string.Join(" · ", new[] { AppText.Get(Kind == "Allergy" ? "Allergy" : "Condition"), MedicalViewModel.SeverityText(Severity),
        FromParent && !Checked ? AppText.Get("NotCheckedYet") : null }.Where(s => !string.IsNullOrEmpty(s)));
    public string Details => string.Join("\n", new[] { Symptoms is null ? null : AppText.Get("Signs") + ": " + Symptoms,
        CarePlan is null ? null : AppText.Get("WhatToDo") + ": " + CarePlan, Notes }.Where(s => s is not null));
}

public sealed class MedicationItem
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string? Dosage { get; set; }
    public string? Instructions { get; set; }
    public bool HeldAtSchool { get; set; }
    public DateTime? ExpiresOn { get; set; }
    public bool ExpiringSoon { get; set; }
    public bool Expired { get; set; }
    public bool FromParent { get; set; }
    public bool Checked { get; set; }

    public string Subtitle => string.Join(" · ", new[]
    {
        Dosage, HeldAtSchool ? AppText.Get("KeptAtSchool") : null,
        ExpiresOn is { } e ? string.Format(AppText.Get(Expired ? "ExpiredOn" : "ExpiresOn"), e.ToString("d MMM yyyy", CultureInfo.CurrentCulture)) : null,
        FromParent && !Checked ? AppText.Get("NotCheckedYet") : null
    }.Where(s => !string.IsNullOrEmpty(s)));
}

public sealed class SickBayVisitItem
{
    public DateTime VisitedAt { get; set; }
    public string Complaint { get; set; } = "";
    public string? Treatment { get; set; }
    /// <summary>ReturnedToClass, RestedThenReturned, CollectedByFamily or SentToHospital.</summary>
    public string Outcome { get; set; } = "";

    public string When => HomeViewModel.ShortDate(DateTime.SpecifyKind(VisitedAt, DateTimeKind.Utc), DateTime.UtcNow);
    public string Summary => Complaint + (Treatment is null ? "" : " — " + Treatment) + " · " + AppText.Get("Outcome" + Outcome);
}

public sealed class MedicalRecordItem
{
    public Guid StudentProfileId { get; set; }
    public string Student { get; set; } = "";
    public string? DoctorName { get; set; }
    public string? DoctorPhone { get; set; }
    public string? Notes { get; set; }
    public List<MedicalConditionItem> Conditions { get; set; } = [];
    public List<MedicationItem> Medications { get; set; } = [];
    public List<SickBayVisitItem> Visits { get; set; } = [];
}

/// <summary>A child's medical details: what the school knows, the doctor (the parent keeps it up to date) and visits.</summary>
public sealed class MedicalViewModel : PageViewModel
{
    private readonly EduSphereClient _client;
    private string _doctorName = "";
    private string _doctorPhone = "";
    private string _notes = "";

    public MedicalViewModel(EduSphereClient client, Guid studentProfileId, string student)
    {
        _client = client;
        StudentProfileId = studentProfileId;
        Student = student;
        LoadCommand = new AsyncCommand(LoadAsync);
    }

    public Guid StudentProfileId { get; }
    public string Student { get; }
    public ObservableCollection<MedicalConditionItem> Conditions { get; } = [];
    public ObservableCollection<MedicationItem> Medications { get; } = [];
    public ObservableCollection<SickBayVisitItem> Visits { get; } = [];
    public string DoctorName { get => _doctorName; set => Set(ref _doctorName, value); }
    public string DoctorPhone { get => _doctorPhone; set => Set(ref _doctorPhone, value); }
    public string Notes { get => _notes; set => Set(ref _notes, value); }
    public AsyncCommand LoadCommand { get; }

    public static string SeverityText(string severity) => severity is "Mild" or "Moderate" or "Severe" or "LifeThreatening" ? AppText.Get("Severity" + severity) : "";

    public Task LoadAsync() => RunAsync(async () =>
    {
        var r = await _client.GetMedicalRecordAsync(StudentProfileId);
        if (r is null) return;
        Show(r);
    });

    private void Show(MedicalRecordItem r)
    {
        Replace(Conditions, r.Conditions);
        Replace(Medications, r.Medications);
        Replace(Visits, r.Visits);
        DoctorName = r.DoctorName ?? "";
        DoctorPhone = r.DoctorPhone ?? "";
        Notes = r.Notes ?? "";
    }

    public async Task SaveDoctorAsync()
    {
        MedicalRecordItem? saved = null;
        if (await RunAsync(async () => saved = await _client.SaveMedicalProfileAsync(StudentProfileId, Blank(DoctorName), Blank(DoctorPhone), Blank(Notes))))
        {
            if (saved is not null) Show(saved);
            Notice = AppText.Get("Saved");
        }
    }

    private static string? Blank(string s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    private static void Replace<T>(ObservableCollection<T> target, IEnumerable<T> items)
    {
        target.Clear();
        foreach (var i in items) target.Add(i);
    }
}

/// <summary>A parent adds a condition, an allergy or a medicine (the school checks it).</summary>
public sealed class AddMedicalViewModel : PageViewModel
{
    public static readonly string[] Kinds = ["Condition", "Allergy", "Medicine"];
    public static readonly string[] Severities = ["Mild", "Moderate", "Severe", "LifeThreatening"];

    private readonly EduSphereClient _client;
    private string _kind = "Condition";
    private string _name = "";
    private string _severity = "Moderate";
    private string _details = "";
    private string _whatToDo = "";
    private bool _heldAtSchool;
    private bool _hasExpiry;
    private DateTime _expiresOn = DateTime.Today.AddMonths(6);

    public AddMedicalViewModel(EduSphereClient client, Guid studentProfileId)
    {
        _client = client;
        StudentProfileId = studentProfileId;
    }

    public Guid StudentProfileId { get; }
    public string Kind { get => _kind; set { if (Set(ref _kind, Kinds.Contains(value) ? value : "Condition")) OnPropertyChanged(nameof(IsMedicine)); } }
    public bool IsMedicine => Kind == "Medicine";
    public string Name { get => _name; set => Set(ref _name, value); }
    public string Severity { get => _severity; set => Set(ref _severity, Severities.Contains(value) ? value : "Moderate"); }
    /// <summary>Signs (condition, allergy) or the dose (medicine).</summary>
    public string Details { get => _details; set => Set(ref _details, value); }
    /// <summary>What staff should do (condition, allergy) or when and how it is given (medicine).</summary>
    public string WhatToDo { get => _whatToDo; set => Set(ref _whatToDo, value); }
    public bool HeldAtSchool { get => _heldAtSchool; set => Set(ref _heldAtSchool, value); }
    public bool HasExpiry { get => _hasExpiry; set => Set(ref _hasExpiry, value); }
    public DateTime ExpiresOn { get => _expiresOn; set => Set(ref _expiresOn, value); }
    public bool Saved { get; private set; }

    public static string KindText(string kind) => AppText.Get(kind);

    public async Task SaveAsync()
    {
        if (string.IsNullOrWhiteSpace(Name)) { Error = AppText.Get("EnterTheName"); return; }
        if (!IsMedicine && Severity is "Severe" or "LifeThreatening" && string.IsNullOrWhiteSpace(WhatToDo)) { Error = AppText.Get("SayWhatToDo"); return; }
        string? Blank(string s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
        var ok = await RunAsync(() => IsMedicine
            ? _client.AddMedicationAsync(StudentProfileId, Name.Trim(), Blank(Details), Blank(WhatToDo), HeldAtSchool, HasExpiry ? ExpiresOn.Date : null)
            : _client.AddMedicalConditionAsync(StudentProfileId, Kind, Name.Trim(), Severity, Blank(Details), Blank(WhatToDo)));
        if (ok)
        {
            Saved = true;
            Notice = AppText.Get("SentToSchool");
        }
    }
}

// ── Excursions ──────────────────────────────────────────────────────────────────────────────

public sealed class FamilyExcursionItem
{
    public Guid ExcursionId { get; set; }
    public Guid StudentProfileId { get; set; }
    public string Student { get; set; } = "";
    public string Title { get; set; } = "";
    public string? Location { get; set; }
    public DateTime StartsAt { get; set; }
    public DateTime EndsAt { get; set; }
    public bool AllDay { get; set; }
    public string Purpose { get; set; } = "";
    public string? Transport { get; set; }
    public string? Supervision { get; set; }
    public decimal Cost { get; set; }
    public DateTime? PaymentDueAt { get; set; }
    public string ConsentText { get; set; } = "";
    /// <summary>Approved or Cancelled.</summary>
    public string Status { get; set; } = "";
    /// <summary>Pending, Given or Declined.</summary>
    public string Consent { get; set; } = "";
    /// <summary>NotRequired, Unpaid, ToConfirm, Paid or Waived.</summary>
    public string Payment { get; set; } = "";
    public string? PayMethod { get; set; }
    public string? PaymentReference { get; set; }
    public string? SignedName { get; set; }
    public string? ParentNote { get; set; }
    public DateTime? AnsweredAt { get; set; }
    public bool CanAnswer { get; set; }
    public bool Cleared { get; set; }
    public string? PaymentInstructions { get; set; }

    public bool Cancelled => Status == "Cancelled";
    public bool Waiting => CanAnswer && (Consent == "Pending" || (Consent == "Given" && Payment == "Unpaid"));
    public string When => AllDay
        ? StartsAt.ToString("ddd d MMM yyyy", CultureInfo.CurrentCulture)
        : DateTime.SpecifyKind(StartsAt, DateTimeKind.Utc).ToLocalTime().ToString("ddd d MMM yyyy, HH:mm", CultureInfo.CurrentCulture);
    public string CostText => Cost > 0 ? string.Format(AppText.Get("CostEach"), Cost.ToString("N2", CultureInfo.CurrentCulture)) : AppText.Get("Free");
    public string ForWhom => string.Format(AppText.Get("ForChild"), Student);
    /// <summary>"Consent given · Paid", "Waiting for your answer", "Cancelled".</summary>
    public string State => Cancelled ? AppText.Get("Cancelled")
        : Consent switch
        {
            "Given" => AppText.Get("ConsentGiven") + (Payment is "NotRequired" ? "" : " · " + AppText.Get("Payment" + Payment)),
            "Declined" => AppText.Get("NotGoing"),
            _ => AppText.Get("WaitingForYourAnswer")
        };
}

/// <summary>The family's excursions (each child's).</summary>
public sealed class ExcursionsViewModel : PageViewModel
{
    private readonly EduSphereClient _client;

    public ExcursionsViewModel(EduSphereClient client)
    {
        _client = client;
        LoadCommand = new AsyncCommand(LoadAsync);
    }

    public ObservableCollection<FamilyExcursionItem> Items { get; } = [];
    public AsyncCommand LoadCommand { get; }

    public Task LoadAsync() => RunAsync(async () =>
    {
        var items = await _client.GetFamilyExcursionsAsync();
        Items.Clear();
        foreach (var i in items.OrderByDescending(i => i.Waiting).ThenBy(i => i.StartsAt)) Items.Add(i);
    });
}

/// <summary>Consent and payment in one step: going or not, the parent's name as signature, the medical details confirmed,
/// and (when the trip costs something) a bank transfer reference or "at the office".</summary>
public sealed class ExcursionAnswerViewModel : PageViewModel
{
    private readonly EduSphereClient _client;
    private bool _going = true;
    private string _signedName;
    private bool _medicalConfirmed;
    private bool _byTransfer = true;
    private string _reference;
    private string _note;

    public ExcursionAnswerViewModel(EduSphereClient client, FamilyExcursionItem item)
    {
        _client = client;
        Item = item;
        _going = item.Consent != "Declined";
        _signedName = item.SignedName ?? "";
        _medicalConfirmed = item.Consent == "Given";
        _byTransfer = item.PayMethod != "AtOffice";
        _reference = item.PaymentReference ?? "";
        _note = item.ParentNote ?? "";
    }

    public FamilyExcursionItem Item { get; private set; }
    public bool Going { get => _going; set { if (Set(ref _going, value)) OnPropertyChanged(nameof(ShowsPayment)); } }
    public string SignedName { get => _signedName; set => Set(ref _signedName, value); }
    public bool MedicalConfirmed { get => _medicalConfirmed; set => Set(ref _medicalConfirmed, value); }
    public bool ByTransfer { get => _byTransfer; set => Set(ref _byTransfer, value); }
    public string Reference { get => _reference; set => Set(ref _reference, value); }
    public string Note { get => _note; set => Set(ref _note, value); }
    /// <summary>Payment is asked for when going and there is still something to pay.</summary>
    public bool ShowsPayment => Going && Item.Cost > 0 && Item.Payment is "Unpaid" or "ToConfirm";
    public bool Sent { get; private set; }

    public async Task SendAsync()
    {
        if (Going)
        {
            if (string.IsNullOrWhiteSpace(SignedName)) { Error = AppText.Get("TypeYourName"); return; }
            if (!MedicalConfirmed) { Error = AppText.Get("ConfirmMedical"); return; }
            if (ShowsPayment && ByTransfer && string.IsNullOrWhiteSpace(Reference)) { Error = AppText.Get("EnterReference"); return; }
        }
        FamilyExcursionItem? saved = null;
        var method = ShowsPayment ? (ByTransfer ? "BankTransfer" : "AtOffice") : null;
        if (await RunAsync(async () => saved = await _client.AnswerExcursionAsync(Item.ExcursionId, Item.StudentProfileId, Going, Going ? SignedName.Trim() : null,
                string.IsNullOrWhiteSpace(Note) ? null : Note.Trim(), Going && MedicalConfirmed, method, ByTransfer ? Reference.Trim() : null)))
        {
            if (saved is not null) Item = saved;
            Sent = true;
            Notice = AppText.Get(Going ? "ConsentSent" : "AnswerSent");
        }
    }
}
