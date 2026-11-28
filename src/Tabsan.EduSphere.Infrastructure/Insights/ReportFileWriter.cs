using Tabsan.EduSphere.Application.Insights;
using Tabsan.EduSphere.Infrastructure.Reporting;

namespace Tabsan.EduSphere.Infrastructure.Insights;

/// <summary>Custom report files in the same CSV, Excel and PDF styles as the built-in reports.</summary>
public sealed class ReportFileWriter : IReportFileWriter
{
    // The PDF library's community licence (as the built-in reports set it).
    static ReportFileWriter() => QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

    public byte[] Csv(IReadOnlyList<string> headers, IEnumerable<IReadOnlyList<string>> rows)
        => ReportService.BuildCsvBytes(headers.ToArray(), rows.Select(r => r.Select(Safe).ToArray()));

    public byte[] Excel(string title, IReadOnlyList<string> headers, IReadOnlyList<IReadOnlyList<object?>> rows)
        => ReportService.BuildExcelBytes(Sheet(title), headers.ToArray(), rows.Select(r => r.Select(v => v ?? (object)"").ToArray()).ToList());

    public byte[] Pdf(string title, IReadOnlyList<string> headers, IReadOnlyList<IReadOnlyList<string>> rows)
        => ReportService.BuildPdfBytes(title, headers.ToArray(), rows.Select(r => r.ToArray()).ToList());

    /// <summary>Cells that a spreadsheet would run as a formula start with an apostrophe.</summary>
    private static string Safe(string cell) => cell.Length > 0 && "=+-@\t\r".Contains(cell[0]) ? "'" + cell : cell;

    /// <summary>A worksheet name: up to 31 characters, without the characters Excel refuses.</summary>
    private static string Sheet(string title)
    {
        var name = new string(title.Where(c => !"[]:*?/\\".Contains(c)).ToArray()).Trim();
        if (name.Length == 0) name = "Report";
        return name.Length > 31 ? name[..31] : name;
    }
}
