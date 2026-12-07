using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Tabsan.EduSphere.Domain.Common;

namespace Tabsan.EduSphere.Domain.Lms;

// Videos' captions (WebVTT, one track per language) and questions that pause the video for students to answer.

/// <summary>A caption track of a video, kept as WebVTT.</summary>
public partial class VideoCaption : BaseEntity
{
    public const int MaxBytes = 512 * 1024;

    public Guid VideoId { get; private set; }
    /// <summary>A language tag such as "en", "ur" or "ar".</summary>
    public string Language { get; private set; } = default!;
    public string Label { get; private set; } = default!;
    public string Vtt { get; private set; } = default!;
    public bool IsDefault { get; private set; }

    private VideoCaption() { }

    public VideoCaption(Guid videoId, string language, string label, string text, bool isDefault)
    {
        var lang = (language ?? "").Trim().ToLowerInvariant();
        if (!LanguageTag().IsMatch(lang)) throw new ArgumentException("Enter the language as a short code, such as en, ur or ar.", nameof(language));
        var l = (label ?? "").Trim();
        if (l.Length == 0 || l.Length > 60) throw new ArgumentException("Enter a name for the captions (up to 60 characters).", nameof(label));
        VideoId = videoId;
        Language = lang;
        Label = l;
        Vtt = ToVtt(text);
        IsDefault = isDefault;
    }

    public void SetDefault(bool isDefault) { IsDefault = isDefault; Touch(); }

    /// <summary>WebVTT as it is, or SubRip (.srt) turned into WebVTT. Anything else is refused.</summary>
    public static string ToVtt(string? text)
    {
        var t = (text ?? "").Replace("\r\n", "\n").Replace('\r', '\n').TrimStart('﻿').Trim();
        if (Encoding.UTF8.GetByteCount(t) > MaxBytes) throw new ArgumentException("A caption file can be up to 512 KB.", nameof(text));
        if (t.StartsWith("WEBVTT", StringComparison.Ordinal)) return t + "\n";
        // SubRip: numbered cues with "00:00:01,000 --> 00:00:02,000" times (commas become dots).
        if (!SrtTime().IsMatch(t)) throw new ArgumentException("This is not a caption file: choose a .vtt or .srt file.", nameof(text));
        var sb = new StringBuilder("WEBVTT\n\n");
        foreach (var block in t.Split("\n\n", StringSplitOptions.RemoveEmptyEntries))
        {
            var lines = block.Split('\n').ToList();
            if (lines.Count > 0 && int.TryParse(lines[0].Trim(), out _)) lines.RemoveAt(0);
            if (lines.Count == 0 || !SrtTime().IsMatch(lines[0])) continue;
            lines[0] = lines[0].Replace(',', '.');
            sb.Append(string.Join("\n", lines)).Append("\n\n");
        }
        return sb.ToString();
    }

    [GeneratedRegex("^[a-z]{2,3}(-[a-z0-9]{2,8})?$")]
    private static partial Regex LanguageTag();

    [GeneratedRegex(@"\d{1,2}:\d{2}:\d{2}[,.]\d{3}\s*-->\s*\d{1,2}:\d{2}:\d{2}[,.]\d{3}")]
    private static partial Regex SrtTime();
}

public sealed record VideoChoice(string Text, bool Correct);

/// <summary>A question that pauses the video at a moment until the student answers.</summary>
public class VideoQuestion : BaseEntity
{
    public const int MaxQuestionLength = 1000, MaxExplanationLength = 2000, MaxChoices = 6;

    public Guid VideoId { get; private set; }
    public int AtSeconds { get; private set; }
    public string Question { get; private set; } = default!;
    public string ChoicesJson { get; private set; } = "[]";
    /// <summary>Shown after answering (why the right answer is right).</summary>
    public string? Explanation { get; private set; }

    private VideoQuestion() { }

    public VideoQuestion(Guid videoId) { VideoId = videoId; }

    public IReadOnlyList<VideoChoice> Choices()
    {
        try { return JsonSerializer.Deserialize<List<VideoChoice>>(ChoicesJson) ?? []; }
        catch (JsonException) { return []; }
    }

    public void Update(int atSeconds, string question, IReadOnlyList<VideoChoice> choices, string? explanation)
    {
        if (atSeconds is < 0 or > 24 * 3600) throw new ArgumentException("Choose when in the video the question comes.", nameof(atSeconds));
        var q = (question ?? "").Trim();
        if (q.Length == 0) throw new ArgumentException("Write the question.", nameof(question));
        if (q.Length > MaxQuestionLength) throw new ArgumentException($"A question has at most {MaxQuestionLength} characters.", nameof(question));
        var list = choices.Where(c => !string.IsNullOrWhiteSpace(c.Text)).Select(c => c with { Text = c.Text.Trim() }).ToList();
        if (list.Count < 2) throw new ArgumentException("A question needs at least two answers.", nameof(choices));
        if (list.Count > MaxChoices) throw new ArgumentException($"A question has at most {MaxChoices} answers.", nameof(choices));
        if (list.Count(c => c.Correct) == 0) throw new ArgumentException("Tick the right answer.", nameof(choices));
        if (list.Any(c => c.Text.Length > 300)) throw new ArgumentException("An answer has at most 300 characters.", nameof(choices));
        var e = string.IsNullOrWhiteSpace(explanation) ? null : explanation.Trim();
        if (e is { Length: > MaxExplanationLength }) throw new ArgumentException($"An explanation has at most {MaxExplanationLength} characters.", nameof(explanation));
        AtSeconds = atSeconds;
        Question = q;
        ChoicesJson = JsonSerializer.Serialize(list);
        Explanation = e;
        Touch();
    }
}

/// <summary>A student's latest answer to a video question.</summary>
public class VideoQuestionAnswer : BaseEntity
{
    public Guid QuestionId { get; private set; }
    public Guid StudentProfileId { get; private set; }
    public int Choice { get; private set; }
    public bool Correct { get; private set; }

    private VideoQuestionAnswer() { }

    public VideoQuestionAnswer(Guid questionId, Guid studentProfileId, DateTime now)
    {
        QuestionId = questionId;
        StudentProfileId = studentProfileId;
        CreatedAt = now;
    }

    public void Answer(int choice, bool correct, DateTime now)
    {
        Choice = choice;
        Correct = correct;
        UpdatedAt = now;
    }
}
