using Microsoft.AspNetCore.Html;
using Tabsan.EduSphere.Domain.Common;

namespace Tabsan.EduSphere.Web.Helpers;

/// <summary>
/// Shows text written in the content editor (lesson pages, assignments, announcements, discussions, quiz instructions):
/// editor HTML cleaned through the allow-list every time it is shown (so older content is safe too), plain text with its
/// paragraphs and line breaks.
/// </summary>
public static class RichContent
{
    public static IHtmlContent Show(string? text) => new HtmlString(RichText.ToHtml(text));

    /// <summary>The words only, for short previews.</summary>
    public static string Words(string? text, int max = 200)
    {
        var plain = RichText.ToPlainText(text).Replace('\n', ' ');
        return plain.Length <= max ? plain : plain[..(max - 1)].TrimEnd() + "…";
    }
}
