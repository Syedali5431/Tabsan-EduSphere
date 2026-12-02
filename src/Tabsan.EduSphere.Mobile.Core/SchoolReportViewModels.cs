using System.Collections.ObjectModel;
using System.Globalization;

namespace Tabsan.EduSphere.Mobile.Core;

// Plan M20.1: school reports in the app — a student's own, or a parent's children's.

public sealed class SchoolReportItem
{
    public Guid RoundId { get; set; }
    public Guid StudentProfileId { get; set; }
    public string Student { get; set; } = "";
    public string Name { get; set; } = "";
    public string ClassName { get; set; } = "";
    public DateTime PublishedAt { get; set; }
    public DateTime? CorrectedAt { get; set; }
    public decimal? Average { get; set; }
    public string? Grade { get; set; }
    public bool IsNew { get; set; }

    public string Line => string.Join(" · ", new[]
    {
        ClassName, Average is { } a ? $"{AppText.Get("Average")} {ReportText.Number(a)}%{(Grade is null ? "" : $" ({Grade})")}" : null,
        (CorrectedAt is null ? "" : AppText.Get("Corrected") + " ") + (CorrectedAt ?? PublishedAt).ToLocalTime().ToString("d MMM yyyy", CultureInfo.CurrentCulture)
    }.Where(x => !string.IsNullOrWhiteSpace(x)));
}

public sealed class SchoolReportDetail
{
    public Guid RoundId { get; set; }
    public Guid StudentProfileId { get; set; }
    public SchoolReportContent Report { get; set; } = new();
}

public sealed class SchoolReportContent
{
    public string Student { get; set; } = "";
    public string ClassName { get; set; } = "";
    public string School { get; set; } = "";
    public string Round { get; set; } = "";
    public DateOnly From { get; set; }
    public DateOnly To { get; set; }
    public string? Message { get; set; }
    public List<SchoolReportSubject> Subjects { get; set; } = [];
    public decimal? Average { get; set; }
    public string? Grade { get; set; }
    public SchoolReportAttendance? Attendance { get; set; }
    public string? GeneralComment { get; set; }
    public string? GeneralBy { get; set; }

    public string Period => $"{From.ToString("d MMM yyyy", CultureInfo.CurrentCulture)} – {To.ToString("d MMM yyyy", CultureInfo.CurrentCulture)}";
}

public sealed class SchoolReportSubject
{
    public string Course { get; set; } = "";
    public string? Teacher { get; set; }
    public List<SchoolReportMark> Marks { get; set; } = [];
    public decimal? Percent { get; set; }
    public string? Grade { get; set; }
    public string? Effort { get; set; }
    public string? Behaviour { get; set; }
    public string? Comment { get; set; }
    public List<SchoolReportOutcome> Outcomes { get; set; } = [];

    public string MarksLine => string.Join(" · ", Marks.Select(m => $"{m.Type}: {ReportText.Number(m.Obtained)}/{ReportText.Number(m.Max)}"));
    public string RatingsLine => string.Join(" · ", new[] { ("Effort", Effort), ("Behaviour", Behaviour) }.Where(x => x.Item2 is not null).Select(x => $"{AppText.Get(x.Item1)}: {ReportText.Rating(x.Item2)}"));
}

public sealed class SchoolReportMark { public string Type { get; set; } = ""; public decimal Obtained { get; set; } public decimal Max { get; set; } }
public sealed class SchoolReportOutcome
{
    public string Title { get; set; } = "";
    /// <summary>mastered, near or below.</summary>
    public string Status { get; set; } = "";
    public string? Rating { get; set; }
    public string Line => $"{Title}: {Rating ?? AppText.Get(Status switch { "mastered" => "OutcomeAchieved", "near" => "OutcomeNear", _ => "OutcomeLearning" })}";
}
public sealed class SchoolReportAttendance { public int Lessons { get; set; } public int Late { get; set; } public int DaysAbsent { get; set; } public decimal Percent { get; set; } }

public static class ReportText
{
    public static string Number(decimal n) => n.ToString("0.#", CultureInfo.InvariantCulture);
    public static string Rating(string? value) => value is "Excellent" or "Good" or "Satisfactory" or "NeedsImprovement" ? AppText.Get("Rating" + value) : value ?? "—";
}

/// <summary>The published reports of the student or the child in view, newest first.</summary>
public sealed class SchoolReportsViewModel(EduSphereClient client) : PageViewModel
{
    public ObservableCollection<SchoolReportItem> Reports { get; } = [];
    public bool Any => Reports.Count > 0;

    public Task LoadAsync(Guid? childProfileId = null) => RunAsync(async () =>
    {
        var rows = await client.GetSchoolReportsAsync(childProfileId);
        Reports.Clear();
        foreach (var r in rows) Reports.Add(r);
        OnPropertyChanged(nameof(Any));
    });
}

/// <summary>One report, read or opened as a PDF.</summary>
public sealed class SchoolReportViewModel(EduSphereClient client, SchoolReportItem item) : PageViewModel
{
    public SchoolReportItem Item { get; } = item;
    public SchoolReportContent? Report { get; private set; }

    public Task LoadAsync() => RunAsync(async () =>
    {
        Report = (await client.GetSchoolReportAsync(Item.RoundId, Item.StudentProfileId))?.Report;
        OnPropertyChanged(nameof(Report));
    });

    /// <summary>The PDF and a name for it; null (with the error shown) when it could not be fetched.</summary>
    public async Task<(string Name, byte[] Content)?> PdfAsync()
    {
        byte[]? content = null;
        if (!await RunAsync(async () => content = await client.GetSchoolReportPdfAsync(Item.RoundId, Item.StudentProfileId)) || content is null) return null;
        var name = string.Concat($"{Item.Name} - {Item.Student}".Select(c => "<>:\"/\\|?*".Contains(c) || char.IsControl(c) ? '-' : c));
        return (name + ".pdf", content);
    }
}
