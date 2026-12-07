using System.Collections.ObjectModel;
using System.Globalization;
using System.Text.Json;

namespace Tabsan.EduSphere.Mobile.Core;

// Quizzes in the app: start an attempt, answer choice, multiple-answer, short-answer, essay and number questions with the
// time left showing, save as you go and submit. Quizzes with other kinds of questions, or shown one question at a time,
// continue in the browser.

public sealed class QuizAttemptStart
{
    public Guid AttemptId { get; set; }
    public DateTime? DeadlineAt { get; set; }
}

public sealed class QuizChoice
{
    public string Id { get; set; } = "";
    public string Text { get; set; } = "";
}

public sealed class QuizSaved
{
    public List<Guid> SelectedOptionIds { get; set; } = [];
    public string? TextResponse { get; set; }
    public string? ResponseJson { get; set; }
}

public sealed class QuizPaperQuestion
{
    public int Order { get; set; }
    public Guid QuestionId { get; set; }
    public string Type { get; set; } = "";
    public string Text { get; set; } = "";
    public decimal Marks { get; set; }
    public List<QuizChoice>? Options { get; set; }
    public int? WordLimit { get; set; }
    public QuizSaved? Saved { get; set; }
    public bool Locked { get; set; }
}

public sealed class QuizPaper
{
    public Guid AttemptId { get; set; }
    public string QuizTitle { get; set; } = "";
    public string? Instructions { get; set; }
    public string Status { get; set; } = "";
    public DateTime? DeadlineAt { get; set; }
    public DateTime ServerNow { get; set; }
    public bool OneQuestionAtATime { get; set; }
    public decimal TotalMarks { get; set; }
    public List<QuizPaperQuestion> Questions { get; set; } = [];
}

public sealed class QuizResult
{
    public decimal? TotalScore { get; set; }
    public decimal MaxScore { get; set; }
    public string Status { get; set; } = "";
}

/// <summary>A choice of a choice question, ticked or not.</summary>
public sealed class QuizChoiceInput : ObservableObject
{
    private bool _checked;
    public QuizChoiceInput(QuizChoice choice, bool isChecked) { Choice = choice; _checked = isChecked; }
    public QuizChoice Choice { get; }
    public string Text => PlainText.Of(Choice.Text);
    public bool IsChecked { get => _checked; set => Set(ref _checked, value); }
}

/// <summary>One question being answered.</summary>
public sealed class QuizAnswerInput : ObservableObject
{
    /// <summary>The kinds of question the app shows.</summary>
    public static readonly string[] Supported = ["MultipleChoice", "TrueFalse", "MultipleAnswers", "ShortAnswer", "Essay", "Numeric"];

    private string _value;

    public QuizAnswerInput(QuizPaperQuestion question)
    {
        Question = question;
        var picked = question.Saved?.SelectedOptionIds.Select(i => i.ToString()).ToHashSet(StringComparer.OrdinalIgnoreCase) ?? [];
        Choices = (question.Options ?? []).Select(o => new QuizChoiceInput(o, picked.Contains(o.Id))).ToList();
        _value = question.Type == "Numeric" ? NumericOf(question.Saved?.ResponseJson) : PlainText.Of(question.Saved?.TextResponse);
    }

    public QuizPaperQuestion Question { get; }
    public IReadOnlyList<QuizChoiceInput> Choices { get; }
    public string Label => $"{Question.Order}. {PlainText.Of(Question.Text)} ({Question.Marks:0.##})";
    public bool IsChoice => Question.Type is "MultipleChoice" or "TrueFalse" or "MultipleAnswers";
    public bool IsMultiple => Question.Type == "MultipleAnswers";
    public bool IsEssay => Question.Type == "Essay";
    public bool IsNumeric => Question.Type == "Numeric";
    public bool IsAnswered => IsChoice ? Choices.Any(c => c.IsChecked) : !string.IsNullOrWhiteSpace(Value);
    public string Value { get => _value; set => Set(ref _value, value); }

    /// <summary>Ticks a choice (a single-answer question unticks the others).</summary>
    public void Pick(QuizChoiceInput choice, bool on)
    {
        if (!IsMultiple && on) foreach (var c in Choices) if (!ReferenceEquals(c, choice)) c.IsChecked = false;
        choice.IsChecked = on;
    }

    /// <summary>The answer as the API takes it.</summary>
    public object Entry()
    {
        if (IsChoice)
        {
            var ids = Choices.Where(c => c.IsChecked).Select(c => Guid.TryParse(c.Choice.Id, out var g) ? g : Guid.Empty).Where(g => g != Guid.Empty).ToList();
            return new { quizQuestionId = Question.QuestionId, selectedOptionId = IsMultiple ? null : ids.Cast<Guid?>().FirstOrDefault(), selectedOptionIds = ids };
        }
        if (IsNumeric) return new { quizQuestionId = Question.QuestionId, responseJson = JsonSerializer.Serialize(new { value = (Value ?? "").Trim() }) };
        return new { quizQuestionId = Question.QuestionId, textResponse = IsEssay ? Value : (Value ?? "").Trim() };
    }

    private static string NumericOf(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return "";
        try { return JsonDocument.Parse(json).RootElement.TryGetProperty("value", out var v) ? v.ToString() : ""; }
        catch (JsonException) { return ""; }
    }
}

public sealed class QuizAttemptViewModel : PageViewModel
{
    private readonly EduSphereClient _client;
    private readonly Func<Guid, Task>? _openInBrowser;
    private QuizPaper? _paper;
    private string _accessCode = "";
    private bool _submitted;
    private string? _result;
    private TimeSpan _clockOffset;

    public QuizAttemptViewModel(EduSphereClient client, Func<Guid, Task>? openInBrowser = null)
    {
        _client = client;
        _openInBrowser = openInBrowser;
        SaveCommand = new AsyncCommand(SaveAsync);
        SubmitCommand = new AsyncCommand(SubmitAsync);
    }

    public QuizPaper? Paper { get => _paper; private set { if (Set(ref _paper, value)) { OnPropertyChanged(nameof(InApp)); OnPropertyChanged(nameof(NeedsBrowser)); } } }
    public ObservableCollection<QuizAnswerInput> Answers { get; } = [];
    public string AccessCode { get => _accessCode; set => Set(ref _accessCode, value); }
    public bool Submitted { get => _submitted; private set => Set(ref _submitted, value); }
    public string? Result { get => _result; private set => Set(ref _result, value); }
    public AsyncCommand SaveCommand { get; }
    public AsyncCommand SubmitCommand { get; }

    /// <summary>The quiz can be answered here (every question is a kind the app shows, and it is not one question at a time).</summary>
    public bool InApp => Paper is { OneQuestionAtATime: false } p && p.Questions.All(q => QuizAnswerInput.Supported.Contains(q.Type));
    public bool NeedsBrowser => Paper is not null && !InApp;

    /// <summary>The time left (null when the quiz has no time limit); the server's clock decides.</summary>
    public TimeSpan? TimeLeft(DateTime nowUtc)
        => Paper?.DeadlineAt is { } deadline ? (deadline - (nowUtc + _clockOffset)) is var left && left > TimeSpan.Zero ? left : TimeSpan.Zero : null;

    public static string Clock(TimeSpan left) => left.TotalHours >= 1 ? left.ToString(@"h\:mm\:ss", CultureInfo.InvariantCulture) : left.ToString(@"mm\:ss", CultureInfo.InvariantCulture);

    /// <summary>Starts (or resumes) an attempt and loads its questions.</summary>
    public Task StartAsync(Guid quizId) => RunAsync(async () =>
    {
        var start = await _client.StartQuizAsync(quizId, string.IsNullOrWhiteSpace(AccessCode) ? null : AccessCode.Trim());
        if (start is null) return;
        var paper = await _client.GetQuizPaperAsync(start.AttemptId);
        if (paper is null) return;
        _clockOffset = paper.ServerNow == default ? TimeSpan.Zero : paper.ServerNow - DateTime.UtcNow;
        Answers.Clear();
        foreach (var q in paper.Questions.OrderBy(q => q.Order)) Answers.Add(new QuizAnswerInput(q));
        Paper = paper;
    });

    public Task OpenInBrowserAsync() => Paper is { } p && _openInBrowser is not null ? _openInBrowser(p.AttemptId) : Task.CompletedTask;

    public async Task SaveAsync()
    {
        if (Paper is not { } p || Submitted || !InApp) return;
        var entries = Answers.Where(a => !a.Question.Locked).Select(a => a.Entry()).ToList();
        if (await RunAsync(() => _client.SaveQuizAnswersAsync(p.AttemptId, entries))) Notice = AppText.Get("AnswersSaved");
    }

    public async Task SubmitAsync()
    {
        if (Paper is not { } p || Submitted || !InApp) return;
        var entries = Answers.Where(a => !a.Question.Locked).Select(a => a.Entry()).ToList();
        QuizResult? result = null;
        if (await RunAsync(async () => result = await _client.SubmitQuizAsync(p.AttemptId, entries)))
        {
            // The result first: the page shows it when Submitted changes. The "answers saved" notice no longer applies.
            Result = result?.TotalScore is { } score && result.MaxScore > 0
                ? string.Format(AppText.Get("QuizScore"), score.ToString("0.##", CultureInfo.CurrentCulture), result.MaxScore.ToString("0.##", CultureInfo.CurrentCulture))
                : AppText.Get("QuizSubmitted");
            Notice = null;
            Submitted = true;
        }
    }

    /// <summary>How many questions have an answer, as "3 of 5 answered".</summary>
    public string Progress => string.Format(AppText.Get("AnsweredOf"), Answers.Count(a => a.IsAnswered), Answers.Count);
}
