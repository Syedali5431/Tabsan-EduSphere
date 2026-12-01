using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Tabsan.EduSphere.Application.Interfaces;
using Tabsan.EduSphere.Domain.Auditing;
using Tabsan.EduSphere.Domain.Interfaces;
using Tabsan.EduSphere.Domain.Messaging;
using Tabsan.EduSphere.Domain.Notifications;

namespace Tabsan.EduSphere.Application.Messaging;

/// <summary>
/// Keeping pupils safe in messages. Anyone in a conversation can report a message; messages that use one of the school's
/// watch words are flagged by themselves. The school's admins (and SuperAdmins) are told, look at the message with the
/// messages around it, and close the report: nothing to act on, or a concern with what was done. They can hide the
/// message from the conversation (its text is kept for the record) and pause the writer's messaging for some days. Every
/// look at a reported conversation and every review is in the audit log. Schools also choose their watch words and whether
/// students may start conversations or only reply.
/// </summary>
public sealed class MessageSafeguardingService
{
    /// <summary>Messages shown before and after the reported one.</summary>
    public const int ContextBefore = 10, ContextAfter = 5;
    public const int PageSize = 50;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly ISafeguardingStore _store;
    private readonly IMessagingQueries _queries;
    private readonly INotificationService? _notifications;
    private readonly IAuditService? _audit;
    private readonly ILogger<MessageSafeguardingService> _logger;

    public MessageSafeguardingService(ISafeguardingStore store, IMessagingQueries queries, INotificationService? notifications = null, IAuditService? audit = null,
        ILogger<MessageSafeguardingService>? logger = null)
    {
        _store = store;
        _queries = queries;
        _notifications = notifications;
        _audit = audit;
        _logger = logger ?? NullLogger<MessageSafeguardingService>.Instance;
    }

    public static bool IsReviewer(string? role) => role is "Admin" or "SuperAdmin";

    private static bool Sees(SafeguardingActor actor, Guid? tenantId)
        => actor.Role == "SuperAdmin" ? actor.TenantId is null || actor.TenantId == tenantId : actor.Role == "Admin" && actor.TenantId == tenantId;

    // ═════════════════════════════════════════════════════════════════════════
    // While people write
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>Why the person may not send this message (a pause, or a student starting a conversation where the school
    /// does not allow it), or null.</summary>
    public async Task<string?> CheckSendAsync(Guid userId, string? role, bool starting, DateTime now, CancellationToken ct = default)
    {
        if (await _store.ActivePauseAsync(userId, now, ct) is { } pause)
            return $"Your messaging is paused until {pause.Until.ToString("d MMM yyyy", CultureInfo.InvariantCulture)}.";
        if (starting && string.Equals(role, "Student", StringComparison.OrdinalIgnoreCase)
            && await _store.SettingsAsync(await _store.TenantOfAsync(userId, ct), ct) is { StudentsMayStart: false })
            return "Students at this school can reply to messages but not start new conversations.";
        return null;
    }

    /// <summary>Flags the message when it uses the school's watch words, and tells the reviewers. Never fails the sending.</summary>
    public async Task ScanAsync(IReadOnlyList<ConversationMessage> messages, Guid senderUserId, DateTime now, CancellationToken ct = default)
    {
        if (messages.Count == 0) return;
        try
        {
            var tenant = await _store.TenantOfAsync(senderUserId, ct);
            var words = (await _store.SettingsAsync(tenant, ct))?.Words() ?? MessagingSettings.Parse(string.Join("\n", MessagingSettings.DefaultWatchWords));
            var flagged = 0;
            foreach (var message in messages)
            {
                var matches = MessagingSettings.Matches(message.Body, words);
                if (matches.Count == 0) continue;
                _store.Add(new MessageReport(tenant, message.ConversationId, message.Id, senderUserId, null, MessageReportReason.WatchWords, null,
                    string.Join(", ", matches), now));
                flagged++;
            }
            if (flagged == 0) return;
            await _store.SaveChangesAsync(ct);
            await TellReviewersAsync(tenant, flagged == 1 ? "A message was flagged by the watch words" : $"{flagged} messages were flagged by the watch words", ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException) { _logger.LogWarning(ex, "Checking a message for watch words failed."); }
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Reporting
    // ═════════════════════════════════════════════════════════════════════════

    public async Task<MessagingResult<bool>> ReportAsync(Guid userId, Guid conversationId, Guid messageId, ReportMessageRequest request, DateTime now,
        CancellationToken ct = default)
    {
        if (!Enum.TryParse<MessageReportReason>(request?.Reason, true, out var reason) || !Enum.IsDefined(reason) || reason == MessageReportReason.WatchWords)
            return MessagingResult<bool>.Invalid("Choose why you are reporting the message.");
        if (request!.Note is { Length: > MessageReport.MaxNoteLength }) return MessagingResult<bool>.Invalid($"A note has at most {MessageReport.MaxNoteLength} characters.");
        var conversation = await _queries.ConversationAsync(conversationId, ct);
        if (conversation is null || conversation.Participants.All(p => p.UserId != userId)) return MessagingResult<bool>.NotFound();
        var message = await _store.MessageAsync(messageId, ct);
        if (message is null || message.ConversationId != conversationId) return MessagingResult<bool>.NotFound();
        if (message.SenderUserId == userId) return MessagingResult<bool>.Invalid("You cannot report your own message.");
        if (await _store.HasOpenReportAsync(messageId, userId, ct)) return MessagingResult<bool>.Success(true); // already reported: once is enough

        var tenant = await _store.TenantOfAsync(message.SenderUserId, ct);
        _store.Add(new MessageReport(tenant, conversationId, messageId, message.SenderUserId, userId, reason, request.Note, null, now));
        await _store.SaveChangesAsync(ct);
        await TellReviewersAsync(tenant, "A message was reported", ct);
        return MessagingResult<bool>.Success(true);
    }

    private async Task TellReviewersAsync(Guid? tenantId, string title, CancellationToken ct)
    {
        if (_notifications is null) return;
        var reviewers = await _store.ReviewersAsync(tenantId, ct);
        if (reviewers.Count == 0) return;
        try
        {
            await _notifications.SendSystemAsync(title, "Open Message safeguarding to look at it.", NotificationType.Pastoral, reviewers, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException) { _logger.LogWarning(ex, "Telling the safeguarding reviewers failed."); }
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Reviewing
    // ═════════════════════════════════════════════════════════════════════════

    public async Task<MessagingResult<SafeguardingQueueDto>> QueueAsync(SafeguardingActor actor, bool closed, int page, DateTime now, CancellationToken ct = default)
    {
        if (!IsReviewer(actor.Role)) return MessagingResult<SafeguardingQueueDto>.Forbidden("Message safeguarding is for the school's admins.");
        var everySchool = actor.Role == "SuperAdmin" && actor.TenantId is null;
        var reports = await _store.ReportsAsync(actor.TenantId, everySchool, closed ? MessageReportStatus.Closed : MessageReportStatus.Open,
            Math.Max(0, page) * PageSize, PageSize, ct);
        var summaries = await SummariesAsync(reports, ct);
        var pauses = await _store.ActivePausesAsync(actor.TenantId, everySchool, now, ct);
        var people = await _queries.PeopleAsync(pauses.Select(p => p.UserId).ToList(), ct);
        return MessagingResult<SafeguardingQueueDto>.Success(new SafeguardingQueueDto(
            await _store.OpenCountAsync(actor.TenantId, everySchool, ct), summaries,
            pauses.Select(p => new MessagingPauseDto(p.Id, p.UserId, people.GetValueOrDefault(p.UserId)?.Name ?? "", people.GetValueOrDefault(p.UserId)?.Role ?? "",
                p.Until, p.CreatedAt)).ToList()));
    }

    private async Task<List<MessageReportSummaryDto>> SummariesAsync(IReadOnlyList<MessageReport> reports, CancellationToken ct)
    {
        if (reports.Count == 0) return [];
        var messages = await _store.MessagesAsync(reports.Select(r => r.MessageId).Distinct().ToList(), ct);
        var subjects = await _store.SubjectsAsync(reports.Select(r => r.ConversationId).Distinct().ToList(), ct);
        var people = await _queries.PeopleAsync(reports.Select(r => r.SenderUserId).Concat(reports.Where(r => r.ReportedByUserId is not null).Select(r => r.ReportedByUserId!.Value)).Distinct().ToList(), ct);
        return reports.Select(r =>
        {
            var message = messages.GetValueOrDefault(r.MessageId);
            var sender = people.GetValueOrDefault(r.SenderUserId);
            return new MessageReportSummaryDto(r.Id, r.Reason.ToString(), r.Status.ToString(), r.Outcome == MessageReportOutcome.None ? null : r.Outcome.ToString(),
                r.CreatedAt, r.ReportedByUserId is { } by ? people.GetValueOrDefault(by)?.Name ?? "" : null, r.SenderUserId, sender?.Name ?? "", sender?.Role ?? "",
                Excerpt(message?.Body), subjects.GetValueOrDefault(r.ConversationId) ?? "", r.MatchedWords, message?.HiddenAt is not null);
        }).ToList();
    }

    private static string Excerpt(string? body)
    {
        var text = (body ?? "").ReplaceLineEndings(" ").Trim();
        return text.Length > 160 ? text[..159].TrimEnd() + "…" : text;
    }

    /// <summary>The report with the messages around the reported one (the look is in the audit log).</summary>
    public async Task<MessagingResult<MessageReportDto>> DetailAsync(SafeguardingActor actor, Guid reportId, DateTime now, CancellationToken ct = default)
    {
        if (!IsReviewer(actor.Role)) return MessagingResult<MessageReportDto>.Forbidden("Message safeguarding is for the school's admins.");
        var report = await _store.ReportAsync(reportId, ct);
        if (report is null || !Sees(actor, report.TenantId)) return new MessagingResult<MessageReportDto>(default, 404, "Report not found.");
        var message = await _store.MessageAsync(report.MessageId, ct);
        var conversation = await _queries.ConversationAsync(report.ConversationId, ct);
        if (message is null || conversation is null) return new MessagingResult<MessageReportDto>(default, 404, "Report not found.");

        var around = await _store.AroundAsync(report.ConversationId, message.CreatedAt, ContextBefore, ContextAfter, ct);
        var reported = (await _store.ReportsOfConversationAsync(report.ConversationId, ct)).Select(r => r.MessageId).ToHashSet();
        var ids = conversation.Participants.Select(p => p.UserId).Concat(around.Select(m => m.SenderUserId))
            .Concat(new[] { report.ReviewedByUserId }.OfType<Guid>()).Distinct().ToList();
        var people = await _queries.PeopleAsync(ids, ct);
        var summary = (await SummariesAsync([report], ct)).Single();
        var pause = await _store.ActivePauseAsync(report.SenderUserId, now, ct);
        var dto = new MessageReportDto(summary, report.Note,
            conversation.Participants.Select(p => people.GetValueOrDefault(p.UserId) ?? new ConversationPersonDto(p.UserId, "", "")).OrderBy(p => p.Name).ToList(),
            around.Select(m => new ReviewMessageDto(m.Id, m.SenderUserId, people.GetValueOrDefault(m.SenderUserId)?.Name ?? "", m.Body, m.CreatedAt,
                m.Id == report.MessageId, reported.Contains(m.Id), m.HiddenAt is not null)).ToList(),
            await _store.ReportsAboutSenderAsync(report.SenderUserId, ct) - 1, pause?.Until,
            report.ReviewNote, report.ReviewedByUserId is { } r ? people.GetValueOrDefault(r)?.Name : null, report.ReviewedAt, report.PausedDays);
        await AuditAsync(actor, "MessageReportViewed", report.Id, new { conversation = report.ConversationId }, ct);
        return MessagingResult<MessageReportDto>.Success(dto);
    }

    public async Task<MessagingResult<bool>> ReviewAsync(SafeguardingActor actor, Guid reportId, ReviewMessageReportRequest request, DateTime now, CancellationToken ct = default)
    {
        if (!IsReviewer(actor.Role)) return MessagingResult<bool>.Forbidden("Message safeguarding is for the school's admins.");
        var outcome = request?.Outcome?.Trim().ToLowerInvariant() switch
        {
            "no-concern" or "noconcern" => MessageReportOutcome.NoConcern,
            "concern" => MessageReportOutcome.Concern,
            _ => MessageReportOutcome.None
        };
        if (outcome == MessageReportOutcome.None) return MessagingResult<bool>.Invalid("Choose what the review found.");
        if (request!.PauseDays is < 0 or > MessagingPause.MaxDays) return MessagingResult<bool>.Invalid($"Messaging can be paused for 1 to {MessagingPause.MaxDays} days.");
        if (request.Note is { Length: > MessageReport.MaxNoteLength }) return MessagingResult<bool>.Invalid($"A note has at most {MessageReport.MaxNoteLength} characters.");
        var report = await _store.ReportAsync(reportId, ct);
        if (report is null || !Sees(actor, report.TenantId)) return new MessagingResult<bool>(default, 404, "Report not found.");
        if (report.Status == MessageReportStatus.Closed) return MessagingResult<bool>.Invalid("This report has already been reviewed.");
        var message = await _store.MessageAsync(report.MessageId, ct);
        if (message is null) return new MessagingResult<bool>(default, 404, "Report not found.");

        try
        {
            // Every open report about the same message is answered by this review.
            foreach (var other in await _store.ReportsOfMessageAsync(report.MessageId, ct))
                if (other.Status == MessageReportStatus.Open)
                    other.Close(actor.UserId, outcome, request.Note, request.HideMessage, request.PauseDays, now);
        }
        catch (ArgumentException ex) { return MessagingResult<bool>.Invalid(ex.Plain()); }
        if (request.HideMessage) message.Hide(actor.UserId, now);
        if (request.PauseDays > 0) _store.Add(new MessagingPause(report.SenderUserId, request.PauseDays, actor.UserId, report.Id, now));
        await _store.SaveChangesAsync(ct);
        await AuditAsync(actor, "MessageReportReviewed", report.Id,
            new { outcome = outcome.ToString(), hid = request.HideMessage, pausedDays = request.PauseDays, message = report.MessageId, sender = report.SenderUserId }, ct);
        return MessagingResult<bool>.Success(true);
    }

    public async Task<MessagingResult<bool>> LiftPauseAsync(SafeguardingActor actor, Guid pauseId, DateTime now, CancellationToken ct = default)
    {
        if (!IsReviewer(actor.Role)) return MessagingResult<bool>.Forbidden("Message safeguarding is for the school's admins.");
        var pause = await _store.PauseAsync(pauseId, ct);
        if (pause is null || !Sees(actor, await _store.TenantOfAsync(pause.UserId, ct))) return new MessagingResult<bool>(default, 404, "Not found.");
        pause.Lift(now);
        await _store.SaveChangesAsync(ct);
        await AuditAsync(actor, "MessagingPauseLifted", pause.Id, new { user = pause.UserId }, ct);
        return MessagingResult<bool>.Success(true);
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Settings
    // ═════════════════════════════════════════════════════════════════════════

    public async Task<MessagingResult<MessagingSettingsDto>> SettingsAsync(SafeguardingActor actor, CancellationToken ct = default)
    {
        if (!IsReviewer(actor.Role)) return MessagingResult<MessagingSettingsDto>.Forbidden("Message safeguarding is for the school's admins.");
        var settings = await _store.SettingsAsync(actor.TenantId, ct) ?? new MessagingSettings(actor.TenantId, actor.UserId);
        return MessagingResult<MessagingSettingsDto>.Success(new MessagingSettingsDto(string.Join("\n", settings.Words()), settings.StudentsMayStart,
            MessagingSettings.DefaultWatchWords));
    }

    public async Task<MessagingResult<MessagingSettingsDto>> SaveSettingsAsync(SafeguardingActor actor, SaveMessagingSettingsRequest request, CancellationToken ct = default)
    {
        if (!IsReviewer(actor.Role)) return MessagingResult<MessagingSettingsDto>.Forbidden("Message safeguarding is for the school's admins.");
        var settings = await _store.SettingsAsync(actor.TenantId, ct);
        if (settings is null) _store.Add(settings = new MessagingSettings(actor.TenantId, actor.UserId));
        try { settings.Update(request?.WatchWords, request?.StudentsMayStart ?? true, actor.UserId); }
        catch (ArgumentException ex) { return MessagingResult<MessagingSettingsDto>.Invalid(ex.Plain()); }
        await _store.SaveChangesAsync(ct);
        await AuditAsync(actor, "MessagingSettingsSaved", settings.Id, new { words = settings.Words().Count, settings.StudentsMayStart }, ct);
        return MessagingResult<MessagingSettingsDto>.Success(new MessagingSettingsDto(string.Join("\n", settings.Words()), settings.StudentsMayStart,
            MessagingSettings.DefaultWatchWords));
    }

    private async Task AuditAsync(SafeguardingActor actor, string action, Guid id, object values, CancellationToken ct)
    {
        if (_audit is null) return;
        await _audit.LogAsync(new AuditLog(action, "MessageSafeguarding", id.ToString(), actorUserId: actor.UserId, actorRole: actor.Role,
            newValuesJson: JsonSerializer.Serialize(values, Json)), ct);
    }
}

public sealed record SafeguardingActor(Guid UserId, string Role, Guid? TenantId);

/// <param name="Reason">Bullying, Inappropriate, SafetyConcern, Spam or Other.</param>
public sealed record ReportMessageRequest(string? Reason, string? Note);

/// <param name="Outcome">"no-concern" or "concern" (a concern needs a note of what was done).</param>
/// <param name="PauseDays">0, or 1 to 90 days without sending messages.</param>
public sealed record ReviewMessageReportRequest(string? Outcome, string? Note, bool HideMessage, int PauseDays);

public sealed record MessageReportSummaryDto(Guid Id, string Reason, string Status, string? Outcome, DateTime ReportedAt, string? ReportedBy, Guid SenderUserId,
    string SenderName, string SenderRole, string Excerpt, string Subject, string? MatchedWords, bool MessageHidden);

public sealed record ReviewMessageDto(Guid Id, Guid SenderUserId, string SenderName, string Body, DateTime SentAt, bool IsReported, bool HasReports, bool Hidden);

public sealed record MessageReportDto(MessageReportSummaryDto Report, string? Note, IReadOnlyList<ConversationPersonDto> People, IReadOnlyList<ReviewMessageDto> Messages,
    int EarlierReportsAboutSender, DateTime? SenderPausedUntil, string? ReviewNote, string? ReviewedBy, DateTime? ReviewedAt, int? PausedDays);

public sealed record MessagingPauseDto(Guid Id, Guid UserId, string Name, string Role, DateTime Until, DateTime PausedAt);

public sealed record SafeguardingQueueDto(int Open, IReadOnlyList<MessageReportSummaryDto> Reports, IReadOnlyList<MessagingPauseDto> Pauses);

public sealed record MessagingSettingsDto(string WatchWords, bool StudentsMayStart, IReadOnlyList<string> DefaultWatchWords);

public sealed record SaveMessagingSettingsRequest(string? WatchWords, bool StudentsMayStart);

/// <summary>Reads and keeps reports, pauses and settings (Infrastructure: the database).</summary>
public interface ISafeguardingStore
{
    /// <summary>The school of a user (null on installations without schools).</summary>
    Task<Guid?> TenantOfAsync(Guid userId, CancellationToken ct = default);

    /// <summary>The school's settings (tracked), or null when it has not saved any.</summary>
    Task<MessagingSettings?> SettingsAsync(Guid? tenantId, CancellationToken ct = default);

    Task<MessagingPause?> ActivePauseAsync(Guid userId, DateTime now, CancellationToken ct = default);
    Task<MessagingPause?> PauseAsync(Guid pauseId, CancellationToken ct = default);
    Task<IReadOnlyList<MessagingPause>> ActivePausesAsync(Guid? tenantId, bool everySchool, DateTime now, CancellationToken ct = default);

    /// <summary>The message (tracked).</summary>
    Task<ConversationMessage?> MessageAsync(Guid messageId, CancellationToken ct = default);
    Task<IReadOnlyDictionary<Guid, ConversationMessage>> MessagesAsync(IReadOnlyCollection<Guid> messageIds, CancellationToken ct = default);
    Task<IReadOnlyDictionary<Guid, string>> SubjectsAsync(IReadOnlyCollection<Guid> conversationIds, CancellationToken ct = default);

    /// <summary>Up to <paramref name="before"/> messages before <paramref name="at"/>, the message itself and <paramref name="after"/> after, in order.</summary>
    Task<IReadOnlyList<ConversationMessage>> AroundAsync(Guid conversationId, DateTime at, int before, int after, CancellationToken ct = default);

    Task<bool> HasOpenReportAsync(Guid messageId, Guid reportedByUserId, CancellationToken ct = default);
    Task<MessageReport?> ReportAsync(Guid reportId, CancellationToken ct = default);
    Task<IReadOnlyList<MessageReport>> ReportsOfMessageAsync(Guid messageId, CancellationToken ct = default);
    Task<IReadOnlyList<MessageReport>> ReportsOfConversationAsync(Guid conversationId, CancellationToken ct = default);
    Task<int> ReportsAboutSenderAsync(Guid senderUserId, CancellationToken ct = default);

    /// <summary>Reports of the school (or every school), newest first.</summary>
    Task<IReadOnlyList<MessageReport>> ReportsAsync(Guid? tenantId, bool everySchool, MessageReportStatus status, int skip, int take, CancellationToken ct = default);
    Task<int> OpenCountAsync(Guid? tenantId, bool everySchool, CancellationToken ct = default);

    /// <summary>The school's active admins (who review reports).</summary>
    Task<IReadOnlyList<Guid>> ReviewersAsync(Guid? tenantId, CancellationToken ct = default);

    void Add(MessageReport report);
    void Add(MessagingPause pause);
    void Add(MessagingSettings settings);
    Task SaveChangesAsync(CancellationToken ct = default);
}
