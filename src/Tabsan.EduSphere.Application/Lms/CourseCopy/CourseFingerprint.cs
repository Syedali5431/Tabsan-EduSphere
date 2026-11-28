using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Tabsan.EduSphere.Domain.Assignments;
using Tabsan.EduSphere.Domain.Lms;
using Tabsan.EduSphere.Domain.Quizzes;

namespace Tabsan.EduSphere.Application.Lms;

/// <summary>
/// Short fingerprints of what a template keeps in step with its courses: a module's text and release settings, a module
/// item, an assignment's instructions, dates and submission settings, a quiz's settings and questions. Two fingerprints are
/// equal when nothing that a sync would copy has changed. Values are written the same way however they were loaded (dates
/// without their kind, numbers without trailing zeros), so a saved and a reloaded entity give the same fingerprint.
/// </summary>
public static class CourseFingerprint
{
    private static string Text(object? value) => value switch
    {
        null => "",
        DateTime d => d.ToString("yyyy-MM-ddTHH:mm:ss.fffffff", CultureInfo.InvariantCulture),
        decimal m => m.ToString("0.############", CultureInfo.InvariantCulture),
        bool b => b ? "1" : "0",
        IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString() ?? ""
    };

    private static string Hash(params object?[] parts)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join("\u001f", parts.Select(Text)))))[..32];

    public static string Of(CourseContentModule m)
        => Hash("module", m.Title, m.WeekNumber, m.Body, m.UnlockAt, m.RequireSequentialProgress, m.CompletionMode);

    public static string Of(ModuleItem i)
        => Hash("item", i.ItemType, i.Title, i.Url, i.Body, i.IndentLevel, i.RequirementType, i.MinScorePercent, i.Position);

    public static string Of(Assignment a)
        => Hash("assignment", a.Title, a.Description, a.DueDate, a.MaxMarks, a.AllowedAttempts, a.AllowedFileTypes, a.MaxFileSizeMb, a.AvailableFrom, a.AvailableUntil);

    public static string Of(Quiz q, IEnumerable<QuizQuestion> questions, IEnumerable<QuizOption> options)
    {
        var settings = Hash("quiz", q.Title, q.Instructions, q.TimeLimitMinutes, q.MaxAttempts, q.AvailableFrom, q.AvailableUntil, q.ShuffleQuestions,
            q.ShuffleOptions, q.OneQuestionAtATime, q.LockAnsweredQuestions, q.AccessCode, q.AllowedIpRanges, q.ReviewVisibility, q.ReviewAfterCloseOnly);
        return Hash(settings, Questions(q.Id, questions, options));
    }

    /// <summary>The quiz's questions alone (whether they changed decides if a sync replaces them).</summary>
    public static string Questions(Guid quizId, IEnumerable<QuizQuestion> questions, IEnumerable<QuizOption> options)
    {
        var byQuestion = options.ToLookup(o => o.QuizQuestionId);
        return Hash(questions.Where(x => x.QuizId == quizId && !x.IsArchived).OrderBy(x => x.OrderIndex).ThenBy(x => x.Text, StringComparer.Ordinal)
            .Select(x => Hash(x.Type, x.Text, x.Marks, x.OrderIndex, x.ConfigJson,
                string.Join(";", byQuestion[x.Id].OrderBy(o => o.OrderIndex).Select(o => Hash(o.Text, o.IsCorrect, o.OrderIndex)))))
            .Cast<object?>().ToArray());
    }

    public static string Of(QuestionBank b) => Hash("bank", b.Title, b.Description);
}
