using System.Net;
using System.Text;
using System.Text.Json;
using Tabsan.EduSphere.API.Services.DegreeTranscriptGeneration;
using Tabsan.EduSphere.Application.Community;
using Tabsan.EduSphere.Application.Mobile;
using Tabsan.EduSphere.Application.SchoolReports;
using Tabsan.EduSphere.Domain.SchoolReports;
using Tabsan.EduSphere.Infrastructure.SchoolReports;

namespace Tabsan.EduSphere.UnitTests;

/// <summary>Plan M20.1: school reports — who writes what, handing in and sending back, publishing, what families see, and correcting.</summary>
public class SchoolReportTests
{
    private static readonly DateTime Now = new(2026, 12, 3, 9, 0, 0, DateTimeKind.Utc);
    private static readonly Guid School = Guid.NewGuid(), Gulberg = Guid.NewGuid(), Dha = Guid.NewGuid(), Department = Guid.NewGuid(), Maths = Guid.NewGuid(), English = Guid.NewGuid(), MathsCourse = Guid.NewGuid(),
        Siddiqui = Guid.NewGuid(), Iqbal = Guid.NewGuid(), Ali = Guid.NewGuid(), Sara = Guid.NewGuid(), AliUser = Guid.NewGuid(), SaraUser = Guid.NewGuid(), Parent = Guid.NewGuid();
    private static readonly HashSet<Guid> None = [];

    private static CommunityMember Member(string role, Guid? id = null, IReadOnlySet<Guid>? adminCampuses = null, IReadOnlyList<CommunityChild>? children = null, Guid? tenant = null)
        => new(id ?? Guid.NewGuid(), role, "Somebody", tenant ?? School, adminCampuses, None, None, None, children ?? [], None);

    private static readonly CommunityMember Admin = Member("Admin"), Teacher = Member("Faculty", Siddiqui), Other = Member("Faculty", Iqbal), Student = Member("Student", AliUser);
    private static CommunityMember ParentOfAli => Member("Parent", Parent, children: [ChildOf(Ali)]);

    private static CommunityChild ChildOf(Guid student) => new(student, AliUser, "Ali Raza", None, None, None);

    private sealed class World : ISchoolReportStore
    {
        public readonly List<object> Rows = [];
        public readonly CommunityTests.Notifications Sent = new();
        public readonly SchoolReportService Service;
        public List<ReportPerson> People = [new(Ali, AliUser, "Ali Raza", "R-1", Department, "Gulberg", "Matric", 9, 1, Gulberg), new(Sara, SaraUser, "Sara Khan", "R-2", Department, "Gulberg", "Matric", 9, 1, Gulberg)];
        public List<ReportResult> Results = [new(Ali, Maths, "Midterm", 40, 50), new(Ali, Maths, "Quiz", 14, 20), new(Ali, Maths, "Total", 54, 70), new(Ali, English, "Midterm", 25, 50), new(Sara, Maths, "Midterm", 45, 50)];
        public World() => Service = new SchoolReportService(this, null!, Sent);

        private List<T> All<T>() => Rows.OfType<T>().ToList();
        public Task<List<ReportRound>> RoundsAsync(Guid? tenantId, CancellationToken ct = default) => Task.FromResult(All<ReportRound>());
        public Task<ReportRound?> RoundAsync(Guid id, CancellationToken ct = default) => Task.FromResult(All<ReportRound>().FirstOrDefault(r => r.Id == id));
        public Task<List<ReportCourse>> CoursesAsync(IReadOnlyCollection<Guid> roundIds, CancellationToken ct = default) => Task.FromResult(All<ReportCourse>().Where(c => roundIds.Contains(c.RoundId)).ToList());
        public Task<List<ReportClassTeacher>> ClassTeachersAsync(IReadOnlyCollection<Guid> roundIds, CancellationToken ct = default) => Task.FromResult(All<ReportClassTeacher>().Where(c => roundIds.Contains(c.RoundId)).ToList());
        public Task<List<SubjectReport>> SubjectReportsAsync(Guid roundId, Guid? offeringId, IReadOnlyCollection<Guid>? ids, CancellationToken ct = default) => Task.FromResult(All<SubjectReport>().Where(s => s.RoundId == roundId).ToList());
        public Task<List<StudentReport>> StudentReportsAsync(Guid roundId, IReadOnlyCollection<Guid>? ids, CancellationToken ct = default)
            => Task.FromResult(All<StudentReport>().Where(s => s.RoundId == roundId && (ids is null || ids.Contains(s.StudentProfileId))).ToList());
        public Task<List<StudentReport>> FamilyReportsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default) => Task.FromResult(All<StudentReport>().Where(s => ids.Contains(s.StudentProfileId) && s.IsWithFamily).ToList());
        public Task<IReadOnlyDictionary<Guid, string>> CommentsBeforeAsync(Guid roundId, Guid courseId, IReadOnlyCollection<Guid> ids, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyDictionary<Guid, string>>(courseId == MathsCourse ? new Dictionary<Guid, string> { [Ali] = "Last time" } : []);
        public Task<List<ReportPhrase>> PhrasesAsync(Guid owner, CancellationToken ct = default) => Task.FromResult(All<ReportPhrase>().Where(p => p.OwnerUserId == owner).ToList());
        public Task<IReadOnlyList<ReportPerson>> StudentsAsync(ReportRound r, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<ReportPerson>>(People.Where(p => p.Level >= r.LevelFrom && p.Level <= r.LevelTo).ToList());
        public Task<IReadOnlyDictionary<Guid, ReportPerson>> PeopleAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default) => Task.FromResult<IReadOnlyDictionary<Guid, ReportPerson>>(People.Where(p => ids.Contains(p.StudentProfileId)).ToDictionary(p => p.StudentProfileId));
        public Task<(IReadOnlyList<ReportOffering> Offerings, ILookup<Guid, Guid> Students)> OfferingsAsync(ReportRound r, IReadOnlyCollection<Guid> ids, CancellationToken ct = default)
            => Task.FromResult(((IReadOnlyList<ReportOffering>)[new(Maths, MathsCourse, "Mathematics", "M9", "Class 9", Gulberg, Siddiqui, "Mr Siddiqui"), new(English, Guid.NewGuid(), "English", "E9", "Class 9", Gulberg, Iqbal, "Mr Iqbal")],
                new[] { (Maths, Ali), (Maths, Sara), (English, Ali), (English, Sara) }.Where(x => ids.Contains(x.Item2)).ToLookup(x => x.Item1, x => x.Item2)));
        public Task<IReadOnlyList<ReportResult>> ResultsAsync(IReadOnlyCollection<Guid> ids, IReadOnlyCollection<Guid> offerings, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<ReportResult>>(Results.Where(r => ids.Contains(r.StudentProfileId)).ToList());
        public Task<IReadOnlyList<ReportAttendanceCount>> AttendanceAsync(IReadOnlyCollection<Guid> ids, DateOnly from, DateOnly to, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<ReportAttendanceCount>>(ids.Contains(Ali) ? [new(Ali, Maths, 1, 7), new(Ali, Maths, 3, 1), new(Ali, English, 2, 2)] : []);
        public Task<IReadOnlyDictionary<Guid, int>> DaysAbsentAsync(IReadOnlyCollection<Guid> ids, DateOnly from, DateOnly to, CancellationToken ct = default) => Task.FromResult<IReadOnlyDictionary<Guid, int>>(new Dictionary<Guid, int> { [Ali] = 2 });
        public static readonly Guid Outcome = Guid.NewGuid();
        public Task<IReadOnlyList<ReportOutcomeResult>> OutcomeResultsAsync(IReadOnlyCollection<Guid> ids, IReadOnlyCollection<Guid> offerings, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<ReportOutcomeResult>>(ids.Contains(Ali) ? [new(Ali, Maths, Outcome, 0.9m, Now)] : []);
        public Task<IReadOnlyDictionary<Guid, ReportOutcomeInfo>> OutcomesAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyDictionary<Guid, ReportOutcomeInfo>>(new Dictionary<Guid, ReportOutcomeInfo> { [Outcome] = new(Outcome, "C1", "Solves equations", 0, 65, 3, [("Exceeds", 4), ("Meets", 3), ("Near", 2)]) });
        public Task<(IReadOnlyDictionary<Guid, string> Courses, string? Institution)> GradeRangesAsync(IReadOnlyCollection<Guid> ids, int kind, CancellationToken ct = default)
            => Task.FromResult<(IReadOnlyDictionary<Guid, string>, string?)>((new Dictionary<Guid, string>(), """[{"From":80,"To":100,"Label":"A"},{"From":60,"To":79,"Label":"B"}]"""));
        public Task<IReadOnlyList<string>> ResultTypesAsync(Guid? tenantId, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<string>>(["Midterm", "Quiz"]);
        public Task<string> SchoolNameAsync(Guid? tenantId, CancellationToken ct = default) => Task.FromResult("Model School");
        public Task<IReadOnlyList<ReportCampusDto>> CampusesAsync(Guid? tenantId, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<ReportCampusDto>>([new(Gulberg, "Gulberg", School), new(Dha, "DHA", School)]);
        public Task<IReadOnlyList<ReportTeacherDto>> TeachersAsync(Guid? tenantId, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<ReportTeacherDto>>([new(Siddiqui, "Mr Siddiqui"), new(Iqbal, "Mr Iqbal")]);
        public Task<IReadOnlyDictionary<Guid, string>> NamesAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default) => Task.FromResult<IReadOnlyDictionary<Guid, string>>(ids.ToDictionary(i => i, i => i == Siddiqui ? "Mr Siddiqui" : "The head"));
        public Task<Guid?> StudentOfUserAsync(Guid userId, CancellationToken ct = default) => Task.FromResult(People.FirstOrDefault(p => p.UserId == userId)?.StudentProfileId);
        public Task<IReadOnlyList<(Guid ParentUserId, Guid StudentProfileId)>> ParentsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<(Guid, Guid)>>(ids.Contains(Ali) ? [(Parent, Ali)] : []);
        public void Add(object entity) => Rows.Add(entity);
        public void Remove(object entity) => Rows.Remove(entity);
        public Task SaveAsync(CancellationToken ct = default) => Task.CompletedTask;

        public static SaveReportRoundRequest Round(Guid? campus, int from = 9, int to = 9, bool ratings = true, IReadOnlyList<string>? types = null)
            => new(campus, 1, from, to, "Mid-year", new(2026, 8, 1), new(2026, 12, 1), Now.AddDays(7), types, true, true, ratings, "See you on 12 January.");
        public async Task<Guid> OpenAsync(bool ratings = true, IReadOnlyList<string>? types = null)
        {
            var id = (await Service.SaveRoundAsync(Admin, null, Round(Gulberg, ratings: ratings, types: types))).Value!.Round.Id;
            Assert.True((await Service.OpenAsync(Admin, id, new(true), Now)).Ok);
            return id;
        }
        public Task<CommunityResult<SubjectReportsDto>> Write(Guid id, CommunityMember by, Guid course, bool handIn, params Guid[] students)
            => Service.WriteAsync(by, id, course, new(students.Select(s => new WriteSubjectReport(s, s == Ali ? "Ali works well." : "Sara works well.", "Good", "Excellent")).ToList(), handIn), Now);
        public async Task<Guid> PublishedAsync()
        {
            var id = await OpenAsync();
            await Write(id, Teacher, Maths, true, Ali, Sara);
            await Write(id, Other, English, false, Ali);
            await Service.ApproveAllAsync(Admin, id);
            Assert.True((await Service.PublishAsync(Admin, id, new(true, true), Now)).Ok);
            return id;
        }
    }

    [Fact]
    public async Task OnlyTheAdminsOfTheCampus_StartARound_AndADraftIsTheirs()
    {
        var w = new World();
        Assert.Equal(403, (await w.Service.SaveRoundAsync(Teacher, null, World.Round(Gulberg))).Status);
        Assert.Equal(400, (await w.Service.SaveRoundAsync(Member("Admin", adminCampuses: new HashSet<Guid> { Dha }), null, World.Round(Gulberg))).Status);
        Assert.Equal(400, (await w.Service.SaveRoundAsync(Member("Admin", adminCampuses: new HashSet<Guid> { Gulberg }), null, World.Round(null))).Status); // the whole school
        Assert.Equal("There are no students in these classes.", (await w.Service.SaveRoundAsync(Admin, null, World.Round(Gulberg, 1, 2))).Error);
        Assert.Equal(400, (await w.Service.SaveRoundAsync(Admin, null, World.Round(Gulberg) with { PeriodTo = new(2026, 1, 1) })).Status);
        Assert.Empty(w.Rows);

        var made = await w.Service.SaveRoundAsync(Admin, null, World.Round(Gulberg));
        Assert.Equal((201, 2, 2, "Class 9"), (made.Status, made.Value!.Round.Courses, made.Value.Round.Students, made.Value.Round.Levels));
        var id = made.Value.Round.Id;
        Assert.Equal(404, (await w.Service.GetAsync(Teacher, id)).Status);
        Assert.Empty((await w.Service.ListAsync(Teacher)).Value!.Rounds);
        Assert.Equal(404, (await w.Service.GetAsync(Member("Admin", tenant: Guid.NewGuid()), id)).Status); // another school
        Assert.Equal(409, (await w.Service.PublishAsync(Admin, id, new(false, true), Now)).Status);
        Assert.Equal(403, (await w.Service.ListAsync(Student)).Status);

        await w.Service.OpenAsync(Admin, id, new(true), Now);
        Assert.Equal([Siddiqui, Iqbal], w.Sent.Sent.Single().To);
        Assert.Equal(1, (await w.Service.ListAsync(Teacher)).Value!.Rounds.Single().Mine);
    }

    [Fact]
    public async Task ATeacher_WritesOnlyInTheirCourse_AndHandsInWhenEverybodyIsFinished()
    {
        var w = new World();
        var id = await w.OpenAsync();
        Assert.Equal(404, (await w.Service.CourseReportsAsync(Teacher, id, English)).Status);
        var page = (await w.Service.CourseReportsAsync(Teacher, id, Maths)).Value!;
        // 40/50 and 14/20 (the "Total" repeats them); attendance of this course only; what was written last time.
        Assert.Equal((77.1m, "B", 100m, "Last time"), (page.Students[0].Percent, page.Students[0].Grade, page.Students[0].Attendance, page.Students[0].Before));
        Assert.True(page.CanWrite && !page.CanDecide);

        var early = await w.Write(id, Teacher, Maths, true, Ali);
        Assert.Equal((409, "Saved, but not handed in: one student is not finished."), (early.Status, early.Error));
        Assert.Equal("Ali works well.", (await w.Service.CourseReportsAsync(Teacher, id, Maths)).Value!.Students[0].Comment); // kept all the same
        Assert.Equal(400, (await w.Service.WriteAsync(Teacher, id, Maths, new([new(Guid.NewGuid(), "x", null, null)], false), Now)).Status);
        Assert.Equal("Choose a rating from the list.", (await w.Service.WriteAsync(Teacher, id, Maths, new([new(Sara, "x", "7", null)], false), Now)).Error);
        Assert.Equal(400, (await w.Service.WriteAsync(Teacher, id, Maths, new([new(Sara, new string('x', 1001), null, null)], false), Now)).Status);
        Assert.Equal(409, (await w.Service.WriteAsync(Teacher, id, Maths, new([new(Sara, "Without ratings", null, null)], true), Now)).Status);

        Assert.Equal("HandedIn", (await w.Write(id, Teacher, Maths, true, Sara)).Value!.Course.Status);
        Assert.Equal(409, (await w.Write(id, Teacher, Maths, false, Sara)).Status);
        Assert.Equal(0, (await w.Service.ListAsync(Teacher)).Value!.Rounds.Single().Mine);
        Assert.Equal(403, (await w.Service.DecideAsync(Teacher, id, Maths, new(true, null))).Status);
        Assert.Equal(400, (await w.Service.DecideAsync(Admin, id, Maths, new(false, " "))).Status);
        Assert.Equal(409, (await w.Service.DecideAsync(Admin, id, English, new(true, null))).Status); // not handed in
        await w.Service.DecideAsync(Admin, id, Maths, new(false, "Say more about Sara."));
        Assert.Contains(w.Sent.Sent, s => s.Title == "Reports sent back to you" && s.Body.EndsWith("Say more about Sara.") && s.To.Single() == Siddiqui);
        Assert.True((await w.Service.CourseReportsAsync(Teacher, id, Maths)).Value!.CanWrite);
    }

    [Fact]
    public async Task WithoutRatings_AComment_IsEnough()
    {
        var w = new World();
        var id = await w.OpenAsync(ratings: false);
        Assert.Equal("HandedIn", (await w.Service.WriteAsync(Teacher, id, Maths, new([new(Ali, "Good.", null, null), new(Sara, "Good.", null, null)], true), Now)).Value!.Course.Status);
    }

    [Fact]
    public async Task TheClassTeacher_WritesTheGeneralComments_AndIsRemindedUntilTheyAreThere()
    {
        var w = new World();
        var id = await w.OpenAsync();
        Assert.Equal(404, (await w.Service.ClassReportsAsync(Teacher, id, Department, 9)).Status);
        Assert.Equal(400, (await w.Service.SetClassTeacherAsync(Admin, id, new(Department, 9, Guid.NewGuid()))).Status);
        Assert.Equal(404, (await w.Service.SetClassTeacherAsync(Admin, id, new(Department, 8, Siddiqui))).Status);
        Assert.Equal("Mr Siddiqui", (await w.Service.SetClassTeacherAsync(Admin, id, new(Department, 9, Siddiqui))).Value!.Classes.Single().Teacher);
        await w.Write(id, Teacher, Maths, true, Ali, Sara);
        await w.Write(id, Other, English, true, Ali, Sara);
        Assert.Contains(w.Sent.Sent, s => s.Title == "All courses are handed in" && s.To.Single() == Admin.UserId);
        Assert.Equal(1, (await w.Service.RemindAsync(Admin, id)).Value); // only the general comments are missing
        await w.Service.ApproveAllAsync(Admin, id);
        Assert.Equal("Not everything is finished: 0 courses are not approved and 2 general comments are missing.", (await w.Service.PublishAsync(Admin, id, new(true, false), Now)).Error);

        var page = (await w.Service.ClassReportsAsync(Teacher, id, Department, 9)).Value!;
        Assert.Equal(["Ali works well.", "Ali works well."], page.Students[0].Report.Subjects.Select(s => s.Comment));
        Assert.Equal(404, (await w.Service.WriteGeneralAsync(Other, id, new(Department, 9, [new(Ali, "x")]))).Status);
        await w.Service.WriteGeneralAsync(Teacher, id, new(Department, 9, [new(Ali, "A good half-year."), new(Sara, "Very good.")]));
        Assert.Equal(0, (await w.Service.RemindAsync(Admin, id)).Value);
        Assert.True((await w.Service.PublishAsync(Admin, id, new(true, false), Now)).Ok);
    }

    [Fact]
    public async Task Publishing_GivesEachFamilyItsReport_WithoutUnfinishedWords()
    {
        var w = new World();
        var id = await w.OpenAsync();
        Assert.Empty((await w.Service.MineAsync(Student, null)).Value!);
        Assert.Equal(404, (await w.Service.StudentAsync(Student, id, Ali, Now)).Status);
        await w.Write(id, Teacher, Maths, true, Ali, Sara);
        await w.Write(id, Other, English, false, Ali); // not handed in
        await w.Service.ApproveAllAsync(Admin, id);
        await w.Service.HoldAsync(Admin, id, Sara, new(true, "Talk first"));
        Assert.Equal(409, (await w.Service.PublishAsync(Admin, id, new(true, false), Now)).Status);
        w.Sent.Sent.Clear();
        Assert.Equal("Published", (await w.Service.PublishAsync(Admin, id, new(true, true), Now)).Value!.Round.Status);
        Assert.Equal([Parent, AliUser], w.Sent.Sent.Single().To); // Sara's is held back

        var mine = (await w.Service.MineAsync(Student, null)).Value!.Single();
        Assert.Equal((65.8m, "B", true), (mine.Average, mine.Grade, mine.IsNew)); // 79 of 120
        // The student reading it does not count: the school asks whether the parents did.
        var report = (await w.Service.StudentAsync(Student, id, Ali, Now)).Value!;
        Assert.Null(report.SeenAt);
        Assert.Equal(("Ali works well.", "Good", "mastered", "Meets"), (report.Report.Subjects[1].Comment, report.Report.Subjects[1].Effort, report.Report.Subjects[1].Outcomes.Single().Status, report.Report.Subjects[1].Outcomes.Single().Rating));
        Assert.Equal(("English", 50m, null, null), (report.Report.Subjects[0].Course, report.Report.Subjects[0].Percent, report.Report.Subjects[0].Comment, report.Report.Subjects[0].Effort));
        Assert.Equal(new ReportAttendance(10, 7, 1, 2, 0, 2, 80m), report.Report.Attendance);
        Assert.Equal(("See you on 12 January.", "Model School"), (report.Report.Message, report.Report.School));
        Assert.Equal(Now, (await w.Service.StudentAsync(ParentOfAli, id, Ali, Now)).Value!.SeenAt);

        Assert.Equal(404, (await w.Service.StudentAsync(Student, id, Sara, Now)).Status);
        Assert.Equal(404, (await w.Service.StudentAsync(Member("Student", SaraUser), id, Sara, Now)).Status); // held back
        Assert.Equal(404, (await w.Service.MineAsync(ParentOfAli, Sara)).Status);
        Assert.Equal(409, (await w.Service.DeleteAsync(Admin, id)).Status);
        Assert.Equal(409, (await w.Write(id, Teacher, Maths, false, Ali)).Status);

        w.Sent.Sent.Clear();
        await w.Service.HoldAsync(Admin, id, Sara, new(false, null));
        Assert.Equal([SaraUser], w.Sent.Sent.Single().To);
        Assert.NotNull((await w.Service.StudentAsync(Member("Student", SaraUser), id, Sara, Now)).Value!.SeenAt); // no parent is linked
    }

    [Fact]
    public async Task APublishedReport_StaysAsItWas_UntilTheSchoolCorrectsIt()
    {
        var w = new World();
        var id = await w.PublishedAsync();
        await w.Service.StudentAsync(ParentOfAli, id, Ali, Now);
        w.Results[0] = w.Results[0] with { Obtained = 50 };
        w.People[0] = w.People[0] with { Level = 10 }; // promoted
        Assert.Equal((77.1m, "Class 9"), await Of(Student));
        Assert.Equal(2, (await w.Service.GetAsync(Admin, id)).Value!.Students.Count);

        Assert.Equal(404, (await w.Service.CorrectAsync(Teacher, id, Ali, new("x", [], true), Now)).Status);
        w.Sent.Sent.Clear();
        var fixedOne = (await w.Service.CorrectAsync(Admin, id, Ali, new("Well done.", [new(Maths, "Ali works very well.", "Excellent", "Good")], true), Now.AddDays(1))).Value!;
        Assert.Equal((Now.AddDays(1), null, "The head"), (fixedOne.CorrectedAt, fixedOne.SeenAt, fixedOne.Report.GeneralBy)); // to be read again
        Assert.Equal("A report was corrected", w.Sent.Sent.Single().Title);
        Assert.Equal("Ali works very well.", fixedOne.Report.Subjects.First(s => s.Course == "Mathematics").Comment);
        Assert.Null(fixedOne.Report.Subjects.First(s => s.Course == "English").Comment); // never handed in, and not sent now
        Assert.Equal(91.4m, fixedOne.Report.Subjects.First(s => s.Course == "Mathematics").Percent);

        async Task<(decimal?, string)> Of(CommunityMember m) { var r = (await w.Service.StudentAsync(m, id, Ali, Now)).Value!.Report; return (r.Subjects.First(s => s.Course == "Mathematics").Percent, r.ClassName); }
    }

    [Fact]
    public async Task OnlyTheChosenResults_AreShown_AndOnlyFinishedClassesArePrinted()
    {
        var w = new World();
        var id = await w.OpenAsync(types: ["midterm"]);
        Assert.Equal((80m, 1), ((await w.Service.CourseReportsAsync(Teacher, id, Maths)).Value!.Students[0].Percent, (await w.Service.CourseReportsAsync(Teacher, id, Maths)).Value!.Students[0].Marks.Count));
        Assert.Equal(404, (await w.Service.PrintAsync(Teacher, id, null, null)).Status);
        await w.Service.SetClassTeacherAsync(Admin, id, new(Department, 9, Siddiqui));
        Assert.Equal(2, (await w.Service.PrintAsync(Teacher, id, Department, 9)).Value!.Count);
        await w.Service.HoldAsync(Admin, id, Sara, new(true, null));
        Assert.Equal(Ali, (await w.Service.PrintAsync(Admin, id, null, null)).Value!.Single().StudentProfileId);
    }

    [Fact]
    public async Task Sentences_AreTheTeachersOwn()
    {
        var w = new World();
        await w.Service.AddPhraseAsync(Teacher, new("{name} asks good questions."));
        Assert.Single((await w.Service.AddPhraseAsync(Teacher, new(" {name} asks good questions. "))).Value!); // not twice
        Assert.Empty((await w.Service.MyPhrasesAsync(Other)).Value!);
        Assert.Equal(404, (await w.Service.RemovePhraseAsync(Other, w.Rows.OfType<ReportPhrase>().Single().Id)).Status);
        Assert.Equal(400, (await w.Service.AddPhraseAsync(Teacher, new(" "))).Status);
        Assert.Equal(403, (await w.Service.AddPhraseAsync(Student, new("x"))).Status);
    }

    [Theory]
    [InlineData(89.9, "B")] // between 89 and 90 there is no gap
    [InlineData(90, "A")]
    [InlineData(10, null)]
    public void Grades_ComeFromTheSchoolsBands(double percent, string? grade)
        => Assert.Equal(grade, SchoolReportService.GradeFor((decimal)percent, """[{"From":90,"To":100,"Label":"A"},{"from":60,"To":89,"label":"B"}]"""));

    [Fact]
    public void BrokenBands_GiveNoGrade()
    {
        Assert.Null(SchoolReportService.GradeFor(80, "not json"));
        Assert.Null(SchoolReportService.GradeFor(80, """{"From":1}"""));
        Assert.Null(SchoolReportService.GradeFor(null, """[{"From":0,"Label":"A"}]"""));
    }

    private static readonly ReportContent Content = new("Ali Raza", "R-1", "Class 9", "Matric", "Gulberg", "Model School", "Mid-year", new(2026, 8, 1), new(2026, 12, 1), "See you.",
        [new(Maths, "Mathematics", "M9", "Mr Siddiqui", [new("Midterm", 40, 50)], 80, "A", "NeedsImprovement", "Good", "Ali works well.", [new("C1", "Solves equations", "mastered", null)])],
        80, "A", new(10, 8, 1, 1, 0, 1, 90), "A good half-year.", "The head");

    [Fact]
    public void ThePdf_IsMade_AndOlderAppsGetTheReportAsLines()
    {
        Assert.Equal("%PDF", Encoding.ASCII.GetString(new SchoolReportPdf().Create([(Content, false, Now, null), (Content with { Subjects = [], Attendance = null }, true, null, null)], null), 0, 4));
        var lines = ReportCardLines.FromReport(Content);
        Assert.Contains(lines, l => l is { Label: "Mathematics", Value: "80% (A)", IsHeading: true });
        Assert.Contains(lines, l => l is { Label: "Effort", Value: "Needs improvement" });
        Assert.Contains(lines, l => l is { Label: "The head", Value: "A good half-year." });
    }

    [Fact]
    public void TheMarksSheet_ShowsOnlyWhatIsThere()
    {
        var html = new HtmlCertificateService().GenerateReportCard(new HtmlCertificateService.ReportCardData
        {
            StudentName = "Ali", ClassRows = [new() { ClassName = "Class 9", Subjects = new() { ["Physics"] = 81.25m }, Average = 35, Grade = "F", Passed = false }, new() { ClassName = "Class 10", Subjects = new() { ["<b>Art</b>"] = 70 }, Average = 70, Grade = "B", Passed = true, Attendance = 91 }],
            Remarks = null
        });
        Assert.Contains("<th>Physics</th>", html);
        Assert.Contains("&lt;b&gt;Art&lt;/b&gt;", html);
        Assert.Contains("<td>81.3%</td>", html);
        Assert.Contains("Not passed", html);
        Assert.Contains("<td>91%</td>", html);
        Assert.DoesNotContain("Remarks", html);
        Assert.DoesNotContain("{{", html);
        Assert.DoesNotMatch("(Dr|Mr|Mrs|Prof)\\. ", html); // nobody's name under an empty line
        Assert.Contains("Enrollment: <strong>2019</strong>", new HtmlCertificateService().GenerateCompletionCertificate(new() { EnrollmentYear = "2019", CompletionYear = "2025" }));
    }
}
