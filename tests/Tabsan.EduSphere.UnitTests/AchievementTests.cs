using Microsoft.Extensions.Configuration;
using Tabsan.EduSphere.Application.Achievements;
using Tabsan.EduSphere.Domain.Achievements;
using Tabsan.EduSphere.Domain.Lms;

namespace Tabsan.EduSphere.UnitTests;

/// <summary>
/// Badges, certificates and portfolios: who makes and gives badges, completion badges given by the course once, taking a
/// badge back (its link then says so), certificates only for their owner or by the award's code, Open Badges output, and
/// portfolios: only one's own work and badges go in, who sees them, sharing by link and moving entries.
/// </summary>
public class AchievementTests
{
    private static readonly DateTime Now = new(2026, 11, 28, 9, 0, 0, DateTimeKind.Utc);
    private static readonly Guid School = Guid.NewGuid(), Dept = Guid.NewGuid(), Course = Guid.NewGuid(), Module = Guid.NewGuid();
    private static readonly Guid Teacher = Guid.NewGuid(), OtherTeacher = Guid.NewGuid(), Admin = Guid.NewGuid(), Ali = Guid.NewGuid(), Sara = Guid.NewGuid(),
        Outsider = Guid.NewGuid(), AliProfile = Guid.NewGuid();

    private static AchievementActor As(Guid user, string role) => new(user, role, School);

    [Fact]
    public void Badge_ChecksItsRule_AndAwardCodesAreUnguessable()
    {
        var badge = new Badge(School, null, Admin);
        Assert.Throws<ArgumentException>(() => badge.Update("Reader", null, null, null, null, BadgeRule.CourseCompletion, null, false)); // a school badge is given by hand
        var course = new Badge(School, Course, Teacher);
        Assert.Throws<ArgumentException>(() => course.Update("Week 1", null, null, null, null, BadgeRule.ModuleCompletion, null, false));
        course.Update("Week 1", null, null, "ROCKET", "#AABBCC", BadgeRule.ModuleCompletion, Module, true);
        Assert.Equal(("rocket", "#aabbcc", Module), (course.Emblem, course.Color, course.ModuleId));
        course.Update("Week 1", null, null, "unicorn", "red", BadgeRule.Manual, Module, true);
        Assert.Equal(("star", "#0d6efd", (Guid?)null), (course.Emblem, course.Color, course.ModuleId));
        var codes = Enumerable.Range(0, 200).Select(_ => BadgeAward.NewCode()).ToList();
        Assert.Equal(200, codes.Distinct().Count());
        Assert.All(codes, c => Assert.Matches("^[a-z0-9]{16}$", c));
    }

    [Fact]
    public async Task Teachers_MakeAndGiveTheirCoursesBadges_ToTheirStudentsOnly()
    {
        var w = new World();
        Assert.Equal(403, (await w.Service.BadgesAsync(As(Ali, "Student"), Course)).Status);
        Assert.Equal(403, (await w.Service.BadgesAsync(As(OtherTeacher, "Faculty"), Course)).Status);
        Assert.Equal(403, (await w.Service.SaveBadgeAsync(As(Teacher, "Faculty"), null, new SaveBadgeRequest(null, "Reader", null, null, null, null, "Manual", null, false), Now)).Status);

        var made = await w.Service.SaveBadgeAsync(As(Teacher, "Faculty"), null, new SaveBadgeRequest(Course, "Helpful", "Helps others", "Help three classmates", "heart", "#ff0000", "Manual", null, true), Now);
        Assert.Equal(201, made.Status);
        var badge = made.Value!;
        Assert.Equal(400, (await w.Service.AwardAsync(As(Teacher, "Faculty"), badge.Id, new AwardBadgeRequest([Ali, Outsider], null), Now)).Status);
        Assert.Equal(2, (await w.Service.AwardAsync(As(Teacher, "Faculty"), badge.Id, new AwardBadgeRequest([Ali, Sara, Ali], "Well done"), Now)).Value);
        Assert.Equal(0, (await w.Service.AwardAsync(As(Teacher, "Faculty"), badge.Id, new AwardBadgeRequest([Ali], null), Now)).Value); // once each
        Assert.Equal(2, w.Notifications);

        var list = (await w.Service.BadgesAsync(As(Teacher, "Faculty"), Course)).Value!;
        Assert.Equal((1, 2, true), (list.Badges.Count, list.Badges[0].Awarded, list.CanManage));
        var awards = (await w.Service.AwardsAsync(As(Teacher, "Faculty"), badge.Id, null)).Value!;
        Assert.Equal(["Ali Raza", "Sara Malik"], awards.Candidates.Select(c => c.Name));
        Assert.All(awards.Awards, a => Assert.Equal("Ms Khan", a.AwardedBy));

        var mine = Assert.Single(await w.Service.MyBadgesAsync(Ali));
        Assert.Equal(("Helpful", "ENG7 — English", true, "Well done"), (mine.Name, mine.Course, mine.HasCertificate, mine.Note));
    }

    [Fact]
    public async Task CompletionBadges_AreGivenOnce_AndRevokedOnesAreNotGivenAgain()
    {
        var w = new World();
        var course = (await w.Service.SaveBadgeAsync(As(Teacher, "Faculty"), null, new SaveBadgeRequest(Course, "Finished English", null, null, "trophy", null, "CourseCompletion", null, true), Now)).Value!;
        var module = (await w.Service.SaveBadgeAsync(As(Teacher, "Faculty"), null, new SaveBadgeRequest(Course, "Week 1 done", null, null, null, null, "ModuleCompletion", Module, false), Now)).Value!;
        Assert.Equal(400, (await w.Service.SaveBadgeAsync(As(Teacher, "Faculty"), null, new SaveBadgeRequest(Course, "Bad", null, null, null, null, "ModuleCompletion", Guid.NewGuid(), false), Now)).Status);

        await w.Service.ProgressAsync(Course, AliProfile, [(Module, false)], false, Now);
        Assert.Empty(w.Store.Awards);
        await w.Service.ProgressAsync(Course, AliProfile, [(Module, true)], false, Now);
        Assert.Equal([module.Id], w.Store.Awards.Select(a => a.BadgeId));
        await w.Service.ProgressAsync(Course, AliProfile, [(Module, true)], true, Now);
        await w.Service.ProgressAsync(Course, AliProfile, [(Module, true)], true, Now);
        Assert.Equal(2, w.Store.Awards.Count);
        Assert.Null(w.Store.Awards.Single(a => a.BadgeId == course.Id).AwardedByUserId); // given by the course

        var award = w.Store.Awards.Single(a => a.BadgeId == course.Id);
        Assert.True((await w.Service.RevokeAsync(As(Teacher, "Faculty"), award.Id, Now)).Ok);
        await w.Service.ProgressAsync(Course, AliProfile, [(Module, true)], true, Now);
        Assert.Equal(2, w.Store.Awards.Count); // not given again by itself
        var check = (await w.Service.VerifyAsync(award.VerificationCode))!;
        Assert.Equal((false, "Ali Raza", "Finished English", "Hillside School"), (check.Valid, check.StudentName, check.BadgeName, check.School));
        Assert.Null(await w.Service.VerifyAsync("not-a-real-code!"));
    }

    [Fact]
    public async Task Certificates_ForTheirOwner_OrByTheAwardsCode()
    {
        var w = new World();
        var badge = (await w.Service.SaveBadgeAsync(As(Teacher, "Faculty"), null, new SaveBadgeRequest(Course, "Helpful", null, "Help others", null, null, "Manual", null, true), Now)).Value!;
        await w.Service.AwardAsync(As(Teacher, "Faculty"), badge.Id, new AwardBadgeRequest([Ali], null), Now);
        var award = w.Store.Awards.Single();

        var own = await w.Service.CertificateAsync(As(Ali, "Student"), award.Id, null);
        Assert.True(own.Ok);
        Assert.Equal("certificate-Helpful.pdf", own.Value.FileName);
        Assert.Equal(("Ali Raza", "Helpful", "https://portal.test/verify/" + award.VerificationCode), (w.Pdf.Student, w.Pdf.Badge, w.Pdf.Link));
        Assert.Equal(404, (await w.Service.CertificateAsync(As(Sara, "Student"), award.Id, null)).Status);
        Assert.True((await w.Service.CertificateAsync(As(Teacher, "Faculty"), award.Id, null)).Ok);
        Assert.True((await w.Service.CertificateAsync(null, null, award.VerificationCode)).Ok);

        var open = (Dictionary<string, object?>)(await w.Service.OpenBadgeAsync(award.VerificationCode))!;
        Assert.Equal(("Assertion", "https://portal.test/verify/" + award.VerificationCode, false), (open["type"], open["id"], open["revoked"]));
    }

    [Fact]
    public async Task Portfolios_TakeOnlyTheirOwnersWork_AndAreSeenAsShared()
    {
        var w = new World();
        var badge = (await w.Service.SaveBadgeAsync(As(Teacher, "Faculty"), null, new SaveBadgeRequest(Course, "Helpful", null, null, null, null, "Manual", null, false), Now)).Value!;
        await w.Service.AwardAsync(As(Teacher, "Faculty"), badge.Id, new AwardBadgeRequest([Ali, Sara], null), Now);
        var aliAward = w.Store.Awards.Single(a => a.UserId == Ali);
        var saraAward = w.Store.Awards.Single(a => a.UserId == Sara);

        var made = await w.Service.CreatePortfolioAsync(As(Ali, "Student"), new SavePortfolioRequest("My English", "<p>Best work</p><script>x</script>", null), Now);
        var id = made.Value!.Id;
        Assert.Equal("<p>Best work</p>", w.Store.Portfolios.Single().Summary);

        Assert.Equal(201, (await w.Service.AddEntryAsync(As(Ali, "Student"), id, new AddPortfolioEntryRequest("Reflection", "What I learned", "<p>Commas!</p>", null, null, null, null), Now)).Status);
        Assert.Equal(400, (await w.Service.AddEntryAsync(As(Ali, "Student"), id, new AddPortfolioEntryRequest("Reflection", "Empty", "<p> </p>", null, null, null, null), Now)).Status);
        Assert.Equal(201, (await w.Service.AddEntryAsync(As(Ali, "Student"), id, new AddPortfolioEntryRequest("Work", "My essay", null, w.AliWork, null, null, null), Now)).Status);
        Assert.Equal(400, (await w.Service.AddEntryAsync(As(Ali, "Student"), id, new AddPortfolioEntryRequest("Work", "Sara's essay", null, w.SaraWork, null, null, null), Now)).Status);
        Assert.Equal(201, (await w.Service.AddEntryAsync(As(Ali, "Student"), id, new AddPortfolioEntryRequest("Badge", "Badge", null, null, aliAward.Id, null, null), Now)).Status);
        Assert.Equal(400, (await w.Service.AddEntryAsync(As(Ali, "Student"), id, new AddPortfolioEntryRequest("Badge", "Badge", null, null, saraAward.Id, null, null), Now)).Status);
        Assert.Equal(400, (await w.Service.AddEntryAsync(As(Ali, "Student"), id, new AddPortfolioEntryRequest("Link", "Site", null, null, null, null, "javascript:alert(1)"), Now)).Status);
        Assert.Equal(404, (await w.Service.AddEntryAsync(As(Teacher, "Faculty"), id, new AddPortfolioEntryRequest("Reflection", "x", "<p>x</p>", null, null, null, null), Now)).Status);

        // Private: the teacher cannot see it, until it is shared with the school.
        Assert.Equal(404, (await w.Service.PortfolioAsync(As(Teacher, "Faculty"), id)).Status);
        Assert.Empty((await w.Service.SharedAsync(As(Teacher, "Faculty"), null)).Value!);
        await w.Service.UpdatePortfolioAsync(As(Ali, "Student"), id, new SavePortfolioRequest("My English", null, "School"));
        var seen = (await w.Service.PortfolioAsync(As(Teacher, "Faculty"), id)).Value!;
        Assert.Equal((false, null, 3), (seen.Mine, seen.ShareCode, seen.Entries.Count));
        Assert.Equal("My essay", seen.Entries[1].Title);
        Assert.Equal("Essay on rivers", seen.Entries[1].Work!.AssignmentTitle);
        Assert.Equal("Helpful", seen.Entries[2].Badge!.Name);
        Assert.Equal(404, (await w.Service.PortfolioAsync(As(Sara, "Student"), id)).Status); // other students never
        Assert.Single((await w.Service.SharedAsync(As(Teacher, "Faculty"), "ali")).Value!);

        // By link: a new code each time it is shared by link again.
        var shared = (await w.Service.UpdatePortfolioAsync(As(Ali, "Student"), id, new SavePortfolioRequest("My English", null, "Link"))).Value!;
        Assert.NotNull(shared.ShareCode);
        Assert.Equal("My English", (await w.Service.SharedPortfolioAsync(shared.ShareCode!))!.Title);
        await w.Service.UpdatePortfolioAsync(As(Ali, "Student"), id, new SavePortfolioRequest("My English", null, "Private"));
        Assert.Null(await w.Service.SharedPortfolioAsync(shared.ShareCode!));
        var again = (await w.Service.UpdatePortfolioAsync(As(Ali, "Student"), id, new SavePortfolioRequest("My English", null, "Link"))).Value!;
        Assert.NotEqual(shared.ShareCode, again.ShareCode);

        // Moving and removing.
        var entries = w.Store.Entries.OrderBy(e => e.Position).ToList();
        await w.Service.MoveEntryAsync(As(Ali, "Student"), entries[2].Id, up: true);
        Assert.Equal(["What I learned", "Badge", "My essay"], w.Store.Entries.OrderBy(e => e.Position).Select(e => e.Title));
        Assert.True((await w.Service.RemoveEntryAsync(As(Ali, "Student"), entries[0].Id)).Ok);
        Assert.Equal(2, w.Store.Entries.Count);
        Assert.Equal(403, (await w.Service.DeletePortfolioAsync(As(Teacher, "Faculty"), id)).Status);
        Assert.True((await w.Service.DeletePortfolioAsync(As(Ali, "Student"), id)).Ok);
    }

    // ── fakes ──

    private sealed class Pdf : ICourseCertificatePdf
    {
        public string? Student, Badge, Link;
        public byte[] Create(string studentName, string badgeName, string? course, string school, string? criteria, DateTime awardedAt, string verificationUrl)
        {
            (Student, Badge, Link) = (studentName, badgeName, verificationUrl);
            return "%PDF-1.4"u8.ToArray();
        }
    }

    private sealed class Notify : Tabsan.EduSphere.Application.Interfaces.INotificationService
    {
        public int Count;
        public Task<Guid> SendSystemAsync(string title, string body, Tabsan.EduSphere.Domain.Notifications.NotificationType type, IReadOnlyList<Guid> recipientUserIds, CancellationToken ct = default)
        { Count += recipientUserIds.Count; return Task.FromResult(Guid.NewGuid()); }
        public Task<Guid> SendAsync(Tabsan.EduSphere.Application.DTOs.Notifications.SendNotificationRequest request, Guid senderUserId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<bool> DeactivateAsync(Guid notificationId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<Tabsan.EduSphere.Application.DTOs.Notifications.NotificationResponse>> GetInboxAsync(Guid userId, bool unreadOnly = false, int page = 0, int pageSize = 20, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<Tabsan.EduSphere.Application.DTOs.Notifications.NotificationBadgeResponse> GetBadgeAsync(Guid userId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<bool> MarkReadAsync(Guid notificationId, Guid userId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task MarkAllReadAsync(Guid userId, CancellationToken ct = default) => throw new NotSupportedException();
    }

    private sealed class World
    {
        public readonly Store Store = new();
        public readonly Pdf Pdf = new();
        private readonly Notify _notify = new();
        public readonly AchievementService Service;
        public readonly Guid AliWork = Guid.NewGuid(), SaraWork = Guid.NewGuid();
        public int Notifications => _notify.Count;

        public World()
        {
            var config = new Microsoft.Extensions.Configuration.ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?> { ["Mobile:PortalBaseUrl"] = "https://portal.test/" }).Build();
            Service = new AchievementService(Store, Pdf, _notify, null, config);
            Store.Names[Teacher] = "Ms Khan";
            Store.Names[Ali] = "Ali Raza";
            Store.Names[Sara] = "Sara Malik";
            Store.Names[Outsider] = "Omar";
            Store.Students[AliProfile] = Ali;
            Store.Roster = [new AchievementStudent(Ali, AliProfile, "Ali Raza", "R-1"), new AchievementStudent(Sara, Guid.NewGuid(), "Sara Malik", "R-2")];
            Store.Work[AliWork] = new PortfolioWorkDto(AliWork, Ali, "Essay on rivers", "ENG7 — English", Now, "<p>Rivers…</p>", null, 18, 20);
            Store.Work[SaraWork] = new PortfolioWorkDto(SaraWork, Sara, "Essay on rivers", "ENG7 — English", Now, "<p>Mine</p>", null, null, 20);
        }
    }

    private sealed class Store : IAchievementStore
    {
        public readonly Dictionary<Guid, string> Names = new();
        public readonly Dictionary<Guid, Guid> Students = new();
        public List<AchievementStudent> Roster = [];
        public readonly List<Badge> Badges = [];
        public readonly List<BadgeAward> Awards = [];
        public readonly List<Portfolio> Portfolios = [];
        public readonly List<PortfolioEntry> Entries = [];
        public readonly Dictionary<Guid, PortfolioWorkDto> Work = new();

        public Task<Guid?> TenantOfAsync(Guid userId, CancellationToken ct = default) => Task.FromResult<Guid?>(School);
        public Task<string> SchoolNameAsync(Guid? tenantId, CancellationToken ct = default) => Task.FromResult("Hillside School");
        public Task<AchievementOffering?> OfferingAsync(Guid offeringId, CancellationToken ct = default)
            => Task.FromResult(offeringId == Course ? new AchievementOffering(Course, "ENG7", "English", "Term 1", School, Dept, Teacher) : null);
        public Task<IReadOnlyList<Guid>> DepartmentsOfAsync(Guid userId, string role, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<Guid>>(userId == Admin ? [Dept] : []);
        public Task<IReadOnlyList<AchievementStudent>> RosterAsync(Guid offeringId, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<AchievementStudent>>(Roster);
        public Task<IReadOnlyList<AchievementStudent>> StudentsAsync(Guid? tenantId, string? search, int limit, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<AchievementStudent>>(Roster);
        public Task<Guid?> UserOfStudentAsync(Guid studentProfileId, CancellationToken ct = default) => Task.FromResult<Guid?>(Students.TryGetValue(studentProfileId, out var u) ? u : null);
        public Task<IReadOnlyDictionary<Guid, string>> NamesAsync(IReadOnlyCollection<Guid> userIds, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyDictionary<Guid, string>>(Names.Where(n => userIds.Contains(n.Key)).ToDictionary(n => n.Key, n => n.Value));
        public Task<IReadOnlyList<BadgeModuleDto>> ModulesAsync(Guid offeringId, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<BadgeModuleDto>>([new BadgeModuleDto(Module, "Week 1")]);
        public Task<IReadOnlyDictionary<Guid, string>> CourseNamesAsync(IReadOnlyCollection<Guid> offeringIds, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyDictionary<Guid, string>>(offeringIds.Contains(Course) ? new Dictionary<Guid, string> { [Course] = "ENG7 — English" } : new Dictionary<Guid, string>());
        public Task<IReadOnlyList<Badge>> BadgesAsync(Guid? tenantId, Guid? offeringId, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<Badge>>(Badges.Where(b => b.OfferingId == offeringId || (b.OfferingId == null && offeringId != null)).ToList());
        public Task<IReadOnlyList<Badge>> AutomaticBadgesAsync(Guid offeringId, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<Badge>>(Badges.Where(b => b.OfferingId == offeringId && b.IsActive && b.Rule != BadgeRule.Manual).ToList());
        public Task<Badge?> BadgeAsync(Guid badgeId, CancellationToken ct = default) => Task.FromResult(Badges.FirstOrDefault(b => b.Id == badgeId));
        public Task<IReadOnlyDictionary<Guid, Badge>> BadgesByIdAsync(IReadOnlyCollection<Guid> badgeIds, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyDictionary<Guid, Badge>>(Badges.Where(b => badgeIds.Contains(b.Id)).ToDictionary(b => b.Id));
        public Task<IReadOnlyDictionary<Guid, int>> AwardCountsAsync(IReadOnlyCollection<Guid> badgeIds, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyDictionary<Guid, int>>(badgeIds.ToDictionary(id => id, id => Awards.Count(a => a.BadgeId == id && !a.IsRevoked)));
        public Task<IReadOnlyList<BadgeAward>> AwardsOfBadgeAsync(Guid badgeId, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<BadgeAward>>(Awards.Where(a => a.BadgeId == badgeId).ToList());
        public Task<IReadOnlyList<BadgeAward>> AwardsOfUserAsync(Guid userId, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<BadgeAward>>(Awards.Where(a => a.UserId == userId).ToList());
        public Task<BadgeAward?> AwardAsync(Guid awardId, CancellationToken ct = default) => Task.FromResult(Awards.FirstOrDefault(a => a.Id == awardId));
        public Task<BadgeAward?> AwardByCodeAsync(string code, CancellationToken ct = default) => Task.FromResult(Awards.FirstOrDefault(a => a.VerificationCode == code));
        public Task<IReadOnlyList<Portfolio>> PortfoliosOfAsync(Guid userId, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<Portfolio>>(Portfolios.Where(p => p.OwnerUserId == userId).ToList());
        public Task<Portfolio?> PortfolioAsync(Guid portfolioId, CancellationToken ct = default) => Task.FromResult(Portfolios.FirstOrDefault(p => p.Id == portfolioId));
        public Task<Portfolio?> PortfolioByCodeAsync(string code, CancellationToken ct = default) => Task.FromResult(Portfolios.FirstOrDefault(p => p.ShareCode == code));
        public Task<List<PortfolioEntry>> EntriesAsync(Guid portfolioId, CancellationToken ct = default) => Task.FromResult(Entries.Where(e => e.PortfolioId == portfolioId).ToList());
        public Task<IReadOnlyDictionary<Guid, int>> EntryCountsAsync(IReadOnlyCollection<Guid> portfolioIds, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyDictionary<Guid, int>>(portfolioIds.ToDictionary(id => id, id => Entries.Count(e => e.PortfolioId == id)));
        public Task<PortfolioEntry?> EntryAsync(Guid entryId, CancellationToken ct = default) => Task.FromResult(Entries.FirstOrDefault(e => e.Id == entryId));
        public Task<IReadOnlyList<Portfolio>> SharedPortfoliosAsync(Guid? tenantId, bool everySchool, string? search, int limit, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<Portfolio>>(Portfolios.Where(p => p.Visibility != PortfolioVisibility.Private
                && (search is null || Names.GetValueOrDefault(p.OwnerUserId, "").Contains(search, StringComparison.OrdinalIgnoreCase))).ToList());
        public Task<IReadOnlyList<PortfolioWorkDto>> WorkOfAsync(Guid userId, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<PortfolioWorkDto>>(Work.Values.Where(w => w.UserId == userId).ToList());
        public Task<IReadOnlyDictionary<Guid, PortfolioWorkDto>> WorkAsync(IReadOnlyCollection<Guid> submissionIds, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyDictionary<Guid, PortfolioWorkDto>>(Work.Where(w => submissionIds.Contains(w.Key)).ToDictionary(w => w.Key, w => w.Value));
        public Task<IReadOnlyDictionary<Guid, EditorImage>> FilesAsync(IReadOnlyCollection<Guid> fileIds, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyDictionary<Guid, EditorImage>>(new Dictionary<Guid, EditorImage>());
        public void Add(Badge badge) => Badges.Add(badge);
        public void Add(BadgeAward award) => Awards.Add(award);
        public void Add(Portfolio portfolio) => Portfolios.Add(portfolio);
        public void Add(PortfolioEntry entry) => Entries.Add(entry);
        public void Remove(Portfolio portfolio) => Portfolios.Remove(portfolio);
        public void Remove(PortfolioEntry entry) => Entries.Remove(entry);
        public Task SaveChangesAsync(CancellationToken ct = default) => Task.CompletedTask;
    }
}
