namespace Tabsan.EduSphere.Mobile.Core;

/// <summary>A parent explains why their child was away (or late): a reason and, for "Other", a note.</summary>
public sealed class ExplainAbsenceViewModel : PageViewModel
{
    /// <summary>The reasons the school accepts, in the order shown.</summary>
    public static readonly string[] Reasons = ["Illness", "MedicalAppointment", "FamilyReasons", "ReligiousOrCulturalDay", "Travel", "Other"];

    private readonly EduSphereClient _client;
    private string _reason = "Illness";
    private string _note = "";

    public ExplainAbsenceViewModel(EduSphereClient client, AbsenceNoticeItem absence)
    {
        _client = client;
        Absence = absence;
        if (absence.Reason is { } r && Reasons.Contains(r)) _reason = r;
        _note = absence.Note ?? "";
        SendCommand = new AsyncCommand(SendAsync);
    }

    public AbsenceNoticeItem Absence { get; private set; }
    public string Reason { get => _reason; set => Set(ref _reason, Reasons.Contains(value) ? value : "Other"); }
    public string Note { get => _note; set => Set(ref _note, value); }
    public bool Sent { get; private set; }
    public AsyncCommand SendCommand { get; }

    /// <summary>The words shown for a reason (translated).</summary>
    public static string ReasonText(string? reason) => reason is null ? "" : AppText.Get("Reason" + reason);

    public async Task SendAsync()
    {
        if (Reason == "Other" && string.IsNullOrWhiteSpace(Note)) { Error = AppText.Get("SayWhyInTheNote"); return; }
        AbsenceNoticeItem? saved = null;
        if (await RunAsync(async () => saved = await _client.ExplainAbsenceAsync(Absence.Id, Reason, string.IsNullOrWhiteSpace(Note) ? null : Note.Trim())))
        {
            if (saved is not null) Absence = saved;
            Sent = true;
            Notice = AppText.Get("ExplanationSent");
        }
    }
}
