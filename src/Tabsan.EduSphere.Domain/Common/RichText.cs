using System.Globalization;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace Tabsan.EduSphere.Domain.Common;

/// <summary>
/// Text written in the content editor (HTML) or typed as plain text. HTML is kept only through an allow-list: the output is
/// rebuilt from the tags and attributes it permits (formatting, headings, lists, links, tables, pictures stored by the
/// portal or on https, and maths in MathML), so scripts, styles, event handlers, frames and unsafe links never survive —
/// whatever the input looks like. Plain text stays plain.
/// </summary>
public static partial class RichText
{
    private static readonly HashSet<string> Allowed = new(StringComparer.Ordinal)
    {
        "p", "br", "hr", "h1", "h2", "h3", "h4", "h5", "h6", "strong", "b", "em", "i", "u", "s", "sub", "sup", "small", "mark", "code", "pre",
        "blockquote", "ul", "ol", "li", "a", "img", "table", "thead", "tbody", "tfoot", "tr", "th", "td", "caption", "colgroup", "col", "span", "div",
        "figure", "figcaption",
        // MathML (shown by the browser itself).
        "math", "semantics", "annotation", "mrow", "mi", "mn", "mo", "ms", "mtext", "mspace", "msup", "msub", "msubsup", "mfrac", "msqrt", "mroot",
        "mover", "munder", "munderover", "mtable", "mtr", "mtd", "mstyle", "mpadded", "mphantom"
    };

    private static readonly HashSet<string> Void = new(StringComparer.Ordinal) { "br", "hr", "img", "col", "mspace" };

    /// <summary>Removed together with everything inside them.</summary>
    private static readonly HashSet<string> DropWithContent = new(StringComparer.Ordinal)
    {
        "script", "style", "iframe", "object", "embed", "noscript", "template", "textarea", "select", "option", "svg", "head", "title", "frameset",
        "frame", "applet", "xml", "noembed", "noframes", "plaintext", "xmp", "button"
    };

    /// <summary>The classes the editor sets (alignment and the picture sizes); any other class is dropped.</summary>
    private static readonly HashSet<string> Classes = new(StringComparer.Ordinal)
    {
        "text-start", "text-center", "text-end", "rt-img-small", "rt-img-medium", "rt-img-full", "rt-table", "rt-note"
    };

    private const int MaxDepth = 64;

    [GeneratedRegex(@"\G<(/?)([a-zA-Z][a-zA-Z0-9]*)((?:\s+[^\s""'>/=]+(?:\s*=\s*(?:""[^""]*""|'[^']*'|[^\s""'=<>`]+))?)*)\s*/?>", RegexOptions.CultureInvariant)]
    private static partial Regex Tag();

    [GeneratedRegex(@"([^\s""'>/=]+)(?:\s*=\s*(?:""([^""]*)""|'([^']*)'|([^\s""'=<>`]+)))?", RegexOptions.CultureInvariant)]
    private static partial Regex Attribute();

    [GeneratedRegex(@"^\s*<[a-zA-Z!/]", RegexOptions.CultureInvariant)]
    private static partial Regex LooksLikeHtml();

    [GeneratedRegex(@"^[a-zA-Z]{2,3}(-[a-zA-Z0-9]{2,8})*$", RegexOptions.CultureInvariant)]
    private static partial Regex Language();

    [GeneratedRegex(@"^\d{1,4}$", RegexOptions.CultureInvariant)]
    private static partial Regex Number();

    [GeneratedRegex(@"^-?\d{0,3}(\.\d{1,3})?(em|ex|px|%)?$", RegexOptions.CultureInvariant)]
    private static partial Regex Length();

    /// <summary>Text from the editor (it starts with a tag) rather than typed plain text.</summary>
    public static bool IsHtml(string? text) => text is not null && LooksLikeHtml().IsMatch(text);

    /// <summary>What to store: editor HTML cleaned (null when nothing is left), plain text trimmed.</summary>
    public static string? Clean(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        if (!IsHtml(text)) return text.Trim();
        var html = Sanitize(text);
        return string.IsNullOrWhiteSpace(ToPlainText(html)) && !html.Contains("<img", StringComparison.Ordinal) && !html.Contains("<math", StringComparison.Ordinal)
            ? null
            : html;
    }

    /// <summary>Safe HTML to show: editor HTML cleaned again; plain text encoded, with paragraphs and line breaks kept.</summary>
    public static string ToHtml(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return "";
        if (IsHtml(text)) return Sanitize(text);
        var paragraphs = text.Replace("\r\n", "\n").Trim().Split("\n\n", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return string.Concat(paragraphs.Select(p => "<p>" + string.Join("<br>", p.Split('\n').Select(Encode)) + "</p>"));
    }

    /// <summary>The words only (for previews, notifications, search and the app): tags removed, paragraphs on their own lines.</summary>
    public static string ToPlainText(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return "";
        if (!IsHtml(text)) return text.Trim();
        var s = BlockBreak().Replace(text, "\n");
        s = AnyTag().Replace(s, "");
        s = WebUtility.HtmlDecode(s);
        s = Spaces().Replace(s, " ");
        return string.Join("\n", s.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0));
    }

    [GeneratedRegex(@"<\s*(br|/p|/h[1-6]|/li|/tr|/div|/blockquote|/pre|/table|/figure)\b[^>]*>", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex BlockBreak();

    [GeneratedRegex(@"<[^>]*>", RegexOptions.CultureInvariant)]
    private static partial Regex AnyTag();

    [GeneratedRegex(@"[ \t ]+", RegexOptions.CultureInvariant)]
    private static partial Regex Spaces();

    /// <summary>Rebuilds HTML from the allowed tags and attributes only; all text is re-encoded.</summary>
    public static string Sanitize(string html)
    {
        var output = new StringBuilder(html.Length);
        var open = new List<string>();
        var i = 0;
        while (i < html.Length)
        {
            var lt = html.IndexOf('<', i);
            if (lt < 0) lt = html.Length;
            if (lt > i)
            {
                output.Append(Encode(WebUtility.HtmlDecode(html[i..lt])));
                i = lt;
                continue;
            }

            // At a '<'.
            if (string.CompareOrdinal(html, i, "<!--", 0, 4) == 0)
            {
                var end = html.IndexOf("-->", i + 4, StringComparison.Ordinal);
                i = end < 0 ? html.Length : end + 3;
                continue;
            }
            var m = Tag().Match(html, i);
            if (!m.Success)
            {
                // Not a tag we understand (a doctype, a processing instruction, or a lone "<"): skip declarations, keep a lone "<" as text.
                if (i + 1 < html.Length && html[i + 1] is '!' or '?')
                {
                    var end = html.IndexOf('>', i);
                    i = end < 0 ? html.Length : end + 1;
                }
                else
                {
                    output.Append("&lt;");
                    i++;
                }
                continue;
            }
            i += m.Length;
            var closing = m.Groups[1].Value == "/";
            var name = m.Groups[2].Value.ToLowerInvariant();

            if (DropWithContent.Contains(name))
            {
                if (!closing && !m.Value.EndsWith("/>", StringComparison.Ordinal))
                {
                    var end = html.IndexOf("</" + name, i, StringComparison.OrdinalIgnoreCase);
                    if (end < 0) i = html.Length;
                    else
                    {
                        var gt = html.IndexOf('>', end);
                        i = gt < 0 ? html.Length : gt + 1;
                    }
                }
                continue;
            }
            if (!Allowed.Contains(name)) continue;

            if (closing)
            {
                var at = open.LastIndexOf(name);
                if (at < 0) continue;
                for (var k = open.Count - 1; k >= at; k--) output.Append("</").Append(open[k]).Append('>');
                open.RemoveRange(at, open.Count - at);
                continue;
            }
            if (open.Count >= MaxDepth) continue;

            output.Append('<').Append(name);
            foreach (var (attr, value) in Attributes(name, m.Groups[3].Value)) output.Append(' ').Append(attr).Append("=\"").Append(Encode(value)).Append('"');
            output.Append('>');
            if (!Void.Contains(name)) open.Add(name);
        }
        for (var k = open.Count - 1; k >= 0; k--) output.Append("</").Append(open[k]).Append('>');
        return output.ToString();
    }

    private static IEnumerable<(string Name, string Value)> Attributes(string tag, string raw)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        string? href = null;
        foreach (Match a in Attribute().Matches(raw))
        {
            var name = a.Groups[1].Value.ToLowerInvariant();
            var value = WebUtility.HtmlDecode(a.Groups[2].Success ? a.Groups[2].Value : a.Groups[3].Success ? a.Groups[3].Value : a.Groups[4].Value).Trim();
            if (!seen.Add(name)) continue;
            var kept = Keep(tag, name, value);
            if (kept is null) continue;
            if (tag == "a" && name == "href") href = kept;
            yield return (name, kept);
        }
        // Links that leave the portal open in a new tab, without giving that page access to this one.
        if (tag == "a" && href is not null && (href.StartsWith("http:", StringComparison.OrdinalIgnoreCase) || href.StartsWith("https:", StringComparison.OrdinalIgnoreCase)))
        {
            yield return ("target", "_blank");
            yield return ("rel", "noopener noreferrer");
        }
    }

    /// <summary>The attribute's value when it is allowed on the tag (made safe), else null.</summary>
    private static string? Keep(string tag, string name, string value)
    {
        switch (name)
        {
            case "dir": return value is "ltr" or "rtl" or "auto" ? value : null;
            case "lang": return Language().IsMatch(value) ? value : null;
            case "title": return value.Length <= 300 ? value : null;
            case "class":
                var classes = value.Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(Classes.Contains).ToList();
                return classes.Count == 0 ? null : string.Join(' ', classes);
        }
        return tag switch
        {
            "a" when name == "href" => SafeUrl(value, allowMail: true),
            "img" when name == "src" => SafeImage(value),
            "img" when name == "alt" => value.Length <= 500 ? value : value[..500],
            "img" when name is "width" or "height" => Number().IsMatch(value) ? value : null,
            "th" when name == "scope" => value is "row" or "col" or "rowgroup" or "colgroup" ? value : null,
            "th" or "td" when name is "colspan" or "rowspan" => Number().IsMatch(value) && int.Parse(value, CultureInfo.InvariantCulture) is > 0 and <= 100 ? value : null,
            "col" or "colgroup" when name == "span" => Number().IsMatch(value) ? value : null,
            "ol" when name == "start" => Number().IsMatch(value) ? value : null,
            "ol" when name == "type" => value is "1" or "a" or "A" or "i" or "I" ? value : null,
            "math" when name == "display" => value is "block" or "inline" ? value : null,
            "math" when name == "xmlns" => value == "http://www.w3.org/1998/Math/MathML" ? value : null,
            "annotation" when name == "encoding" => value is "application/x-tex" or "text/plain" ? value : null,
            "mo" when name is "stretchy" or "fence" or "separator" or "largeop" or "movablelimits" or "symmetric" => value is "true" or "false" ? value : null,
            "mo" when name == "form" => value is "prefix" or "infix" or "postfix" ? value : null,
            "mo" when name is "lspace" or "rspace" => Length().IsMatch(value) ? value : null,
            "mspace" or "mpadded" when name is "width" or "height" or "depth" => Length().IsMatch(value) ? value : null,
            "mfrac" when name == "linethickness" => Length().IsMatch(value) ? value : null,
            "mi" or "mn" or "mo" or "mtext" when name == "mathvariant" => value is "normal" or "bold" or "italic" or "bold-italic" or "double-struck" or "script" or "fraktur" or "sans-serif" or "monospace" ? value : null,
            "mstyle" when name == "displaystyle" => value is "true" or "false" ? value : null,
            "mstyle" when name == "scriptlevel" => value is "0" or "1" or "2" or "+1" or "-1" ? value : null,
            "mover" or "munder" or "munderover" when name is "accent" or "accentunder" => value is "true" or "false" ? value : null,
            "mtd" when name is "columnspan" or "rowspan" => Number().IsMatch(value) ? value : null,
            _ => null
        };
    }

    /// <summary>http(s), mailto (links only), a path on this site, or a place on the page; nothing that runs.</summary>
    private static string? SafeUrl(string value, bool allowMail)
    {
        var v = new string(value.Where(c => !char.IsControl(c)).ToArray()).Trim();
        if (v.Length == 0 || v.Length > 2000) return null;
        if (v.StartsWith('#')) return v.Length > 1 && v.Skip(1).All(c => char.IsLetterOrDigit(c) || c is '-' or '_') ? v : null;
        if (v.StartsWith('/')) return v.StartsWith("//", StringComparison.Ordinal) || v.Contains('\\') ? null : v;
        if (!Uri.TryCreate(v, UriKind.Absolute, out var uri)) return null;
        if (uri.Scheme is "http" or "https") return uri.AbsoluteUri;
        if (allowMail && uri.Scheme == "mailto") return v;
        return null;
    }

    /// <summary>Pictures stored by the portal, or on https.</summary>
    private static string? SafeImage(string value)
    {
        var v = SafeUrl(value, allowMail: false);
        if (v is null) return null;
        if (v.StartsWith('/')) return v.StartsWith("/Portal/EditorImage/", StringComparison.OrdinalIgnoreCase) ? v : null;
        return v.StartsWith("https:", StringComparison.OrdinalIgnoreCase) ? v : null;
    }

    private static string Encode(string text)
    {
        var sb = new StringBuilder(text.Length + 16);
        foreach (var c in text)
        {
            switch (c)
            {
                case '&': sb.Append("&amp;"); break;
                case '<': sb.Append("&lt;"); break;
                case '>': sb.Append("&gt;"); break;
                case '"': sb.Append("&quot;"); break;
                case '\'': sb.Append("&#39;"); break;
                default:
                    if (char.IsControl(c) && c is not '\n' and not '\r' and not '\t') continue;
                    sb.Append(c);
                    break;
            }
        }
        return sb.ToString();
    }
}
