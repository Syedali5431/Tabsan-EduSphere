using System.Net;
using System.Text.RegularExpressions;

namespace Tabsan.EduSphere.Mobile.Core;

/// <summary>Text written in the portal's content editor (HTML), as the app shows it: the words, one paragraph per line.
/// Plain text is returned as it is.</summary>
public static partial class PlainText
{
    [GeneratedRegex(@"^\s*<[a-zA-Z!/]", RegexOptions.CultureInvariant)]
    private static partial Regex LooksLikeHtml();

    [GeneratedRegex(@"<\s*(br|/p|/h[1-6]|/li|/tr|/div|/blockquote|/pre|/table|/figure)\b[^>]*>", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex BlockBreak();

    [GeneratedRegex(@"<(script|style)\b[\s\S]*?</\1\s*>", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Hidden();

    [GeneratedRegex(@"<annotation\b[\s\S]*?</annotation\s*>", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex MathSource();

    [GeneratedRegex(@"<[^>]*>", RegexOptions.CultureInvariant)]
    private static partial Regex AnyTag();

    [GeneratedRegex(@"[ \t ]+", RegexOptions.CultureInvariant)]
    private static partial Regex Spaces();

    public static string Of(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return text ?? "";
        if (!LooksLikeHtml().IsMatch(text)) return text;
        var s = Hidden().Replace(text, "");
        s = MathSource().Replace(s, "");
        s = BlockBreak().Replace(s, "\n");
        s = WebUtility.HtmlDecode(AnyTag().Replace(s, ""));
        s = Spaces().Replace(s, " ");
        return string.Join("\n", s.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0));
    }
}
