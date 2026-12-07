using System.Reflection;
using Tabsan.EduSphere.Application.Classes;
using Tabsan.EduSphere.Application.Lms.Activities;
using Tabsan.EduSphere.Domain.Classes;

namespace Tabsan.EduSphere.UnitTests;

/// <summary>
/// Plan M19.9: the class builder — balanced classes that keep the requests that must be kept, families naming friends without
/// being told who is in the year, teachers' requests, changes by hand, and publishing.
/// </summary>
public class ClassPlanTests
{
    private static readonly DateTime Now = new(2026, 12, 2, 9, 0, 0, DateTimeKind.Utc);

    // ── Balancing ────────────────────────────────────────────────────────────

    private static Guid Id(int n) => new(n, 0, 0, new byte[8]);

    private static List<BalanceStudent> Year(int n) => Enumerable.Range(1, n)
        .Select(i => new BalanceStudent(Id(i), 40 + i * 37 % 60, i % 10 == 0, i % 2 == 0 ? "Girls" : "Boys", null, false)).ToList();

    [Fact]
    public void Classes_are_even_in_size_averages_support_plans_and_groups()
    {
        var students = Year(60);
        var at = ClassBalancer.Balance(students, [], 3, 25);
        var classes = students.GroupBy(s => at[s.Id]).ToList();
        Assert.Equal(3, classes.Count);
        Assert.All(classes, c => Assert.Equal(20, c.Count()));
        Assert.All(classes, c => Assert.Equal(2, c.Count(s => s.Support)));
        Assert.All(classes, c => Assert.Equal(10, c.Count(s => s.Label == "Girls")));
        Assert.True(classes.Max(c => c.Average(s => s.Score!.Value)) - classes.Min(c => c.Average(s => s.Score!.Value)) < 2);
    }

    [Fact]
    public void Requests_that_must_be_kept_are_kept_and_nearly_everybody_has_a_friend()
    {
        var students = Year(60);
        var links = new List<BalanceLink>
        {
            new(Id(1), Id(2), false, true), new(Id(2), Id(3), false, true), new(Id(1), Id(3), false, true), // three who must all be apart
            new(Id(4), Id(5), true, true), new(Id(5), Id(6), true, true)
        };
        links.AddRange(Enumerable.Range(1, 60).SelectMany(i => new[] { i * 7 % 60 + 1, i * 11 % 60 + 1 }.Where(o => o != i).Select(o => new BalanceLink(Id(i), Id(o), true, false))));
        var at = ClassBalancer.Balance(students, links, 3, 25);
        Assert.All(links.Where(l => l.Must), l => Assert.Equal(l.Together, at[l.A] == at[l.B]));
        var alone = links.Where(l => !l.Must).GroupBy(l => l.A).Count(g => g.All(l => at[l.A] != at[l.B]));
        Assert.True(alone <= 3, $"{alone} students are without any of their friends");
        Assert.All(at.Values.GroupBy(c => c), c => Assert.InRange(c.Count(), 19, 21));
    }

    [Fact]
    public void Fixed_students_stay_the_order_does_not_matter_and_a_class_is_never_over_its_limit()
    {
        var students = Year(30).Select((s, i) => i < 5 ? s with { Class = 1, Fixed = true } : s).ToList();
        var at = ClassBalancer.Balance(students, [], 2, 15);
        Assert.All(students.Take(5), s => Assert.Equal(1, at[s.Id]));
        Assert.All(at.Values.GroupBy(c => c), c => Assert.Equal(15, c.Count()));
        Assert.Equal(at.OrderBy(x => x.Key), ClassBalancer.Balance(students.AsEnumerable().Reverse().ToList(), [], 2, 15).OrderBy(x => x.Key));
    }

    [Fact]
    public void Students_without_grades_one_class_and_nobody_are_fine()
    {
        Assert.Empty(ClassBalancer.Balance([], [], 3, 10));
        var news = Enumerable.Range(1, 4).Select(i => new BalanceStudent(Id(i), null, false, null, null, false)).ToList();
        Assert.All(ClassBalancer.Balance(news, [], 1, 10).Values, c => Assert.Equal(0, c));
        Assert.All(ClassBalancer.Balance(news, [], 2, 10).Values.GroupBy(c => c), c => Assert.Equal(2, c.Count()));
    }

    // ── The plan ─────────────────────────────────────────────────────────────

    private static readonly Guid School = Guid.NewGuid(), OtherSchool = Guid.NewGuid(), Gulberg = Guid.NewGuid(), Dha = Guid.NewGuid(), Classes1To10 = Guid.NewGuid();
    private static readonly Guid AdminId = Guid.NewGuid(), OtherAdminId = Guid.NewGuid(), TeacherId = Guid.NewGuid(), MumId = Guid.NewGuid();
    private static readonly Guid Ali = Guid.NewGuid(), Zoya = Guid.NewGuid(), Omar = Guid.NewGuid(), Sara = Guid.NewGuid(), Sara2 = Guid.NewGuid(), Hina = Guid.NewGuid(), Newcomer = Guid.NewGuid();
    private static readonly Dictionary<Guid, Guid> UserOf = new[] { Ali, Zoya, Omar, Sara, Sara2, Hina, Newcomer }.ToDictionary(s => s, _ => Guid.NewGuid());

    private static ActivityActor Admin => new(AdminId, "Admin", School, null);
    private static ActivityActor OtherAdmin => new(OtherAdminId, "Admin", School, null);
    private static ActivityActor Teacher => new(TeacherId, "Faculty", School, null);
    private static ActivityActor Mum => new(MumId, "Parent", School, null);
    private static ActivityActor Student(Guid s) => new(UserOf[s], "Student", School, s);

    public class People : DispatchProxy
    {
        protected override object? Invoke(MethodInfo? method, object?[]? args) => method!.Name == nameof(IActivityStore.DepartmentsOfAsync)
            ? Task.FromResult<IReadOnlyList<Guid>>((Guid)args![0]! == AdminId ? [Gulberg] : (Guid)args[0]! == OtherAdminId ? [Dha] : [])
            : throw new NotSupportedException(method.Name);
    }

    private sealed class Store : IClassPlanStore
    {
        public readonly List<object> Rows = [];
        public List<Guid> InLevel = [Ali, Zoya, Omar, Sara, Sara2, Hina];
        private static readonly Dictionary<Guid, (string Name, decimal Average)> Persons = new()
        {
            [Ali] = ("Ali Raza", 90), [Zoya] = ("Zoya Khan", 80), [Omar] = ("Omar Malik", 70), [Sara] = ("Sara Butt", 60), [Sara2] = ("Sara Butt", 50), [Hina] = ("Hina Shah", 0),
            [Newcomer] = ("Bilal New", 0)
        };
        private static readonly ClassProgram Program = new(Classes1To10, "Class 1 to 10", Gulberg, "Gulberg Campus", School, 1, 10);

        public Task<IReadOnlyList<ClassProgram>> ProgramsAsync(Guid? tenantId, IReadOnlyCollection<Guid>? departments, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<ClassProgram>>(departments is null || departments.Contains(Gulberg) ? [Program] : []);
        public Task<ClassProgram?> ProgramAsync(Guid id, CancellationToken ct = default) => Task.FromResult(id == Classes1To10 ? Program : null);
        public Task<IReadOnlyList<ClassLevelCount>> LevelCountsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<ClassLevelCount>>(ids.Contains(Classes1To10) ? [new(Classes1To10, 9, InLevel.Count), new(Classes1To10, 10, 4)] : []);
        public Task<IReadOnlyList<Guid>> StudentsInAsync(Guid programId, int level, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<Guid>>(level == 9 ? InLevel : []);
        public Task<IReadOnlyDictionary<Guid, ClassPerson>> PeopleAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyDictionary<Guid, ClassPerson>>(ids.Distinct().ToDictionary(i => i, i => new ClassPerson(i, UserOf[i], Persons[i].Name, "R-" + UserOf[i], Persons[i].Average)));
        public Task<IReadOnlySet<Guid>> WithSupportPlanAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default) => Task.FromResult<IReadOnlySet<Guid>>(new HashSet<Guid> { Omar });
        public Task<IReadOnlyList<ClassTeacherDto>> TeachersAsync(Guid departmentId, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<ClassTeacherDto>>([new(TeacherId, "Mr Siddiqui")]);
        public Task<IReadOnlyDictionary<Guid, string>> NamesAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyDictionary<Guid, string>>(ids.Distinct().ToDictionary(i => i, i => i == TeacherId ? "Mr Siddiqui" : i == MumId ? "Mrs Raza" : "Somebody"));
        public Task<IReadOnlyList<Guid>> ChildrenOfAsync(Guid parent, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<Guid>>(parent == MumId ? [Ali] : []);
        public Task<IReadOnlyList<(Guid ParentUserId, Guid StudentProfileId)>> ParentsOfAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<(Guid, Guid)>>(ids.Contains(Ali) ? [(MumId, Ali)] : []);
        public Task<IReadOnlyList<Guid>> StudentsTaughtByAsync(Guid faculty, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<Guid>>(faculty == TeacherId ? [Ali, Zoya, Omar] : []);

        public Task<List<ClassPlan>> PlansAsync(IReadOnlyCollection<Guid> programIds, CancellationToken ct = default) => Task.FromResult(Rows.OfType<ClassPlan>().Where(p => programIds.Contains(p.ProgramId)).ToList());
        public Task<List<ClassPlan>> PlansWithAsync(IReadOnlyCollection<Guid> students, CancellationToken ct = default)
            => Task.FromResult(Rows.OfType<ClassPlan>().Where(p => Rows.OfType<ClassPlanStudent>().Any(m => m.PlanId == p.Id && students.Contains(m.StudentProfileId))).ToList());
        public Task<ClassPlan?> PlanAsync(Guid id, CancellationToken ct = default) => Task.FromResult(Rows.OfType<ClassPlan>().FirstOrDefault(p => p.Id == id));
        public Task<List<PlannedClass>> ClassesAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default) => Task.FromResult(Rows.OfType<PlannedClass>().Where(c => ids.Contains(c.PlanId)).OrderBy(c => c.Position).ToList());
        public Task<List<ClassPlanStudent>> MembersAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default) => Task.FromResult(Rows.OfType<ClassPlanStudent>().Where(c => ids.Contains(c.PlanId)).ToList());
        public Task<List<ClassRequest>> RequestsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default) => Task.FromResult(Rows.OfType<ClassRequest>().Where(c => ids.Contains(c.PlanId)).ToList());
        public void Add(object entity) => Rows.Add(entity);
        public void Remove(object entity) => Rows.Remove(entity);
        public Task SaveAsync(CancellationToken ct = default) => Task.CompletedTask;
    }

    private static async Task<(Store Store, CommunityTests.Notifications Sent, ClassPlanService Service, Guid Plan)> World()
    {
        var store = new Store();
        var sent = new CommunityTests.Notifications();
        var service = new ClassPlanService(store, DispatchProxy.Create<IActivityStore, People>(), sent);
        var made = await service.CreateAsync(Admin, new CreateClassPlanRequest(Classes1To10, 9, true, "Class 10 for 2027", ["10A", "10B"], 4, 2), Now);
        Assert.Equal(201, made.Status);
        return (store, sent, service, made.Value!.Plan.Id);
    }

    private static AddClassRequestRequest Friend(Guid student, string name) => new(student, null, name, "Together", null, true);
    private static AddClassRequestRequest Pair(Guid a, Guid b, string kind, bool must = true) => new(a, b, null, kind, null, must);

    [Fact]
    public async Task Admins_plan_the_levels_of_their_departments_only()
    {
        var (_, _, service, plan) = await World();
        var levels = (await service.LevelsAsync(Admin)).Value!;
        Assert.Equal(("Class 9", "Class 10"), (levels[0].LevelName, levels[0].NextLevelName));
        Assert.Null(levels[1].NextLevelName); // the last class of a school
        Assert.Empty((await service.LevelsAsync(OtherAdmin)).Value!);
        Assert.Equal(404, (await service.GetAsync(OtherAdmin, plan, Now)).Status);
        Assert.Equal(404, (await service.GetAsync(new ActivityActor(Guid.NewGuid(), "SuperAdmin", OtherSchool, null), plan, Now)).Status);
        Assert.True((await service.GetAsync(new ActivityActor(Guid.NewGuid(), "SuperAdmin", null, null), plan, Now)).Ok);
        Assert.Equal(403, (await service.CreateAsync(OtherAdmin, new CreateClassPlanRequest(Classes1To10, 9, true, "X", ["A"], 4, 2), Now)).Status);
        Assert.Equal(400, (await service.CreateAsync(Admin, new CreateClassPlanRequest(Classes1To10, 10, true, "X", ["A"], 4, 2), Now)).Status);
        Assert.Equal(400, (await service.CreateAsync(Admin, new CreateClassPlanRequest(Classes1To10, 9, true, "X", ["A", "a"], 4, 2), Now)).Status);
        Assert.Equal(6, Assert.Single((await service.ListAsync(Admin, Now)).Value!).WithoutClass);
        Assert.Equal(403, (await service.ListAsync(Teacher, Now)).Status);
    }

    [Fact]
    public async Task Families_name_friends_while_requests_are_open_and_learn_nothing_about_the_year()
    {
        var (store, sent, service, plan) = await World();
        Assert.Equal(409, (await service.AddRequestAsync(Student(Ali), plan, Friend(Ali, "Zoya Khan"), Now)).Status);
        Assert.Empty((await service.FamilyAsync(Student(Ali), Now)).Value!);
        Assert.True((await service.OpenRequestsAsync(Admin, plan, new OpenClassRequestsRequest(Now.AddDays(7), true), Now)).Ok);
        Assert.Contains(sent.Sent, s => s.To.Contains(MumId) && s.To.Contains(UserOf[Zoya]));

        // A name that fits one student, one that fits two and one that fits nobody all look the same to the family.
        Assert.Equal(201, (await service.AddRequestAsync(Student(Ali), plan, Friend(Ali, "  zoya   KHAN "), Now)).Status);
        Assert.Equal(409, (await service.AddRequestAsync(Student(Ali), plan, Friend(Ali, "Zoya Khan"), Now)).Status);
        Assert.Equal(201, (await service.AddRequestAsync(Student(Ali), plan, Friend(Ali, "Sara Butt"), Now)).Status);
        Assert.Equal(409, (await service.AddRequestAsync(Student(Ali), plan, Friend(Ali, "Omar Malik"), Now)).Status); // two friends each
        Assert.Equal(201, (await service.AddRequestAsync(Mum, plan, Friend(Ali, "Nobody Here"), Now)).Status);
        Assert.Equal(201, (await service.AddRequestAsync(Mum, plan, Friend(Ali, "Omar Malik") with { Kind = "Apart", Note = "They fight." }, Now)).Status);
        Assert.Equal(403, (await service.AddRequestAsync(Student(Ali), plan, Friend(Ali, "Omar Malik") with { Kind = "Apart" }, Now)).Status);
        Assert.Equal(404, (await service.AddRequestAsync(Mum, plan, Friend(Zoya, "Ali Raza"), Now)).Status); // not her child
        Assert.Equal(404, (await service.AddRequestAsync(Student(Zoya), plan, Friend(Ali, "Hina Shah"), Now)).Status);

        var requests = store.Rows.OfType<ClassRequest>().ToList();
        Assert.Equal([Zoya, null, null, Omar], requests.Select(r => r.OtherStudentProfileId));
        Assert.All(requests, r => Assert.False(r.Must)); // only staff decide that

        var mine = Assert.Single((await service.FamilyAsync(Student(Ali), Now)).Value!);
        Assert.Equal((true, 2, 0, 2), (mine.Open, mine.FriendsEach, mine.ApartEach, mine.Requests.Count));
        var mums = Assert.Single((await service.FamilyAsync(Mum, Now)).Value!);
        Assert.Equal(["Nobody Here", "Omar Malik"], mums.Requests.Select(r => r.Other)); // not what the child asked
        Assert.Equal(404, (await service.RemoveRequestAsync(Student(Ali), plan, mums.Requests[0].Id, Now)).Status);
        Assert.True((await service.RemoveRequestAsync(Mum, plan, mums.Requests[0].Id, Now)).Ok);

        // After the last day nothing can be added or taken back.
        Assert.Equal(409, (await service.AddRequestAsync(Mum, plan, Friend(Ali, "Hina Shah"), Now.AddDays(8))).Status);
        Assert.Equal(409, (await service.RemoveRequestAsync(Mum, plan, mums.Requests[1].Id, Now.AddDays(8))).Status);
        Assert.False(Assert.Single((await service.FamilyAsync(Mum, Now.AddDays(8))).Value!).Open);
    }

    [Fact]
    public async Task Admins_link_keep_and_set_aside_requests_and_teachers_ask_about_students_they_teach()
    {
        var (store, _, service, plan) = await World();
        await service.OpenRequestsAsync(Admin, plan, new OpenClassRequestsRequest(Now.AddDays(7), false), Now);
        await service.AddRequestAsync(Student(Ali), plan, Friend(Ali, "Sara Butt"), Now);
        var request = store.Rows.OfType<ClassRequest>().Single();
        Assert.Equal(400, (await service.DecideRequestAsync(Admin, plan, request.Id, new DecideClassRequestRequest(false, false, Ali), Now)).Status);
        Assert.True((await service.DecideRequestAsync(Admin, plan, request.Id, new DecideClassRequestRequest(true, false, Sara2), Now)).Ok);
        Assert.Equal((Sara2, true), (request.OtherStudentProfileId, request.Must));

        Assert.Equal(201, (await service.AddRequestAsync(Teacher, plan, Pair(Zoya, Omar, "Apart"), Now)).Status);
        Assert.Equal(409, (await service.AddRequestAsync(Teacher, plan, Pair(Zoya, Omar, "Together"), Now)).Status);
        Assert.Equal(400, (await service.AddRequestAsync(Teacher, plan, Pair(Zoya, Hina, "Apart"), Now)).Status); // does not teach Hina
        Assert.Equal(404, (await service.AddRequestAsync(Teacher, plan, Pair(Hina, Zoya, "Apart"), Now)).Status);
        Assert.Equal(404, (await service.AddRequestAsync(OtherAdmin, plan, Pair(Hina, Zoya, "Apart"), Now)).Status);
        Assert.Equal(201, (await service.AddRequestAsync(Admin, plan, Pair(Hina, Zoya, "Together", must: false), Now)).Status);

        var teaching = Assert.Single((await service.TeachingAsync(Teacher, Now)).Value!);
        Assert.Equal(["Ali Raza", "Omar Malik", "Zoya Khan"], teaching.Students.Select(s => s.Name));
        Assert.Equal("Zoya Khan", Assert.Single(teaching.Requests).Student); // only their own

        var board = (await service.BalanceAsync(Admin, plan, new BalanceClassesRequest(false), Now)).Value!;
        Assert.Empty(board.WithoutClass);
        Assert.All(board.Classes, c => Assert.Equal(3, c.Students.Count));
        Assert.All(board.Requests.Where(r => r.Must), r => Assert.True(r.Met));
        Assert.DoesNotContain(board.Problems, p => p.Serious);

        await service.DecideRequestAsync(Admin, plan, request.Id, new DecideClassRequestRequest(true, true, null), Now);
        Assert.Null((await service.GetAsync(Admin, plan, Now)).Value!.Requests.Single(r => r.Id == request.Id).Met);
    }

    [Fact]
    public async Task Changes_by_hand_stay_when_locked_and_show_what_they_break()
    {
        var (_, _, service, plan) = await World();
        await service.AddRequestAsync(Admin, plan, Pair(Ali, Zoya, "Apart"), Now);
        var board = (await service.GetAsync(Admin, plan, Now)).Value!;
        var (a, b) = (board.Classes[0].Id, board.Classes[1].Id);
        await service.PlaceAsync(Admin, plan, Ali, new PlaceStudentRequest(a), Now);
        board = (await service.PlaceAsync(Admin, plan, Zoya, new PlaceStudentRequest(a), Now)).Value!;
        Assert.Equal(("Apart", true, "Ali Raza", "Zoya Khan"), board.Problems.Select(p => (p.Kind, p.Serious, p.Student, p.Other)).Single());
        Assert.Equal(400, (await service.PlaceAsync(Admin, plan, Ali, new PlaceStudentRequest(Guid.NewGuid()), Now)).Status);
        Assert.Equal(404, (await service.PlaceAsync(Admin, plan, Newcomer, new PlaceStudentRequest(a), Now)).Status);

        await service.PlaceAsync(Admin, plan, Zoya, new PlaceStudentRequest(b), Now);
        await service.SaveStudentAsync(Admin, plan, Zoya, new SaveClassStudentRequest(true, "Girls"), Now);
        board = (await service.BalanceAsync(Admin, plan, new BalanceClassesRequest(false), Now)).Value!;
        Assert.Contains(board.Classes[1].Students, s => s.StudentProfileId == Zoya && s is { Locked: true, Label: "Girls" });
        Assert.Equal(("Girls", 1), board.Classes[1].Labels.Select(l => (l.Label, l.Count)).Single());

        // Removing a class leaves its students without one; too small classes are refused.
        board = (await service.SaveAsync(Admin, plan, new SaveClassPlanRequest("Class 10", 4, 2, [new(a, "10 Blue", TeacherId), new(null, "10 Green", null)]), Now)).Value!;
        Assert.Equal(["10 Blue", "10 Green"], board.Classes.Select(c => c.Name));
        Assert.Equal(("Mr Siddiqui", 3), (board.Classes[0].Teacher, board.WithoutClass.Count));
        Assert.DoesNotContain(board.WithoutClass, s => s.Locked);
        Assert.Equal(400, (await service.SaveAsync(Admin, plan, new SaveClassPlanRequest("Class 10", 4, 2, [new(a, "A", Guid.NewGuid())]), Now)).Status);
        await service.SaveAsync(Admin, plan, new SaveClassPlanRequest("Class 10", 2, 2, [new(a, "10 Blue", TeacherId), new(board.Classes[1].Id, "10 Green", null)]), Now);
        Assert.Equal(400, (await service.BalanceAsync(Admin, plan, new BalanceClassesRequest(false), Now)).Status);
    }

    [Fact]
    public async Task Students_who_join_or_leave_the_level_are_brought_in_and_taken_out()
    {
        var (store, _, service, plan) = await World();
        await service.AddRequestAsync(Admin, plan, Pair(Ali, Zoya, "Together"), Now);
        await service.AddRequestAsync(Admin, plan, Pair(Zoya, Omar, "Together"), Now);
        store.InLevel = [Ali, Omar, Sara, Sara2, Hina, Newcomer];
        var board = (await service.GetAsync(Admin, plan, Now)).Value!;
        Assert.Equal((1, 1), (board.Joined, board.Left));
        board = (await service.SyncAsync(Admin, plan, Now)).Value!;
        Assert.Equal((0, 0, 6), (board.Joined, board.Left, board.Plan.Students));
        Assert.Null(Assert.Single(board.Requests).OtherStudentProfileId); // Zoya's own request went with her
        store.InLevel = [];
        Assert.Equal(409, (await service.SyncAsync(Admin, plan, Now)).Status); // promoted: the plan is kept
    }

    [Fact]
    public async Task Publishing_needs_a_class_for_everybody_and_tells_each_family_its_own_class_once()
    {
        var (_, sent, service, plan) = await World();
        await service.AddRequestAsync(Admin, plan, Pair(Ali, Zoya, "Apart"), Now);
        Assert.Equal(400, (await service.PublishAsync(Admin, plan, new PublishClassPlanRequest(true, false), Now)).Status);
        var board = (await service.BalanceAsync(Admin, plan, new BalanceClassesRequest(false), Now)).Value!;
        await service.SaveAsync(Admin, plan, new SaveClassPlanRequest("Class 10", 4, 2, board.Classes.Select(c => new PlannedClassRequest(c.Id, c.Name, TeacherId)).ToList()), Now);
        var alis = board.Classes.Single(c => c.Students.Any(s => s.StudentProfileId == Ali));
        await service.PlaceAsync(Admin, plan, Zoya, new PlaceStudentRequest(alis.Id), Now);
        Assert.Equal(409, (await service.PublishAsync(Admin, plan, new PublishClassPlanRequest(true, false), Now)).Status);
        Assert.Empty((await service.FamilyAsync(Mum, Now)).Value!); // a draft is not shown

        Assert.True((await service.PublishAsync(Admin, plan, new PublishClassPlanRequest(true, true), Now)).Ok);
        var told = Assert.Single(sent.Sent, s => s.To.Contains(MumId));
        Assert.Contains($"Ali Raza is in {alis.Name}, with Mr Siddiqui", told.Body);
        Assert.Single(sent.Sent, s => s.To.Contains(UserOf[Hina]));
        var seen = Assert.Single((await service.FamilyAsync(Mum, Now)).Value!);
        Assert.Equal((alis.Name, "Mr Siddiqui", "Class 10", false), (seen.ClassName, seen.Teacher, seen.ToLevel, seen.Open));
        Assert.Equal(alis.Name, Assert.Single((await service.TeachingAsync(Teacher, Now)).Value!).Students.Single(s => s.Name == "Ali Raza").ClassName);
        Assert.Equal(409, (await service.PlaceAsync(Admin, plan, Ali, new PlaceStudentRequest(null), Now)).Status);
        Assert.Equal(409, (await service.DeleteAsync(Admin, plan)).Status);
        Assert.Equal(409, (await service.AddRequestAsync(Teacher, plan, Pair(Zoya, Omar, "Apart"), Now)).Status);

        // Reopened, changed and published again: only those whose class changed hear about it.
        sent.Sent.Clear();
        await service.ReopenAsync(Admin, plan, Now);
        Assert.Empty((await service.FamilyAsync(Mum, Now)).Value!);
        await service.PlaceAsync(Admin, plan, Zoya, new PlaceStudentRequest(board.Classes.Single(c => c.Id != alis.Id).Id), Now);
        Assert.True((await service.PublishAsync(Admin, plan, new PublishClassPlanRequest(true, false), Now)).Ok);
        Assert.Equal([UserOf[Zoya]], Assert.Single(sent.Sent).To);
        Assert.Empty((await service.FamilyAsync(Mum, Now.AddDays(401))).Value!);
    }

    // ── The app ──────────────────────────────────────────────────────────────

    [Fact]
    public void The_app_counts_the_names_left_and_shows_the_class()
    {
        var plan = new Mobile.Core.FamilyClassPlanItem { Open = true, FriendsEach = 2, ApartEach = 3, Requests = [new() { Kind = "Together", Other = "Zoya" }, new() { Kind = "Apart", Other = "Omar" }] };
        Assert.Equal((1, 2, false), (plan.FriendsLeft, plan.ApartLeft, plan.Waiting));
        plan.Open = false;
        Assert.Equal((0, 0), (plan.FriendsLeft, plan.ApartLeft));
        (plan.ClassName, plan.Teacher) = ("10A", "Mr Siddiqui");
        Assert.EndsWith("10A · Mr Siddiqui", plan.Status);
    }
}
