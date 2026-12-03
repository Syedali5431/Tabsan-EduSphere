using Tabsan.EduSphere.Domain.Quizzes;

namespace Tabsan.EduSphere.Application.Lms.CourseExchange;

// A course as it travels between systems: modules of pages, links, assignments, quizzes and files. The Common Cartridge,
// QTI and Moodle backup readers fill it; the import turns it into EduSphere content; the export writes it out again.

public enum ExchangeItemKind
{
    /// <summary>A heading inside a module.</summary>
    Header,
    Page,
    Link,
    Assignment,
    Quiz,
    /// <summary>A discussion topic (arrives as a page: discussions belong to the class that holds them).</summary>
    Discussion,
    /// <summary>A file (PDF, Office document, picture …) offered for download.</summary>
    File
}

public sealed class ExchangeCourse
{
    public string? Title { get; set; }
    public List<ExchangeModule> Modules { get; } = [];
    /// <summary>Files in the package by their path (pictures used by pages, and downloadable files).</summary>
    public Dictionary<string, byte[]> Files { get; } = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>What could not be brought in, in words (for example "LTI link: Turnitin").</summary>
    public List<string> Skipped { get; } = [];

    public int Count(ExchangeItemKind kind) => Modules.Sum(m => m.Items.Count(i => i.Kind == kind));
}

public sealed class ExchangeModule
{
    public string Title { get; set; } = "";
    /// <summary>The module's own introduction (HTML).</summary>
    public string? Html { get; set; }
    public List<ExchangeItem> Items { get; } = [];
}

public sealed class ExchangeItem
{
    public ExchangeItemKind Kind { get; init; }
    public string Title { get; init; } = "";
    /// <summary>Pages and discussions: the text (HTML). Picture and file paths point into <see cref="ExchangeCourse.Files"/>.</summary>
    public string? Html { get; set; }
    /// <summary>Links: the address. Files: the path in the package.</summary>
    public string? Url { get; init; }
    public ExchangeAssignment? Assignment { get; init; }
    public ExchangeQuiz? Quiz { get; init; }
    public int Indent { get; init; }
}

public sealed class ExchangeAssignment
{
    public string Title { get; set; } = "";
    public string? Html { get; set; }
    public decimal Points { get; set; } = 100;
    public DateTime? DueAt { get; set; }
}

public sealed class ExchangeQuiz
{
    public string Title { get; set; } = "";
    public string? Instructions { get; set; }
    public int? TimeLimitMinutes { get; set; }
    /// <summary>0 = unlimited.</summary>
    public int Attempts { get; set; } = 1;
    public List<ExchangeQuestion> Questions { get; } = [];
    /// <summary>Questions of kinds EduSphere cannot take, by title.</summary>
    public List<string> Skipped { get; } = [];
}

public sealed class ExchangeQuestion
{
    public QuestionType Type { get; set; }
    public string Title { get; set; } = "";
    /// <summary>The question (HTML).</summary>
    public string Text { get; set; } = "";
    public decimal Points { get; set; } = 1;
    /// <summary>Choice questions: the choices and whether each is correct.</summary>
    public List<(string Text, bool Correct)> Choices { get; } = [];
    /// <summary>Short answers: the answers accepted.</summary>
    public List<string> Accepted { get; } = [];
    /// <summary>Numeric: the answer and tolerance, or a range.</summary>
    public double? Answer { get; set; }
    public double Tolerance { get; set; }
    public double? Min { get; set; }
    public double? Max { get; set; }
    /// <summary>Matching: prompts each with the right answer.</summary>
    public List<(string Prompt, string Answer)> Pairs { get; } = [];
}

/// <summary>What an import brought in, and what it could not.</summary>
public sealed record CourseImportResultDto(string Format, int Modules, int Pages, int Links, int Assignments, int Quizzes, int Questions, int Files,
    IReadOnlyList<string> Skipped);
