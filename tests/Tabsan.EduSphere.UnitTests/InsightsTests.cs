using Tabsan.EduSphere.Application.Insights;
using Tabsan.EduSphere.Application.Interfaces;
using Tabsan.EduSphere.Application.DTOs.Notifications;
using Tabsan.EduSphere.Domain.Insights;
using Tabsan.EduSphere.Domain.Notifications;

namespace Tabsan.EduSphere.UnitTests;

/// <summary>Students at risk (the model, the kept checks, telling teachers once) and the report builder (filters, grouping, access, schedules).</summary>
public class InsightsTests
{
    private static readonly DateTime Now = new(2026, 11, 20, 9, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime TermStart = Now.AddDays(-60);

    private static RiskSignals Good() => new(20, 19, 4, 0, 4, 0,
        [new(Now.AddDays(-30), 80), new(Now.AddDays(-20), 75), new(Now.AddDays(-10), 82)], Now.AddDays(-1), TermStart);

    // ═════════════════════════════════════════════════════════════════════════
    // The risk model
    // ═════════════════════════════════════════════════════════════════════════

    [Fact]
    public void GoodStudent_IsLowRisk_WithNoReasons()
    {
        var a = RiskModel.Assess(Good(), Now);
        Assert.Equal((0, RiskLevel.Low), (a.Score, a.Level));
        Assert.Empty(a.Reasons);
        Assert.Equal(95m, a.AttendancePercent);
        Assert.Equal(79m, a.AverageGrade);
        Assert.Equal(1, a.DaysInactive);
    }

    [Fact]
    public void StrugglingStudent_IsHighRisk_WithEveryReasonExplained()
    {
        var s = new RiskSignals(20, 10, 4, 2, 2, 2,
            [new(Now.AddDays(-40), 70), new(Now.AddDays(-30), 65), new(Now.AddDays(-10), 30), new(Now.AddDays(-5), 20)], Now.AddDays(-15), TermStart);
        var a = RiskModel.Assess(s, Now);
        Assert.Equal(RiskLevel.High, a.Level);
        Assert.Equal(["attendance", "missing", "marks", "inactive", "falling", "late"], a.Reasons.Select(r => r.Key));
        Assert.Equal(100, a.Score); // 105 points, capped
        Assert.Equal("Attended 50% of classes (10 of 20)", a.Reasons[0].Explain());
        Assert.Equal("2 of 4 assignments due have not been handed in", a.Reasons.Single(r => r.Key == "missing").Explain());
        Assert.Equal("Marks fell from 68% to 25% in the latest work", a.Reasons.Single(r => r.Key == "falling").Explain());
        Assert.Equal("No sign-in or course activity for 15 days", a.Reasons.Single(r => r.Key == "inactive").Explain());
    }

    [Fact]
    public void Thresholds_AndEarlyCourses()
    {
        // 74% attendance → 20 points (medium on its own needs 25): low.
        Assert.Equal((20, RiskLevel.Low), Score(Good() with { AttendedSessions = 74, AttendanceSessions = 100 }));
        // Plus one missing piece of four (a quarter, 20 points) → 40: medium.
        Assert.Equal((40, RiskLevel.Medium), Score(Good() with { AttendedSessions = 74, AttendanceSessions = 100, AssignmentsMissing = 1 }));
        // Fewer than 3 classes or 2 marks do not count yet.
        Assert.Equal(0, Score(Good() with { AttendanceSessions = 2, AttendedSessions = 0 }).Score);
        Assert.Equal(0, Score(Good() with { Grades = [new(Now, 10)] }).Score);
        // Never active: only once the course has run a week.
        Assert.Equal(20, Score(Good() with { LastActiveAt = null }).Score);
        Assert.Equal(0, Score(Good() with { LastActiveAt = null, CourseStartedAt = Now.AddDays(-3) }).Score);
        // Inactivity counts from the start of the course, not from a sign-in long before it.
        var since = RiskModel.Assess(Good() with { LastActiveAt = Now.AddDays(-90), CourseStartedAt = Now.AddDays(-10) }, Now);
        Assert.Equal(10, since.DaysInactive);
        Assert.Equal(5, since.Score);
        // Custom levels.
        Assert.Equal(RiskLevel.High, RiskModel.Assess(Good() with { LastActiveAt = null }, Now, new RiskModelOptions { HighScore = 20, MediumScore = 10 }).Level);

        static (int Score, RiskLevel Level) Score(RiskSignals s) { var a = RiskModel.Assess(s, Now); return (a.Score, a.Level); }
    }

    // ═════════════════════════════════════════════════════════════════════════
    // The kept checks: told once, follow-ups stand until the risk rises
    // ═════════════════════════════════════════════════════════════════════════

    [Fact]
    public void Flag_TellsOnce_AndFollowUpsStandUntilTheRiskRises()
    {
        var flag = new StudentRiskFlag(Guid.NewGuid(), Guid.NewGuid());
        Assert.False(flag.Record(RiskLevel.Medium, 30, "[]", Now));
        Assert.Equal(Now, flag.FlaggedAt);
        Assert.True(flag.Record(RiskLevel.High, 60, "[]", Now.AddHours(6)));
        flag.MarkNotified();
        Assert.False(flag.Record(RiskLevel.High, 65, "[]", Now.AddHours(12))); // told already
        Assert.Equal(Now, flag.FlaggedAt);

        // Back to low ends the episode; becoming high again tells again.
        flag.Record(RiskLevel.Low, 10, "[]", Now.AddDays(2));
        Assert.Null(flag.FlaggedAt);
        Assert.True(flag.Record(RiskLevel.High, 55, "[]", Now.AddDays(3)));

        // A follow-up at medium stands while medium, and is cleared when the risk rises to high.
        var other = new StudentRiskFlag(Guid.NewGuid(), Guid.NewGuid());
        Assert.Throws<InvalidOperationException>(() => other.Acknowledge(Guid.NewGuid(), null, Now));
        other.Record(RiskLevel.Medium, 30, "[]", Now);
        other.Acknowledge(Guid.NewGuid(), "  Spoke to her  ", Now);
        Assert.Equal(("Spoke to her", RiskLevel.Medium), (other.AcknowledgedNote, other.AcknowledgedLevel));
        other.Record(RiskLevel.Medium, 35, "[]", Now.AddHours(6));
        Assert.NotNull(other.AcknowledgedAt);
        Assert.True(other.Record(RiskLevel.High, 70, "[]", Now.AddHours(12)));
        Assert.Null(other.AcknowledgedAt);
        // Followed up at high: not told.
        var third = new StudentRiskFlag(Guid.NewGuid(), Guid.NewGuid());
        third.Record(RiskLevel.High, 70, "[]", Now);
        third.Acknowledge(Guid.NewGuid(), null, Now);
        Assert.False(third.Record(RiskLevel.High, 72, "[]", Now.AddHours(6)));
        Assert.Throws<ArgumentException>(() => third.Acknowledge(Guid.NewGuid(), new string('x', 501), Now));
    }

    [Fact]
    public async Task Service_TellsTheTeacherOnce_AndNotWhenTheyAreLooking()
    {
        var store = new FakeRiskStore();
        var notes = new FakeNotifications();
        var service = new AtRiskService(store, notes);

        Assert.Equal(1, await service.CheckAllAsync(Now));
        Assert.Single(notes.Sent);
        Assert.Contains("Struggling Sam", notes.Sent[0].Body);
        Assert.Equal([store.Offering.TeacherUserId!.Value], notes.Sent[0].To);
        Assert.Equal(0, await service.CheckAllAsync(Now.AddHours(6))); // told already
        Assert.Single(notes.Sent);

        // The teacher sees the list (most at risk first, with reasons).
        var teacher = new InsightActor(store.Offering.TeacherUserId!.Value, "Faculty", null);
        var course = await service.CourseAsync(teacher, store.Offering.OfferingId, Now);
        Assert.True(course.Ok);
        Assert.Equal(["Struggling Sam", "Good Gita"], course.Value!.Students.Select(s => s.Name));
        Assert.Equal((1, 0, 1), (course.Value.High, course.Value.Medium, course.Value.Low));
        Assert.Contains(course.Value.Students[0].Reasons, r => r.Key == "attendance");

        // A new high-risk student while the teacher looks: not told later either.
        store.Students.Add(new RiskStudentSignals(Guid.NewGuid(), Guid.NewGuid(), "Quiet Quinn", "R-3", Good() with { LastActiveAt = null, AssignmentsMissing = 4 }));
        Assert.True((await service.CourseAsync(teacher, store.Offering.OfferingId, Now.AddHours(7))).Ok);
        Assert.Equal(0, await service.CheckAllAsync(Now.AddHours(8)));

        // Following up; other teachers and students cannot see the course.
        var sam = course.Value.Students[0].StudentProfileId;
        var ack = await service.AcknowledgeAsync(teacher, store.Offering.OfferingId, sam, "Called home", Now.AddHours(9));
        Assert.True(ack.Ok);
        Assert.Equal(("Called home", "Ms Teacher"), (ack.Value!.AcknowledgedNote, ack.Value.AcknowledgedBy));
        Assert.Equal(400, (await service.AcknowledgeAsync(teacher, store.Offering.OfferingId, store.Students[1].StudentProfileId, null, Now)).Status); // low risk
        Assert.Equal(403, (await service.CourseAsync(new InsightActor(Guid.NewGuid(), "Faculty", null), store.Offering.OfferingId, Now)).Status);
        Assert.Equal(403, (await service.CourseAsync(new InsightActor(Guid.NewGuid(), "Student", null), store.Offering.OfferingId, Now)).Status);
        Assert.Equal(404, (await service.CourseAsync(teacher, Guid.NewGuid(), Now)).Status);

        // The overview counts from the kept checks.
        var overview = await service.OverviewAsync(new InsightActor(Guid.NewGuid(), "SuperAdmin", null), Now);
        Assert.Equal(2, overview.Value!.Courses.Single().High);
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Report builder: filters, sorting, grouping
    // ═════════════════════════════════════════════════════════════════════════

    public sealed class Row
    {
        public string Name { get; set; } = "";
        public string? Program { get; set; }
        public int SemesterNumber { get; set; }
        public decimal? Mark { get; set; }
        public DateTime? LastSignIn { get; set; }
        public bool Late { get; set; }
    }

    private static readonly ReportSourceDef TestSource = new("test", "Test", "Rows for tests",
        [new("Name", "Name", ReportColumnType.Text), new("Program", "Programme", ReportColumnType.Text), new("SemesterNumber", "Semester", ReportColumnType.Number),
         new("Mark", "Mark", ReportColumnType.Number), new("LastSignIn", "Last sign-in", ReportColumnType.Date), new("Late", "Late", ReportColumnType.YesNo)],
        ["Name"]);

    private static readonly List<Row> Rows =
    [
        new() { Name = "Ann", Program = "Science", SemesterNumber = 1, Mark = 80, LastSignIn = Now.AddDays(-1), Late = false },
        new() { Name = "Ben", Program = "Science", SemesterNumber = 2, Mark = 45, LastSignIn = Now.AddDays(-20), Late = true },
        new() { Name = "Cara", Program = "Arts", SemesterNumber = 2, Mark = null, LastSignIn = null, Late = true },
        new() { Name = "Dan", Program = null, SemesterNumber = 3, Mark = 60.5m, LastSignIn = new DateTime(2026, 9, 1, 14, 0, 0), Late = false }
    ];

    private static List<string> Names(params ReportFilter[] filters)
        => ReportQueryBuilder.Filter(Rows.AsQueryable(), TestSource, filters, Now).Select(r => r.Name).ToList();

    [Fact]
    public void Filters_ByType()
    {
        Assert.Equal(["Ann", "Ben"], Names(new ReportFilter("program", "eq", "Science")));
        Assert.Equal(["Cara", "Dan"], Names(new ReportFilter("Program", "neq", "Science"))); // empty counts as "not"
        Assert.Equal(["Cara"], Names(new ReportFilter("Program", "contains", "rt")));
        Assert.Equal(["Dan"], Names(new ReportFilter("Program", "empty", null)));
        Assert.Equal(["Ann", "Dan"], Names(new ReportFilter("Mark", "gte", "60.5")));
        Assert.Equal(["Ben"], Names(new ReportFilter("Mark", "lt", "60"), new ReportFilter("Late", "yes", null)));
        Assert.Equal(["Ben", "Cara"], Names(new ReportFilter("SemesterNumber", "eq", "2")));
        Assert.Equal(["Ann"], Names(new ReportFilter("LastSignIn", "lastdays", "7")));
        Assert.Equal(["Dan"], Names(new ReportFilter("LastSignIn", "on", "2026-09-01")));
        Assert.Equal(["Ann", "Ben"], Names(new ReportFilter("LastSignIn", "after", "2026-09-01")));
        Assert.Equal(["Cara"], Names(new ReportFilter("LastSignIn", "empty", null)));
        Assert.Equal(["Ann", "Dan"], Names(new ReportFilter("Late", "no", null)));

        var sorted = ReportQueryBuilder.Sort(Rows.AsQueryable(), TestSource, "Mark", descending: true).Select(r => r.Name).ToList();
        Assert.Equal(["Ann", "Dan", "Ben", "Cara"], sorted);
    }

    [Fact]
    public void Validate_ChecksColumnsFiltersAndValues()
    {
        var (q, error) = ReportBuilderService.Validate(TestSource, ["name", "Mark", "Name"], [new("mark", "GT", " 50 "), new("", "", null)], "mark", true, "program", "SUM");
        Assert.Null(error);
        Assert.Equal(["Name", "Mark"], q!.Columns);
        Assert.Equal(new ReportFilter("Mark", "gt", "50"), q.Filters.Single());
        Assert.Equal(("Mark", "Program", "sum"), (q.SortColumn, q.GroupBy, q.Aggregate));

        Assert.Equal("Choose at least one column.", ReportBuilderService.Validate(TestSource, [], null, null, false, null, null).Error);
        Assert.Contains("does not offer", ReportBuilderService.Validate(TestSource, ["Salary"], null, null, false, null, null).Error);
        Assert.Contains("does not fit", ReportBuilderService.Validate(TestSource, ["Name"], [new("Name", "gt", "3")], null, false, null, null).Error);
        Assert.Contains("Enter a number", ReportBuilderService.Validate(TestSource, ["Name"], [new("Mark", "gt", "lots")], null, false, null, null).Error);
        Assert.Contains("Enter a date", ReportBuilderService.Validate(TestSource, ["Name"], [new("LastSignIn", "before", "yesterday")], null, false, null, null).Error);
        Assert.Contains("Enter a value", ReportBuilderService.Validate(TestSource, ["Name"], [new("Name", "contains", " ")], null, false, null, null).Error);
        Assert.Contains("up to 10 filters", ReportBuilderService.Validate(TestSource, ["Name"],
            Enumerable.Range(0, 11).Select(_ => new ReportFilter("Late", "yes", null)).ToList(), null, false, null, null).Error);
        Assert.Contains("totals", ReportBuilderService.Validate(TestSource, ["Name"], null, null, false, null, "median").Error);
    }

    [Fact]
    public void Shape_GroupsWithCountsAndTotals()
    {
        var rows = Rows.Select(r => (IReadOnlyDictionary<string, object?>)new Dictionary<string, object?>
        {
            ["Name"] = r.Name, ["Program"] = r.Program, ["SemesterNumber"] = r.SemesterNumber, ["Mark"] = r.Mark, ["LastSignIn"] = r.LastSignIn, ["Late"] = r.Late
        }).ToList();
        var (q, _) = ReportBuilderService.Validate(TestSource, ["Name", "Mark", "SemesterNumber"], null, null, false, "Program", "avg");
        var run = ReportBuilderService.Shape("By programme", TestSource, q!, new ReportRows(rows, 4, false), 500, Now);
        Assert.True(run.Grouped);
        Assert.Equal(["Program", "Count", "Mark", "SemesterNumber"], run.Columns.Select(c => c.Key));
        Assert.Equal("Science", run.Rows[0][0]); // most rows first
        Assert.Equal(["", "Arts", "Science"], run.Rows.Select(r => (string)r[0]!).OrderBy(x => x, StringComparer.Ordinal));
        var science = run.Rows.Single(r => (string)r[0]! == "Science");
        Assert.Equal((2, 62.5m, 1.5m), ((int)science[1]!, (decimal)science[2]!, (decimal)science[3]!));
        Assert.Null(run.Rows.Single(r => (string)r[0]! == "Arts")[2]); // no marks

        var (byLate, _) = ReportBuilderService.Validate(TestSource, ["Mark"], null, "Late", false, "Late", "max");
        var late = ReportBuilderService.Shape("Late", TestSource, byLate!, new ReportRows(rows, 4, false), 500, Now);
        Assert.Equal(["No", "Yes"], late.Rows.Select(r => (string)r[0]!)); // sorted by the group
        Assert.Equal(80m, late.Rows[0][2]);
        var (byMonth, _) = ReportBuilderService.Validate(TestSource, ["Name"], null, null, false, "LastSignIn", null);
        Assert.Contains(ReportBuilderService.Shape("Month", TestSource, byMonth!, new ReportRows(rows, 4, false), 500, Now).Rows, r => (string)r[0]! == "2026-09");

        var plain = ReportBuilderService.Shape("All", TestSource, ReportBuilderService.Validate(TestSource, ["Name", "Late"], null, null, false, null, null).Query!,
            new ReportRows(rows, 9, true), 2, Now);
        Assert.Equal((2, 9, true), (plain.Shown, plain.TotalRows, plain.Truncated));
        Assert.Equal(new object?[] { "Ann", false }, plain.Rows[0]);
        Assert.Equal("2026-09-01 14:00", ReportBuilderService.Text(new DateTime(2026, 9, 1, 14, 0, 0)));
        Assert.Equal(("Yes", "60.5", ""), (ReportBuilderService.Text(true), ReportBuilderService.Text(60.50m), ReportBuilderService.Text(null)));
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Report builder: saved reports, access and schedules
    // ═════════════════════════════════════════════════════════════════════════

    [Fact]
    public void CustomReport_SharingAndSchedule()
    {
        var r = new CustomReport(null, Guid.NewGuid(), "  Late work  ", "submissions");
        Assert.Equal("Late work", r.Name);
        r.Share(["faculty", "Admin", "faculty"]);
        Assert.Equal("Admin,Faculty", r.SharedWithRoles);
        Assert.True(r.IsSharedWith("Faculty"));
        Assert.False(r.IsSharedWith("SuperAdmin"));
        Assert.Throws<ArgumentException>(() => r.Share(["Student"]));
        Assert.Throws<ArgumentException>(() => r.Rename("", null));

        r.SetSchedule(ReportSchedule.Weekly, Now);
        Assert.Equal(Now.AddDays(7), r.NextSendAt);
        r.MarkSent(Now.AddDays(30)); // missed a few: next one is still in the future, one period on
        Assert.Equal(Now.AddDays(35), r.NextSendAt);
        r.SetSchedule(ReportSchedule.None, Now);
        Assert.Null(r.NextSendAt);
    }

    [Fact]
    public async Task ReportService_OwnerSharedAndScheduled()
    {
        var store = new FakeReportStore();
        var notes = new FakeNotifications();
        var email = new FakeEmail();
        var service = new ReportBuilderService(store, null, notes, email);
        var owner = new InsightActor(Guid.NewGuid(), "Admin", null);
        store.Users[owner.UserId] = ("Admin", null, "head@school.test", true);

        var created = await service.SaveAsync(owner, null, new SaveCustomReportRequest("Students", null, "students", ["Name", "Cgpa"], [new("Cgpa", "lt", "2")],
            null, false, null, null, ["Faculty"], "Daily"), Now);
        Assert.True(created.Ok, created.Error);
        Assert.Equal(201, created.Status);
        var id = created.Value!.Id;

        // Teachers it was shared with run it (with their own scope); they cannot change it but can copy it.
        var teacher = new InsightActor(Guid.NewGuid(), "Faculty", null);
        Assert.True((await service.RunAsync(teacher, id, 50, Now)).Ok);
        Assert.Equal(teacher, store.LastActor);
        Assert.Equal(403, (await service.SaveAsync(teacher, id, new SaveCustomReportRequest("Mine", null, "students", ["Name"], null, null, false, null, null, null, null), Now)).Status);
        Assert.Equal(403, (await service.DeleteAsync(teacher, id)).Status);
        var copy = await service.CopyAsync(teacher, id, Now);
        Assert.Equal(("Students (copy)", true, "None"), (copy.Value!.Name, copy.Value.IsOwner, copy.Value.Schedule));
        // Admins it was not shared with do not see it; teachers share only with teachers.
        Assert.Equal(404, (await service.RunAsync(new InsightActor(Guid.NewGuid(), "SuperAdmin", null), id, 50, Now)).Status);
        Assert.Equal(400, (await service.SaveAsync(teacher, null, new SaveCustomReportRequest("X", null, "students", ["Name"], null, null, false, null, null, ["Admin"], null), Now)).Status);
        Assert.Equal(400, (await service.SaveAsync(owner, id, new SaveCustomReportRequest("X", null, "courses", ["CourseCode"], null, null, false, null, null, null, null), Now)).Status);
        Assert.Equal(403, (await service.ListAsync(new InsightActor(Guid.NewGuid(), "Student", null))).Status);

        // The schedule runs as the owner and sends a notification and an email.
        Assert.Equal(0, await service.SendDueAsync(Now.AddHours(23)));
        Assert.Equal(1, await service.SendDueAsync(Now.AddDays(1)));
        Assert.Equal(owner, store.LastActor);
        Assert.Equal("Report: Students", notes.Sent.Single().Title);
        Assert.Equal("head@school.test", email.Sent.Single().To);
        Assert.Contains("<td style=\"border:1px solid #ccc;padding:4px\">Ann &lt;A&gt;</td>", email.Sent.Single().Body); // encoded
        Assert.Equal(Now.AddDays(2), store.Reports.Single(r => r.Id == id).NextSendAt);

        Assert.True((await service.DeleteAsync(owner, id)).Ok);
        Assert.Equal(404, (await service.GetAsync(owner, id)).Status);
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Fakes
    // ═════════════════════════════════════════════════════════════════════════

    private sealed class FakeRiskStore : IRiskStore
    {
        public RiskOffering Offering { get; } = new(Guid.NewGuid(), "SCI-101 — Science", null, Guid.NewGuid(), Guid.NewGuid(), TermStart, Now.AddDays(30));
        public List<RiskStudentSignals> Students { get; } =
        [
            new(Guid.NewGuid(), Guid.NewGuid(), "Struggling Sam", "R-1", new RiskSignals(20, 9, 4, 3, 1, 1, [], Now.AddDays(-25), TermStart)),
            new(Guid.NewGuid(), Guid.NewGuid(), "Good Gita", "R-2", Good())
        ];
        private readonly List<StudentRiskFlag> _flags = [];

        public Task<RiskOffering?> OfferingAsync(Guid offeringId, CancellationToken ct = default) => Task.FromResult(offeringId == Offering.OfferingId ? Offering : null);
        public Task<IReadOnlyList<Guid>> DepartmentsOfAsync(Guid userId, string role, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<Guid>>([]);
        public Task<IReadOnlyList<RiskOffering>> CurrentOfferingsAsync(InsightActor? actor, DateTime now, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<RiskOffering>>([Offering]);
        public Task<IReadOnlyList<RiskStudentSignals>> SignalsAsync(Guid offeringId, DateTime now, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<RiskStudentSignals>>(Students.ToList());
        public Task<List<StudentRiskFlag>> FlagsAsync(Guid offeringId, CancellationToken ct = default) => Task.FromResult(_flags.Where(f => f.OfferingId == offeringId).ToList());
        public Task<IReadOnlyList<StudentRiskFlag>> FlagsAsync(IReadOnlyCollection<Guid> offeringIds, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<StudentRiskFlag>>(_flags.Where(f => offeringIds.Contains(f.OfferingId)).ToList());
        public Task<IReadOnlyDictionary<Guid, int>> EnrolledCountsAsync(IReadOnlyCollection<Guid> offeringIds, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyDictionary<Guid, int>>(new Dictionary<Guid, int> { [Offering.OfferingId] = Students.Count });
        public Task<IReadOnlyDictionary<Guid, (string Name, string RegistrationNumber)>> StudentsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyDictionary<Guid, (string, string)>>(Students.Where(s => ids.Contains(s.StudentProfileId)).ToDictionary(s => s.StudentProfileId, s => (s.Name, s.RegistrationNumber)));
        public Task<IReadOnlyDictionary<Guid, string>> NamesAsync(IReadOnlyCollection<Guid> userIds, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyDictionary<Guid, string>>(userIds.ToDictionary(id => id, id => id == Offering.TeacherUserId ? "Ms Teacher" : "Someone"));
        public void Add(StudentRiskFlag flag) => _flags.Add(flag);
        public Task SaveAsync(CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class FakeReportStore : IReportBuilderStore
    {
        public List<CustomReport> Reports { get; } = [];
        public Dictionary<Guid, (string Role, Guid? TenantId, string? Email, bool Active)> Users { get; } = [];
        public InsightActor? LastActor { get; private set; }

        public Task<ReportRows> RowsAsync(InsightActor actor, ReportSourceDef source, ReportQuery query, int limit, DateTime now, CancellationToken ct = default)
        {
            LastActor = actor;
            IReadOnlyDictionary<string, object?> row = source.Columns.ToDictionary(c => c.Key, c => c.Key == "Name" ? (object?)"Ann <A>" : null);
            return Task.FromResult(new ReportRows([row], 1, false));
        }
        public Task<IReadOnlyList<CustomReport>> ReportsForAsync(InsightActor actor, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<CustomReport>>(Reports.Where(r => r.OwnerUserId == actor.UserId || r.IsSharedWith(actor.Role)).ToList());
        public Task<CustomReport?> ReportAsync(Guid id, CancellationToken ct = default) => Task.FromResult(Reports.FirstOrDefault(r => r.Id == id));
        public Task<IReadOnlyList<CustomReport>> DueAsync(DateTime now, int max, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<CustomReport>>(Reports.Where(r => r.NextSendAt <= now).ToList());
        public Task<(string Role, Guid? TenantId, string? Email, bool Active)?> UserAsync(Guid userId, CancellationToken ct = default)
            => Task.FromResult<(string, Guid?, string?, bool)?>(Users.TryGetValue(userId, out var u) ? u : null);
        public Task<IReadOnlyDictionary<Guid, string>> NamesAsync(IReadOnlyCollection<Guid> userIds, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyDictionary<Guid, string>>(userIds.ToDictionary(id => id, _ => "Person"));
        public void Add(CustomReport report) => Reports.Add(report);
        public void Remove(CustomReport report) => Reports.Remove(report);
        public Task SaveAsync(CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class FakeNotifications : INotificationService
    {
        public List<(string Title, string Body, NotificationType Type, IReadOnlyList<Guid> To)> Sent { get; } = [];
        public Task<Guid> SendSystemAsync(string title, string body, NotificationType type, IReadOnlyList<Guid> recipientUserIds, CancellationToken ct = default)
        {
            Sent.Add((title, body, type, recipientUserIds));
            return Task.FromResult(Guid.NewGuid());
        }
        public Task<Guid> SendAsync(SendNotificationRequest request, Guid senderUserId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<bool> DeactivateAsync(Guid notificationId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<NotificationResponse>> GetInboxAsync(Guid userId, bool unreadOnly = false, int page = 0, int pageSize = 20, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<NotificationBadgeResponse> GetBadgeAsync(Guid userId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<bool> MarkReadAsync(Guid notificationId, Guid userId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task MarkAllReadAsync(Guid userId, CancellationToken ct = default) => throw new NotSupportedException();
    }

    private sealed class FakeEmail : IEmailSender
    {
        public List<(string To, string Subject, string Body)> Sent { get; } = [];
        public Task SendAsync(string to, string subject, string htmlBody, CancellationToken ct = default) { Sent.Add((to, subject, htmlBody)); return Task.CompletedTask; }
        public Task SendAsync(string to, string subject, string htmlBody, IEnumerable<string>? cc, CancellationToken ct = default) => SendAsync(to, subject, htmlBody, ct);
    }
}
