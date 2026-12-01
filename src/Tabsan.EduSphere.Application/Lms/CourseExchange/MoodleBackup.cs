using System.Formats.Tar;
using System.Globalization;
using System.IO.Compression;
using System.Net;
using System.Xml.Linq;
using Tabsan.EduSphere.Domain.Quizzes;

namespace Tabsan.EduSphere.Application.Lms.CourseExchange;

/// <summary>
/// A Moodle course backup (.mbz: a gzipped tar, or a zip from older Moodles). Each section becomes a module; pages, labels,
/// web links, assignments, forums (as their introduction), files and quizzes (with multiple choice, true/false, short
/// answer, numerical, essay and matching questions, from Moodle 3 or Moodle 4 backups) become its items.
/// </summary>
public static class MoodleBackup
{
    private static IEnumerable<XElement> All(XElement? e, string name) => e?.Descendants().Where(d => d.Name.LocalName == name) ?? [];
    private static XElement? First(XElement? e, string name) => All(e, name).FirstOrDefault();
    private static IEnumerable<XElement> Kids(XElement? e, string name) => e?.Elements().Where(d => d.Name.LocalName == name) ?? [];
    private static string Val(XElement? e, string name) => Kids(e, name).FirstOrDefault()?.Value.Trim() ?? "";

    /// <summary>Whether the bytes look like a Moodle backup (gzip or zip containing moodle_backup.xml is checked when read).</summary>
    public static bool IsGzip(ReadOnlySpan<byte> head) => head.Length >= 2 && head[0] == 0x1F && head[1] == 0x8B;

    /// <summary>The files of a backup by path (folders left out).</summary>
    public static Dictionary<string, byte[]> Unpack(Stream stream)
    {
        var files = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        buffer.Position = 0;
        if (IsGzip(buffer.GetBuffer().AsSpan(0, (int)Math.Min(buffer.Length, 4))))
        {
            using var gzip = new GZipStream(buffer, CompressionMode.Decompress);
            using var tar = new TarReader(gzip);
            while (tar.GetNextEntry() is { } entry)
            {
                if (entry.EntryType is not (TarEntryType.RegularFile or TarEntryType.V7RegularFile) || entry.DataStream is null) continue;
                if (entry.Length > CommonCartridge.MaxFileBytes) continue;
                using var m = new MemoryStream();
                entry.DataStream.CopyTo(m);
                files[CommonCartridge.Norm(entry.Name)] = m.ToArray();
            }
        }
        else
        {
            using var zip = new ZipArchive(buffer, ZipArchiveMode.Read);
            foreach (var e in zip.Entries.Where(e => !e.FullName.EndsWith('/') && e.Length <= CommonCartridge.MaxFileBytes))
                files[CommonCartridge.Norm(e.FullName)] = CommonCartridge.Bytes(e);
        }
        return files;
    }

    private sealed record StoredFile(string ContextId, string Component, string Area, string Name, string Hash);

    public static ExchangeCourse Read(IReadOnlyDictionary<string, byte[]> files)
    {
        if (!files.TryGetValue("moodle_backup.xml", out var backupXml)) throw new InvalidDataException("The file has no moodle_backup.xml, so it is not a Moodle course backup.");
        XElement? Doc(string path)
        {
            if (!files.TryGetValue(path, out var bytes)) return null;
            try { return CommonCartridge.Xml(bytes).Root; }
            catch (System.Xml.XmlException) { return null; }
        }

        var backup = CommonCartridge.Xml(backupXml).Root!;
        var course = new ExchangeCourse { Title = First(backup, "original_course_fullname")?.Value.Trim() };

        // Files: by context and name, for @@PLUGINFILE@@ links and file activities.
        var stored = All(Doc("files.xml"), "file")
            .Select(f => new StoredFile(Val(f, "contextid"), Val(f, "component"), Val(f, "filearea"), Val(f, "filename"), Val(f, "contenthash")))
            .Where(f => f.Name is not ("" or ".") && f.Hash.Length > 2).ToList();
        byte[]? Bytes(StoredFile f) => files.GetValueOrDefault($"files/{f.Hash[..2]}/{f.Hash}");
        string Html(string html, string contextId)
        {
            if (!html.Contains("@@PLUGINFILE@@", StringComparison.Ordinal)) return html;
            return System.Text.RegularExpressions.Regex.Replace(html, @"@@PLUGINFILE@@/([^""'?#\s>]+)", m =>
            {
                var name = Uri.UnescapeDataString(m.Groups[1].Value.Split('/').Last());
                var file = stored.FirstOrDefault(f => f.ContextId == contextId && f.Name == name) ?? stored.FirstOrDefault(f => f.Name == name);
                if (file is null || Bytes(file) is not { } bytes) return m.Value;
                var path = $"files/{file.Hash}/{file.Name}";
                course.Files.TryAdd(path, bytes);
                return CommonCartridge.PackagePrefix + WebUtility.HtmlEncode(path);
            });
        }

        var questions = Questions(Doc("questions.xml"), course);

        // Sections in order, each with its activities in the order Moodle shows them.
        var activities = All(First(backup, "contents"), "activity").Select(a => new
        {
            Id = Val(a, "moduleid"), Section = Val(a, "sectionid"), Kind = Val(a, "modulename"), Title = Val(a, "title"), Dir = Val(a, "directory")
        }).ToList();
        var sections = All(First(backup, "contents"), "section").Select(s =>
        {
            var xml = Doc(Val(s, "directory") + "/section.xml");
            var number = int.TryParse(Val(xml, "number"), out var n) ? n : 0;
            var name = Val(xml, "name");
            return new { Id = Val(s, "sectionid"), Number = number, Title = name.Length > 0 && name != "$@NULL@$" ? name : Val(s, "title"), Summary = Val(xml, "summary"),
                Sequence = Val(xml, "sequence").Split(',', StringSplitOptions.RemoveEmptyEntries).ToList(), Context = (string?)xml?.Attribute("id") ?? "" };
        }).OrderBy(s => s.Number).ToList();

        foreach (var section in sections)
        {
            var module = new ExchangeModule
            {
                Title = section.Title.Length > 0 ? section.Title : section.Number == 0 ? course.Title ?? "General" : $"Topic {section.Number}",
                Html = string.IsNullOrWhiteSpace(section.Summary) ? null : section.Summary
            };
            var inSection = activities.Where(a => a.Section == section.Id)
                .OrderBy(a => section.Sequence.IndexOf(a.Id) is var i && i < 0 ? int.MaxValue : i).ToList();
            foreach (var a in inSection)
            {
                var root = Doc($"{a.Dir}/{a.Kind}.xml");
                var activity = Kids(root, a.Kind).FirstOrDefault();
                var context = (string?)root?.Attribute("contextid") ?? "";
                var title = Val(activity, "name") is { Length: > 0 } name ? name : a.Title;
                switch (a.Kind)
                {
                    case "page":
                        module.Items.Add(new ExchangeItem { Kind = ExchangeItemKind.Page, Title = title, Html = Html(Val(activity, "content"), context) });
                        break;
                    case "label":
                        var label = Html(Val(activity, "intro"), context);
                        module.Items.Add(RichTextLength(label) < 80 && !label.Contains("<img", StringComparison.OrdinalIgnoreCase)
                            ? new ExchangeItem { Kind = ExchangeItemKind.Header, Title = Domain.Common.RichText.ToPlainText(label) is { Length: > 0 } t ? t : title }
                            : new ExchangeItem { Kind = ExchangeItemKind.Page, Title = title, Html = label });
                        break;
                    case "url":
                        var url = Val(activity, "externalurl");
                        if (url.Length > 0) module.Items.Add(new ExchangeItem { Kind = ExchangeItemKind.Link, Title = title, Url = url });
                        break;
                    case "assign":
                        var assignment = new ExchangeAssignment
                        {
                            Title = title, Html = Html(Val(activity, "intro"), context),
                            Points = decimal.TryParse(Val(activity, "grade"), NumberStyles.Number, CultureInfo.InvariantCulture, out var g) && g > 0 ? g : 100,
                            DueAt = long.TryParse(Val(activity, "duedate"), out var due) && due > 0 ? DateTimeOffset.FromUnixTimeSeconds(due).UtcDateTime : null
                        };
                        module.Items.Add(new ExchangeItem { Kind = ExchangeItemKind.Assignment, Title = title, Assignment = assignment });
                        break;
                    case "forum":
                        module.Items.Add(new ExchangeItem { Kind = ExchangeItemKind.Discussion, Title = title, Html = Html(Val(activity, "intro"), context) });
                        break;
                    case "resource":
                        var file = stored.FirstOrDefault(f => f.ContextId == context && f.Component == "mod_resource" && f.Area == "content");
                        if (file is not null && Bytes(file) is { } bytes)
                        {
                            var path = $"files/{file.Hash}/{file.Name}";
                            course.Files.TryAdd(path, bytes);
                            module.Items.Add(new ExchangeItem { Kind = ExchangeItemKind.File, Title = title, Url = path });
                        }
                        else course.Skipped.Add($"File not in the backup: {title}");
                        break;
                    case "quiz":
                        var quiz = new ExchangeQuiz
                        {
                            Title = title, Instructions = Html(Val(activity, "intro"), context) is { Length: > 0 } intro ? intro : null,
                            TimeLimitMinutes = int.TryParse(Val(activity, "timelimit"), out var secs) && secs > 0 ? Math.Max(1, secs / 60) : null,
                            Attempts = int.TryParse(Val(activity, "attempts_number"), out var attempts) ? Math.Max(attempts, 0) : 1
                        };
                        foreach (var instance in All(activity, "question_instance"))
                        {
                            var key = Val(instance, "questionid") is { Length: > 0 } qid ? "q:" + qid : "e:" + Val(First(instance, "question_reference"), "questionbankentryid");
                            if (!questions.TryGetValue(key, out var question)) { quiz.Skipped.Add($"Question {Val(instance, "slot")}"); continue; }
                            var copy = question.Copy();
                            if (decimal.TryParse(Val(instance, "maxmark"), NumberStyles.Number, CultureInfo.InvariantCulture, out var mark) && mark > 0) copy.Points = mark;
                            copy.Text = Html(copy.Text, "");
                            quiz.Questions.Add(copy);
                        }
                        module.Items.Add(new ExchangeItem { Kind = ExchangeItemKind.Quiz, Title = title, Quiz = quiz });
                        break;
                    default:
                        course.Skipped.Add($"Not supported ({a.Kind}): {title}");
                        break;
                }
            }
            if (module.Items.Count > 0 || module.Html is not null) course.Modules.Add(module);
        }
        return course;
    }

    private static int RichTextLength(string html) => Domain.Common.RichText.ToPlainText(html).Length;

    /// <summary>Questions by "q:{question id}" (Moodle 3 quizzes) and "e:{question bank entry id}" (Moodle 4, its latest version).</summary>
    private static Dictionary<string, ExchangeQuestion> Questions(XElement? root, ExchangeCourse course)
    {
        var set = new Dictionary<string, ExchangeQuestion>(StringComparer.Ordinal);
        foreach (var q in All(root, "question"))
        {
            var id = (string?)q.Attribute("id");
            if (id is null || Kids(q, "qtype").FirstOrDefault() is null) continue;
            var question = Question(q);
            if (question is null) { course.Skipped.Add($"Question ({Val(q, "qtype")}): {Val(q, "name")}"); continue; }
            set["q:" + id] = question;
            if (q.Ancestors().FirstOrDefault(a => a.Name.LocalName == "question_bank_entry") is { } entry && (string?)entry.Attribute("id") is { } entryId)
                set["e:" + entryId] = question; // later versions replace earlier ones
        }
        return set;
    }

    private static ExchangeQuestion? Question(XElement q)
    {
        var type = Val(q, "qtype");
        var question = new ExchangeQuestion
        {
            Title = Val(q, "name"),
            Text = Val(q, "questiontext"),
            Points = decimal.TryParse(Val(q, "defaultmark"), NumberStyles.Number, CultureInfo.InvariantCulture, out var mark) && mark > 0 ? mark : 1
        };
        var answers = All(q, "answer").Where(a => Kids(a, "answertext").Any())
            .Select(a => (Text: Domain.Common.RichText.ToPlainText(Val(a, "answertext")), Fraction: double.TryParse(Val(a, "fraction"), NumberStyles.Float, CultureInfo.InvariantCulture, out var f) ? f : 0, Id: (string?)a.Attribute("id")))
            .ToList();
        switch (type)
        {
            case "multichoice":
                var single = Val(First(q, "multichoice"), "single") != "0";
                foreach (var a in answers) question.Choices.Add((a.Text, a.Fraction > 0));
                question.Type = single ? QuestionType.MultipleChoice : QuestionType.MultipleAnswers;
                return question.Choices.Count >= 2 && question.Choices.Any(c => c.Correct) ? question : null;
            case "truefalse":
                foreach (var a in answers) question.Choices.Add((a.Text, a.Fraction > 0));
                question.Type = QuestionType.TrueFalse;
                return question.Choices.Count == 2 ? question : null;
            case "shortanswer":
                question.Accepted.AddRange(answers.Where(a => a.Fraction >= 0.999 && a.Text.Length > 0 && a.Text != "*").Select(a => a.Text));
                question.Type = QuestionType.ShortAnswer;
                return question.Accepted.Count > 0 ? question : null;
            case "numerical":
                var best = answers.Where(a => a.Fraction >= 0.999).Select(a => a.Text).FirstOrDefault();
                if (!double.TryParse(best, NumberStyles.Float, CultureInfo.InvariantCulture, out var value)) return null;
                question.Answer = value;
                question.Tolerance = double.TryParse(Val(First(q, "numerical_record"), "tolerance"), NumberStyles.Float, CultureInfo.InvariantCulture, out var tol) ? Math.Abs(tol) : 0;
                question.Type = QuestionType.Numeric;
                return question;
            case "essay":
                question.Type = QuestionType.Essay;
                return question;
            case "match":
                foreach (var m in All(q, "match"))
                {
                    var prompt = Domain.Common.RichText.ToPlainText(Val(m, "questiontext"));
                    var answer = Val(m, "answertext");
                    if (prompt.Length > 0 && answer.Length > 0) question.Pairs.Add((prompt, answer));
                }
                question.Type = QuestionType.Matching;
                return question.Pairs.Count >= 2 ? question : null;
            default:
                return null;
        }
    }

    private static ExchangeQuestion Copy(this ExchangeQuestion q)
    {
        var copy = new ExchangeQuestion { Type = q.Type, Title = q.Title, Text = q.Text, Points = q.Points, Answer = q.Answer, Tolerance = q.Tolerance, Min = q.Min, Max = q.Max };
        copy.Choices.AddRange(q.Choices);
        copy.Accepted.AddRange(q.Accepted);
        copy.Pairs.AddRange(q.Pairs);
        return copy;
    }

    /// <summary>Whether a backup's files include moodle_backup.xml.</summary>
    public static bool IsBackup(IReadOnlyDictionary<string, byte[]> files) => files.ContainsKey("moodle_backup.xml");

}
