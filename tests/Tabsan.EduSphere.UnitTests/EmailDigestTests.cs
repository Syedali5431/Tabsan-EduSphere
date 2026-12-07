using FluentAssertions;
using Microsoft.Extensions.Options;
using Tabsan.EduSphere.Application.DTOs.Notifications;
using Tabsan.EduSphere.Application.Interfaces;
using Tabsan.EduSphere.Application.Notifications;
using Tabsan.EduSphere.Domain.Interfaces;
using Tabsan.EduSphere.Domain.Notifications;

namespace Tabsan.EduSphere.UnitTests;

/// <summary>
/// Plan M19.6: the email summary goes out at the chosen hour in the person's own time zone (every day or on one day),
/// lists only unread notifications received since the last one, is skipped when there is nothing new, is tried again
/// after a failure, can be stopped with its signed link, and replaces single notification emails unless asked for both.
/// </summary>
public class EmailDigestTests
{
    // Wednesday 2 December 2026, 09:00 UTC = 14:00 in Karachi (UTC+5).
    private static readonly DateTime Now = new(2026, 12, 2, 9, 0, 0, DateTimeKind.Utc);
    private const string Karachi = "Asia/Karachi";
    private static readonly Guid Sara = Guid.NewGuid(), NoEmail = Guid.NewGuid();

    private sealed class Store : IEmailDigestStore
    {
        public readonly List<EmailDigestSetting> Settings = [];
        public readonly List<(Guid User, DigestItem Item, bool Read)> Inbox = [];
        public readonly Dictionary<Guid, DigestPerson> People = new()
        {
            [Sara] = new(Sara, "sara@example.com", "Sara Ahmed", true),
            [NoEmail] = new(NoEmail, null, "No Email", true)
        };

        public Task<EmailDigestSetting?> GetAsync(Guid userId, CancellationToken ct = default) => Task.FromResult(Settings.FirstOrDefault(s => s.UserId == userId));
        public Task<List<EmailDigestSetting>> DueAsync(DateTime now, int take, CancellationToken ct = default)
            => Task.FromResult(Settings.Where(s => s.IsDue(now)).OrderBy(s => s.NextDueAt).Take(take).ToList());
        public Task<DigestPerson?> PersonAsync(Guid userId, CancellationToken ct = default) => Task.FromResult(People.GetValueOrDefault(userId));
        private IEnumerable<DigestItem> Unread(Guid userId, DateTime after, DateTime upTo)
            => Inbox.Where(i => i.User == userId && !i.Read && i.Item.CreatedAt > after && i.Item.CreatedAt <= upTo).Select(i => i.Item);
        public Task<List<DigestItem>> UnreadAsync(Guid userId, DateTime after, DateTime upTo, int take, CancellationToken ct = default)
            => Task.FromResult(Unread(userId, after, upTo).OrderByDescending(i => i.CreatedAt).Take(take).ToList());
        public Task<int> CountUnreadAsync(Guid userId, DateTime after, DateTime upTo, CancellationToken ct = default)
            => Task.FromResult(Unread(userId, after, upTo).Count());
        public Task<IReadOnlySet<Guid>> ReplacingSingleEmailsAsync(IReadOnlyCollection<Guid> userIds, CancellationToken ct = default)
            => Task.FromResult<IReadOnlySet<Guid>>(Settings.Where(s => userIds.Contains(s.UserId) && s.ReplacesSingleEmails).Select(s => s.UserId).ToHashSet());
        public void Add(EmailDigestSetting setting) => Settings.Add(setting);
        public Task SaveAsync(CancellationToken ct = default) => Task.CompletedTask;

        public void Notify(Guid user, string title, DateTime at, NotificationType type = NotificationType.General, bool read = false, string body = "Body")
            => Inbox.Add((user, new DigestItem(Guid.NewGuid(), title, body, type, at), read));
    }

    private sealed class Mail : IEmailSender
    {
        public readonly List<(string To, string Subject, string Html)> Sent = [];
        public bool Fail { get; set; }
        public Task SendAsync(string to, string subject, string htmlBody, CancellationToken ct = default) => SendAsync(to, subject, htmlBody, null, ct);
        public Task SendAsync(string to, string subject, string htmlBody, IEnumerable<string>? cc, CancellationToken ct = default)
        {
            if (Fail) throw new InvalidOperationException("SMTP is down");
            Sent.Add((to, subject, htmlBody));
            return Task.CompletedTask;
        }
    }

    private static EmailDigestService Service(Store store, Mail? mail, string portal = "https://school.example.com")
        => new(store, Options.Create(new EmailDigestOptions { PortalBaseUrl = portal, SigningKey = "test-key-0123456789", MaxItems = 4 }), mail);

    [Fact]
    public void Next_time_is_the_chosen_hour_in_the_persons_time_zone_daily_or_on_the_chosen_day()
    {
        var s = new EmailDigestSetting(Sara, Now);
        s.Change(DigestFrequency.Daily, DayOfWeek.Friday, 17, Karachi, false, Now);
        s.NextDueAt.Should().Be(new DateTime(2026, 12, 2, 12, 0, 0, DateTimeKind.Utc), "17:00 in Karachi is 12:00 UTC, later today");

        s.Change(DigestFrequency.Daily, DayOfWeek.Friday, 7, Karachi, false, Now);
        s.NextDueAt.Should().Be(new DateTime(2026, 12, 3, 2, 0, 0, DateTimeKind.Utc), "07:00 has passed in Karachi, so tomorrow");

        s.Change(DigestFrequency.Weekly, DayOfWeek.Friday, 17, Karachi, false, Now);
        s.NextDueAt.Should().Be(new DateTime(2026, 12, 4, 12, 0, 0, DateTimeKind.Utc), "the next Friday");

        s.Change(DigestFrequency.Daily, DayOfWeek.Friday, 17, "Not/AZone", false, Now);
        s.TimeZoneId.Should().Be("UTC");
        s.NextDueAt.Should().Be(new DateTime(2026, 12, 2, 17, 0, 0, DateTimeKind.Utc));

        s.Change(DigestFrequency.Off, DayOfWeek.Friday, 17, Karachi, false, Now);
        s.NextDueAt.Should().BeNull();
        FluentActions.Invoking(() => s.Change(DigestFrequency.Daily, DayOfWeek.Friday, 24, Karachi, false, Now)).Should().Throw<ArgumentException>();
    }

    [Fact]
    public async Task Turning_it_on_needs_an_email_address_and_leaves_out_older_notifications()
    {
        var store = new Store();
        var sut = Service(store, new Mail());

        var (_, error) = await sut.SaveAsync(NoEmail, new EmailDigestSaveRequest("Daily", 5, 17, Karachi, false), Now);
        error.Should().Contain("no email address");
        (await sut.SaveAsync(NoEmail, new EmailDigestSaveRequest("Off", 5, 17, Karachi, false), Now)).Error.Should().BeNull("turning it off always works");
        (await sut.SaveAsync(Sara, new EmailDigestSaveRequest("Hourly", 5, 17, Karachi, false), Now)).Error.Should().NotBeNull();

        store.Notify(Sara, "Old news", Now.AddHours(-2));
        var (dto, ok) = await sut.SaveAsync(Sara, new EmailDigestSaveRequest("daily", 5, 17, Karachi, false), Now);
        ok.Should().BeNull();
        dto!.Frequency.Should().Be("Daily");
        dto.EmailHint.Should().Be("s••••@example.com");
        dto.Waiting.Should().Be(0, "what came before it was turned on is not summarised");

        var off = Service(store, mail: null);
        (await off.SaveAsync(Sara, new EmailDigestSaveRequest("Weekly", 5, 17, Karachi, false), Now)).Error.Should().Contain("not available");
    }

    [Fact]
    public async Task Due_summary_lists_unread_notifications_since_the_last_one_encoded_and_grouped()
    {
        var store = new Store();
        var mail = new Mail();
        var sut = Service(store, mail);
        await sut.SaveAsync(Sara, new EmailDigestSaveRequest("Daily", 5, 17, Karachi, false), Now);
        store.Notify(Sara, "Oldest", Now.AddHours(1));
        store.Notify(Sara, "Sick-bay visit", Now.AddHours(2.7), NotificationType.Health);
        store.Notify(Sara, "<script>alert(1)</script>", Now.AddHours(2), NotificationType.Message, body: "Hi & bye");
        store.Notify(Sara, "Already read", Now.AddHours(2), read: true);
        store.Notify(Sara, "Homework due", Now.AddHours(2.5), NotificationType.DueReminder);
        store.Notify(Sara, "Results out", Now.AddHours(2.6), NotificationType.Result);

        (await sut.RunAsync(Now.AddHours(2.9))).Should().Be(0, "not due before 12:00 UTC");
        var due = new DateTime(2026, 12, 2, 12, 0, 0, DateTimeKind.Utc);
        (await sut.RunAsync(due)).Should().Be(1);

        var (to, subject, html) = mail.Sent.Single();
        to.Should().Be("sara@example.com");
        subject.Should().Be("Your EduSphere summary: 5 new notifications");
        html.Should().Contain("Hello Sara Ahmed").And.Contain("&lt;script&gt;alert(1)&lt;/script&gt;").And.Contain("Hi &amp; bye").And.NotContain("<script>");
        html.Should().NotContain("Already read");
        html.Should().Contain("Health and sick bay").And.Contain("… and 1 more", "only 4 are listed");
        html.IndexOf("Health and sick bay", StringComparison.Ordinal).Should().BeLessThan(html.IndexOf("Messages", StringComparison.Ordinal), "health comes first");
        html.Should().Contain("https://school.example.com/email-summary/stop?u=" + Sara.ToString("N"));
        html.Should().Contain("https://school.example.com/Portal/Messages").And.NotContain("/Portal/MedicalRecords", "a parent cannot open the staff page; health links to the inbox");

        var setting = store.Settings.Single();
        setting.LastSentCount.Should().Be(5);
        setting.CoveredUpTo.Should().Be(due);
        setting.NextDueAt.Should().Be(due.AddDays(1));

        // Nothing new the next day: no email, but it moves on.
        (await sut.RunAsync(due.AddDays(1))).Should().Be(0);
        mail.Sent.Should().HaveCount(1);
        setting.NextDueAt.Should().Be(due.AddDays(2));
    }

    [Fact]
    public async Task Failed_send_is_kept_and_the_same_notifications_are_tried_again()
    {
        var store = new Store();
        var mail = new Mail { Fail = true };
        var sut = Service(store, mail);
        await sut.SaveAsync(Sara, new EmailDigestSaveRequest("Daily", 5, 17, Karachi, false), Now);
        store.Notify(Sara, "Excursion consent needed", Now.AddHours(1), NotificationType.Excursions);
        var due = new DateTime(2026, 12, 2, 12, 0, 0, DateTimeKind.Utc);

        (await sut.RunAsync(due)).Should().Be(0);
        var setting = store.Settings.Single();
        setting.LastError.Should().Contain("SMTP is down");
        setting.CoveredUpTo.Should().Be(Now, "nothing was covered");

        mail.Fail = false;
        (await sut.RunAsync(due.AddDays(1))).Should().Be(1);
        mail.Sent.Single().Html.Should().Contain("Excursion consent needed");
        setting.LastError.Should().BeNull();
    }

    [Fact]
    public async Task Send_now_needs_it_on_and_waits_between_tries()
    {
        var store = new Store();
        var mail = new Mail();
        var sut = Service(store, mail);
        (await sut.SendNowAsync(Sara, Now)).Error.Should().Contain("Turn the email summary on");
        await sut.SaveAsync(Sara, new EmailDigestSaveRequest("Weekly", 5, 17, Karachi, false), Now);
        (await sut.SendNowAsync(Sara, Now)).Error.Should().Contain("nothing new");
        store.Notify(Sara, "Timetable changed", Now.AddMinutes(1));
        var (sent, error) = await sut.SendNowAsync(Sara, Now.AddMinutes(2));
        sent.Should().Be(1);
        error.Should().BeNull();
        mail.Sent.Single().Subject.Should().Be("Your weekly EduSphere summary: 1 new notification");
        store.Notify(Sara, "Another", Now.AddMinutes(3));
        (await sut.SendNowAsync(Sara, Now.AddMinutes(5))).Error.Should().Contain("few minutes ago");
    }

    [Fact]
    public async Task Signed_link_stops_the_summary_and_a_wrong_one_does_not()
    {
        var store = new Store();
        var sut = Service(store, new Mail());
        await sut.SaveAsync(Sara, new EmailDigestSaveRequest("Daily", 5, 17, Karachi, false), Now);

        (await sut.StopAsync(Sara, "forged", Now)).Should().BeFalse();
        (await sut.StopAsync(Sara, sut.StopToken(NoEmail), Now)).Should().BeFalse("a link for someone else");
        store.Settings.Single().IsOn.Should().BeTrue();

        (await sut.StopAsync(Sara, sut.StopToken(Sara), Now)).Should().BeTrue();
        store.Settings.Single().IsOn.Should().BeFalse();
        Service(new Store(), new Mail()).StopToken(Sara).Should().Be(sut.StopToken(Sara), "the same key signs the same link");
        new EmailDigestService(store, Options.Create(new EmailDigestOptions { SigningKey = "another-key" }), new Mail()).StopToken(Sara)
            .Should().NotBe(sut.StopToken(Sara));
    }

    [Fact]
    public async Task Summary_replaces_single_notification_emails_unless_both_are_asked_for()
    {
        var store = new Store();
        var sut = Service(store, new Mail());
        var both = Guid.NewGuid();
        store.People[both] = new(both, "both@example.com", "Both", true);
        var plain = Guid.NewGuid();
        await sut.SaveAsync(Sara, new EmailDigestSaveRequest("Daily", 5, 17, Karachi, false), Now);
        await sut.SaveAsync(both, new EmailDigestSaveRequest("Daily", 5, 17, Karachi, true), Now);

        var repo = new EmailRepo();
        var provider = new Provider();
        var notifications = new NotificationService(repo, emailDeliveryProvider: provider,
            emailOptions: Options.Create(new NotificationEmailOptions { Enabled = true }), digests: store);
        await notifications.SendSystemAsync("Hello", "Body", NotificationType.General, [Sara, both, plain]);

        repo.AskedFor.Should().BeEquivalentTo([both, plain]);
        provider.To.Should().BeEquivalentTo(["both@example.com", "plain@example.com"]);
    }

    private sealed class Provider : IEmailDeliveryProvider
    {
        public readonly List<string> To = [];
        public string ProviderKey => "test";
        public Task SendHtmlAsync(string to, string subject, string htmlBody, CancellationToken ct = default) { To.Add(to); return Task.CompletedTask; }
        public Task SendTemplateAsync(string to, string subject, string templateName, IDictionary<string, string> tokens, CancellationToken ct = default) { To.Add(to); return Task.CompletedTask; }
    }

    private sealed class EmailRepo : INotificationRepository
    {
        public List<Guid> AskedFor { get; } = [];
        public Task<Notification?> GetByIdAsync(Guid id, CancellationToken ct = default) => Task.FromResult<Notification?>(null);
        public Task AddAsync(Notification notification, CancellationToken ct = default) => Task.CompletedTask;
        public void Update(Notification notification) { }
        public Task<IReadOnlyList<NotificationRecipient>> GetForUserAsync(Guid userId, bool unreadOnly = false, int skip = 0, int take = 20, bool asNoTracking = false, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<NotificationRecipient>>([]);
        public Task<int> GetUnreadCountAsync(Guid userId, CancellationToken ct = default) => Task.FromResult(0);
        public Task<NotificationRecipient?> GetRecipientAsync(Guid notificationId, Guid userId, CancellationToken ct = default) => Task.FromResult<NotificationRecipient?>(null);
        public Task<IReadOnlyList<string>> GetActiveUserEmailsAsync(IReadOnlyList<Guid> userIds, CancellationToken ct = default)
        {
            AskedFor.AddRange(userIds);
            return Task.FromResult<IReadOnlyList<string>>(userIds.Select(id => id == Sara ? "sara@example.com" : AskedFor.IndexOf(id) == 0 ? "both@example.com" : "plain@example.com").ToList());
        }
        public Task<IReadOnlyList<string>> GetActiveUserPhoneNumbersAsync(IReadOnlyList<Guid> userIds, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<string>>([]);
        public Task AddRecipientsAsync(IEnumerable<NotificationRecipient> recipients, CancellationToken ct = default) => Task.CompletedTask;
        public void UpdateRecipient(NotificationRecipient recipient) { }
        public Task<int> SaveChangesAsync(CancellationToken ct = default) => Task.FromResult(0);
    }
}
