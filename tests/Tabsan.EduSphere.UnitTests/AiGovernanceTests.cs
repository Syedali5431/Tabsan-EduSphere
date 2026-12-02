using System.Reflection;
using Tabsan.EduSphere.Application.AiChat;
using Tabsan.EduSphere.Application.AiTools;
using Tabsan.EduSphere.Application.DTOs.AiChat;
using Tabsan.EduSphere.Application.Interfaces;
using Tabsan.EduSphere.Application.Lms.Activities;
using Tabsan.EduSphere.Domain.AiChat;
using Tabsan.EduSphere.Domain.Interfaces;

namespace Tabsan.EduSphere.UnitTests;

/// <summary>
/// Plan M19.8: teachers turn the AI assistant off for students in a course or for one assignment, quiz or activity (or on for
/// one item of a course where it is off); an unfinished quiz where it is off switches it off everywhere; staff are never
/// limited; the log has who, where and how it went; and nobody reads or continues somebody else's conversation.
/// </summary>
public class AiGovernanceTests
{
    private static readonly DateTime Now = new(2026, 12, 2, 9, 0, 0, DateTimeKind.Utc);
    private static readonly Guid School = Guid.NewGuid(), Sciences = Guid.NewGuid(), Arts = Guid.NewGuid();
    private static readonly Guid Maths = Guid.NewGuid(), History = Guid.NewGuid();
    private static readonly Guid TeacherId = Guid.NewGuid(), OtherTeacherId = Guid.NewGuid(), AdminId = Guid.NewGuid(), AliId = Guid.NewGuid(), Ali = Guid.NewGuid();
    private static readonly Guid Essay = Guid.NewGuid(), Practice = Guid.NewGuid(), Exam = Guid.NewGuid(), Wiki = Guid.NewGuid(), HistoryEssay = Guid.NewGuid();

    private static ActivityActor Teacher => new(TeacherId, "Faculty", School, null);
    private static ActivityActor OtherTeacher => new(OtherTeacherId, "Faculty", School, null);
    private static ActivityActor Admin => new(AdminId, "Admin", School, null);
    private static ActivityActor Student => new(AliId, "Student", School, Ali);

    /// <summary>Only the course questions the rules ask; everything else of the activity store is not used here.</summary>
    public class Courses : DispatchProxy
    {
        protected override object? Invoke(MethodInfo? method, object?[]? args) => method!.Name switch
        {
            nameof(IActivityStore.OfferingAsync) => Task.FromResult<ActivityOffering?>((Guid)args![0]! == Maths ? new(Maths, "MTH09 — Mathematics", School, Sciences, TeacherId)
                : (Guid)args[0]! == History ? new(History, "HIS09 — History", School, Arts, OtherTeacherId) : null),
            nameof(IActivityStore.DepartmentsOfAsync) => Task.FromResult<IReadOnlyList<Guid>>((Guid)args![0]! == AdminId ? [Sciences] : []),
            nameof(IActivityStore.IsEnrolledAsync) => Task.FromResult((Guid)args![0]! == Maths && (Guid)args[1]! == Ali),
            nameof(IActivityStore.StudentOfUserAsync) => Task.FromResult<Guid?>(null),
            _ => throw new NotSupportedException(method.Name)
        };
    }

    private sealed class Store : IAiGovernanceStore
    {
        public readonly List<AiRule> Rules = [];
        public readonly List<AiUse> Uses = [];
        public readonly List<AiPlace> Open = [];
        public AiUseFilter? Asked;
        public readonly List<AiPlace> Items =
        [
            new(AiPlaceKind.Assignment, Essay, Maths, "Word problems"), new(AiPlaceKind.Quiz, Practice, Maths, "Practice quiz"), new(AiPlaceKind.Quiz, Exam, Maths, "Term exam"),
            new(AiPlaceKind.Activity, Wiki, Maths, "Class wiki"), new(AiPlaceKind.Assignment, HistoryEssay, History, "Essay")
        ];

        public Task<AiPlace?> PlaceAsync(string kind, Guid id, CancellationToken ct = default)
            => Task.FromResult(kind == "Course" ? new AiPlace(AiPlaceKind.Course, id, id, "A course") : Items.FirstOrDefault(i => i.Kind.ToString() == kind && i.TargetId == id));
        public Task<IReadOnlyList<AiPlace>> ItemsAsync(Guid offeringId, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<AiPlace>>(Items.Where(i => i.OfferingId == offeringId).ToList());
        public Task<List<AiRule>> RulesAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default) => Task.FromResult(Rules.Where(r => ids.Contains(r.CourseOfferingId)).ToList());
        public Task<IReadOnlyList<AiPlace>> OpenQuizzesAsync(Guid studentProfileId, DateTime now, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<AiPlace>>(Open.ToList());
        public Task<AiPerson> PersonAsync(Guid userId, CancellationToken ct = default) => Task.FromResult(new AiPerson(School, Arts));
        public Task<AiUseTotals> TotalsAsync(AiUseFilter filter, CancellationToken ct = default) { Asked = filter; return Task.FromResult(new AiUseTotals(120, 100, 15, 5, 8, 9000)); }
        public Task<IReadOnlyList<AiUseRowDto>> UsesAsync(AiUseFilter filter, int skip, int take, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<AiUseRowDto>>([]);
        public void Add(AiRule rule) => Rules.Add(rule);
        public void Add(AiUse use) => Uses.Add(use);
        public void Remove(AiRule rule) => Rules.Remove(rule);
        public Task SaveAsync(CancellationToken ct = default) => Task.CompletedTask;
    }

    private static (Store Store, AiGovernanceService Service) World()
    {
        var store = new Store();
        var courses = DispatchProxy.Create<IActivityStore, Courses>();
        return (store, new AiGovernanceService(store, courses, new CourseActivityService(courses)));
    }

    private static SaveAiRulesRequest Save(bool course, params (string Kind, Guid Id, string Rule)[] items) => new(course, items.Select(i => new AiItemRuleRequest(i.Kind, i.Id, i.Rule)).ToList());

    [Fact]
    public async Task The_assistant_is_on_until_a_teacher_turns_it_off_in_the_course_or_for_an_item()
    {
        var (_, ai) = World();
        Assert.True((await ai.DecideAsync(Student, "Assignment", Essay, Now)).Allowed);

        var saved = (await ai.SaveRulesAsync(Teacher, Maths, Save(true, ("Assignment", Essay, "Off")))).Value!;
        Assert.True(saved.CourseAllowed);
        Assert.Equal(("Off", false), (saved.Items.Single(i => i.TargetId == Essay).Rule, saved.Items.Single(i => i.TargetId == Essay).Allowed));
        var refused = await ai.DecideAsync(Student, "Assignment", Essay, Now);
        Assert.Equal((false, "Your teacher has turned the AI assistant off for \"Word problems\"."), (refused.Allowed, refused.Message));
        Assert.True((await ai.DecideAsync(Student, "Course", Maths, Now)).Allowed);

        // The whole course off, the practice quiz on.
        await ai.SaveRulesAsync(Teacher, Maths, Save(false, ("Assignment", Essay, "Course"), ("Quiz", Practice, "On")));
        Assert.Equal("Your teacher has turned the AI assistant off in this course.", (await ai.DecideAsync(Student, "Course", Maths, Now)).Message);
        Assert.False((await ai.DecideAsync(Student, "Assignment", Essay, Now)).Allowed);
        Assert.False((await ai.DecideAsync(Student, "Activity", Wiki, Now)).Allowed);
        Assert.True((await ai.DecideAsync(Student, "Quiz", Practice, Now)).Allowed);
        Assert.True((await ai.DecideAsync(Student, null, null, Now)).Allowed, "outside the course it still helps");

        // What the student's pages show: no titles, only what differs from the course.
        var mine = (await ai.MyCourseAsync(Student, Maths)).Value!;
        Assert.False(mine.CourseAllowed);
        Assert.Equal(new AiMyItemDto("Quiz", Practice, true), Assert.Single(mine.Items));
        Assert.Equal(403, (await ai.MyCourseAsync(Student, History)).Status);
    }

    [Fact]
    public async Task An_unfinished_quiz_where_it_is_off_turns_it_off_everywhere()
    {
        var (store, ai) = World();
        await ai.SaveRulesAsync(Teacher, Maths, Save(true, ("Quiz", Exam, "Off")));
        store.Open.Add(store.Items.Single(i => i.TargetId == Practice));
        Assert.True((await ai.DecideAsync(Student, null, null, Now)).Allowed, "the practice quiz allows it");

        store.Open.Add(store.Items.Single(i => i.TargetId == Exam));
        foreach (var (kind, id) in new (string?, Guid?)[] { (null, null), ("Course", Maths), ("Quiz", Practice), ("Course", History) })
        {
            var decision = await ai.DecideAsync(Student, kind, id, Now);
            Assert.Equal((false, "The AI assistant is off until you finish the quiz \"Term exam\"."), (decision.Allowed, decision.Message));
        }
        store.Open.Clear();
        Assert.True((await ai.DecideAsync(Student, "Course", Maths, Now)).Allowed);
    }

    [Fact]
    public async Task Only_the_courses_staff_set_rules_and_staff_are_never_limited()
    {
        var (store, ai) = World();
        Assert.Equal(403, (await ai.SaveRulesAsync(OtherTeacher, Maths, Save(false))).Status);
        Assert.Equal(403, (await ai.SaveRulesAsync(Student, Maths, Save(false))).Status);
        Assert.Equal(403, (await ai.RulesAsync(Student, Maths)).Status);
        Assert.Equal(404, (await ai.SaveRulesAsync(Teacher, Guid.NewGuid(), Save(false))).Status);
        Assert.Equal("One of the items is not part of this course.", (await ai.SaveRulesAsync(Teacher, Maths, Save(false, ("Assignment", HistoryEssay, "Off")))).Error);
        Assert.Equal("Choose: as in the course, on or off.", (await ai.SaveRulesAsync(Teacher, Maths, Save(false, ("Assignment", Essay, "Maybe")))).Error);
        Assert.Empty(store.Rules); // a refused save changes nothing

        Assert.True((await ai.SaveRulesAsync(Admin, Maths, Save(false))).Ok, "the department's admin");
        Assert.True((await ai.DecideAsync(Teacher, "Course", Maths, Now)).Allowed);
        Assert.Null((await ai.DecideAsync(OtherTeacher, "Course", Maths, Now)).Place);

        // A course the student is not in neither limits them nor gets their use in its log.
        store.Rules.Add(new AiRule(History, AiPlaceKind.Course, History, false, OtherTeacherId));
        var elsewhere = await ai.DecideAsync(Student, "Assignment", HistoryEssay, Now);
        Assert.True(elsewhere.Allowed);
        Assert.Null(elsewhere.Place);
    }

    [Fact]
    public async Task The_log_keeps_who_and_where_and_shows_each_role_its_part()
    {
        var (store, ai) = World();
        var place = store.Items.Single(i => i.TargetId == Essay);
        await ai.RecordAsync(Student, AiFeature.Assistant, AiOutcome.Refused, place, 0, Now);
        await ai.RecordAsync(Teacher, AiFeature.LessonPlan, AiOutcome.Answered, null, 850, Now);
        Assert.Equal((AliId, Sciences, Maths, Essay, AiOutcome.Refused), (store.Uses[0].UserId, store.Uses[0].DepartmentId!.Value, store.Uses[0].CourseOfferingId!.Value, store.Uses[0].TargetId!.Value, store.Uses[0].Outcome));
        Assert.Equal(((Guid?)null, (Guid?)Arts, 850), (store.Uses[1].CourseOfferingId, store.Uses[1].DepartmentId, store.Uses[1].Tokens));
        Assert.DoesNotContain(typeof(AiUse).GetProperties(), p => p.PropertyType == typeof(string) && p.Name != nameof(AiUse.Role)); // no words

        Assert.Equal("Choose one of your courses.", (await ai.LogAsync(Teacher, null, null, null, 30, 1, Now)).Error);
        Assert.Equal(403, (await ai.LogAsync(Teacher, History, null, null, 30, 1, Now)).Status);
        Assert.Equal(403, (await ai.LogAsync(Student, Maths, null, null, 30, 1, Now)).Status);
        var log = (await ai.LogAsync(Teacher, Maths, "Assistant", "Refused", 30, 99, Now)).Value!;
        Assert.Equal((3, 3), (log.Page, log.Pages));
        Assert.Equal((Maths, TeacherId, AiFeature.Assistant, AiOutcome.Refused, Now.AddDays(-30)),
            (store.Asked!.OfferingId!.Value, store.Asked.StudentsOrUserId!.Value, store.Asked.Feature!.Value, store.Asked.Outcome!.Value, store.Asked.Since));

        await ai.LogAsync(Admin, null, null, null, 0, 1, Now);
        Assert.Equal((School, (Guid?)null), (store.Asked!.TenantId!.Value, store.Asked.StudentsOrUserId));
        Assert.Equal([Sciences], store.Asked.DepartmentIds!);
        Assert.Equal("Unknown AI feature.", (await ai.LogAsync(Admin, null, "Poems", null, 30, 1, Now)).Error);
    }

    // ── Conversations are the person's own ──

    private sealed class Chats : IAiChatRepository
    {
        public readonly List<ChatConversation> All = [];
        public Task<ChatConversation?> GetByIdAsync(Guid id, CancellationToken ct = default) => Task.FromResult(All.FirstOrDefault(c => c.Id == id));
        public Task<IReadOnlyList<ChatConversation>> GetByUserAsync(Guid userId, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<ChatConversation>>(All.Where(c => c.UserId == userId).ToList());
        public Task<ChatConversation?> GetWithMessagesAsync(Guid id, CancellationToken ct = default) => GetByIdAsync(id, ct);
        public Task AddConversationAsync(ChatConversation c, CancellationToken ct = default) { All.Add(c); return Task.CompletedTask; }
        public Task AddMessageAsync(ChatMessage m, CancellationToken ct = default) => Task.CompletedTask;
        public Task SaveChangesAsync(CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class Model : ILlmClient
    {
        public int Asked;
        public Task<(string Reply, int TokensUsed)> SendAsync(string systemPrompt, IEnumerable<(string Role, string Content)> messages, CancellationToken ct = default)
        { Asked++; return Task.FromResult(("Hello", 5)); }
    }

    public class ActiveModules : DispatchProxy
    {
        protected override object? Invoke(MethodInfo? method, object?[]? args)
            => method!.Name == nameof(IModuleRepository.IsActiveAsync) ? Task.FromResult(true) : throw new NotSupportedException(method.Name);
    }

    [Fact]
    public async Task Nobody_reads_or_continues_somebody_elses_conversation()
    {
        var chats = new Chats();
        var model = new Model();
        var service = new AiChatService(chats, model, DispatchProxy.Create<IModuleRepository, ActiveModules>());
        var mine = (await service.SendMessageAsync(AliId, "Student", null, new SendMessageRequest(null, "Hi")))!.ConversationId;

        Assert.NotNull(await service.GetConversationAsync(AliId, mine));
        Assert.Null(await service.GetConversationAsync(TeacherId, mine));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.SendMessageAsync(TeacherId, "Faculty", null, new SendMessageRequest(mine, "What did they ask?")));
        Assert.Equal(1, model.Asked);
        Assert.NotNull(await service.SendMessageAsync(AliId, "Student", null, new SendMessageRequest(mine, "More")));
    }
}
