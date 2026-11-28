using System.IO.Compression;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Tabsan.EduSphere.Application.Lms.CourseExchange;
using Tabsan.EduSphere.Application.Quizzes.Grading;
using Tabsan.EduSphere.Domain.Assignments;
using Tabsan.EduSphere.Domain.Auditing;
using Tabsan.EduSphere.Domain.Common;
using Tabsan.EduSphere.Domain.Lms;
using Tabsan.EduSphere.Domain.Quizzes;

namespace Tabsan.EduSphere.Application.Lms;

// Moving courses between systems: exporting a course as a Common Cartridge 1.3 package (pages, links, assignments, QTI
// quizzes, pictures and files) and importing a Common Cartridge (from Canvas, Moodle, Blackboard, D2L …), a Moodle course
// backup (.mbz) or a QTI quiz file. Imported content arrives in new modules after the course's own, hidden from students.
public sealed partial class CourseCopyService
{
    public const long MaxImportBytes = 300L * 1024 * 1024;

    [GeneratedRegex(@"/Portal/EditorImage/([0-9a-fA-F-]{36})", RegexOptions.CultureInvariant)]
    private static partial Regex EditorFileLink();

    [GeneratedRegex(@"pkg:([^""'<>\s]+)", RegexOptions.CultureInvariant)]
    private static partial Regex PackageLink();

    [GeneratedRegex(@"\[\[[^\]]+\]\]", RegexOptions.CultureInvariant)]
    private static partial Regex Blank();

    // ═════════════════════════════════════════════════════════════════════════
    // Export
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>The course as a Common Cartridge 1.3 package that Canvas, Moodle and other systems import.</summary>
    public async Task<CourseCopyResult<(byte[] Content, string FileName)>> ExportAsync(CourseCopyActor actor, Guid offeringId, CancellationToken ct = default)
    {
        var access = await AccessAsync(actor, ct);
        var offering = await _store.OfferingAsync(offeringId, ct);
        if (offering is null) return CourseCopyResult<(byte[], string)>.NotFound();
        if (!access.CanManage(offering)) return CourseCopyResult<(byte[], string)>.Forbidden("You cannot export this course.");

        var content = await _store.ReadAsync(offering, ct);
        var course = new ExchangeCourse { Title = $"{offering.CourseCode} — {offering.CourseTitle}" };

        // Pictures and files the content editor stored: put in the package, linked from the pages.
        var texts = content.Modules.Select(m => m.Body).Concat(content.Items.Select(i => i.Body)).Concat(content.Assignments.Select(a => a.Description))
            .Concat(content.Quizzes.Select(q => q.Instructions)).Concat(content.Questions.Select(q => q.Text));
        var ids = texts.Where(t => t is not null).SelectMany(t => EditorFileLink().Matches(t!).Select(m => Guid.Parse(m.Groups[1].Value))).Distinct().ToList();
        var paths = new Dictionary<Guid, string>();
        if (_media is not null)
            foreach (var (id, file) in await _store.EditorFilesAsync(ids, ct))
                if (await _media.ReadAsBytesAsync(file.StorageKey, ct) is { } bytes)
                {
                    var path = $"web_resources/files/{id:N}{Path.GetExtension(file.StorageKey)}";
                    course.Files[path] = bytes;
                    paths[id] = path;
                }
        string? Html(string? text)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            var html = RichText.ToHtml(text);
            return EditorFileLink().Replace(html, m => paths.TryGetValue(Guid.Parse(m.Groups[1].Value), out var p) ? CommonCartridge.PackagePrefix + p : m.Value);
        }

        var assignments = content.Assignments.ToDictionary(a => a.Id);
        var quizzes = content.Quizzes.ToDictionary(q => q.Id);
        var materials = content.Materials.ToDictionary(m => m.Id);
        var videos = content.Videos.ToDictionary(v => v.Id);
        var used = new HashSet<Guid>();

        ExchangeAssignment Assignment(Assignment a) => new() { Title = a.Title, Html = Html(a.Description), Points = a.MaxMarks, DueAt = a.DueDate };

        ExchangeQuiz Quiz(Quiz q)
        {
            var quiz = new ExchangeQuiz { Title = q.Title, Instructions = Html(q.Instructions), TimeLimitMinutes = q.TimeLimitMinutes, Attempts = q.MaxAttempts };
            foreach (var question in content.Questions.Where(x => x.QuizId == q.Id && !x.IsArchived).OrderBy(x => x.OrderIndex))
                if (ExportQuestion(question, content.Options.Where(o => o.QuizQuestionId == question.Id).OrderBy(o => o.OrderIndex).ToList(), Html) is { } e) quiz.Questions.Add(e);
                else quiz.Skipped.Add(RichText.ToPlainText(question.Text));
            foreach (var s in quiz.Skipped) course.Skipped.Add($"{q.Title}: question not exported ({s})");
            return quiz;
        }

        async Task<ExchangeItem?> Item(ModuleItem item)
        {
            switch (item.ItemType)
            {
                case ModuleItemType.Header:
                    return new ExchangeItem { Kind = ExchangeItemKind.Header, Title = item.Title, Indent = item.IndentLevel };
                case ModuleItemType.Page:
                    return new ExchangeItem { Kind = ExchangeItemKind.Page, Title = item.Title, Html = Html(item.Body), Indent = item.IndentLevel };
                case ModuleItemType.ExternalUrl:
                    return new ExchangeItem { Kind = ExchangeItemKind.Link, Title = item.Title, Url = item.Url, Indent = item.IndentLevel };
                case ModuleItemType.Assignment when item.TargetId is { } id && assignments.TryGetValue(id, out var a):
                    used.Add(id);
                    return new ExchangeItem { Kind = ExchangeItemKind.Assignment, Title = item.Title, Assignment = Assignment(a), Indent = item.IndentLevel };
                case ModuleItemType.Quiz when item.TargetId is { } id && quizzes.TryGetValue(id, out var q):
                    used.Add(id);
                    return new ExchangeItem { Kind = ExchangeItemKind.Quiz, Title = item.Title, Quiz = Quiz(q), Indent = item.IndentLevel };
                case ModuleItemType.Video when item.TargetId is { } id && videos.TryGetValue(id, out var v) && (v.EmbedUrl ?? v.StorageUrl) is { } url
                                                 && Uri.TryCreate(url, UriKind.Absolute, out _):
                    return new ExchangeItem { Kind = ExchangeItemKind.Link, Title = item.Title, Url = url, Indent = item.IndentLevel };
                case ModuleItemType.Material when item.TargetId is { } id && materials.TryGetValue(id, out var m):
                    if (m.FilePath is { Length: > 0 } key && _media is not null && await _media.ReadAsBytesAsync(key, ct) is { } bytes)
                    {
                        var path = $"web_resources/files/{m.Id:N}{Path.GetExtension(key)}";
                        course.Files[path] = bytes;
                        return new ExchangeItem { Kind = ExchangeItemKind.File, Title = item.Title, Url = path, Indent = item.IndentLevel };
                    }
                    if (m.LinkUrl is { Length: > 0 } link) return new ExchangeItem { Kind = ExchangeItemKind.Link, Title = item.Title, Url = link, Indent = item.IndentLevel };
                    break;
                case ModuleItemType.Discussion:
                    return new ExchangeItem { Kind = ExchangeItemKind.Discussion, Title = item.Title, Html = null, Indent = item.IndentLevel };
            }
            course.Skipped.Add($"{item.ItemType}: {item.Title}");
            return null;
        }

        foreach (var module in content.Modules.OrderBy(m => m.WeekNumber).ThenBy(m => m.Title))
        {
            var exported = new ExchangeModule { Title = module.Title, Html = Html(module.Body) };
            foreach (var item in content.Items.Where(i => i.ModuleId == module.Id).OrderBy(i => i.Position))
                if (await Item(item) is { } e) exported.Items.Add(e);
            course.Modules.Add(exported);
        }
        var other = new ExchangeModule { Title = "Other content" };
        foreach (var a in content.Assignments.Where(a => !used.Contains(a.Id)).OrderBy(a => a.DueDate))
            other.Items.Add(new ExchangeItem { Kind = ExchangeItemKind.Assignment, Title = a.Title, Assignment = Assignment(a) });
        foreach (var q in content.Quizzes.Where(q => !used.Contains(q.Id)).OrderBy(q => q.Title))
            other.Items.Add(new ExchangeItem { Kind = ExchangeItemKind.Quiz, Title = q.Title, Quiz = Quiz(q) });
        if (other.Items.Count > 0) course.Modules.Add(other);

        var bytesOut = CommonCartridge.Write(course);
        if (_audit is not null)
            await _audit.LogAsync(new AuditLog("CourseExported", "CourseOffering", offeringId.ToString(), actorUserId: actor.UserId, actorRole: actor.Role), ct);
        var name = string.Concat($"{offering.CourseCode}-{offering.SemesterName}".Select(c => char.IsLetterOrDigit(c) || c is '-' or '_' ? c : '-')).Trim('-');
        return CourseCopyResult<(byte[], string)>.Success((bytesOut, (name.Length > 0 ? name : "course") + ".imscc"));
    }

    private static ExchangeQuestion? ExportQuestion(QuizQuestion q, IReadOnlyList<QuizOption> options, Func<string?, string?> html)
    {
        var e = new ExchangeQuestion { Type = q.Type, Title = Short(RichText.ToPlainText(q.Text), 60), Points = q.Marks, Text = html(q.Text) ?? "" };
        switch (q.Type)
        {
            case QuestionType.MultipleChoice or QuestionType.TrueFalse or QuestionType.MultipleAnswers:
                foreach (var o in options) e.Choices.Add((o.Text, o.IsCorrect));
                return e.Choices.Count >= 2 ? e : null;
            case QuestionType.FillInBlank:
                if (QuizJson.Read<FillInBlankConfig>(q.ConfigJson) is not { Blanks.Count: 1 } blanks) return null;
                e.Type = QuestionType.ShortAnswer;
                e.Text = Blank().Replace(e.Text, "____");
                e.Accepted.AddRange(blanks.Blanks[0].Answers);
                return e;
            case QuestionType.ShortAnswer or QuestionType.Essay:
                return e;
            case QuestionType.Numeric:
                if (QuizJson.Read<NumericConfig>(q.ConfigJson) is not { } n) return null;
                (e.Answer, e.Tolerance, e.Min, e.Max) = (n.Answer, n.Tolerance, n.Min, n.Max);
                return e;
            case QuestionType.Matching:
                if (QuizJson.Read<MatchingConfig>(q.ConfigJson) is not { } m) return null;
                foreach (var p in m.Pairs) e.Pairs.Add((p.Prompt, p.Answer));
                return e.Pairs.Count >= 2 ? e : null;
            default:
                return null; // ordering, formula and file-upload questions have no common exchange form
        }
    }

    private static string Short(string text, int max) => text.Length <= max ? text : text[..(max - 1)].TrimEnd() + "…";

    // ═════════════════════════════════════════════════════════════════════════
    // Import
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Brings a Common Cartridge, Moodle backup or QTI file into the course as new modules after its own, hidden from
    /// students; pictures and files the pages use are stored with them.
    /// </summary>
    public async Task<CourseCopyResult<CourseImportResultDto>> ImportAsync(CourseCopyActor actor, Guid offeringId, Stream file, string fileName, DateTime now,
        CancellationToken ct = default)
    {
        var access = await AccessAsync(actor, ct);
        var target = await _store.OfferingAsync(offeringId, ct);
        if (target is null) return CourseCopyResult<CourseImportResultDto>.NotFound();
        if (!access.CanManage(target)) return CourseCopyResult<CourseImportResultDto>.Forbidden("You cannot change this course.");

        string format;
        ExchangeCourse course;
        try { (format, course) = ReadPackage(file, fileName); }
        catch (InvalidDataException ex) { return CourseCopyResult<CourseImportResultDto>.Invalid(ex.Message); }
        catch (Exception ex) when (ex is System.Xml.XmlException or IOException or FormatException)
        { return CourseCopyResult<CourseImportResultDto>.Invalid("The file could not be read. Export it again and try once more."); }
        if (course.Modules.All(m => m.Items.Count == 0 && m.Html is null))
            return CourseCopyResult<CourseImportResultDto>.Invalid("Nothing in the file could be imported.");

        // Pictures and files the pages use, and file items: stored once each, as editor files, before the content is built.
        var files = new List<EditorImage>();
        var urls = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var texts = course.Modules.SelectMany(m => new[] { m.Html }.Concat(m.Items.SelectMany(i => new[] { i.Html, i.Assignment?.Html, i.Quiz?.Instructions }
            .Concat(i.Quiz?.Questions.Select(q => (string?)q.Text) ?? []))));
        var wanted = texts.Where(t => t is not null).SelectMany(t => PackageLink().Matches(t!).Select(m => System.Net.WebUtility.HtmlDecode(m.Groups[1].Value)))
            .Concat(course.Modules.SelectMany(m => m.Items).Where(i => i.Kind == ExchangeItemKind.File && i.Url is not null).Select(i => i.Url!))
            .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        foreach (var path in wanted)
        {
            if (_media is null || !course.Files.TryGetValue(path, out var bytes)) continue;
            if (EditorImage.DetectImported(path, bytes.AsSpan(0, Math.Min(bytes.Length, 16))) is not { } type)
            {
                course.Skipped.Add($"File type not allowed: {Path.GetFileName(path)}");
                continue;
            }
            using var stream = new MemoryStream(bytes);
            var saved = await _media.SaveAsync(stream, "editor-images", type.Extension, type.ContentType, Path.GetFileName(path), ct);
            var image = new EditorImage(saved.StorageKey, type.ContentType, saved.Length, actor.UserId);
            files.Add(image);
            urls[path] = $"/Portal/EditorImage/{image.Id}";
        }
        string? Store(string path) => urls.GetValueOrDefault(path);
        string? Html(string? html)
            => string.IsNullOrWhiteSpace(html) ? null
                : PackageLink().Replace(html, m => Store(System.Net.WebUtility.HtmlDecode(m.Groups[1].Value)) is { Length: > 0 } url ? url : "#");

        var content = new CourseContent();
        var week = await _store.LastWeekAsync(offeringId, ct);
        int pages = 0, links = 0, questionCount = 0, fileCount = 0;
        try
        {
            foreach (var module in course.Modules.Where(m => m.Items.Count > 0 || m.Html is not null))
            {
                var m = new CourseContentModule(offeringId, Clip(module.Title, 300), ++week, Html(module.Html));
                content.Modules.Add(m);
                var position = 0;
                foreach (var item in module.Items)
                {
                    ModuleItem? added = null;
                    switch (item.Kind)
                    {
                        case ExchangeItemKind.Header:
                            added = new ModuleItem(m.Id, offeringId, ModuleItemType.Header, null, Clip(item.Title, 300), null, null, ++position, actor.UserId);
                            break;
                        case ExchangeItemKind.Page or ExchangeItemKind.Discussion:
                            var body = Html(item.Html) ?? (item.Kind == ExchangeItemKind.Discussion ? $"<p>{System.Net.WebUtility.HtmlEncode(item.Title)}</p>" : null);
                            added = new ModuleItem(m.Id, offeringId, ModuleItemType.Page, null, Clip(item.Title, 300), null, body, ++position, actor.UserId);
                            pages++;
                            break;
                        case ExchangeItemKind.Link when Uri.TryCreate(item.Url, UriKind.Absolute, out var u) && u.Scheme is "http" or "https":
                            added = new ModuleItem(m.Id, offeringId, ModuleItemType.ExternalUrl, null, Clip(item.Title, 300), u.ToString(), null, ++position, actor.UserId);
                            links++;
                            break;
                        case ExchangeItemKind.File when item.Url is { } path && Store(path) is { Length: > 0 } url:
                            added = new ModuleItem(m.Id, offeringId, ModuleItemType.Page, null, Clip(item.Title, 300), null,
                                $"<p><a href=\"{url}\">{System.Net.WebUtility.HtmlEncode(Path.GetFileName(path))}</a></p>", ++position, actor.UserId);
                            fileCount++;
                            break;
                        case ExchangeItemKind.Assignment when item.Assignment is { } a:
                            var assignment = new Assignment(offeringId, Clip(a.Title, 200), Html(a.Html), a.DueAt ?? now.Date.AddDays(14).AddHours(23).AddMinutes(59), a.Points > 0 ? a.Points : 100);
                            content.Assignments.Add(assignment);
                            added = new ModuleItem(m.Id, offeringId, ModuleItemType.Assignment, assignment.Id, Clip(item.Title, 300), null, null, ++position, actor.UserId);
                            break;
                        case ExchangeItemKind.Quiz when item.Quiz is { } q:
                            var quiz = new Quiz(offeringId, Clip(q.Title, 200), actor.UserId, Html(q.Instructions), q.TimeLimitMinutes, q.Attempts);
                            content.Quizzes.Add(quiz);
                            var order = 0;
                            foreach (var question in q.Questions)
                                if (ImportQuestion(quiz.Id, question, ++order, Html, content)) questionCount++;
                                else order--;
                            foreach (var s in q.Skipped) course.Skipped.Add($"{q.Title}: question not supported ({s})");
                            added = new ModuleItem(m.Id, offeringId, ModuleItemType.Quiz, quiz.Id, Clip(item.Title, 300), null, null, ++position, actor.UserId);
                            break;
                        default:
                            course.Skipped.Add($"{item.Kind}: {item.Title}");
                            break;
                    }
                    if (added is null) continue;
                    if (item.Indent > 0) added.Update(added.Title, added.Url, added.Body, item.Indent);
                    content.Items.Add(added);
                }
            }
        }
        catch (ArgumentException ex) { return CourseCopyResult<CourseImportResultDto>.Invalid(ex.Plain()); }

        await _store.SaveImportAsync(content, files, ct);
        if (_audit is not null)
            await _audit.LogAsync(new AuditLog("CourseImported", "CourseOffering", offeringId.ToString(), actorUserId: actor.UserId, actorRole: actor.Role), ct);
        return CourseCopyResult<CourseImportResultDto>.Success(new CourseImportResultDto(format, content.Modules.Count, pages, links, content.Assignments.Count,
            content.Quizzes.Count, questionCount, fileCount, course.Skipped.Distinct().Take(100).ToList()), 201);
    }

    private static string Clip(string text, int max)
    {
        var t = string.IsNullOrWhiteSpace(text) ? "Untitled" : text.Trim();
        return t.Length <= max ? t : t[..max];
    }

    private static bool ImportQuestion(Guid quizId, ExchangeQuestion q, int order, Func<string?, string?> html, CourseContent content)
    {
        var text = html(q.Text) ?? System.Net.WebUtility.HtmlEncode(q.Title);
        QuizQuestion question;
        switch (q.Type)
        {
            case QuestionType.MultipleChoice or QuestionType.TrueFalse or QuestionType.MultipleAnswers:
                if (q.Choices.Count < 2) return false;
                question = new QuizQuestion(quizId, text, q.Type, q.Points, order, q.Type == QuestionType.MultipleAnswers ? QuizJson.Write(new MultipleAnswersConfig()) : null);
                var i = 0;
                foreach (var (choice, correct) in q.Choices) content.Options.Add(new QuizOption(question.Id, Clip(choice, 1000), correct, ++i));
                break;
            case QuestionType.ShortAnswer when q.Accepted.Count > 0:
                // Marked automatically: one blank after the question, with the answers accepted.
                question = new QuizQuestion(quizId, text + " [[b1]]", QuestionType.FillInBlank, q.Points, order,
                    QuizJson.Write(new FillInBlankConfig([new BlankDefinition("b1", q.Accepted)])));
                break;
            case QuestionType.ShortAnswer or QuestionType.Essay:
                question = new QuizQuestion(quizId, text, q.Type == QuestionType.Essay ? QuestionType.Essay : QuestionType.ShortAnswer, q.Points, order);
                break;
            case QuestionType.Numeric:
                question = new QuizQuestion(quizId, text, QuestionType.Numeric, q.Points, order, QuizJson.Write(new NumericConfig(q.Answer, q.Tolerance, q.Min, q.Max)));
                break;
            case QuestionType.Matching when q.Pairs.Count >= 2:
                question = new QuizQuestion(quizId, text, QuestionType.Matching, q.Points, order,
                    QuizJson.Write(new MatchingConfig(q.Pairs.Select((p, n) => new MatchingPair($"p{n + 1}", p.Prompt, p.Answer)).ToList())));
                break;
            default:
                return false;
        }
        content.Questions.Add(question);
        return true;
    }

    /// <summary>Which kind of file it is, and what is in it.</summary>
    private static (string Format, ExchangeCourse Course) ReadPackage(Stream file, string fileName)
    {
        using var buffer = new MemoryStream();
        file.CopyTo(buffer);
        if (buffer.Length == 0) throw new InvalidDataException("The file is empty.");
        if (buffer.Length > MaxImportBytes) throw new InvalidDataException("The file is larger than 300 MB.");
        var head = buffer.GetBuffer().AsSpan(0, (int)Math.Min(buffer.Length, 8));

        if (MoodleBackup.IsGzip(head))
        {
            buffer.Position = 0;
            return ("Moodle backup", MoodleBackup.Read(MoodleBackup.Unpack(buffer)));
        }
        if (head.Length >= 2 && head[0] == (byte)'P' && head[1] == (byte)'K')
        {
            buffer.Position = 0;
            using var zip = new ZipArchive(buffer, ZipArchiveMode.Read, leaveOpen: true);
            if (zip.GetEntry("imsmanifest.xml") is not null) return ("Common Cartridge", CommonCartridge.Read(zip));
            if (zip.GetEntry("moodle_backup.xml") is not null)
            {
                buffer.Position = 0;
                return ("Moodle backup", MoodleBackup.Read(MoodleBackup.Unpack(buffer)));
            }
            // A zip of QTI files.
            var course = new ExchangeCourse { Title = Path.GetFileNameWithoutExtension(fileName) };
            var module = new ExchangeModule { Title = "Quizzes" };
            foreach (var entry in zip.Entries.Where(e => e.FullName.EndsWith(".xml", StringComparison.OrdinalIgnoreCase)))
            {
                XDocument doc;
                try { doc = CommonCartridge.Xml(CommonCartridge.Bytes(entry)); }
                catch (System.Xml.XmlException) { continue; }
                if (doc.Root?.Name.LocalName is not ("questestinterop" or "assessment")) continue;
                foreach (var quiz in Qti.Read(doc, Path.GetFileNameWithoutExtension(entry.Name)))
                    module.Items.Add(new ExchangeItem { Kind = ExchangeItemKind.Quiz, Title = quiz.Title, Quiz = quiz });
            }
            if (module.Items.Count == 0) throw new InvalidDataException("The file is not a Common Cartridge, a Moodle backup or a QTI quiz.");
            course.Modules.Add(module);
            return ("QTI", course);
        }
        buffer.Position = 0;
        var xml = XDocument.Load(buffer);
        if (xml.Root?.Name.LocalName is "questestinterop" or "assessment")
        {
            var course = new ExchangeCourse { Title = Path.GetFileNameWithoutExtension(fileName) };
            var module = new ExchangeModule { Title = "Quizzes" };
            foreach (var quiz in Qti.Read(xml, Path.GetFileNameWithoutExtension(fileName)))
                module.Items.Add(new ExchangeItem { Kind = ExchangeItemKind.Quiz, Title = quiz.Title, Quiz = quiz });
            course.Modules.Add(module);
            return ("QTI", course);
        }
        throw new InvalidDataException("The file is not a Common Cartridge, a Moodle backup or a QTI quiz.");
    }
}
