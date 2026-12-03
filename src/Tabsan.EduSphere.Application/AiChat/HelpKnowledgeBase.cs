using System.Text;
using System.Text.RegularExpressions;

namespace Tabsan.EduSphere.Application.AiChat;

/// <summary>One section of a user guide: the guide's file name, its heading path and its text.</summary>
public sealed record HelpSection(string Guide, string Title, string Text);

/// <summary>
/// What the AI assistant knows about EduSphere: the Markdown user guides, split at their headings, searched with BM25
/// keyword scoring. Each question brings the best-matching sections into the assistant's instructions, so a small local
/// model answers from the guides instead of guessing, and the answers follow the guides whenever they are updated
/// (no retraining). Each role searches only the guides written for it plus the general ones.
/// </summary>
public sealed class HelpKnowledgeBase
{
    // Which roles may see each guide (file name without extension). Guides not listed are for everyone.
    private static readonly Dictionary<string, string[]> GuideRoles = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Student-Guide"] = ["Student", "Parent", "Faculty", "Admin", "SuperAdmin"],
        ["Faculty-Guide"] = ["Faculty", "Admin", "SuperAdmin"],
        ["Admin-Guide"] = ["Admin", "SuperAdmin"],
        ["SuperAdmin-Guide"] = ["SuperAdmin"],
        ["Finance-Guide"] = ["Finance", "Admin", "SuperAdmin"],
        ["SSO-Setup-Guide"] = ["Admin", "SuperAdmin"],
        ["LTI-Tool-Setup-Guide"] = ["Admin", "SuperAdmin"],
    };

    // Never used as knowledge: the change log, and the licence key generator (internal to Tabsan).
    private static readonly HashSet<string> Excluded = new(StringComparer.OrdinalIgnoreCase) { "README", "License-KeyGen-Guide" };

    private static readonly HashSet<string> StopWords = new(StringComparer.Ordinal)
    {
        "the", "and", "for", "are", "but", "not", "you", "your", "can", "how", "what", "when", "where", "which", "who", "why",
        "with", "this", "that", "from", "have", "has", "had", "was", "were", "will", "would", "should", "could", "does", "did",
        "into", "onto", "then", "than", "them", "they", "their", "there", "here", "about", "also", "only", "each", "every",
        "all", "any", "some", "more", "most", "other", "its", "our", "out", "own", "one", "two", "may", "might", "must",
        "page", "click", "open", "use", "using", "see", "get", "set", "want", "need", "please", "help", "tell", "show", "able",
    };

    private const int MaxSectionChars = 1600;
    private readonly List<(HelpSection Section, string[] Roles, Dictionary<string, int> Terms, HashSet<string> TitleTerms, int Length)> _sections = [];
    private readonly Dictionary<string, int> _documentFrequency = new(StringComparer.Ordinal);
    private readonly double _averageLength;

    public HelpKnowledgeBase(IEnumerable<(string FileName, string Markdown)> guides)
    {
        foreach (var (fileName, markdown) in guides)
        {
            var guide = Path.GetFileNameWithoutExtension(fileName);
            if (Excluded.Contains(guide) || string.IsNullOrWhiteSpace(markdown)) continue;
            var guideRoles = GuideRoles.TryGetValue(guide, out var r) ? r : [];
            string? lastTitle = null;
            string[] lastRoles = [];
            foreach (var section in Split(guide, markdown))
            {
                // The later parts of a long section have no "For:" line of their own: they keep the first part's roles.
                var roles = guideRoles.Length > 0 ? guideRoles
                    : section.Title == lastTitle && !section.Text.StartsWith("For:", StringComparison.Ordinal) ? lastRoles
                    : SectionRoles(section.Text);
                (lastTitle, lastRoles) = (section.Title, roles);
                var terms = new Dictionary<string, int>(StringComparer.Ordinal);
                foreach (var t in Tokens(section.Title + " " + section.Text)) terms[t] = terms.GetValueOrDefault(t) + 1;
                if (terms.Count == 0) continue;
                foreach (var t in terms.Keys) _documentFrequency[t] = _documentFrequency.GetValueOrDefault(t) + 1;
                _sections.Add((section, roles, terms, Tokens(section.Title).ToHashSet(StringComparer.Ordinal), terms.Values.Sum()));
            }
        }
        _averageLength = _sections.Count == 0 ? 1 : _sections.Average(s => s.Length);
    }

    /// <summary>Reads every Markdown file in a folder (none when it does not exist).</summary>
    public static HelpKnowledgeBase FromFolder(string folder)
        => new(Directory.Exists(folder)
            ? Directory.EnumerateFiles(folder, "*.md").OrderBy(f => f, StringComparer.OrdinalIgnoreCase).Select(f => (Path.GetFileName(f), File.ReadAllText(f)))
            : []);

    public int Count => _sections.Count;

    /// <summary>The sections that best answer <paramref name="question"/> for someone in <paramref name="role"/>.</summary>
    public IReadOnlyList<HelpSection> Search(string question, string? role, int max = 5)
    {
        var query = Tokens(question).Distinct(StringComparer.Ordinal).ToList();
        if (query.Count == 0 || _sections.Count == 0) return [];
        const double k1 = 1.4, b = 0.75;
        double n = _sections.Count;
        return _sections
            .Where(s => s.Roles.Length == 0 || (role is not null && s.Roles.Contains(role, StringComparer.OrdinalIgnoreCase)))
            .Select(s =>
            {
                double score = 0;
                foreach (var q in query)
                {
                    if (!s.Terms.TryGetValue(q, out var tf)) continue;
                    var idf = Math.Log(1 + (n - _documentFrequency[q] + 0.5) / (_documentFrequency[q] + 0.5));
                    score += idf * tf * (k1 + 1) / (tf + k1 * (1 - b + b * s.Length / _averageLength));
                    if (s.TitleTerms.Contains(q)) score += idf; // a word in the heading counts for more
                }
                return (s.Section, Score: score);
            })
            .Where(x => x.Score > 0)
            .OrderByDescending(x => x.Score)
            .Take(max)
            .Select(x => x.Section)
            .ToList();
    }

    /// <summary>
    /// The roles a section of a general guide is for, from its "For: Faculty, Admin." line (the user manual has one per
    /// section). SuperAdmins see every section. No line, or one naming nobody (such as "For: everyone."), means everyone.
    /// </summary>
    internal static string[] SectionRoles(string text)
    {
        var line = Regex.Match(text, @"^For:\s*(.+)$", RegexOptions.Multiline);
        if (!line.Success) return [];
        var words = line.Groups[1].Value;
        if (Regex.IsMatch(words, @"\b(all|every|everyone|anyone)\b", RegexOptions.IgnoreCase)) return [];
        var roles = new List<string> { "SuperAdmin" };
        void Add(string pattern, string role) { if (Regex.IsMatch(words, pattern, RegexOptions.IgnoreCase) && !roles.Contains(role)) roles.Add(role); }
        Add(@"\b(?<!Super)Admins?\b|administrators?", "Admin");
        Add(@"\b(faculty|teachers?)\b", "Faculty");
        Add(@"\bstudents?\b", "Student");
        Add(@"\bparents?\b", "Parent");
        Add(@"\bfinance\b", "Finance");
        return roles.Count == 1 && !Regex.IsMatch(words, @"SuperAdmin", RegexOptions.IgnoreCase) ? [] : [.. roles];
    }

    /// <summary>Splits a guide at its headings; long sections are cut at paragraph breaks.</summary>
    internal static IEnumerable<HelpSection> Split(string guide, string markdown)
    {
        var path = new string?[7];
        var body = new StringBuilder();
        string Title() => string.Join(" › ", path.Where(p => !string.IsNullOrWhiteSpace(p)));
        IEnumerable<HelpSection> Flush()
        {
            var text = body.ToString().Trim();
            body.Clear();
            if (text.Length == 0) yield break;
            var title = Title();
            if (text.Length <= MaxSectionChars) { yield return new HelpSection(guide, title, text); yield break; }
            var part = new StringBuilder();
            foreach (var para in Regex.Split(text, @"\n\s*\n"))
            {
                if (part.Length > 0 && part.Length + para.Length > MaxSectionChars)
                {
                    yield return new HelpSection(guide, title, part.ToString().Trim());
                    part.Clear();
                }
                part.Append(para.Length > MaxSectionChars ? para[..MaxSectionChars] : para).Append("\n\n");
            }
            if (part.ToString().Trim().Length > 0) yield return new HelpSection(guide, title, part.ToString().Trim());
        }

        foreach (var raw in markdown.Replace("\r\n", "\n").Split('\n'))
        {
            var heading = Regex.Match(raw, @"^(#{1,6})\s+(.+?)\s*#*\s*$");
            if (heading.Success)
            {
                foreach (var s in Flush()) yield return s;
                var level = heading.Groups[1].Length;
                path[level] = heading.Groups[2].Value.Replace("*", "").Trim();
                for (var i = level + 1; i < path.Length; i++) path[i] = null;
                continue;
            }
            if (raw.TrimStart().StartsWith("<!--", StringComparison.Ordinal)) continue;
            body.Append(raw).Append('\n');
        }
        foreach (var s in Flush()) yield return s;
    }

    internal static IEnumerable<string> Tokens(string text)
    {
        foreach (Match m in Regex.Matches(text.ToLowerInvariant(), @"[a-z0-9][a-z0-9\-]+"))
        {
            var w = m.Value.Trim('-');
            if (w.Length < 3 || StopWords.Contains(w)) continue;
            yield return Stem(w);
        }
    }

    // A light English stemmer, so "grade", "grades", "graded" and "grading" find each other.
    internal static string Stem(string w)
    {
        if (w.Length > 5 && w.EndsWith("ing", StringComparison.Ordinal)) w = w[..^3];
        else if (w.Length > 4 && w.EndsWith("ies", StringComparison.Ordinal)) w = w[..^3] + "y";
        else if (w.Length > 4 && w.EndsWith("ed", StringComparison.Ordinal)) w = w[..^2];
        else if (w.Length > 3 && w.EndsWith('s') && !w.EndsWith("ss", StringComparison.Ordinal)) w = w[..^1];
        if (w.Length > 3 && w.EndsWith('e')) w = w[..^1];
        return w;
    }
}
