using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Tabsan.EduSphere.Application.Attendance;
using Tabsan.EduSphere.Application.DTOs.Notifications;
using Tabsan.EduSphere.Application.Interfaces;
using Tabsan.EduSphere.Domain.Attendance;
using Tabsan.EduSphere.Domain.Notifications;
using Xunit;

namespace Tabsan.EduSphere.UnitTests;

/// <summary>Absence alerts: parents told once per child per day, explanations, and the school's decision.</summary>
public class AbsenceAlertTests
{
    private static readonly DateTime Now = new(2026, 12, 2, 6, 0, 0, DateTimeKind.Utc);
    private static readonly Guid Child = Guid.NewGuid(), Parent = Guid.NewGuid(), Teacher = Guid.NewGuid(), Maths = Guid.NewGuid(), School = Guid.NewGuid();

    private static (AbsenceAlertService Service, FakeStore Store, FakeNotifications Sent) Make(Dictionary<string, string?>? settings = null)
    {
        var store = new FakeStore();
        var sent = new FakeNotifications();
        var config = new ConfigurationBuilder().AddInMemoryCollection(settings ?? new()).Build();
        return (new AbsenceAlertService(store, sent, config), store, sent);
    }

    [Fact]
    public async Task AParent_IsToldOnce_WithTheChildTheDayAndTheCourses()
    {
        var (service, store, sent) = Make();
        store.Pending.Add(new PendingAbsence(Child, Now.Date, 2, 1, [Maths]));

        (await service.NotifyDueAsync(Now)).Should().Be(1);
        sent.Messages.Should().ContainSingle();
        var (title, body, type, to) = sent.Messages[0];
        title.Should().Be("Fatima Sheikh was marked absent on Wed 2 Dec");
        body.Should().Contain("absent from 2 class(es) (Mathematics) on Wed 2 Dec and late to 1").And.Contain("More › Attendance");
        type.Should().Be(NotificationType.AttendanceAlert);
        to.Should().Equal(Parent);
        store.Notices.Should().ContainSingle(n => n.StudentProfileId == Child && n.ParentsTold == 1);

        // The store no longer reports the day once it has a notice, so nothing is sent twice.
        store.Pending.Clear();
        (await service.NotifyDueAsync(Now.AddMinutes(1))).Should().Be(0);
        sent.Messages.Should().HaveCount(1);
    }

    [Fact]
    public async Task OnlyRecentMarks_MadeLongEnoughAgo_AreAskedFor()
    {
        var (service, store, _) = Make(new() { ["AbsenceAlerts:DelayMinutes"] = "45" });
        await service.NotifyDueAsync(Now);
        store.AskedSince.Should().Be(Now.AddDays(-1));
        store.AskedUntil.Should().Be(Now.AddMinutes(-45));
        store.AskedFromDate.Should().Be(Now.Date.AddDays(-1));
    }

    [Fact]
    public async Task Lateness_CanBeLeftOut_AndAlertsTurnedOff()
    {
        var (service, store, sent) = Make(new() { ["AbsenceAlerts:IncludeLate"] = "false" });
        store.Pending.Add(new PendingAbsence(Child, Now.Date, 0, 2, [Maths]));
        (await service.NotifyDueAsync(Now)).Should().Be(0);
        sent.Messages.Should().BeEmpty();

        var (off, offStore, offSent) = Make(new() { ["AbsenceAlerts:Enabled"] = "false" });
        offStore.Pending.Add(new PendingAbsence(Child, Now.Date, 1, 0, [Maths]));
        (await off.NotifyDueAsync(Now)).Should().Be(0);
        offSent.Messages.Should().BeEmpty();
    }

    [Fact]
    public async Task AStudentWithoutLinkedParents_GetsANotice_ButNoMessage()
    {
        var (service, store, sent) = Make();
        store.ParentsOf.Clear();
        store.Pending.Add(new PendingAbsence(Child, Now.Date, 1, 0, [Maths]));
        (await service.NotifyDueAsync(Now)).Should().Be(1);
        sent.Messages.Should().BeEmpty();
        store.Notices.Should().ContainSingle(n => n.ParentsTold == 0);
    }

    [Fact]
    public async Task TheParent_Explains_AndTheSchool_Accepts_SoTheDayIsExcused()
    {
        var (service, store, _) = Make();
        var notice = new AbsenceNotice(Child, Now.Date, 2, 0, ["Mathematics"], 1, Now);
        store.Notices.Add(notice);

        var mine = await service.MineAsync(new AbsenceActor(Parent, "Parent", School), Now);
        mine.Value!.Should().ContainSingle().Which.CanExplain.Should().BeTrue();

        (await service.ExplainAsync(new AbsenceActor(Parent, "Parent", School), notice.Id, new ExplainAbsenceRequest("Other", ""), Now)).Status
            .Should().Be(400, "\"Other\" needs a note");
        var explained = await service.ExplainAsync(new AbsenceActor(Parent, "Parent", School), notice.Id, new ExplainAbsenceRequest("Illness", "Fever"), Now);
        explained.Ok.Should().BeTrue();
        explained.Value!.Status.Should().Be("Explained");
        explained.Value.Reason.Should().Be("Illness");

        var accepted = await service.ReviewAsync(new AbsenceActor(Teacher, "Faculty", School), notice.Id, new ReviewAbsenceRequest(true, "Get well soon"), Now);
        accepted.Value!.Status.Should().Be("Accepted");
        store.Excused.Should().Equal((Child, Now.Date));

        (await service.ExplainAsync(new AbsenceActor(Parent, "Parent", School), notice.Id, new ExplainAbsenceRequest("Travel", null), Now)).Status
            .Should().Be(400, "the school has decided");
    }

    [Fact]
    public async Task OtherFamilies_AndOtherTeachers_CannotSeeOrChangeIt()
    {
        var (service, store, _) = Make();
        var notice = new AbsenceNotice(Child, Now.Date, 1, 0, ["Mathematics"], 1, Now);
        store.Notices.Add(notice);

        (await service.ExplainAsync(new AbsenceActor(Guid.NewGuid(), "Parent", School), notice.Id, new ExplainAbsenceRequest("Illness", null), Now)).Status.Should().Be(404);
        (await service.ExplainAsync(new AbsenceActor(Teacher, "Faculty", School), notice.Id, new ExplainAbsenceRequest("Illness", null), Now)).Status.Should().Be(403);
        (await service.ReviewAsync(new AbsenceActor(Guid.NewGuid(), "Faculty", School), notice.Id, new ReviewAbsenceRequest(false, null), Now)).Status.Should().Be(404);
        (await service.ReviewAsync(new AbsenceActor(Guid.NewGuid(), "Admin", Guid.NewGuid()), notice.Id, new ReviewAbsenceRequest(false, null), Now)).Status.Should().Be(404);
        (await service.ListAsync(new AbsenceActor(Parent, "Parent", School), null, Now)).Status.Should().Be(403);
        (await service.MineAsync(new AbsenceActor(Teacher, "Faculty", School), Now)).Status.Should().Be(403);
    }

    [Fact]
    public async Task Staff_CannotAcceptBeforeTheFamilyExplains_ButCanFilterByStatus()
    {
        var (service, store, _) = Make();
        var notice = new AbsenceNotice(Child, Now.Date, 1, 0, ["Mathematics"], 1, Now);
        store.Notices.Add(notice);
        var admin = new AbsenceActor(Guid.NewGuid(), "Admin", School);

        (await service.ReviewAsync(admin, notice.Id, new ReviewAbsenceRequest(true, null), Now)).Status.Should().Be(400);
        (await service.ListAsync(admin, "Unexplained", Now)).Value!.Should().ContainSingle();
        (await service.ListAsync(admin, "Explained", Now)).Value!.Should().BeEmpty();
        (await service.ListAsync(admin, "Nonsense", Now)).Status.Should().Be(400);
    }

    private sealed class FakeStore : IAbsenceStore
    {
        public readonly List<PendingAbsence> Pending = [];
        public readonly List<AbsenceNotice> Notices = [];
        public readonly Dictionary<Guid, List<Guid>> ParentsOf = new() { [Child] = [Parent] };
        public readonly List<(Guid, DateTime)> Excused = [];
        public DateTime AskedSince, AskedUntil, AskedFromDate;

        public Task<IReadOnlyList<PendingAbsence>> PendingAsync(DateTime since, DateTime until, DateTime fromDate, CancellationToken ct = default)
        {
            (AskedSince, AskedUntil, AskedFromDate) = (since, until, fromDate);
            return Task.FromResult<IReadOnlyList<PendingAbsence>>(Pending.Where(p => Notices.All(n => n.StudentProfileId != p.StudentProfileId || n.Date != p.Date)).ToList());
        }
        public Task<IReadOnlyDictionary<Guid, string>> CourseTitlesAsync(IReadOnlyCollection<Guid> offeringIds, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyDictionary<Guid, string>>(new Dictionary<Guid, string> { [Maths] = "Mathematics" });
        public Task<IReadOnlyDictionary<Guid, AbsenceStudent>> StudentsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyDictionary<Guid, AbsenceStudent>>(new Dictionary<Guid, AbsenceStudent> { [Child] = new(Child, "Fatima Sheikh", "TMS-09-01", School) });
        public Task<IReadOnlyList<Guid>> ParentUserIdsAsync(Guid studentProfileId, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<Guid>>(ParentsOf.GetValueOrDefault(studentProfileId) ?? []);
        public Task<IReadOnlyList<Guid>> StudentsForAsync(Guid userId, string role, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<Guid>>(role == "Parent" && userId == Parent ? [Child] : []);
        public Task<IReadOnlyList<Guid>> StudentsTaughtByAsync(Guid facultyUserId, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<Guid>>(facultyUserId == Teacher ? [Child] : []);
        public Task<List<AbsenceNotice>> NoticesAsync(IReadOnlyCollection<Guid>? ids, Guid? tenantId, DateTime fromDate, CancellationToken ct = default)
            => Task.FromResult(Notices.Where(n => (ids == null || ids.Contains(n.StudentProfileId)) && (tenantId == null || tenantId == School) && n.Date >= fromDate).ToList());
        public Task<AbsenceNotice?> NoticeAsync(Guid id, CancellationToken ct = default) => Task.FromResult(Notices.FirstOrDefault(n => n.Id == id));
        public Task<int> ExcuseAsync(Guid studentProfileId, DateTime date, Guid byUserId, string remark, CancellationToken ct = default)
        {
            Excused.Add((studentProfileId, date));
            return Task.FromResult(1);
        }
        public Task<IReadOnlyDictionary<Guid, string>> NamesAsync(IReadOnlyCollection<Guid> userIds, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyDictionary<Guid, string>>(new Dictionary<Guid, string> { [Parent] = "Demo Parent", [Teacher] = "Mr. Ali" });
        public void Add(object entity) => Notices.Add((AbsenceNotice)entity);
        public Task SaveAsync(CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class FakeNotifications : INotificationService
    {
        public readonly List<(string Title, string Body, NotificationType Type, IReadOnlyList<Guid> To)> Messages = [];
        public Task<Guid> SendSystemAsync(string title, string body, NotificationType type, IReadOnlyList<Guid> recipientUserIds, CancellationToken ct = default)
        {
            Messages.Add((title, body, type, recipientUserIds));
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
