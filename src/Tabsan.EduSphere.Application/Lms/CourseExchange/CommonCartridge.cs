using System.Globalization;
using System.IO.Compression;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Tabsan.EduSphere.Application.Lms.CourseExchange;

/// <summary>
/// IMS Common Cartridge (.imscc, versions 1.0 to 1.3), the course package Canvas, Moodle, Blackboard, D2L and Schoology
/// export and import. Reading takes modules and their pages, links, discussion topics, QTI quizzes, assignments (the
/// Common Cartridge 1.3 kind and Canvas's) and files; pictures and files the pages use are kept by their path. Writing
/// produces a Common Cartridge 1.3 package of the same things.
/// </summary>
public static partial class CommonCartridge
{
    /// <summary>Package files larger than this are left out (each); the import's upload limit caps the whole package.</summary>
    public const int MaxFileBytes = 50 * 1024 * 1024;
    /// <summary>A placeholder for a file in the package, used in page HTML until the import stores the file.</summary>
    public const string PackagePrefix = "pkg:";

    private static IEnumerable<XElement> All(XElement? e, string name) => e?.Descendants().Where(d => d.Name.LocalName == name) ?? [];
    private static XElement? First(XElement? e, string name) => All(e, name).FirstOrDefault();
    private static IEnumerable<XElement> Kids(XElement? e, string name) => e?.Elements().Where(d => d.Name.LocalName == name) ?? [];

    internal static string Norm(string path)
    {
        var p = Uri.UnescapeDataString(path.Replace('\\', '/')).TrimStart('/');
        while (p.StartsWith("./", StringComparison.Ordinal)) p = p[2..];
        return p;
    }

    /// <summary>A relative path from a file's folder, with "." and ".." worked out; null when it leaves the package.</summary>
    internal static string? Resolve(string folder, string relative)
    {
        var parts = new List<string>(folder.Length == 0 ? [] : folder.Split('/', StringSplitOptions.RemoveEmptyEntries));
        foreach (var part in Norm(relative).Split('/'))
        {
            if (part is "" or ".") continue;
            if (part == "..") { if (parts.Count == 0) return null; parts.RemoveAt(parts.Count - 1); }
            else parts.Add(part);
        }
        return string.Join('/', parts);
    }

    internal static string FolderOf(string path) => path.Contains('/') ? path[..path.LastIndexOf('/')] : "";

    internal static byte[] Bytes(ZipArchiveEntry entry)
    {
        using var s = entry.Open();
        using var m = new MemoryStream();
        s.CopyTo(m);
        return m.ToArray();
    }

    internal static XDocument Xml(byte[] bytes)
    {
        using var m = new MemoryStream(bytes);
        return XDocument.Load(m, LoadOptions.None);
    }

    [GeneratedRegex(@"<body[^>]*>(.*)</body>", RegexOptions.Singleline | RegexOptions.IgnoreCase)]
    private static partial Regex Body();

    [GeneratedRegex(@"\b(src|href)\s*=\s*(""([^""]*)""|'([^']*)')", RegexOptions.IgnoreCase)]
    private static partial Regex Reference();

    [GeneratedRegex(@"<title[^>]*>(.*?)</title>", RegexOptions.Singleline | RegexOptions.IgnoreCase)]
    private static partial Regex HtmlTitle();

    /// <summary>A page's body, with the package's files it uses written as <see cref="PackagePrefix"/> paths.</summary>
    internal static string PageHtml(string html, string pagePath, IReadOnlyDictionary<string, ZipArchiveEntry> entries, ExchangeCourse course)
    {
        var body = Body().Match(html) is { Success: true } m ? m.Groups[1].Value : html;
        return Reference().Replace(body, r =>
        {
            var value = WebUtility.HtmlDecode(r.Groups[3].Success ? r.Groups[3].Value : r.Groups[4].Value).Trim();
            if (value.Length == 0 || value.StartsWith('#') || Regex.IsMatch(value, "^[a-zA-Z][a-zA-Z0-9+.-]*:") && !value.StartsWith("$IMS-CC-FILEBASE$", StringComparison.Ordinal))
                return r.Value;
            var target = value.StartsWith("$IMS-CC-FILEBASE$", StringComparison.Ordinal)
                ? Resolve("web_resources", value["$IMS-CC-FILEBASE$".Length..].TrimStart('/'))
                : Resolve(FolderOf(pagePath), value.Split('?', '#')[0]);
            if (target is null || !entries.TryGetValue(target, out var entry) || entry.Length > MaxFileBytes) return r.Value;
            course.Files.TryAdd(target, Bytes(entry));
            return $"{r.Groups[1].Value}=\"{PackagePrefix}{WebUtility.HtmlEncode(target)}\"";
        });
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Reading
    // ═════════════════════════════════════════════════════════════════════════

    private sealed record Resource(string Id, string Type, string? Href, IReadOnlyList<string> Files);

    public static ExchangeCourse Read(ZipArchive zip)
    {
        var entries = zip.Entries.Where(e => !e.FullName.EndsWith('/')).GroupBy(e => Norm(e.FullName), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
        if (!entries.TryGetValue("imsmanifest.xml", out var manifestEntry)) throw new InvalidDataException("The file has no imsmanifest.xml, so it is not a Common Cartridge.");
        var manifest = Xml(Bytes(manifestEntry)).Root!;
        var course = new ExchangeCourse
        {
            Title = First(First(First(manifest, "metadata"), "title"), "string")?.Value.Trim() is { Length: > 0 } t ? t : null
        };

        var resources = new Dictionary<string, Resource>(StringComparer.Ordinal);
        foreach (var r in All(First(manifest, "resources"), "resource"))
        {
            var id = (string?)r.Attribute("identifier");
            if (id is null) continue;
            var xmlBase = (string?)r.Attributes().FirstOrDefault(a => a.Name.LocalName == "base") ?? "";
            var files = Kids(r, "file").Select(f => (string?)f.Attribute("href")).Where(h => h is not null).Select(h => Norm(xmlBase + h)).ToList();
            var href = (string?)r.Attribute("href") is { } h ? Norm(xmlBase + h) : files.FirstOrDefault();
            resources[id] = new Resource(id, ((string?)r.Attribute("type") ?? "").ToLowerInvariant(), href, files);
        }

        var used = new HashSet<string>(StringComparer.Ordinal);
        var organization = First(First(manifest, "organizations"), "organization");
        var top = Kids(organization, "item").ToList();
        // Most packages wrap everything in one root item ("LearningModules").
        if (top.Count == 1 && Kids(top[0], "item").Any() && (string?)top[0].Attribute("identifierref") is null) top = Kids(top[0], "item").ToList();
        ExchangeModule? loose = null;
        foreach (var item in top)
        {
            if (Kids(item, "item").Any())
            {
                var module = new ExchangeModule { Title = Title(item, "Module") };
                foreach (var child in Kids(item, "item")) AddItem(module, child, 0, resources, entries, course, used);
                course.Modules.Add(module);
            }
            else
            {
                loose ??= new ExchangeModule { Title = course.Title ?? "Course content" };
                AddItem(loose, item, 0, resources, entries, course, used);
            }
        }
        if (loose is not null) course.Modules.Insert(0, loose);

        // Pages, assignments, quizzes and topics no module lists (Canvas exports every wiki page and assignment).
        var other = new ExchangeModule { Title = "Other content" };
        foreach (var r in resources.Values.Where(r => !used.Contains(r.Id)))
        {
            if (r.Type.StartsWith("webcontent", StringComparison.Ordinal) && !(r.Href ?? "").StartsWith("wiki_content/", StringComparison.OrdinalIgnoreCase)) continue;
            if (Item(r, null, 0, entries, course) is { } extra) other.Items.Add(extra);
        }
        if (other.Items.Count > 0) course.Modules.Add(other);
        return course;
    }

    private static string Title(XElement item, string fallback) => Kids(item, "title").FirstOrDefault()?.Value.Trim() is { Length: > 0 } t ? t : fallback;

    private static void AddItem(ExchangeModule module, XElement item, int indent, IReadOnlyDictionary<string, Resource> resources,
        IReadOnlyDictionary<string, ZipArchiveEntry> entries, ExchangeCourse course, HashSet<string> used)
    {
        var title = Title(item, "Untitled");
        var children = Kids(item, "item").ToList();
        if (children.Count > 0)
        {
            module.Items.Add(new ExchangeItem { Kind = ExchangeItemKind.Header, Title = title, Indent = indent });
            foreach (var child in children) AddItem(module, child, Math.Min(indent + 1, 3), resources, entries, course, used);
            return;
        }
        var reference = (string?)item.Attribute("identifierref");
        if (reference is null || !resources.TryGetValue(reference, out var resource))
        {
            module.Items.Add(new ExchangeItem { Kind = ExchangeItemKind.Header, Title = title, Indent = indent });
            return;
        }
        used.Add(resource.Id);
        if (Item(resource, title, indent, entries, course) is { } exchange) module.Items.Add(exchange);
    }

    private static ExchangeItem? Item(Resource r, string? title, int indent, IReadOnlyDictionary<string, ZipArchiveEntry> entries, ExchangeCourse course)
    {
        byte[]? Read(string? path) => path is not null && entries.TryGetValue(path, out var e) && e.Length <= MaxFileBytes ? Bytes(e) : null;
        XElement? XmlOf(string? path) { try { return Read(path) is { } b ? Xml(b).Root : null; } catch (System.Xml.XmlException) { return null; } }

        try
        {
            if (r.Type.StartsWith("imswl_", StringComparison.Ordinal))
            {
                var link = XmlOf(r.Href ?? r.Files.FirstOrDefault());
                var url = (string?)First(link, "url")?.Attribute("href");
                return url is null ? null : new ExchangeItem { Kind = ExchangeItemKind.Link, Title = title ?? First(link, "title")?.Value.Trim() ?? url, Url = url, Indent = indent };
            }
            if (r.Type.StartsWith("imsdt_", StringComparison.Ordinal))
            {
                var topic = XmlOf(r.Href ?? r.Files.FirstOrDefault());
                var text = First(topic, "text");
                var html = text is null ? "" : ((string?)text.Attribute("texttype") ?? "").Contains("html") ? text.Value : WebUtility.HtmlEncode(text.Value);
                var path = r.Href ?? r.Files.FirstOrDefault() ?? "";
                return new ExchangeItem { Kind = ExchangeItemKind.Discussion, Title = title ?? First(topic, "title")?.Value.Trim() ?? "Discussion", Html = PageHtml(html, path, entries, course), Indent = indent };
            }
            if (r.Type.Contains("assessment") && r.Type.StartsWith("imsqti", StringComparison.Ordinal))
            {
                var qti = r.Files.Concat(new[] { r.Href }).Where(f => f is not null && f.EndsWith(".xml", StringComparison.OrdinalIgnoreCase) && !f.EndsWith("assessment_meta.xml", StringComparison.OrdinalIgnoreCase))
                    .Select(f => Read(f)).FirstOrDefault(b => b is not null);
                if (qti is null) return null;
                var quiz = Qti.Read(Xml(qti), title ?? "Quiz").FirstOrDefault();
                if (quiz is null) return null;
                if (title is not null) quiz.Title = title;
                return new ExchangeItem { Kind = ExchangeItemKind.Quiz, Title = quiz.Title, Quiz = quiz, Indent = indent };
            }
            if (r.Type.Contains("question-bank"))
            {
                course.Skipped.Add($"Question bank: {title ?? r.Id}");
                return null;
            }
            if (r.Type.StartsWith("assignment_xmlv", StringComparison.Ordinal))
            {
                var a = XmlOf(r.Href ?? r.Files.FirstOrDefault());
                var text = First(a, "text");
                var html = text is null ? null : ((string?)text.Attribute("texttype") ?? "").Contains("html") ? text.Value : WebUtility.HtmlEncode(text.Value);
                var points = decimal.TryParse((string?)First(a, "gradable")?.Attribute("points_possible"), NumberStyles.Number, CultureInfo.InvariantCulture, out var p) && p > 0 ? p : 100;
                var assignment = new ExchangeAssignment { Title = title ?? First(a, "title")?.Value.Trim() ?? "Assignment", Points = points,
                    Html = html is null ? null : PageHtml(html, r.Href ?? "", entries, course) };
                return new ExchangeItem { Kind = ExchangeItemKind.Assignment, Title = assignment.Title, Assignment = assignment, Indent = indent };
            }
            if (r.Type.Contains("learning-application-resource"))
            {
                // Canvas: an assignment is its settings file plus an HTML description.
                var settingsPath = r.Files.FirstOrDefault(f => f.EndsWith("assignment_settings.xml", StringComparison.OrdinalIgnoreCase));
                if (settingsPath is null) return null;
                var s = XmlOf(settingsPath);
                var page = r.Files.FirstOrDefault(f => f.EndsWith(".html", StringComparison.OrdinalIgnoreCase));
                var html = page is not null && Read(page) is { } b ? PageHtml(Encoding.UTF8.GetString(b), page, entries, course) : null;
                var points = decimal.TryParse(First(s, "points_possible")?.Value, NumberStyles.Number, CultureInfo.InvariantCulture, out var p) && p > 0 ? p : 100;
                DateTime? due = DateTime.TryParse(First(s, "due_at")?.Value, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var d)
                    ? DateTime.SpecifyKind(d, DateTimeKind.Utc) : null;
                var assignment = new ExchangeAssignment { Title = title ?? First(s, "title")?.Value.Trim() ?? "Assignment", Points = points, DueAt = due, Html = html };
                return new ExchangeItem { Kind = ExchangeItemKind.Assignment, Title = assignment.Title, Assignment = assignment, Indent = indent };
            }
            if (r.Type.Contains("basiclti"))
            {
                course.Skipped.Add($"External tool: {title ?? r.Id}");
                return null;
            }
            if (r.Type.StartsWith("webcontent", StringComparison.Ordinal) && r.Href is { } href)
            {
                var bytes = Read(href);
                if (bytes is null) { course.Skipped.Add($"File too large or missing: {title ?? href}"); return null; }
                if (href.EndsWith(".html", StringComparison.OrdinalIgnoreCase) || href.EndsWith(".htm", StringComparison.OrdinalIgnoreCase))
                {
                    var html = Encoding.UTF8.GetString(bytes);
                    var pageTitle = title ?? (HtmlTitle().Match(html) is { Success: true } m ? WebUtility.HtmlDecode(m.Groups[1].Value).Trim() : Path.GetFileNameWithoutExtension(href));
                    return new ExchangeItem { Kind = ExchangeItemKind.Page, Title = pageTitle, Html = PageHtml(html, href, entries, course), Indent = indent };
                }
                course.Files.TryAdd(href, bytes);
                return new ExchangeItem { Kind = ExchangeItemKind.File, Title = title ?? Path.GetFileName(href), Url = href, Indent = indent };
            }
        }
        catch (Exception ex) when (ex is System.Xml.XmlException or InvalidDataException or IOException)
        {
            course.Skipped.Add($"Could not be read: {title ?? r.Id}");
            return null;
        }
        if (title is not null) course.Skipped.Add($"Not supported: {title}");
        return null;
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Writing
    // ═════════════════════════════════════════════════════════════════════════

    private static readonly XNamespace Cp = "http://www.imsglobal.org/xsd/imsccv1p3/imscp_v1p1";
    private static readonly XNamespace Lom = "http://ltsc.ieee.org/xsd/imsccv1p3/LOM/manifest";
    private static readonly XNamespace Wl = "http://www.imsglobal.org/xsd/imsccv1p3/imswl_v1p3";
    private static readonly XNamespace Dt = "http://www.imsglobal.org/xsd/imsccv1p3/imsdt_v1p3";
    private static readonly XNamespace As = "http://www.imsglobal.org/xsd/imscc_extensions/assignment";

    /// <summary>The course as a Common Cartridge 1.3 package. Page HTML refers to files as <see cref="PackagePrefix"/> paths,
    /// which become paths inside the package.</summary>
    public static byte[] Write(ExchangeCourse course)
    {
        using var buffer = new MemoryStream();
        using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            var resources = new XElement(Cp + "resources");
            var root = new XElement(Cp + "item", new XAttribute("identifier", "LearningModules"));
            var n = 0;
            string Id(string prefix) => $"{prefix}{++n:D4}";

            void Add(string path, byte[] bytes)
            {
                var entry = zip.CreateEntry(path, CompressionLevel.Optimal);
                using var s = entry.Open();
                s.Write(bytes);
            }
            void AddText(string path, string text) => Add(path, Encoding.UTF8.GetBytes(text));
            string Page(string title, string html, string folder)
                => $"<!DOCTYPE html>\n<html>\n<head>\n<meta charset=\"utf-8\">\n<title>{WebUtility.HtmlEncode(title)}</title>\n</head>\n<body>\n{Relink(html, folder)}\n</body>\n</html>\n";

            foreach (var (path, bytes) in course.Files)
            {
                Add(path, bytes);
                resources.Add(new XElement(Cp + "resource", new XAttribute("identifier", Id("f")), new XAttribute("type", "webcontent"), new XAttribute("href", path),
                    new XElement(Cp + "file", new XAttribute("href", path))));
            }

            foreach (var module in course.Modules)
            {
                var m = new XElement(Cp + "item", new XAttribute("identifier", Id("m")), new XElement(Cp + "title", module.Title));
                // The module's own introduction travels as its first page.
                var items = string.IsNullOrWhiteSpace(module.Html)
                    ? module.Items
                    : module.Items.Prepend(new ExchangeItem { Kind = ExchangeItemKind.Page, Title = module.Title, Html = module.Html }).ToList();
                foreach (var item in items)
                {
                    var rid = Id("r");
                    var it = new XElement(Cp + "item", new XAttribute("identifier", Id("i")), new XElement(Cp + "title", item.Title));
                    switch (item.Kind)
                    {
                        case ExchangeItemKind.Page:
                        {
                            var path = $"wiki_content/{rid}.html";
                            AddText(path, Page(item.Title, item.Html ?? "", "wiki_content"));
                            resources.Add(new XElement(Cp + "resource", new XAttribute("identifier", rid), new XAttribute("type", "webcontent"), new XAttribute("href", path),
                                new XElement(Cp + "file", new XAttribute("href", path))));
                            break;
                        }
                        case ExchangeItemKind.Discussion:
                        {
                            var path = $"{rid}/topic.xml";
                            AddText(path, new XDocument(new XElement(Dt + "topic", new XElement(Dt + "title", item.Title),
                                new XElement(Dt + "text", new XAttribute("texttype", "text/html"), Relink(item.Html ?? "", rid)))).ToString());
                            resources.Add(new XElement(Cp + "resource", new XAttribute("identifier", rid), new XAttribute("type", "imsdt_xmlv1p3"), new XElement(Cp + "file", new XAttribute("href", path))));
                            break;
                        }
                        case ExchangeItemKind.Link:
                        {
                            var path = $"{rid}/weblink.xml";
                            AddText(path, new XDocument(new XElement(Wl + "webLink", new XElement(Wl + "title", item.Title),
                                new XElement(Wl + "url", new XAttribute("href", item.Url ?? ""), new XAttribute("target", "_blank")))).ToString());
                            resources.Add(new XElement(Cp + "resource", new XAttribute("identifier", rid), new XAttribute("type", "imswl_xmlv1p3"), new XElement(Cp + "file", new XAttribute("href", path))));
                            break;
                        }
                        case ExchangeItemKind.Assignment when item.Assignment is { } a:
                        {
                            var path = $"{rid}/assignment.xml";
                            AddText(path, new XDocument(new XElement(As + "assignment", new XAttribute("identifier", rid),
                                new XElement(As + "title", a.Title),
                                new XElement(As + "text", new XAttribute("texttype", "text/html"), Relink(a.Html ?? "", rid)),
                                new XElement(As + "gradable", new XAttribute("points_possible", a.Points.ToString(CultureInfo.InvariantCulture)), "true"),
                                new XElement(As + "submission_formats", new XElement(As + "format", new XAttribute("type", "file")), new XElement(As + "format", new XAttribute("type", "text"))))).ToString());
                            resources.Add(new XElement(Cp + "resource", new XAttribute("identifier", rid), new XAttribute("type", "assignment_xmlv1p0"), new XElement(Cp + "file", new XAttribute("href", path))));
                            break;
                        }
                        case ExchangeItemKind.Quiz when item.Quiz is { } q:
                        {
                            var path = $"{rid}/assessment.xml";
                            var qti = Qti.Write(q, rid);
                            AddText(path, qti.Declaration + "\n" + qti.Root);
                            resources.Add(new XElement(Cp + "resource", new XAttribute("identifier", rid), new XAttribute("type", "imsqti_xmlv1p2/imscc_xmlv1p3/assessment"), new XElement(Cp + "file", new XAttribute("href", path))));
                            break;
                        }
                        case ExchangeItemKind.File when item.Url is { } file:
                            if (resources.Elements().FirstOrDefault(r => (string?)r.Attribute("href") == file)?.Attribute("identifier")?.Value is { } fileId)
                                it.Add(new XAttribute("identifierref", fileId));
                            m.Add(it);
                            continue;
                        default: // headers
                            m.Add(it);
                            continue;
                    }
                    it.Add(new XAttribute("identifierref", rid));
                    m.Add(it);
                }
                root.Add(m);
            }

            var manifest = new XElement(Cp + "manifest", new XAttribute("identifier", "EduSphere_" + Guid.NewGuid().ToString("N")),
                new XAttribute(XNamespace.Xmlns + "lomimscc", Lom),
                new XElement(Cp + "metadata", new XElement(Cp + "schema", "IMS Common Cartridge"), new XElement(Cp + "schemaversion", "1.3.0"),
                    new XElement(Lom + "lom", new XElement(Lom + "general", new XElement(Lom + "title", new XElement(Lom + "string", course.Title ?? "Course"))))),
                new XElement(Cp + "organizations", new XElement(Cp + "organization", new XAttribute("identifier", "org_1"), new XAttribute("structure", "rooted-hierarchy"), root)),
                resources);
            AddText("imsmanifest.xml", new XDeclaration("1.0", "UTF-8", null) + "\n" + manifest);
        }
        return buffer.ToArray();
    }

    /// <summary>Package files written as <see cref="PackagePrefix"/> paths become paths relative to the folder the text is in.</summary>
    private static string Relink(string html, string folder)
    {
        var up = string.Concat(Enumerable.Repeat("../", folder.Split('/', StringSplitOptions.RemoveEmptyEntries).Length));
        return html.Replace("\"" + PackagePrefix, "\"" + up, StringComparison.Ordinal);
    }
}
