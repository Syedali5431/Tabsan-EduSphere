using Tabsan.EduSphere.Application.DTOs.Notifications;
using Tabsan.EduSphere.Application.Interfaces;
using Tabsan.EduSphere.Application.Messaging;
using Tabsan.EduSphere.Domain.Messaging;
using Tabsan.EduSphere.Domain.Notifications;

namespace Tabsan.EduSphere.UnitTests;

/// <summary>
/// Message safeguarding: watch words (whole words and phrases, apostrophes, the school's own list) flag messages and tell
/// the school's admins; people report others' messages once; reviewers see their own school only; a review hides the
/// message (the conversation shows it was removed) and pauses the writer, who then cannot send; students may be kept to
/// replying; the review closes every open report about the message.
/// </summary>
public class MessageSafeguardingTests
{
    private static readonly DateTime Now = new(2026, 11, 28, 9, 0, 0, DateTimeKind.Utc);
    private static readonly Guid School = Guid.NewGuid(), OtherSchool = Guid.NewGuid();
    private static readonly Guid Teacher = Guid.NewGuid(), Ali = Guid.NewGuid(), Sara = Guid.NewGuid(), Admin = Guid.NewGuid(), OtherAdmin = Guid.NewGuid();

    [Fact]
    public void WatchWords_MatchWholeWordsAndPhrases()
    {
        var words = MessagingSettings.Parse("Kill myself\nself harm, meet me alone\n\nkill myself\nx");
        Assert.Equal(["kill myself", "self harm", "meet me alone"], words); // lower case, no repeats, no one-letter words
        Assert.Equal(["kill myself"], MessagingSettings.Matches("Sometimes I want to KILL MYSELF!!", words));
        Assert.Equal(["self harm"], MessagingSettings.Matches("Talk about self-harm", words));
        Assert.Empty(MessagingSettings.Matches("Your skill myself… is great; selfharm", words)); // whole words only
        Assert.Equal(["dont tell anyone"], MessagingSettings.Matches("Don't tell anyone, ok?", MessagingSettings.Parse("don’t tell anyone")));
        Assert.Contains("kill myself", MessagingSettings.Parse(new MessagingSettings(School, Admin).WatchWords)); // the suggested list to start with
    }

    [Fact]
    public void Reports_NeedAReason_AndAConcernNeedsANote()
    {
        Assert.Throws<ArgumentException>(() => new MessageReport(School, Guid.NewGuid(), Guid.NewGuid(), Ali, null, MessageReportReason.Bullying, null, null, Now));
        var report = new MessageReport(School, Guid.NewGuid(), Guid.NewGuid(), Ali, Sara, MessageReportReason.Bullying, " mean ", null, Now);
        Assert.Equal(("mean", MessageReportStatus.Open), (report.Note, report.Status));
        Assert.Throws<ArgumentException>(() => report.Close(Admin, MessageReportOutcome.Concern, " ", false, null, Now));
        report.Close(Admin, MessageReportOutcome.NoConcern, null, false, 0, Now);
        Assert.Equal((MessageReportStatus.Closed, (int?)null), (report.Status, report.PausedDays));
        Assert.Throws<ArgumentException>(() => new MessagingPause(Ali, 0, Admin, null, Now));
        Assert.Throws<ArgumentException>(() => new MessagingPause(Ali, MessagingPause.MaxDays + 1, Admin, null, Now));
    }

    [Fact]
    public async Task WatchWords_FlagAMessage_AndTellTheSchoolsAdmins()
    {
        var w = new World();
        var started = await w.Messages.StartAsync(Ali, "Student", new StartConversationRequest([Teacher], "Help", "I don't feel ok, I want to die"), Now);
        Assert.True(started.Ok);
        var report = Assert.Single(w.Store.Reports);
        Assert.Equal((MessageReportReason.WatchWords, (Guid?)null, "want to die", School), (report.Reason, report.ReportedByUserId, report.MatchedWords, report.TenantId));
        var told = Assert.Single(w.Notifications.Sent);
        Assert.Equal(NotificationType.Pastoral, told.Type);
        Assert.Equal([Admin], told.To);

        // The school's own list replaces the suggested one.
        w.Store.Settings.Add(new MessagingSettings(School, Admin));
        w.Store.Settings[0].Update("pizza party", true, Admin);
        var conversation = started.Value!.ConversationIds[0];
        await w.Messages.ReplyAsync(Teacher, conversation, "No one wants to die from a pizza party", Now.AddMinutes(1));
        Assert.Equal("pizza party", w.Store.Reports.Last().MatchedWords);
        await w.Messages.ReplyAsync(Teacher, conversation, "Fine, I want to die laughing", Now.AddMinutes(2));
        Assert.Equal(2, w.Store.Reports.Count);
    }

    [Fact]
    public async Task Report_Review_HideAndPause()
    {
        var w = new World();
        var id = (await w.Messages.StartAsync(Teacher, "Faculty", new StartConversationRequest([Ali], "Homework", "See me after class"), Now)).Value!.ConversationIds[0];
        var reply = (await w.Messages.ReplyAsync(Ali, id, "You are so stupid", Now.AddMinutes(1))).Value!;
        Assert.Empty(w.Store.Reports);

        Assert.Equal(400, (await w.Safeguarding.ReportAsync(Teacher, id, reply.Id, new ReportMessageRequest("WatchWords", null), Now)).Status);
        Assert.Equal(400, (await w.Safeguarding.ReportAsync(Ali, id, reply.Id, new ReportMessageRequest("Bullying", null), Now)).Status); // own message
        Assert.Equal(404, (await w.Safeguarding.ReportAsync(Sara, id, reply.Id, new ReportMessageRequest("Bullying", null), Now)).Status); // not in it
        Assert.True((await w.Safeguarding.ReportAsync(Teacher, id, reply.Id, new ReportMessageRequest("bullying", "Rude to me"), Now.AddMinutes(2))).Ok);
        Assert.True((await w.Safeguarding.ReportAsync(Teacher, id, reply.Id, new ReportMessageRequest("Bullying", null), Now.AddMinutes(3))).Ok);
        var report = Assert.Single(w.Store.Reports); // once is enough

        var reviewer = new SafeguardingActor(Admin, "Admin", School);
        Assert.Equal(403, (await w.Safeguarding.QueueAsync(new SafeguardingActor(Teacher, "Faculty", School), false, 0, Now)).Status);
        Assert.Empty((await w.Safeguarding.QueueAsync(new SafeguardingActor(OtherAdmin, "Admin", OtherSchool), false, 0, Now)).Value!.Reports);
        Assert.Equal(404, (await w.Safeguarding.DetailAsync(new SafeguardingActor(OtherAdmin, "Admin", OtherSchool), report.Id, Now)).Status);
        var queue = (await w.Safeguarding.QueueAsync(reviewer, false, 0, Now)).Value!;
        Assert.Equal((1, "You are so stupid", "Ali Raza", "Teacher"), (queue.Open, queue.Reports[0].Excerpt, queue.Reports[0].SenderName, queue.Reports[0].ReportedBy));

        var detail = (await w.Safeguarding.DetailAsync(reviewer, report.Id, Now)).Value!;
        Assert.Equal(["See me after class", "You are so stupid"], detail.Messages.Select(m => m.Body));
        Assert.True(detail.Messages[1].IsReported);

        Assert.Equal(400, (await w.Safeguarding.ReviewAsync(reviewer, report.Id, new ReviewMessageReportRequest("concern", null, true, 3), Now)).Status); // a concern needs a note
        Assert.Equal(400, (await w.Safeguarding.ReviewAsync(reviewer, report.Id, new ReviewMessageReportRequest("concern", "Talked", true, 400), Now)).Status);
        Assert.True((await w.Safeguarding.ReviewAsync(reviewer, report.Id, new ReviewMessageReportRequest("concern", "Talked with Ali and his parents.", true, 3), Now.AddHours(1))).Ok);
        Assert.Equal((MessageReportStatus.Closed, MessageReportOutcome.Concern, true, 3), (report.Status, report.Outcome, report.HidMessage, report.PausedDays));
        Assert.Equal(400, (await w.Safeguarding.ReviewAsync(reviewer, report.Id, new ReviewMessageReportRequest("no-concern", null, false, 0), Now)).Status);

        // The conversation shows that the school removed the message.
        var opened = (await w.Messages.OpenAsync(Teacher, id, Now.AddHours(2))).Value!;
        Assert.Equal(("", true), (opened.Messages[1].Body, opened.Messages[1].Removed));
        // Ali is paused: no messages for three days, then again.
        var refused = await w.Messages.ReplyAsync(Ali, id, "Sorry", Now.AddHours(2));
        Assert.Equal((403, "Your messaging is paused until 1 Dec 2026."), (refused.Status, refused.Error));
        Assert.Equal(403, (await w.Messages.StartAsync(Ali, "Student", new StartConversationRequest([Teacher], "Sorry", "Sorry"), Now.AddHours(2))).Status);
        Assert.Single((await w.Safeguarding.QueueAsync(reviewer, false, 0, Now.AddHours(2))).Value!.Pauses);
        Assert.True((await w.Messages.ReplyAsync(Ali, id, "Sorry", Now.AddDays(4))).Ok);

        // Lifted early.
        var pause = w.Store.Pauses.Single();
        Assert.True((await w.Safeguarding.LiftPauseAsync(reviewer, pause.Id, Now.AddHours(3))).Ok);
        Assert.False(pause.IsActive(Now.AddHours(3)));
        Assert.Single((await w.Safeguarding.QueueAsync(reviewer, true, 0, Now)).Value!.Reports);
    }

    [Fact]
    public async Task Students_CanBeKeptToReplying()
    {
        var w = new World();
        var reviewer = new SafeguardingActor(Admin, "Admin", School);
        Assert.True((await w.Safeguarding.SettingsAsync(reviewer)).Value!.StudentsMayStart);
        Assert.Equal(403, (await w.Safeguarding.SaveSettingsAsync(new SafeguardingActor(Teacher, "Faculty", School), new SaveMessagingSettingsRequest("x", false))).Status);
        var saved = await w.Safeguarding.SaveSettingsAsync(reviewer, new SaveMessagingSettingsRequest("Fight after school\nfight after school", false));
        Assert.Equal(("fight after school", false), (saved.Value!.WatchWords, saved.Value.StudentsMayStart));

        var refused = await w.Messages.StartAsync(Ali, "Student", new StartConversationRequest([Teacher], "Question", "Hello"), Now);
        Assert.Equal((403, "Students at this school can reply to messages but not start new conversations."), (refused.Status, refused.Error));
        var id = (await w.Messages.StartAsync(Teacher, "Faculty", new StartConversationRequest([Ali], "Question", "Any questions?"), Now)).Value!.ConversationIds[0];
        Assert.True((await w.Messages.ReplyAsync(Ali, id, "Yes, one", Now)).Ok); // replying is fine
    }

    // ── fakes ──

    private sealed class World
    {
        public readonly Queries Q = new();
        public readonly Store Store = new();
        public readonly Notifications Notifications = new();
        public readonly MessageSafeguardingService Safeguarding;
        public readonly MessagingService Messages;

        public World()
        {
            Store.Q = Q;
            void Person(Guid id, string name, string role, Guid tenant) { Q.People[id] = new ConversationPersonDto(id, name, role); Store.Tenants[id] = tenant; }
            Person(Teacher, "Teacher", "Faculty", School);
            Person(Ali, "Ali Raza", "Student", School);
            Person(Sara, "Sara Malik", "Student", School);
            Person(Admin, "Mr Shah", "Admin", School);
            Person(OtherAdmin, "Ms Other", "Admin", OtherSchool);
            MessageContactDto C(Guid id) => new(id, Q.People[id].Name, Q.People[id].Role, null, null);
            Q.Contacts[Teacher] = [C(Ali), C(Sara)];
            Q.Contacts[Ali] = [C(Teacher)];
            Store.Reviewers[School] = [Admin];
            Safeguarding = new MessageSafeguardingService(Store, Q, Notifications);
            Messages = new MessagingService(Q, Notifications, safeguarding: Safeguarding);
        }
    }

    private sealed class Queries : IMessagingQueries
    {
        public readonly Dictionary<Guid, List<MessageContactDto>> Contacts = new();
        public readonly Dictionary<Guid, ConversationPersonDto> People = new();
        public readonly List<Conversation> Conversations = [];
        public readonly List<ConversationMessage> Messages = [];

        public Task<IReadOnlyList<MessageContactDto>> ContactsAsync(Guid userId, string role, string? search, int limit, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<MessageContactDto>>(Contacts.GetValueOrDefault(userId) ?? []);
        public Task<IReadOnlyDictionary<Guid, ConversationPersonDto>> PeopleAsync(IReadOnlyCollection<Guid> userIds, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyDictionary<Guid, ConversationPersonDto>>(People.Where(p => userIds.Contains(p.Key)).ToDictionary(p => p.Key, p => p.Value));
        public Task<IReadOnlyList<ConversationSummaryDto>> InboxAsync(Guid userId, bool archived, int skip, int take, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<int> UnreadConversationsAsync(Guid userId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<Conversation?> ConversationAsync(Guid conversationId, CancellationToken ct = default) => Task.FromResult(Conversations.FirstOrDefault(c => c.Id == conversationId));
        public Task<IReadOnlyList<ConversationMessage>> MessagesAsync(Guid conversationId, int take, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<ConversationMessage>>(Messages.Where(m => m.ConversationId == conversationId).OrderBy(m => m.CreatedAt).TakeLast(take).ToList());
        public void Add(Conversation conversation) => Conversations.Add(conversation);
        public void Add(ConversationMessage message) => Messages.Add(message);
        public Task<int> SaveChangesAsync(CancellationToken ct = default) => Task.FromResult(1);
        public List<ConversationMessage> All => Messages;
    }

    private sealed class Store : ISafeguardingStore
    {
        public Queries? Q;
        public readonly Dictionary<Guid, Guid> Tenants = new();
        public readonly Dictionary<Guid, List<Guid>> Reviewers = new();
        public readonly List<MessagingSettings> Settings = [];
        public readonly List<MessageReport> Reports = [];
        public readonly List<MessagingPause> Pauses = [];
        public readonly List<ConversationMessage> Messages = [];
        private Queries Queries => Q ?? throw new InvalidOperationException();

        public Task<Guid?> TenantOfAsync(Guid userId, CancellationToken ct = default) => Task.FromResult<Guid?>(Tenants.TryGetValue(userId, out var t) ? t : null);
        public Task<MessagingSettings?> SettingsAsync(Guid? tenantId, CancellationToken ct = default) => Task.FromResult(Settings.FirstOrDefault(s => s.TenantId == tenantId));
        public Task<MessagingPause?> ActivePauseAsync(Guid userId, DateTime now, CancellationToken ct = default)
            => Task.FromResult(Pauses.Where(p => p.UserId == userId && p.IsActive(now)).OrderByDescending(p => p.Until).FirstOrDefault());
        public Task<MessagingPause?> PauseAsync(Guid pauseId, CancellationToken ct = default) => Task.FromResult(Pauses.FirstOrDefault(p => p.Id == pauseId));
        public Task<IReadOnlyList<MessagingPause>> ActivePausesAsync(Guid? tenantId, bool everySchool, DateTime now, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<MessagingPause>>(Pauses.Where(p => p.IsActive(now) && (everySchool || Tenants.GetValueOrDefault(p.UserId) == tenantId)).ToList());
        public Task<ConversationMessage?> MessageAsync(Guid messageId, CancellationToken ct = default) => Task.FromResult(All().FirstOrDefault(m => m.Id == messageId));
        public Task<IReadOnlyDictionary<Guid, ConversationMessage>> MessagesAsync(IReadOnlyCollection<Guid> messageIds, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyDictionary<Guid, ConversationMessage>>(All().Where(m => messageIds.Contains(m.Id)).ToDictionary(m => m.Id));
        public Task<IReadOnlyDictionary<Guid, string>> SubjectsAsync(IReadOnlyCollection<Guid> conversationIds, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyDictionary<Guid, string>>(new Dictionary<Guid, string>());
        public Task<IReadOnlyList<ConversationMessage>> AroundAsync(Guid conversationId, DateTime at, int before, int after, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<ConversationMessage>>(All().Where(m => m.ConversationId == conversationId).OrderBy(m => m.CreatedAt).ToList());
        public Task<bool> HasOpenReportAsync(Guid messageId, Guid reportedByUserId, CancellationToken ct = default)
            => Task.FromResult(Reports.Any(r => r.MessageId == messageId && r.ReportedByUserId == reportedByUserId && r.Status == MessageReportStatus.Open));
        public Task<MessageReport?> ReportAsync(Guid reportId, CancellationToken ct = default) => Task.FromResult(Reports.FirstOrDefault(r => r.Id == reportId));
        public Task<IReadOnlyList<MessageReport>> ReportsOfMessageAsync(Guid messageId, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<MessageReport>>(Reports.Where(r => r.MessageId == messageId).ToList());
        public Task<IReadOnlyList<MessageReport>> ReportsOfConversationAsync(Guid conversationId, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<MessageReport>>(Reports.Where(r => r.ConversationId == conversationId).ToList());
        public Task<int> ReportsAboutSenderAsync(Guid senderUserId, CancellationToken ct = default)
            => Task.FromResult(Reports.Where(r => r.SenderUserId == senderUserId).Select(r => r.MessageId).Distinct().Count());
        public Task<IReadOnlyList<MessageReport>> ReportsAsync(Guid? tenantId, bool everySchool, MessageReportStatus status, int skip, int take, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<MessageReport>>(Reports.Where(r => r.Status == status && (everySchool || r.TenantId == tenantId)).Skip(skip).Take(take).ToList());
        public Task<int> OpenCountAsync(Guid? tenantId, bool everySchool, CancellationToken ct = default)
            => Task.FromResult(Reports.Count(r => r.Status == MessageReportStatus.Open && (everySchool || r.TenantId == tenantId)));
        public Task<IReadOnlyList<Guid>> ReviewersAsync(Guid? tenantId, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<Guid>>(tenantId is { } t && Reviewers.TryGetValue(t, out var list) ? list : []);
        public void Add(MessageReport report) => Reports.Add(report);
        public void Add(MessagingPause pause) => Pauses.Add(pause);
        public void Add(MessagingSettings settings) => Settings.Add(settings);
        public Task SaveChangesAsync(CancellationToken ct = default) => Task.CompletedTask;

        private IEnumerable<ConversationMessage> All() => Q?.All ?? Messages;
    }

    private sealed class Notifications : INotificationService
    {
        public readonly List<(string Title, string Body, NotificationType Type, IReadOnlyList<Guid> To)> Sent = [];
        public Task<Guid> SendSystemAsync(string title, string body, NotificationType type, IReadOnlyList<Guid> recipientUserIds, CancellationToken ct = default)
        {
            if (type == NotificationType.Pastoral) Sent.Add((title, body, type, recipientUserIds));
            return Task.FromResult(Guid.NewGuid());
        }
        public Task<Guid> SendAsync(SendNotificationRequest request, Guid senderUserId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<bool> DeactivateAsync(Guid notificationId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<NotificationResponse>> GetInboxAsync(Guid userId, bool unreadOnly = false, int page = 0, int pageSize = 20, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<NotificationBadgeResponse> GetBadgeAsync(Guid userId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<bool> MarkReadAsync(Guid notificationId, Guid userId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task MarkAllReadAsync(Guid userId, CancellationToken ct = default) => throw new NotSupportedException();
    }
}
