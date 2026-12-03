using System.Globalization;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Tabsan.EduSphere.Application.SchoolReports;
using Tabsan.EduSphere.Infrastructure.Reporting;

namespace Tabsan.EduSphere.Infrastructure.SchoolReports;

/// <summary>Plan M20.1: school reports on A4, each student's on pages of their own, in the reader's language.</summary>
public sealed class SchoolReportPdf : ISchoolReportPdf
{
    private static readonly string Ink = Colors.Blue.Darken4, Line = Colors.Grey.Lighten1, Soft = Colors.Grey.Darken2;

    static SchoolReportPdf() => QuestPDF.Settings.License = LicenseType.Community;

    private static string T(string english) => PdfLanguage.Text(english);
    private static string Number(decimal? n) => n is { } v ? v.ToString("0.#", CultureInfo.InvariantCulture) : "—";
    private static string Day(DateOnly d) => d.ToString("d MMM yyyy", CultureInfo.CurrentCulture);

    /// <summary>English words and numbers keep their own direction on a right-to-left page (full stops, brackets and dates stay where they belong).</summary>
    private static TextSpanDescriptor Own(TextSpanDescriptor span, string text)
        => PdfLanguage.IsRtl && !text.Any(c => c is >= '֐' and <= 'ࣿ' or >= 'יִ' and <= 'ﻼ') ? span.DirectionFromLeftToRight() : span;

    private static TextBlockDescriptor Words(IContainer box, string text)
    {
        var block = box.Text(text);
        return PdfLanguage.IsRtl && !text.Any(c => c is >= '֐' and <= 'ࣿ' or >= 'יִ' and <= 'ﻼ') ? block.DirectionFromLeftToRight() : block;
    }

    /// <summary>The words for a rating or an outcome's status.</summary>
    public static string Words(string? value) => value switch
    {
        "NeedsImprovement" => "Needs improvement",
        "mastered" => "Achieved",
        "near" => "Nearly there",
        "below" => "Still learning",
        "none" or null => "—",
        _ => value
    };

    public byte[] Create(IReadOnlyList<(ReportContent Report, bool Draft, DateTime? PublishedAt, DateTime? CorrectedAt)> reports, byte[]? logo)
        => Document.Create(container =>
        {
            foreach (var (r, draft, published, corrected) in reports)
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(1.5f, Unit.Centimetre);
                    page.DefaultTextStyle(t => t.FontSize(10).LineHeight(1.25f).FontFamily(PdfLanguage.Fonts("Segoe UI")));
                    PdfLanguage.Apply(page);
                    page.Content().Column(col => Report(col, r, draft, logo));
                    page.Footer().PaddingTop(6).Row(row =>
                    {
                        row.RelativeItem().Text(t =>
                        {
                            t.DefaultTextStyle(s => s.FontSize(8).FontColor(Soft));
                            t.Span($"{r.Student} · {r.RegistrationNumber}");
                            if (corrected is { } c) { t.Span($" · {T("Corrected on")} "); var on = c.ToString("d MMM yyyy", CultureInfo.CurrentCulture); Own(t.Span(on), on); }
                            else if (published is { } p) { t.Span($" · {T("Published on")} "); var on = p.ToString("d MMM yyyy", CultureInfo.CurrentCulture); Own(t.Span(on), on); }
                        });
                        row.AutoItem().Text(t => { t.DefaultTextStyle(s => s.FontSize(8).FontColor(Soft)); t.CurrentPageNumber(); });
                    });
                });
        }).GeneratePdf();

    private static void Report(ColumnDescriptor col, ReportContent r, bool draft, byte[]? logo)
    {
        col.Spacing(9);
        if (draft) col.Item().Background(Colors.Amber.Lighten4).Padding(5).AlignCenter().Text(T("Draft: not given to the family yet")).SemiBold();
        col.Item().Row(row =>
        {
            row.Spacing(12);
            if (logo is not null) row.ConstantItem(52).Height(52).Image(logo).FitArea();
            row.RelativeItem().Column(c =>
            {
                c.Item().Text(r.School).FontSize(17).Bold().FontColor(Ink);
                if (r.Campus is not null) c.Item().Text(r.Campus).FontColor(Soft);
                c.Item().Text(r.Round).FontSize(13).SemiBold();
            });
        });
        col.Item().LineHorizontal(1.2f).LineColor(Ink);
        col.Item().Table(t =>
        {
            t.ColumnsDefinition(c => { c.RelativeColumn(); c.RelativeColumn(); });
            void Fact(string label, string value) => t.Cell().PaddingVertical(1).Text(x => { x.Span(T(label) + ": ").FontColor(Soft); Own(x.Span(value), value).SemiBold(); });
            Fact("Student", r.Student);
            Fact("Class", r.ClassName);
            Fact("Registration number", r.RegistrationNumber);
            Fact("Programme", r.Programme);
            Fact("Period", $"{Day(r.From)} – {Day(r.To)}");
            if (r.Average is not null) Fact("Average", Number(r.Average) + "%" + (r.Grade is null ? "" : $" ({r.Grade})"));
        });

        foreach (var s in r.Subjects)
            col.Item().ShowEntire().Border(0.7f).BorderColor(Line).Column(box =>
            {
                box.Item().Background(Colors.Blue.Lighten5).PaddingHorizontal(8).PaddingVertical(5).Row(row =>
                {
                    row.RelativeItem().Text(x => { x.Span(s.Course).SemiBold().FontSize(11); if (s.Teacher is not null) x.Span("  " + s.Teacher).FontColor(Soft).FontSize(9); });
                    if (s.Percent is not null) row.AutoItem().Text(Number(s.Percent) + "%" + (s.Grade is null ? "" : $"  {s.Grade}")).Bold().FontSize(11);
                });
                box.Item().PaddingHorizontal(8).PaddingVertical(5).Column(c =>
                {
                    c.Spacing(3);
                    if (s.Marks.Count > 0)
                        c.Item().Text(x =>
                        {
                            for (var i = 0; i < s.Marks.Count; i++)
                            {
                                x.Span((i == 0 ? "" : "   ·   ") + T(s.Marks[i].Type) + ": ").FontColor(Soft);
                                x.Span($"{Number(s.Marks[i].Obtained)}/{Number(s.Marks[i].Max)}");
                            }
                        });
                    if (s.Effort is not null || s.Behaviour is not null)
                        c.Item().Text(x =>
                        {
                            x.Span(T("Effort") + ": ").FontColor(Soft); x.Span(T(Words(s.Effort)));
                            x.Span("   ·   " + T("Behaviour") + ": ").FontColor(Soft); x.Span(T(Words(s.Behaviour)));
                        });
                    foreach (var o in s.Outcomes)
                        c.Item().Row(row => { row.RelativeItem().Text(o.Title).FontSize(9); row.AutoItem().Text(T(o.Rating ?? Words(o.Status))).FontSize(9).SemiBold(); });
                    if (s.Comment is not null) Words(c.Item(), s.Comment);
                    if (s.Comment is null && s.Marks.Count == 0 && s.Effort is null && s.Behaviour is null) c.Item().Text("—").FontColor(Soft);
                });
            });

        if (r.Attendance is { } a)
            col.Item().ShowEntire().Text(x =>
            {
                x.Span(T("Attendance") + ": ").SemiBold().FontColor(Ink);
                x.Span($"{Number(a.Percent)}%  ({T("Lessons")}: {a.Lessons} · {T("Present")}: {a.Present} · {T("Late")}: {a.Late} · {T("Absent")}: {a.Absent} · {T("Excused")}: {a.Excused} · {T("Days with an absence")}: {a.DaysAbsent})");
            });
        if (r.GeneralComment is not null)
            col.Item().ShowEntire().Column(c =>
            {
                c.Item().Text(T("General comment")).SemiBold().FontColor(Ink);
                Words(c.Item(), r.GeneralComment);
                if (r.GeneralBy is not null) Words(c.Item(), "— " + r.GeneralBy).FontColor(Soft);
            });
        if (r.Message is not null)
            col.Item().ShowEntire().BorderTop(0.7f).BorderColor(Line).PaddingTop(5).Element(e => Words(e, r.Message).FontColor(Soft));
    }
}
