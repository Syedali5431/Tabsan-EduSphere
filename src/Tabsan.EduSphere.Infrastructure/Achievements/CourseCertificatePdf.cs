using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Tabsan.EduSphere.Application.Achievements;

namespace Tabsan.EduSphere.Infrastructure.Achievements;

/// <summary>A course certificate (A4 landscape) for a badge that issues one, with the award's verification link.</summary>
public sealed class CourseCertificatePdf : ICourseCertificatePdf
{
    public byte[] Create(string studentName, string badgeName, string? course, string school, string? criteria, DateTime awardedAt, string verificationUrl)
    {
        QuestPDF.Settings.License = LicenseType.Community;
        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(2, Unit.Centimetre);
                page.DefaultTextStyle(t => t.FontSize(13));
                page.Content().Border(2).BorderColor(Colors.Blue.Darken2).Padding(28).Column(col =>
                {
                    col.Spacing(12);
                    col.Item().AlignCenter().Text("CERTIFICATE OF ACHIEVEMENT").Bold().FontSize(26).FontColor(Colors.Blue.Darken3);
                    col.Item().AlignCenter().Text(school).FontSize(15).FontColor(Colors.Grey.Darken2);
                    col.Item().LineHorizontal(1).LineColor(Colors.Grey.Lighten1);
                    col.Item().AlignCenter().PaddingTop(8).Text("This certifies that").Italic();
                    col.Item().AlignCenter().Text(studentName).Bold().FontSize(24);
                    col.Item().AlignCenter().Text("has earned").Italic();
                    col.Item().AlignCenter().Text(badgeName).Bold().FontSize(19);
                    if (!string.IsNullOrWhiteSpace(course)) col.Item().AlignCenter().Text(course).FontSize(13).FontColor(Colors.Grey.Darken2);
                    if (!string.IsNullOrWhiteSpace(criteria)) col.Item().AlignCenter().PaddingHorizontal(40).Text(criteria).FontSize(11).FontColor(Colors.Grey.Darken1);
                    col.Item().AlignCenter().PaddingTop(14).Text($"Awarded on {awardedAt:d MMMM yyyy}");
                    col.Item().LineHorizontal(1).LineColor(Colors.Grey.Lighten1);
                    if (!string.IsNullOrWhiteSpace(verificationUrl))
                        col.Item().AlignCenter().Text($"Check this certificate at {verificationUrl}").FontSize(10).FontColor(Colors.Grey.Darken1);
                });
            });
        }).GeneratePdf();
    }
}
