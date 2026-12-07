using System.Globalization;
using System.Net;
using System.Xml.Linq;
using Tabsan.EduSphere.Domain.Quizzes;

namespace Tabsan.EduSphere.Application.Lms.CourseExchange;

/// <summary>
/// QTI 1.2 quizzes, the form Canvas, Moodle, Blackboard and Common Cartridge exchange questions in. Reading understands
/// Canvas's and Common Cartridge's question kinds (and falls back to the shape of the question): multiple choice,
/// true/false, multiple answers, short answer, essay, numeric and matching. Writing produces the Common Cartridge profile
/// with Canvas's question kinds, which Canvas and Moodle read back.
/// </summary>
public static class Qti
{
    private static readonly XNamespace Ns = "http://www.imsglobal.org/xsd/ims_qtiasiv1p2";

    private static IEnumerable<XElement> All(XElement? e, string name) => e?.Descendants().Where(d => d.Name.LocalName == name) ?? [];
    private static XElement? First(XElement? e, string name) => All(e, name).FirstOrDefault();
    private static IEnumerable<XElement> Kids(XElement? e, string name) => e?.Elements().Where(d => d.Name.LocalName == name) ?? [];

    private static Dictionary<string, string> Meta(XElement? e)
    {
        var meta = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var f in All(e, "qtimetadatafield"))
        {
            var label = First(f, "fieldlabel")?.Value.Trim();
            var entry = First(f, "fieldentry")?.Value.Trim();
            if (!string.IsNullOrEmpty(label) && entry is not null) meta.TryAdd(label, entry);
        }
        return meta;
    }

    /// <summary>The text of a material: HTML as it is, plain text encoded.</summary>
    private static string Text(XElement? material)
    {
        var mattext = First(material, "mattext");
        if (mattext is null) return "";
        var value = mattext.Value.Trim();
        var type = (string?)mattext.Attribute("texttype") ?? "text/plain";
        return type.Contains("html", StringComparison.OrdinalIgnoreCase) ? value : WebUtility.HtmlEncode(value);
    }

    private static string Plain(XElement? material) => WebUtility.HtmlDecode(System.Text.RegularExpressions.Regex.Replace(First(material, "mattext")?.Value ?? "", "<[^>]*>", "")).Trim();

    // ═════════════════════════════════════════════════════════════════════════
    // Reading
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>The quizzes in a QTI 1.2 document (an assessment each; an object bank or loose items become one quiz).</summary>
    public static List<ExchangeQuiz> Read(XDocument doc, string fallbackTitle)
    {
        var result = new List<ExchangeQuiz>();
        var root = doc.Root;
        if (root is null) return result;
        var assessments = All(root, "assessment").ToList();
        if (root.Name.LocalName == "assessment") assessments.Insert(0, root);
        foreach (var a in assessments)
        {
            var quiz = new ExchangeQuiz { Title = ((string?)a.Attribute("title"))?.Trim() is { Length: > 0 } t ? t : fallbackTitle };
            var meta = Meta(Kids(a, "qtimetadata").FirstOrDefault() ?? a);
            if (meta.TryGetValue("cc_maxattempts", out var attempts))
                quiz.Attempts = attempts.Equals("unlimited", StringComparison.OrdinalIgnoreCase) ? 0 : int.TryParse(attempts, out var n) ? Math.Max(n, 1) : 1;
            if (meta.TryGetValue("qmd_timelimit", out var limit) && int.TryParse(limit, out var minutes) && minutes > 0) quiz.TimeLimitMinutes = minutes;
            var rubric = First(a, "rubric") ?? First(a, "presentation_material");
            if (rubric is not null && Text(rubric) is { Length: > 0 } instructions) quiz.Instructions = instructions;
            foreach (var item in All(a, "item")) Add(quiz, item);
            result.Add(quiz);
        }
        if (assessments.Count == 0)
        {
            var bank = new ExchangeQuiz { Title = (string?)First(root, "objectbank")?.Attribute("title") ?? fallbackTitle };
            foreach (var item in All(root, "item")) Add(bank, item);
            if (bank.Questions.Count + bank.Skipped.Count > 0) result.Add(bank);
        }
        return result;
    }

    private static void Add(ExchangeQuiz quiz, XElement item)
    {
        var title = ((string?)item.Attribute("title"))?.Trim() is { Length: > 0 } t ? t : "Question " + (quiz.Questions.Count + 1);
        var meta = Meta(Kids(item, "itemmetadata").FirstOrDefault());
        var kind = (meta.GetValueOrDefault("question_type") ?? meta.GetValueOrDefault("cc_profile") ?? "").ToLowerInvariant();
        var presentation = Kids(item, "presentation").FirstOrDefault() ?? First(item, "presentation");
        var points = decimal.TryParse(meta.GetValueOrDefault("points_possible") ?? meta.GetValueOrDefault("cc_weighting"), NumberStyles.Number, CultureInfo.InvariantCulture, out var p) && p > 0 ? p : 1;
        var question = new ExchangeQuestion { Title = title, Points = points, Text = Text(Kids(presentation, "material").FirstOrDefault() ?? First(presentation, "material")) };
        if (string.IsNullOrWhiteSpace(question.Text)) question.Text = WebUtility.HtmlEncode(title);

        var choices = All(presentation, "response_lid").ToList();
        var strings = All(presentation, "response_str").ToList();
        var numbers = All(presentation, "response_num").ToList();
        var conditions = All(item, "respcondition").ToList();

        // The choices (or values) a condition gives marks for; values inside <not> are wrong answers.
        static bool Scores(XElement c) => Kids(c, "setvar").Any(s => double.TryParse(s.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) && v > 0);
        IEnumerable<XElement> Correct(XElement c) => All(Kids(c, "conditionvar").FirstOrDefault(), "varequal").Where(v => v.Ancestors().All(x => x.Name.LocalName != "not"));
        var correct = conditions.Where(Scores).SelectMany(Correct).ToList();

        if (kind.Contains("matching") && choices.Count > 0)
        {
            foreach (var lid in choices)
            {
                var prompt = Plain(Kids(lid, "material").FirstOrDefault());
                var answerId = correct.FirstOrDefault(v => (string?)v.Attribute("respident") == (string?)lid.Attribute("ident"))?.Value.Trim();
                var answer = All(lid, "response_label").FirstOrDefault(l => (string?)l.Attribute("ident") == answerId);
                if (prompt.Length > 0 && answer is not null) question.Pairs.Add((prompt, Plain(answer)));
            }
            question.Type = QuestionType.Matching;
            Keep(quiz, question, question.Pairs.Count >= 2);
            return;
        }
        if (kind.Contains("numerical") || (numbers.Count > 0 && choices.Count == 0))
        {
            var condition = conditions.FirstOrDefault(Scores);
            double? Num(string name) => condition is null ? null
                : All(condition, name).Select(v => double.TryParse(v.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ? d : (double?)null).FirstOrDefault(d => d is not null);
            question.Answer = Num("varequal");
            question.Min = Num("vargte") ?? Num("vargt");
            question.Max = Num("varlte") ?? Num("varlt");
            if (question.Answer is null && question.Min is { } min && question.Max is { } max) { question.Answer = (min + max) / 2; question.Tolerance = (max - min) / 2; question.Min = question.Max = null; }
            question.Type = QuestionType.Numeric;
            Keep(quiz, question, question.Answer is not null || (question.Min is not null && question.Max is not null));
            return;
        }
        if (choices.Count > 0 && !kind.Contains("text_only") && !kind.Contains("calculated") && !kind.Contains("file_upload"))
        {
            var lid = choices[0];
            var labels = All(lid, "response_label").ToList();
            var right = correct.Select(v => v.Value.Trim()).ToHashSet();
            foreach (var l in labels) question.Choices.Add((Plain(l), right.Contains(((string?)l.Attribute("ident"))?.Trim() ?? "")));
            var multiple = kind.Contains("multiple_answers") || kind.Contains("multiple_response") || (string?)lid.Attribute("rcardinality") == "Multiple";
            var trueFalse = kind.Contains("true_false") || (!multiple && labels.Count == 2 && question.Choices.All(c => c.Text.ToLowerInvariant() is "true" or "false"));
            question.Type = multiple ? QuestionType.MultipleAnswers : trueFalse ? QuestionType.TrueFalse : QuestionType.MultipleChoice;
            Keep(quiz, question, question.Choices.Count >= 2 && question.Choices.Any(c => c.Correct));
            return;
        }
        if (strings.Count > 0 || kind.Contains("essay") || kind.Contains("short_answer") || kind.Contains("fib") || kind.Contains("pattern_match"))
        {
            foreach (var v in correct.Select(v => v.Value.Trim()).Where(v => v.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase)) question.Accepted.Add(v);
            question.Type = question.Accepted.Count > 0 && !kind.Contains("essay") ? QuestionType.ShortAnswer : QuestionType.Essay;
            quiz.Questions.Add(question);
            return;
        }
        quiz.Skipped.Add(title);
    }

    private static void Keep(ExchangeQuiz quiz, ExchangeQuestion question, bool usable)
    {
        if (usable) quiz.Questions.Add(question);
        else quiz.Skipped.Add(question.Title);
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Writing
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>A quiz as a QTI 1.2 document (Common Cartridge profile).</summary>
    public static XDocument Write(ExchangeQuiz quiz, string ident)
    {
        var section = new XElement(Ns + "section", new XAttribute("ident", "root_section"));
        var n = 0;
        foreach (var q in quiz.Questions) section.Add(Item(q, $"{ident}_q{++n}"));
        var assessment = new XElement(Ns + "assessment", new XAttribute("ident", ident), new XAttribute("title", quiz.Title),
            new XElement(Ns + "qtimetadata",
                Field("cc_profile", "cc.exam.v0p1"),
                Field("qmd_assessmenttype", "Examination"),
                Field("cc_maxattempts", quiz.Attempts == 0 ? "unlimited" : quiz.Attempts.ToString(CultureInfo.InvariantCulture)),
                quiz.TimeLimitMinutes is { } minutes ? Field("qmd_timelimit", minutes.ToString(CultureInfo.InvariantCulture)) : null),
            string.IsNullOrWhiteSpace(quiz.Instructions) ? null
                : new XElement(Ns + "rubric", new XElement(Ns + "material", new XElement(Ns + "mattext", new XAttribute("texttype", "text/html"), quiz.Instructions))),
            section);
        return new XDocument(new XDeclaration("1.0", "UTF-8", null), new XElement(Ns + "questestinterop", assessment));
    }

    private static XElement Field(string label, string entry)
        => new(Ns + "qtimetadatafield", new XElement(Ns + "fieldlabel", label), new XElement(Ns + "fieldentry", entry));

    private static XElement Material(string html) => new(Ns + "material", new XElement(Ns + "mattext", new XAttribute("texttype", "text/html"), html));

    private static XElement Item(ExchangeQuestion q, string ident)
    {
        var (profile, canvas) = q.Type switch
        {
            QuestionType.TrueFalse => ("cc.true_false.v0p1", "true_false_question"),
            QuestionType.MultipleAnswers => ("cc.multiple_response.v0p1", "multiple_answers_question"),
            QuestionType.ShortAnswer or QuestionType.FillInBlank => ("cc.fib.v0p1", "short_answer_question"),
            QuestionType.Numeric => ("cc.fib.v0p1", "numerical_question"),
            QuestionType.Essay => ("cc.essay.v0p1", "essay_question"),
            QuestionType.Matching => ("cc.multiple_choice.v0p1", "matching_question"),
            _ => ("cc.multiple_choice.v0p1", "multiple_choice_question")
        };
        var points = q.Points.ToString(CultureInfo.InvariantCulture);
        var meta = new XElement(Ns + "itemmetadata", new XElement(Ns + "qtimetadata",
            Field("cc_profile", profile), Field("question_type", canvas), Field("points_possible", points), Field("cc_weighting", points)));
        var presentation = new XElement(Ns + "presentation", Material(q.Text));
        var processing = new XElement(Ns + "resprocessing",
            new XElement(Ns + "outcomes", new XElement(Ns + "decvar", new XAttribute("maxvalue", "100"), new XAttribute("minvalue", "0"), new XAttribute("varname", "SCORE"), new XAttribute("vartype", "Decimal"))));
        XElement Scores(params object[] condition) => new(Ns + "respcondition", new XAttribute("continue", "No"),
            new XElement(Ns + "conditionvar", condition), new XElement(Ns + "setvar", new XAttribute("action", "Set"), new XAttribute("varname", "SCORE"), "100"));

        switch (q.Type)
        {
            case QuestionType.MultipleChoice or QuestionType.TrueFalse or QuestionType.MultipleAnswers:
            {
                var multiple = q.Type == QuestionType.MultipleAnswers;
                var render = new XElement(Ns + "render_choice");
                var ids = new List<(string Id, bool Correct)>();
                var k = 0;
                foreach (var (text, correct) in q.Choices)
                {
                    var id = $"{ident}_a{++k}";
                    ids.Add((id, correct));
                    render.Add(new XElement(Ns + "response_label", new XAttribute("ident", id), new XElement(Ns + "material", new XElement(Ns + "mattext", new XAttribute("texttype", "text/plain"), text))));
                }
                presentation.Add(new XElement(Ns + "response_lid", new XAttribute("ident", "response1"), new XAttribute("rcardinality", multiple ? "Multiple" : "Single"), render));
                if (multiple)
                    processing.Add(Scores(new XElement(Ns + "and",
                        ids.Select(i => i.Correct
                            ? new XElement(Ns + "varequal", new XAttribute("respident", "response1"), i.Id)
                            : new XElement(Ns + "not", new XElement(Ns + "varequal", new XAttribute("respident", "response1"), i.Id))))));
                else if (ids.FirstOrDefault(i => i.Correct).Id is { } right)
                    processing.Add(Scores(new XElement(Ns + "varequal", new XAttribute("respident", "response1"), right)));
                break;
            }
            case QuestionType.ShortAnswer or QuestionType.FillInBlank:
                presentation.Add(new XElement(Ns + "response_str", new XAttribute("ident", "response1"), new XAttribute("rcardinality", "Single"),
                    new XElement(Ns + "render_fib", new XAttribute("rows", "1"), new XElement(Ns + "response_label", new XAttribute("ident", "answer1")))));
                foreach (var answer in q.Accepted)
                    processing.Add(Scores(new XElement(Ns + "varequal", new XAttribute("respident", "response1"), answer)));
                break;
            case QuestionType.Numeric:
                presentation.Add(new XElement(Ns + "response_num", new XAttribute("ident", "response1"), new XAttribute("rcardinality", "Single"),
                    new XElement(Ns + "render_fib", new XAttribute("fibtype", "Decimal"), new XElement(Ns + "response_label", new XAttribute("ident", "answer1")))));
                var low = q.Min ?? (q.Answer - q.Tolerance);
                var high = q.Max ?? (q.Answer + q.Tolerance);
                if (low is { } lo && high is { } hi)
                    processing.Add(Scores(
                        new XElement(Ns + "vargte", new XAttribute("respident", "response1"), lo.ToString(CultureInfo.InvariantCulture)),
                        new XElement(Ns + "varlte", new XAttribute("respident", "response1"), hi.ToString(CultureInfo.InvariantCulture))));
                break;
            case QuestionType.Matching:
            {
                var answers = q.Pairs.Select(p => p.Answer).Distinct().ToList();
                var r = 0;
                foreach (var (prompt, answer) in q.Pairs)
                {
                    var rid = $"response_{++r}";
                    var render = new XElement(Ns + "render_choice",
                        answers.Select((a, i) => new XElement(Ns + "response_label", new XAttribute("ident", $"{ident}_m{i + 1}"),
                            new XElement(Ns + "material", new XElement(Ns + "mattext", a)))));
                    presentation.Add(new XElement(Ns + "response_lid", new XAttribute("ident", rid), new XElement(Ns + "material", new XElement(Ns + "mattext", prompt)), render));
                    processing.Add(Scores(new XElement(Ns + "varequal", new XAttribute("respident", rid), $"{ident}_m{answers.IndexOf(answer) + 1}")));
                }
                break;
            }
            default: // Essay
                presentation.Add(new XElement(Ns + "response_str", new XAttribute("ident", "response1"), new XAttribute("rcardinality", "Single"),
                    new XElement(Ns + "render_fib", new XElement(Ns + "response_label", new XAttribute("ident", "answer1"), new XAttribute("rshuffle", "No")))));
                break;
        }
        return new XElement(Ns + "item", new XAttribute("ident", ident), new XAttribute("title", q.Title), meta, presentation, processing);
    }
}
