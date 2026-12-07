using System.Text.Json;
using Tabsan.EduSphere.Domain.Common;

namespace Tabsan.EduSphere.Domain.Lms;

// Course activities like Moodle's: a wiki the class writes together, a glossary of terms, a database of entries with the
// teacher's fields, and a lesson whose questions send students to different pages. Each can be a module item.

public enum CourseActivityKind { Wiki = 0, Glossary = 1, Database = 2, Lesson = 3 }

/// <summary>An activity of a course. Students take part once it is published.</summary>
public class CourseActivity : BaseEntity
{
    public const int MaxTitleLength = 200, MaxDescriptionLength = 20_000;

    public Guid OfferingId { get; private set; }
    public CourseActivityKind Kind { get; private set; }
    public string Title { get; private set; } = default!;
    public string? Description { get; private set; }
    public bool IsPublished { get; private set; }
    /// <summary>Wiki: students edit pages. Glossary and database: students add entries. (Teachers always can.)</summary>
    public bool StudentsContribute { get; private set; } = true;
    /// <summary>Glossary and database: students' entries are shown to the class once a teacher approves them.</summary>
    public bool NeedsApproval { get; private set; }
    public Guid CreatedByUserId { get; private set; }

    private CourseActivity() { }

    public CourseActivity(Guid offeringId, CourseActivityKind kind, string title, Guid createdByUserId, DateTime now)
    {
        if (!Enum.IsDefined(kind)) throw new ArgumentException("Choose the kind of activity.", nameof(kind));
        OfferingId = offeringId;
        Kind = kind;
        CreatedByUserId = createdByUserId;
        CreatedAt = now;
        Update(title, null, true, false);
    }

    public void Update(string title, string? description, bool studentsContribute, bool needsApproval)
    {
        var t = (title ?? "").Trim();
        if (t.Length == 0) throw new ArgumentException("Enter a title.", nameof(title));
        if (t.Length > MaxTitleLength) throw new ArgumentException($"A title has at most {MaxTitleLength} characters.", nameof(title));
        var d = RichText.Clean(description);
        if (d is { Length: > MaxDescriptionLength }) throw new ArgumentException($"The description has at most {MaxDescriptionLength} characters.", nameof(description));
        Title = t;
        Description = string.IsNullOrWhiteSpace(RichText.ToPlainText(d)) ? null : d;
        StudentsContribute = Kind == CourseActivityKind.Lesson || studentsContribute;
        NeedsApproval = Kind is CourseActivityKind.Glossary or CourseActivityKind.Database && needsApproval;
        Touch();
    }

    public void SetPublished(bool published) { IsPublished = published; Touch(); }
}

/// <summary>A page of a wiki. Every save keeps the earlier text as a revision.</summary>
public class WikiPage : BaseEntity
{
    public const int MaxTitleLength = 150, MaxBodyLength = 100_000;

    public Guid ActivityId { get; private set; }
    public string Title { get; private set; } = default!;
    public string Body { get; private set; } = "";
    public int Version { get; private set; }
    public Guid LastEditedByUserId { get; private set; }

    private WikiPage() { }

    public WikiPage(Guid activityId, string title, string? body, Guid userId, DateTime now)
    {
        ActivityId = activityId;
        CreatedAt = now;
        Title = CheckTitle(title);
        Edit(body, userId, now);
    }

    public static string CheckTitle(string? title)
    {
        var t = (title ?? "").Trim();
        if (t.Length == 0) throw new ArgumentException("Enter a page title.", nameof(title));
        if (t.Length > MaxTitleLength) throw new ArgumentException($"A page title has at most {MaxTitleLength} characters.", nameof(title));
        return t;
    }

    /// <summary>Saves new text (cleaned like everything written in the editor) and moves to the next version.</summary>
    public void Edit(string? body, Guid userId, DateTime now)
    {
        var b = RichText.Clean(body) ?? "";
        if (b.Length > MaxBodyLength) throw new ArgumentException($"A page has at most {MaxBodyLength} characters.", nameof(body));
        Body = b;
        Version++;
        LastEditedByUserId = userId;
        UpdatedAt = now;
    }
}

/// <summary>A wiki page as it was saved (each version).</summary>
public class WikiRevision : BaseEntity
{
    public Guid PageId { get; private set; }
    public int Version { get; private set; }
    public string Body { get; private set; } = "";
    public Guid EditedByUserId { get; private set; }

    private WikiRevision() { }

    public WikiRevision(WikiPage page, DateTime now)
    {
        PageId = page.Id;
        Version = page.Version;
        Body = page.Body;
        EditedByUserId = page.LastEditedByUserId;
        CreatedAt = now;
    }
}

/// <summary>A term of a glossary.</summary>
public class GlossaryEntry : BaseEntity
{
    public const int MaxTermLength = 150, MaxDefinitionLength = 20_000, MaxAliasesLength = 500;

    public Guid ActivityId { get; private set; }
    public string Term { get; private set; } = default!;
    public string Definition { get; private set; } = "";
    /// <summary>Other words for the term, comma separated.</summary>
    public string? Aliases { get; private set; }
    public Guid AuthorUserId { get; private set; }
    public bool Approved { get; private set; }

    private GlossaryEntry() { }

    public GlossaryEntry(Guid activityId, string term, string? definition, string? aliases, Guid authorUserId, bool approved, DateTime now)
    {
        ActivityId = activityId;
        AuthorUserId = authorUserId;
        Approved = approved;
        CreatedAt = now;
        Update(term, definition, aliases);
    }

    public void Update(string term, string? definition, string? aliases)
    {
        var t = (term ?? "").Trim();
        if (t.Length == 0) throw new ArgumentException("Enter the term.", nameof(term));
        if (t.Length > MaxTermLength) throw new ArgumentException($"A term has at most {MaxTermLength} characters.", nameof(term));
        var d = RichText.Clean(definition) ?? "";
        if (string.IsNullOrWhiteSpace(RichText.ToPlainText(d))) throw new ArgumentException("Write what it means.", nameof(definition));
        if (d.Length > MaxDefinitionLength) throw new ArgumentException($"A definition has at most {MaxDefinitionLength} characters.", nameof(definition));
        var a = string.IsNullOrWhiteSpace(aliases) ? null : string.Join(", ", aliases.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct());
        if (a is { Length: > MaxAliasesLength }) throw new ArgumentException($"Other words have at most {MaxAliasesLength} characters.", nameof(aliases));
        Term = t;
        Definition = d;
        Aliases = a;
        Touch();
    }

    public void Approve() { Approved = true; Touch(); }
}

public enum DatabaseFieldType { Text = 0, LongText = 1, Number = 2, Date = 3, Url = 4, Choice = 5 }

/// <summary>A field of a database activity (what each entry has).</summary>
public class DatabaseField : BaseEntity
{
    public const int MaxNameLength = 100, MaxOptionsLength = 2000;

    public Guid ActivityId { get; private set; }
    public string Name { get; private set; } = default!;
    public DatabaseFieldType FieldType { get; private set; }
    /// <summary>The choices of a Choice field, one per line.</summary>
    public string? Options { get; private set; }
    public bool Required { get; private set; }
    public int Position { get; private set; }

    private DatabaseField() { }

    public DatabaseField(Guid activityId, string name, DatabaseFieldType type, string? options, bool required, int position)
    {
        ActivityId = activityId;
        Position = position;
        Update(name, type, options, required);
    }

    public void Update(string name, DatabaseFieldType type, string? options, bool required)
    {
        var n = (name ?? "").Trim();
        if (n.Length == 0) throw new ArgumentException("Enter the field's name.", nameof(name));
        if (n.Length > MaxNameLength) throw new ArgumentException($"A field name has at most {MaxNameLength} characters.", nameof(name));
        if (!Enum.IsDefined(type)) throw new ArgumentException("Choose the kind of field.", nameof(type));
        var choices = (options ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct().ToList();
        if (type == DatabaseFieldType.Choice && choices.Count < 2) throw new ArgumentException("A choice field needs at least two choices, one per line.", nameof(options));
        var o = type == DatabaseFieldType.Choice ? string.Join("\n", choices) : null;
        if (o is { Length: > MaxOptionsLength }) throw new ArgumentException($"The choices have at most {MaxOptionsLength} characters.", nameof(options));
        Name = n;
        FieldType = type;
        Options = o;
        Required = required;
        Touch();
    }

    public IReadOnlyList<string> Choices() => (Options ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries);

    /// <summary>The value to keep for this field, or an error to show.</summary>
    public (string? Value, string? Error) Check(string? raw)
    {
        var v = (raw ?? "").Trim();
        if (v.Length == 0) return Required ? (null, $"Fill in {Name}.") : (null, null);
        switch (FieldType)
        {
            case DatabaseFieldType.Text when v.Length > 300: return (null, $"{Name} has at most 300 characters.");
            case DatabaseFieldType.LongText:
                var html = RichText.Clean(v) ?? "";
                return html.Length > 20_000 ? (null, $"{Name} has at most 20000 characters.") : (html, null);
            case DatabaseFieldType.Number:
                return decimal.TryParse(v, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var d)
                    ? (d.ToString(System.Globalization.CultureInfo.InvariantCulture), null) : (null, $"{Name} must be a number.");
            case DatabaseFieldType.Date:
                return DateOnly.TryParse(v, System.Globalization.CultureInfo.InvariantCulture, out var day) ? (day.ToString("yyyy-MM-dd"), null) : (null, $"{Name} must be a date.");
            case DatabaseFieldType.Url:
                return Uri.TryCreate(v, UriKind.Absolute, out var u) && (u.Scheme == "https" || u.Scheme == "http") && v.Length <= 1000
                    ? (v, null) : (null, $"{Name} must be a link that starts with https://.");
            case DatabaseFieldType.Choice:
                return Choices().Contains(v) ? (v, null) : (null, $"Choose one of the choices for {Name}.");
        }
        return (v, null);
    }
}

/// <summary>An entry of a database activity: a value for each field (JSON, by field id).</summary>
public class DatabaseRecord : BaseEntity
{
    public Guid ActivityId { get; private set; }
    public Guid AuthorUserId { get; private set; }
    public string ValuesJson { get; private set; } = "{}";
    public bool Approved { get; private set; }

    private DatabaseRecord() { }

    public DatabaseRecord(Guid activityId, Guid authorUserId, bool approved, DateTime now)
    {
        ActivityId = activityId;
        AuthorUserId = authorUserId;
        Approved = approved;
        CreatedAt = now;
    }

    public IReadOnlyDictionary<Guid, string> Values()
    {
        try { return JsonSerializer.Deserialize<Dictionary<Guid, string>>(ValuesJson) ?? new Dictionary<Guid, string>(); }
        catch (JsonException) { return new Dictionary<Guid, string>(); }
    }

    /// <summary>Checks and keeps the values; returns the problems (nothing is kept when there are any).</summary>
    public IReadOnlyList<string> SetValues(IReadOnlyList<DatabaseField> fields, IReadOnlyDictionary<Guid, string?> raw)
    {
        var errors = new List<string>();
        var values = new Dictionary<Guid, string>();
        foreach (var f in fields.OrderBy(f => f.Position))
        {
            var (value, error) = f.Check(raw.GetValueOrDefault(f.Id));
            if (error is not null) errors.Add(error);
            else if (value is not null) values[f.Id] = value;
        }
        if (errors.Count == 0 && values.Count == 0) errors.Add("Fill in at least one field.");
        if (errors.Count > 0) return errors;
        ValuesJson = JsonSerializer.Serialize(values);
        Touch();
        return errors;
    }

    public void Approve() { Approved = true; Touch(); }
}

/// <summary>Where an answer in a lesson leads.</summary>
public sealed record LessonChoice(string Text, bool Correct, Guid? NextPageId, bool EndsLesson);

/// <summary>A page of a lesson: text, and optionally a question whose answers lead to different pages.</summary>
public class LessonPage : BaseEntity
{
    public const int MaxTitleLength = 200, MaxBodyLength = 50_000, MaxChoices = 8;

    public Guid ActivityId { get; private set; }
    public string Title { get; private set; } = default!;
    public string Body { get; private set; } = "";
    public string? Question { get; private set; }
    public string ChoicesJson { get; private set; } = "[]";
    public int Position { get; private set; }

    private LessonPage() { }

    public LessonPage(Guid activityId, int position)
    {
        ActivityId = activityId;
        Position = position;
    }

    public IReadOnlyList<LessonChoice> Choices()
    {
        try { return JsonSerializer.Deserialize<List<LessonChoice>>(ChoicesJson) ?? []; }
        catch (JsonException) { return []; }
    }

    public bool IsQuestion => Question is not null && Choices().Count > 0;

    public void Update(string title, string? body, string? question, IReadOnlyList<LessonChoice> choices)
    {
        var t = (title ?? "").Trim();
        if (t.Length == 0) throw new ArgumentException("Enter a page title.", nameof(title));
        if (t.Length > MaxTitleLength) throw new ArgumentException($"A page title has at most {MaxTitleLength} characters.", nameof(title));
        var b = RichText.Clean(body) ?? "";
        if (b.Length > MaxBodyLength) throw new ArgumentException($"A page has at most {MaxBodyLength} characters.", nameof(body));
        var q = string.IsNullOrWhiteSpace(question) ? null : question.Trim();
        var list = choices.Where(c => !string.IsNullOrWhiteSpace(c.Text)).Select(c => c with { Text = c.Text.Trim() }).ToList();
        if (q is not null && list.Count < 2) throw new ArgumentException("A question needs at least two answers.", nameof(choices));
        if (q is null && list.Count > 0) throw new ArgumentException("Write the question for these answers.", nameof(question));
        if (list.Count > MaxChoices) throw new ArgumentException($"A question has at most {MaxChoices} answers.", nameof(choices));
        if (list.Any(c => c.Text.Length > 500)) throw new ArgumentException("An answer has at most 500 characters.", nameof(choices));
        if (q is { Length: > 1000 }) throw new ArgumentException("A question has at most 1000 characters.", nameof(question));
        Title = t;
        Body = b;
        Question = q;
        ChoicesJson = JsonSerializer.Serialize(list);
        Touch();
    }

    public void MoveTo(int position) { Position = position; Touch(); }
}

/// <summary>A student going through a lesson: where they are and how many questions they got right.</summary>
public class LessonAttempt : BaseEntity
{
    public Guid ActivityId { get; private set; }
    public Guid StudentProfileId { get; private set; }
    public Guid? CurrentPageId { get; private set; }
    public int Answered { get; private set; }
    public int Correct { get; private set; }
    public DateTime? FinishedAt { get; private set; }

    private LessonAttempt() { }

    public LessonAttempt(Guid activityId, Guid studentProfileId, Guid? firstPageId, DateTime now)
    {
        ActivityId = activityId;
        StudentProfileId = studentProfileId;
        CurrentPageId = firstPageId;
        CreatedAt = now;
        if (firstPageId is null) FinishedAt = now;
    }

    /// <summary>Right answers out of questions answered (100 when the lesson had no questions).</summary>
    public decimal ScorePercent => Answered == 0 ? 100 : Math.Round(Correct * 100m / Answered, 1);

    public void Move(Guid? nextPageId, bool? answeredCorrectly, DateTime now)
    {
        if (FinishedAt is not null) return;
        if (answeredCorrectly is { } right)
        {
            Answered++;
            if (right) Correct++;
        }
        CurrentPageId = nextPageId;
        if (nextPageId is null) FinishedAt = now;
        Touch();
    }
}
