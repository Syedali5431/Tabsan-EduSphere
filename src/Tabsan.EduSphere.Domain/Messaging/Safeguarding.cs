using System.Text;
using Tabsan.EduSphere.Domain.Common;

namespace Tabsan.EduSphere.Domain.Messaging;

// Message safeguarding: messages people report, messages flagged by the school's watch words, the school's review of
// them, messages hidden by the school, and people whose messaging is paused.

/// <summary>Why a message was reported.</summary>
public enum MessageReportReason
{
    Bullying = 0,
    Inappropriate = 1,
    /// <summary>The writer, or someone else, may not be safe.</summary>
    SafetyConcern = 2,
    Spam = 3,
    Other = 4,
    /// <summary>Flagged automatically: it uses one of the school's watch words.</summary>
    WatchWords = 5
}

public enum MessageReportStatus { Open = 0, Closed = 1 }

/// <summary>What the review found.</summary>
public enum MessageReportOutcome
{
    None = 0,
    /// <summary>Looked at: nothing to act on.</summary>
    NoConcern = 1,
    /// <summary>Looked at and acted on (the note says how: a talk, a call home, a pastoral note).</summary>
    Concern = 2
}

/// <summary>A message someone reported, or that the school's watch words flagged, waiting for (or after) review.</summary>
public class MessageReport : BaseEntity
{
    public const int MaxNoteLength = 1000;
    public const int MaxWordsLength = 500;

    /// <summary>The school of the message's writer (null on installations without schools).</summary>
    public Guid? TenantId { get; private set; }
    public Guid ConversationId { get; private set; }
    public Guid MessageId { get; private set; }
    public Guid SenderUserId { get; private set; }
    /// <summary>Who reported it; null when the watch words flagged it.</summary>
    public Guid? ReportedByUserId { get; private set; }
    public MessageReportReason Reason { get; private set; }
    public string? Note { get; private set; }
    /// <summary>The watch words it uses (when flagged automatically), comma separated.</summary>
    public string? MatchedWords { get; private set; }

    public MessageReportStatus Status { get; private set; }
    public MessageReportOutcome Outcome { get; private set; }
    public Guid? ReviewedByUserId { get; private set; }
    public DateTime? ReviewedAt { get; private set; }
    public string? ReviewNote { get; private set; }
    /// <summary>The review hid the message from the people in the conversation.</summary>
    public bool HidMessage { get; private set; }
    /// <summary>The review paused the writer's messaging for this many days.</summary>
    public int? PausedDays { get; private set; }

    private MessageReport() { }

    public MessageReport(Guid? tenantId, Guid conversationId, Guid messageId, Guid senderUserId, Guid? reportedByUserId, MessageReportReason reason,
        string? note, string? matchedWords, DateTime now)
    {
        if (!Enum.IsDefined(reason)) throw new ArgumentException("Choose why you are reporting the message.", nameof(reason));
        if (reportedByUserId is null && reason != MessageReportReason.WatchWords) throw new ArgumentException("Only watch words flag messages by themselves.", nameof(reason));
        var text = Clip(note, MaxNoteLength);
        TenantId = tenantId;
        ConversationId = conversationId;
        MessageId = messageId;
        SenderUserId = senderUserId;
        ReportedByUserId = reportedByUserId;
        Reason = reason;
        Note = text;
        MatchedWords = Clip(matchedWords, MaxWordsLength);
        Status = MessageReportStatus.Open;
        CreatedAt = now;
    }

    public void Close(Guid reviewerUserId, MessageReportOutcome outcome, string? note, bool hidMessage, int? pausedDays, DateTime now)
    {
        if (outcome == MessageReportOutcome.None || !Enum.IsDefined(outcome)) throw new ArgumentException("Choose what the review found.", nameof(outcome));
        if (outcome == MessageReportOutcome.Concern && string.IsNullOrWhiteSpace(note))
            throw new ArgumentException("Say what was done about the concern.", nameof(note));
        Status = MessageReportStatus.Closed;
        Outcome = outcome;
        ReviewedByUserId = reviewerUserId;
        ReviewedAt = now;
        ReviewNote = Clip(note, MaxNoteLength);
        HidMessage = hidMessage;
        PausedDays = pausedDays is > 0 ? pausedDays : null;
        Touch();
    }

    private static string? Clip(string? text, int max)
    {
        var t = string.IsNullOrWhiteSpace(text) ? null : text.Trim();
        return t is { Length: > 0 } && t.Length > max ? t[..max] : t;
    }
}

/// <summary>Someone who may not send messages until a date (set by a safeguarding review).</summary>
public class MessagingPause : BaseEntity
{
    public const int MaxDays = 90;

    public Guid UserId { get; private set; }
    public DateTime Until { get; private set; }
    public Guid PausedByUserId { get; private set; }
    public Guid? ReportId { get; private set; }
    public DateTime? LiftedAt { get; private set; }

    private MessagingPause() { }

    public MessagingPause(Guid userId, int days, Guid pausedByUserId, Guid? reportId, DateTime now)
    {
        if (days is < 1 or > MaxDays) throw new ArgumentException($"Messaging can be paused for 1 to {MaxDays} days.", nameof(days));
        UserId = userId;
        Until = now.AddDays(days);
        PausedByUserId = pausedByUserId;
        ReportId = reportId;
        CreatedAt = now;
    }

    public bool IsActive(DateTime now) => LiftedAt is null && Until > now;

    public void Lift(DateTime now)
    {
        LiftedAt ??= now;
        Touch();
    }
}

/// <summary>A school's message settings: its watch words, and whether students may start conversations.</summary>
public class MessagingSettings : BaseEntity
{
    public const int MaxWatchWordsLength = 4000;

    /// <summary>Phrases that often go with a pupil at risk or with grooming and bullying. Schools change the list.</summary>
    public static readonly IReadOnlyList<string> DefaultWatchWords =
    [
        "kill myself", "end my life", "want to die", "hurt myself", "cut myself", "self harm", "suicide", "nobody would miss me",
        "send nudes", "send me a photo of you", "our little secret", "don't tell anyone", "dont tell anyone", "meet me alone",
        "i will hurt you", "kill you", "beat you up"
    ];

    public Guid? TenantId { get; private set; }
    /// <summary>One word or phrase per line.</summary>
    public string WatchWords { get; private set; } = "";
    public bool StudentsMayStart { get; private set; } = true;
    public Guid UpdatedByUserId { get; private set; }

    private MessagingSettings() { }

    public MessagingSettings(Guid? tenantId, Guid userId)
    {
        TenantId = tenantId;
        UpdatedByUserId = userId;
        WatchWords = string.Join("\n", DefaultWatchWords);
    }

    public void Update(string? watchWords, bool studentsMayStart, Guid userId)
    {
        var words = Parse(watchWords);
        var text = string.Join("\n", words);
        if (text.Length > MaxWatchWordsLength) throw new ArgumentException($"The watch words can be up to {MaxWatchWordsLength} characters.", nameof(watchWords));
        WatchWords = text;
        StudentsMayStart = studentsMayStart;
        UpdatedByUserId = userId;
        Touch();
    }

    public IReadOnlyList<string> Words() => Parse(WatchWords);

    /// <summary>One word or phrase per line (or comma separated), lower case, without repeats or empty lines.</summary>
    public static IReadOnlyList<string> Parse(string? text)
        => (text ?? "").Split(['\n', '\r', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(Normalise).Where(w => w.Length >= 2).Distinct().ToList();

    /// <summary>Lower case letters and digits, every other run of characters a single space ("Don't!" → "don t").</summary>
    public static string Normalise(string text)
    {
        var sb = new StringBuilder(text.Length);
        var space = true;
        foreach (var c in text.ToLowerInvariant())
        {
            if (char.IsLetterOrDigit(c)) { sb.Append(c); space = false; }
            else if (c == '\'' || c == '’') continue; // "don't" matches "dont"
            else if (!space) { sb.Append(' '); space = true; }
        }
        return sb.ToString().Trim();
    }

    /// <summary>The watch words a message uses (whole words and phrases only, so "skill" is not "kill").</summary>
    public static IReadOnlyList<string> Matches(string message, IReadOnlyList<string> words)
    {
        var text = " " + Normalise(message) + " ";
        return words.Where(w => text.Contains(" " + w + " ", StringComparison.Ordinal)).ToList();
    }
}
