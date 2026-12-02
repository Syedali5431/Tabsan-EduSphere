using Microsoft.Extensions.Logging;
using Tabsan.EduSphere.Application.Interfaces;
using Tabsan.EduSphere.Application.Lms.Activities;
using Tabsan.EduSphere.Domain.Auditing;
using Tabsan.EduSphere.Domain.Classes;
using Tabsan.EduSphere.Domain.Interfaces;
using Tabsan.EduSphere.Domain.Notifications;

namespace Tabsan.EduSphere.Application.Classes;

/// <summary>
/// Plan M19.9 — the class builder. An admin plans the classes of one year level:
/// <list type="bullet">
///   <item>students name friends, parents name friends and students to keep apart, teachers ask for either about students they
///   teach — each a wish, or (admins and teachers) something that must be kept;</item>
///   <item>the classes are balanced (<see cref="ClassBalancer"/>) and changed by hand; a locked student stays where they are;</item>
///   <item>publishing shows each family its student's class. The students' courses and levels do not change: the admin enrols
///   each class in its courses, and promotes the students, as before.</item>
/// </list>
/// Families never see who is in the year, what others asked for, or what became of a request.
/// </summary>
public sealed class ClassPlanService(IClassPlanStore store, IActivityStore people, INotificationService? notifications = null, IAuditService? audit = null,
    ILogger<ClassPlanService>? logger = null)
{
    public const int MaxStudents = 600;
    /// <summary>Families see a published class for this long.</summary>
    private static readonly TimeSpan ShownFor = TimeSpan.FromDays(400);

    // ── Who may do what ──────────────────────────────────────────────────────

    private async Task<bool> ManagesAsync(ActivityActor actor, Guid departmentId, Guid? tenantId, CancellationToken ct)
    {
        if (actor.TenantId is { } t && tenantId is { } own && t != own) return false;
        return actor.Role == "SuperAdmin" || (actor.Role == "Admin" && (await people.DepartmentsOfAsync(actor.UserId, actor.Role, ct)).Contains(departmentId));
    }

    private async Task<(ClassPlan? Plan, ActivityResult<T>? Error)> OpenAsync<T>(ActivityActor actor, Guid id, bool change, CancellationToken ct)
    {
        if (await store.PlanAsync(id, ct) is not { } plan || !await ManagesAsync(actor, plan.DepartmentId, plan.TenantId, ct)) return (null, ActivityResult<T>.NotFound("Class plan not found."));
        if (change && plan.Status == ClassPlanStatus.Published) return (null, ActivityResult<T>.Conflict("The classes are published. Reopen the plan to change it."));
        return (plan, null);
    }

    private static string LevelName(int institutionType, int level) => institutionType == 0 ? $"Semester {level}" : $"Class {level}";

    private static bool HasNext(ClassProgram p, int level) => level < p.InstitutionType switch { 1 => 10, 2 => 12, _ => Math.Max(1, p.Levels) };

    // ── The plans ────────────────────────────────────────────────────────────

    private async Task<IReadOnlyList<ClassProgram>> ProgramsAsync(ActivityActor actor, CancellationToken ct)
        => await store.ProgramsAsync(actor.TenantId, actor.Role == "SuperAdmin" ? null : await people.DepartmentsOfAsync(actor.UserId, actor.Role, ct), ct);

    /// <summary>The year levels with students the admin may plan classes for.</summary>
    public async Task<ActivityResult<IReadOnlyList<ClassPlanLevelDto>>> LevelsAsync(ActivityActor actor, CancellationToken ct = default)
    {
        if (actor.Role is not ("Admin" or "SuperAdmin")) return ActivityResult<IReadOnlyList<ClassPlanLevelDto>>.Forbidden("Only admins plan classes.");
        var programs = await ProgramsAsync(actor, ct);
        var counts = (await store.LevelCountsAsync(programs.Select(p => p.Id).ToList(), ct)).ToLookup(c => c.ProgramId);
        return ActivityResult<IReadOnlyList<ClassPlanLevelDto>>.Success(programs.SelectMany(p => counts[p.Id].OrderBy(c => c.Level).Select(c =>
            new ClassPlanLevelDto(p.Id, p.Name, p.Department, c.Level, LevelName(p.InstitutionType, c.Level), HasNext(p, c.Level) ? LevelName(p.InstitutionType, c.Level + 1) : null, c.Students))).ToList());
    }

    public async Task<ActivityResult<IReadOnlyList<ClassPlanSummaryDto>>> ListAsync(ActivityActor actor, DateTime now, CancellationToken ct = default)
    {
        if (actor.Role is not ("Admin" or "SuperAdmin")) return ActivityResult<IReadOnlyList<ClassPlanSummaryDto>>.Forbidden("Only admins plan classes.");
        var programs = (await ProgramsAsync(actor, ct)).ToDictionary(p => p.Id);
        var plans = await store.PlansAsync(programs.Keys.ToList(), ct);
        var ids = plans.Select(p => p.Id).ToList();
        var classes = (await store.ClassesAsync(ids, ct)).ToLookup(c => c.PlanId);
        var members = (await store.MembersAsync(ids, ct)).ToLookup(m => m.PlanId);
        var requests = (await store.RequestsAsync(ids, ct)).ToLookup(r => r.PlanId);
        return ActivityResult<IReadOnlyList<ClassPlanSummaryDto>>.Success(plans
            .Select(p => Summary(p, programs[p.ProgramId], classes[p.Id].Count(), members[p.Id].ToList(), requests[p.Id].Count(), now)).ToList());
    }

    private static ClassPlanSummaryDto Summary(ClassPlan p, ClassProgram program, int classes, IReadOnlyCollection<ClassPlanStudent> members, int requests, DateTime now)
        => new(p.Id, p.Name, program.Name, program.Department, LevelName(program.InstitutionType, p.Level), LevelName(program.InstitutionType, p.TargetLevel), p.Status.ToString(),
            members.Count, classes, members.Count(m => m.ClassId is null), requests, p.RequestsOpen(now), p.RequestsUntil, p.PublishedAt);

    public async Task<ActivityResult<ClassPlanBoardDto>> CreateAsync(ActivityActor actor, CreateClassPlanRequest r, DateTime now, CancellationToken ct = default)
    {
        if (await store.ProgramAsync(r.ProgramId, ct) is not { } program || !await ManagesAsync(actor, program.DepartmentId, program.TenantId, ct))
            return ActivityResult<ClassPlanBoardDto>.Forbidden("You cannot plan classes for this programme.");
        var names = Names(r.Classes);
        if (CheckNames(names) is { } wrong) return ActivityResult<ClassPlanBoardDto>.Invalid(wrong);
        if (r.MoveUp && !HasNext(program, r.Level)) return ActivityResult<ClassPlanBoardDto>.Invalid("This is the last level: choose classes for the same level.");
        var students = await store.StudentsInAsync(program.Id, r.Level, ct);
        if (students.Count == 0) return ActivityResult<ClassPlanBoardDto>.Invalid("There are no students in this level.");
        if (students.Count > MaxStudents) return ActivityResult<ClassPlanBoardDto>.Invalid($"A plan can have up to {MaxStudents} students.");
        ClassPlan plan;
        try
        {
            plan = new ClassPlan(program.TenantId, program.DepartmentId, program.Id, r.Name, r.Level, r.MoveUp, r.MaxSize, r.FriendsEach, actor.UserId);
            store.Add(plan);
            for (var i = 0; i < names.Count; i++) store.Add(new PlannedClass(plan.Id, names[i], null, i));
        }
        catch (ArgumentException ex) { return ActivityResult<ClassPlanBoardDto>.Invalid(ex.Message); }
        foreach (var s in students) store.Add(new ClassPlanStudent(plan.Id, s));
        await store.SaveAsync(ct);
        return ActivityResult<ClassPlanBoardDto>.Success(await BoardAsync(plan, now, ct), 201);
    }

    private static List<string> Names(IEnumerable<string?>? names) => (names ?? []).Select(n => (n ?? "").Trim()).Where(n => n.Length > 0).ToList();

    private static string? CheckNames(IReadOnlyCollection<string> names)
        => names.Count is < 1 or > ClassPlan.MaxClasses ? $"Give 1 to {ClassPlan.MaxClasses} classes a name."
            : names.Distinct(StringComparer.OrdinalIgnoreCase).Count() != names.Count ? "Two classes have the same name."
            : names.Any(n => n.Length > PlannedClass.MaxNameLength) ? $"The class name can be up to {PlannedClass.MaxNameLength} characters." : null;

    public async Task<ActivityResult<ClassPlanBoardDto>> GetAsync(ActivityActor actor, Guid id, DateTime now, CancellationToken ct = default)
    {
        var (plan, error) = await OpenAsync<ClassPlanBoardDto>(actor, id, change: false, ct);
        return error ?? ActivityResult<ClassPlanBoardDto>.Success(await BoardAsync(plan!, now, ct));
    }

    /// <summary>The plan's name and limits, and its classes: their names and teachers. A class left out is removed; its students are without a class again.</summary>
    public async Task<ActivityResult<ClassPlanBoardDto>> SaveAsync(ActivityActor actor, Guid id, SaveClassPlanRequest r, DateTime now, CancellationToken ct = default)
    {
        var (plan, error) = await OpenAsync<ClassPlanBoardDto>(actor, id, change: true, ct);
        if (error is not null) return error;
        var wanted = (r.Classes ?? []).Where(c => !string.IsNullOrWhiteSpace(c.Name)).ToList();
        if (CheckNames(Names(wanted.Select(c => c.Name))) is { } wrong) return ActivityResult<ClassPlanBoardDto>.Invalid(wrong);
        var classes = await store.ClassesAsync([id], ct);
        if (wanted.Any(c => c.Id is { } own && classes.All(x => x.Id != own))) return ActivityResult<ClassPlanBoardDto>.Invalid("One of the classes is not in this plan.");
        var teachers = (await store.TeachersAsync(plan!.DepartmentId, ct)).Select(t => t.UserId).ToHashSet();
        if (wanted.Any(c => c.TeacherUserId is { } t && !teachers.Contains(t) && classes.All(x => x.TeacherUserId != t)))
            return ActivityResult<ClassPlanBoardDto>.Invalid("Choose a teacher of this department.");
        try { plan.Edit(r.Name, r.MaxSize, r.FriendsEach); }
        catch (ArgumentException ex) { return ActivityResult<ClassPlanBoardDto>.Invalid(ex.Message); }

        var members = await store.MembersAsync([id], ct);
        foreach (var gone in classes.Where(c => wanted.All(w => w.Id != c.Id)).ToList())
        {
            foreach (var m in members.Where(m => m.ClassId == gone.Id)) m.Place(null);
            store.Remove(gone);
        }
        for (var i = 0; i < wanted.Count; i++)
        {
            var w = wanted[i];
            if (w.Id is { } own) classes.First(c => c.Id == own).Edit(w.Name, w.TeacherUserId, i);
            else store.Add(new PlannedClass(id, w.Name, w.TeacherUserId, i));
        }
        await store.SaveAsync(ct);
        return ActivityResult<ClassPlanBoardDto>.Success(await BoardAsync(plan, now, ct));
    }

    public async Task<ActivityResult<bool>> DeleteAsync(ActivityActor actor, Guid id, CancellationToken ct = default)
    {
        var (plan, error) = await OpenAsync<bool>(actor, id, change: true, ct);
        if (error is not null) return error;
        store.Remove(plan!);
        await store.SaveAsync(ct);
        await LogAsync("ClassPlanDeleted", plan!, actor, ct);
        return ActivityResult<bool>.Success(true);
    }

    /// <summary>Students who came into the level since are added, and those who left it are taken out (with their requests).</summary>
    public async Task<ActivityResult<ClassPlanBoardDto>> SyncAsync(ActivityActor actor, Guid id, DateTime now, CancellationToken ct = default)
    {
        var (plan, error) = await OpenAsync<ClassPlanBoardDto>(actor, id, change: true, ct);
        if (error is not null) return error;
        var here = (await store.StudentsInAsync(plan!.ProgramId, plan.Level, ct)).ToHashSet();
        if (here.Count > MaxStudents) return ActivityResult<ClassPlanBoardDto>.Invalid($"A plan can have up to {MaxStudents} students.");
        // After the students were promoted the level holds other students: taking everybody out would lose the plan.
        var members = await store.MembersAsync([id], ct);
        if (members.Count > 0 && members.All(m => !here.Contains(m.StudentProfileId)))
            return ActivityResult<ClassPlanBoardDto>.Conflict("None of the plan's students are in this level any more; they may have been promoted already.");
        var requests = await store.RequestsAsync([id], ct);
        foreach (var m in members.Where(m => !here.Contains(m.StudentProfileId)))
        {
            store.Remove(m);
            foreach (var r in requests)
            {
                if (r.StudentProfileId == m.StudentProfileId) store.Remove(r);
                else if (r.OtherStudentProfileId == m.StudentProfileId) r.Link(null);
            }
        }
        foreach (var s in here.Except(members.Select(m => m.StudentProfileId))) store.Add(new ClassPlanStudent(id, s));
        await store.SaveAsync(ct);
        return ActivityResult<ClassPlanBoardDto>.Success(await BoardAsync(plan, now, ct));
    }

    // ── Students in classes ──────────────────────────────────────────────────

    public async Task<ActivityResult<ClassPlanBoardDto>> PlaceAsync(ActivityActor actor, Guid id, Guid studentProfileId, PlaceStudentRequest r, DateTime now, CancellationToken ct = default)
    {
        var (plan, error) = await OpenAsync<ClassPlanBoardDto>(actor, id, change: true, ct);
        if (error is not null) return error;
        if ((await store.MembersAsync([id], ct)).FirstOrDefault(m => m.StudentProfileId == studentProfileId) is not { } member)
            return ActivityResult<ClassPlanBoardDto>.NotFound("The student is not in this plan.");
        if (r.ClassId is { } to && (await store.ClassesAsync([id], ct)).All(c => c.Id != to)) return ActivityResult<ClassPlanBoardDto>.Invalid("The class is not in this plan.");
        member.Place(r.ClassId);
        await store.SaveAsync(ct);
        return ActivityResult<ClassPlanBoardDto>.Success(await BoardAsync(plan!, now, ct));
    }

    public async Task<ActivityResult<ClassPlanBoardDto>> SaveStudentAsync(ActivityActor actor, Guid id, Guid studentProfileId, SaveClassStudentRequest r, DateTime now, CancellationToken ct = default)
    {
        var (plan, error) = await OpenAsync<ClassPlanBoardDto>(actor, id, change: true, ct);
        if (error is not null) return error;
        if ((await store.MembersAsync([id], ct)).FirstOrDefault(m => m.StudentProfileId == studentProfileId) is not { } member)
            return ActivityResult<ClassPlanBoardDto>.NotFound("The student is not in this plan.");
        try { member.Edit(r.Locked, r.Label); }
        catch (ArgumentException ex) { return ActivityResult<ClassPlanBoardDto>.Invalid(ex.Message); }
        await store.SaveAsync(ct);
        return ActivityResult<ClassPlanBoardDto>.Success(await BoardAsync(plan!, now, ct));
    }

    public async Task<ActivityResult<ClassPlanBoardDto>> BalanceAsync(ActivityActor actor, Guid id, BalanceClassesRequest r, DateTime now, CancellationToken ct = default)
    {
        var (plan, error) = await OpenAsync<ClassPlanBoardDto>(actor, id, change: true, ct);
        if (error is not null) return error;
        var classes = await store.ClassesAsync([id], ct);
        var members = await store.MembersAsync([id], ct);
        if (members.Count > classes.Count * plan!.MaxSize)
            return ActivityResult<ClassPlanBoardDto>.Invalid($"{members.Count} students do not fit in {classes.Count} classes of {plan.MaxSize}. Add a class or raise the limit.");
        var ids = members.Select(m => m.StudentProfileId).ToList();
        var persons = await store.PeopleAsync(ids, ct);
        var support = await store.WithSupportPlanAsync(ids, ct);
        var students = members.Select(m => new BalanceStudent(m.StudentProfileId, Average(persons.GetValueOrDefault(m.StudentProfileId)) is { } a ? (double)a : null,
            support.Contains(m.StudentProfileId), m.Label, m.ClassId is { } c ? classes.FindIndex(x => x.Id == c) : null, m.ClassId is not null && (m.Locked || r.KeepPlaced))).ToList();
        var links = (await store.RequestsAsync([id], ct)).Where(x => x.Counts)
            .Select(x => new BalanceLink(x.StudentProfileId, x.OtherStudentProfileId!.Value, x.Kind == ClassRequestKind.Together, x.Must)).ToList();
        var at = ClassBalancer.Balance(students, links, classes.Count, plan.MaxSize);
        foreach (var m in members)
        {
            var to = classes[at[m.StudentProfileId]].Id;
            if (m.ClassId != to) m.Place(to);
        }
        await store.SaveAsync(ct);
        return ActivityResult<ClassPlanBoardDto>.Success(await BoardAsync(plan, now, ct));
    }

    // ── Requests: the admin's side ───────────────────────────────────────────

    public async Task<ActivityResult<ClassPlanBoardDto>> OpenRequestsAsync(ActivityActor actor, Guid id, OpenClassRequestsRequest r, DateTime now, CancellationToken ct = default)
    {
        var (plan, error) = await OpenAsync<ClassPlanBoardDto>(actor, id, change: true, ct);
        if (error is not null) return error;
        if (plan!.FriendsEach == 0) return ActivityResult<ClassPlanBoardDto>.Invalid("Families cannot name any friends in this plan. Change that first.");
        if (r.Until <= now || r.Until > now.AddYears(1)) return ActivityResult<ClassPlanBoardDto>.Invalid("Choose a date from today on, within a year.");
        plan.OpenRequests(r.Until);
        await store.SaveAsync(ct);
        if (r.Tell)
        {
            var members = (await store.MembersAsync([id], ct)).Select(m => m.StudentProfileId).ToList();
            var students = (await store.PeopleAsync(members, ct)).Values.Select(p => p.UserId);
            var parents = (await store.ParentsOfAsync(members, ct)).Select(p => p.ParentUserId);
            await TellAsync("Friends for next year's classes", $"{plan.Name}: until {r.Until:d MMMM yyyy} you can name up to {plan.FriendsEach} friends to be in a class with. The school tries to keep friends together but cannot promise it.",
                students.Concat(parents).Distinct().ToList(), ct);
        }
        return ActivityResult<ClassPlanBoardDto>.Success(await BoardAsync(plan, now, ct));
    }

    public async Task<ActivityResult<ClassPlanBoardDto>> CloseRequestsAsync(ActivityActor actor, Guid id, DateTime now, CancellationToken ct = default)
    {
        var (plan, error) = await OpenAsync<ClassPlanBoardDto>(actor, id, change: true, ct);
        if (error is not null) return error;
        plan!.CloseRequests();
        await store.SaveAsync(ct);
        return ActivityResult<ClassPlanBoardDto>.Success(await BoardAsync(plan, now, ct));
    }

    /// <summary>Whether a request must be kept or is set aside, and (when a family's name fits nobody, or several) which student it is about.</summary>
    public async Task<ActivityResult<ClassPlanBoardDto>> DecideRequestAsync(ActivityActor actor, Guid id, Guid requestId, DecideClassRequestRequest r, DateTime now, CancellationToken ct = default)
    {
        var (plan, error) = await OpenAsync<ClassPlanBoardDto>(actor, id, change: true, ct);
        if (error is not null) return error;
        if ((await store.RequestsAsync([id], ct)).FirstOrDefault(x => x.Id == requestId) is not { } request) return ActivityResult<ClassPlanBoardDto>.NotFound("Request not found.");
        if (r.OtherStudentProfileId is { } other && other != request.OtherStudentProfileId)
        {
            if (other == request.StudentProfileId || (await store.MembersAsync([id], ct)).All(m => m.StudentProfileId != other))
                return ActivityResult<ClassPlanBoardDto>.Invalid("Choose another student of this plan.");
            request.Link(other);
        }
        request.Decide(r.Must, r.Declined);
        await store.SaveAsync(ct);
        return ActivityResult<ClassPlanBoardDto>.Success(await BoardAsync(plan!, now, ct));
    }

    // ── Publishing ───────────────────────────────────────────────────────────

    public async Task<ActivityResult<ClassPlanBoardDto>> PublishAsync(ActivityActor actor, Guid id, PublishClassPlanRequest r, DateTime now, CancellationToken ct = default)
    {
        var (plan, error) = await OpenAsync<ClassPlanBoardDto>(actor, id, change: true, ct);
        if (error is not null) return error;
        var board = await BoardAsync(plan!, now, ct);
        if (board.WithoutClass.Count > 0) return ActivityResult<ClassPlanBoardDto>.Invalid($"{board.WithoutClass.Count} students have no class yet.");
        if (!r.AcceptProblems && board.Problems.Any(p => p.Serious))
            return ActivityResult<ClassPlanBoardDto>.Conflict("A request that must be kept is not, or a class is too full. Correct it, or tick that you publish anyway.");
        plan!.Publish(now);
        var told = new List<ClassPlanStudent>();
        if (r.Tell)
            foreach (var m in (await store.MembersAsync([id], ct)).Where(m => m.ClassId != m.ToldClassId))
            {
                m.MarkTold();
                told.Add(m);
            }
        await store.SaveAsync(ct);
        await LogAsync("ClassPlanPublished", plan, actor, ct);
        if (told.Count > 0) await TellClassesAsync(told, board, ct);
        return ActivityResult<ClassPlanBoardDto>.Success(await BoardAsync(plan, now, ct));
    }

    private async Task TellClassesAsync(IReadOnlyList<ClassPlanStudent> told, ClassPlanBoardDto board, CancellationToken ct)
    {
        var ids = told.Select(m => m.StudentProfileId).ToList();
        var persons = await store.PeopleAsync(ids, ct);
        var parents = (await store.ParentsOfAsync(ids, ct)).ToLookup(p => p.StudentProfileId, p => p.ParentUserId);
        foreach (var group in told.GroupBy(m => m.ClassId))
        {
            if (board.Classes.FirstOrDefault(c => c.Id == group.Key) is not { } c) continue;
            var with = c.Teacher is null ? "" : $", with {c.Teacher}";
            await TellAsync("Your class", $"{board.Plan.ToLevel}: you are in {c.Name}{with}.",
                group.Select(m => persons.GetValueOrDefault(m.StudentProfileId)?.UserId).OfType<Guid>().ToList(), ct);
            foreach (var m in group)
                if (persons.GetValueOrDefault(m.StudentProfileId) is { } child)
                    await TellAsync($"{child.Name}'s class", $"{board.Plan.ToLevel}: {child.Name} is in {c.Name}{with}.", parents[m.StudentProfileId].ToList(), ct);
        }
    }

    public async Task<ActivityResult<ClassPlanBoardDto>> ReopenAsync(ActivityActor actor, Guid id, DateTime now, CancellationToken ct = default)
    {
        var (plan, error) = await OpenAsync<ClassPlanBoardDto>(actor, id, change: false, ct);
        if (error is not null) return error;
        if (plan!.Status == ClassPlanStatus.Published)
        {
            plan.Reopen();
            await store.SaveAsync(ct);
            await LogAsync("ClassPlanReopened", plan, actor, ct);
        }
        return ActivityResult<ClassPlanBoardDto>.Success(await BoardAsync(plan, now, ct));
    }

    // ── Families ─────────────────────────────────────────────────────────────

    private async Task<IReadOnlyList<Guid>> OwnStudentsAsync(ActivityActor actor, CancellationToken ct) => actor.Role switch
    {
        "Student" => actor.StudentProfileId is { } s ? [s] : [],
        "Parent" => await store.ChildrenOfAsync(actor.UserId, ct),
        _ => []
    };

    /// <summary>For a student, or a parent for each child: the requests they may send, or the class once it is published.</summary>
    public async Task<ActivityResult<IReadOnlyList<FamilyClassPlanDto>>> FamilyAsync(ActivityActor actor, DateTime now, CancellationToken ct = default)
    {
        if (actor.Role is not ("Student" or "Parent")) return ActivityResult<IReadOnlyList<FamilyClassPlanDto>>.Forbidden("This page is for students and parents.");
        var own = await OwnStudentsAsync(actor, ct);
        if (own.Count == 0) return ActivityResult<IReadOnlyList<FamilyClassPlanDto>>.Success([]);
        var plans = await store.PlansWithAsync(own, ct);
        var ids = plans.Select(p => p.Id).ToList();
        var members = (await store.MembersAsync(ids, ct)).Where(m => own.Contains(m.StudentProfileId)).ToList();
        var classes = (await store.ClassesAsync(ids, ct)).ToDictionary(c => c.Id);
        var mine = (await store.RequestsAsync(ids, ct)).Where(r => r.ByUserId == actor.UserId).ToLookup(r => (r.PlanId, r.StudentProfileId));
        var persons = await store.PeopleAsync(own, ct);
        var teachers = await store.NamesAsync(classes.Values.Select(c => c.TeacherUserId).OfType<Guid>().ToList(), ct);
        var list = new List<FamilyClassPlanDto>();
        foreach (var plan in plans)
        {
            var published = plan.Status == ClassPlanStatus.Published;
            if (published && plan.PublishedAt < now - ShownFor) continue;
            var program = await store.ProgramAsync(plan.ProgramId, ct);
            foreach (var m in members.Where(m => m.PlanId == plan.Id))
            {
                var requests = mine[(plan.Id, m.StudentProfileId)].Select(r => new MyClassRequestDto(r.Id, r.OtherName, r.Kind.ToString(), r.Note)).ToList();
                var open = plan.RequestsOpen(now);
                if (!published && !open && requests.Count == 0) continue;
                var c = published && m.ClassId is { } at ? classes.GetValueOrDefault(at) : null;
                list.Add(new FamilyClassPlanDto(plan.Id, m.StudentProfileId, persons.GetValueOrDefault(m.StudentProfileId)?.Name ?? "", plan.Name,
                    LevelName(program?.InstitutionType ?? 1, plan.TargetLevel), open, open ? plan.RequestsUntil : null, plan.FriendsEach, actor.Role == "Parent" ? ClassRequest.MaxApart : 0,
                    requests, c?.Name, c?.TeacherUserId is { } t ? teachers.GetValueOrDefault(t) : null));
            }
        }
        return ActivityResult<IReadOnlyList<FamilyClassPlanDto>>.Success(list.OrderByDescending(p => p.Open).ThenBy(p => p.Student).ToList());
    }

    /// <summary>
    /// Adds a request. Families (while requests are open) type a name: they are not told whether it fits a student of the year.
    /// Teachers choose two students they teach, admins any two of the plan, until the classes are published.
    /// </summary>
    public async Task<ActivityResult<bool>> AddRequestAsync(ActivityActor actor, Guid id, AddClassRequestRequest r, DateTime now, CancellationToken ct = default)
    {
        if (await store.PlanAsync(id, ct) is not { } plan) return ActivityResult<bool>.NotFound("Class plan not found.");
        if (!Enum.TryParse<ClassRequestKind>(r.Kind, true, out var kind) || !Enum.IsDefined(kind)) return ActivityResult<bool>.Invalid("Choose: together or apart.");
        var members = (await store.MembersAsync([id], ct)).Select(m => m.StudentProfileId).ToHashSet();
        var family = actor.Role is "Student" or "Parent";
        var may = family ? await OwnStudentsAsync(actor, ct)
            : actor.Role == "Faculty" ? await store.StudentsTaughtByAsync(actor.UserId, ct)
            : await ManagesAsync(actor, plan.DepartmentId, plan.TenantId, ct) ? members.ToList() : [];
        if (!members.Contains(r.StudentProfileId) || !may.Contains(r.StudentProfileId)) return ActivityResult<bool>.NotFound("Class plan not found.");
        if (plan.Status == ClassPlanStatus.Published) return ActivityResult<bool>.Conflict("The classes are published.");
        if (family && !plan.RequestsOpen(now)) return ActivityResult<bool>.Conflict("Requests are closed.");
        if (actor.Role == "Student" && kind == ClassRequestKind.Apart) return ActivityResult<bool>.Forbidden("Talk to a teacher you trust about somebody you do not want to be with.");

        var before = (await store.RequestsAsync([id], ct)).Where(x => x.ByUserId == actor.UserId && x.StudentProfileId == r.StudentProfileId).ToList();
        Guid? other;
        string name;
        if (family)
        {
            name = string.Join(' ', (r.OtherName ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
            if (name.Length < 3) return ActivityResult<bool>.Invalid("Type the student's first and last name.");
            var limit = kind == ClassRequestKind.Together ? plan.FriendsEach : ClassRequest.MaxApart;
            if (before.Count(x => x.Kind == kind) >= limit)
                return ActivityResult<bool>.Conflict(kind == ClassRequestKind.Together ? $"You can name up to {limit} friends." : $"You can name up to {limit} students.");
            if (before.Any(x => string.Equals(x.OtherName, name, StringComparison.OrdinalIgnoreCase))) return ActivityResult<bool>.Conflict("You have already named this student.");
            var fits = (await store.PeopleAsync(members, ct)).Values.Where(p => p.StudentProfileId != r.StudentProfileId
                && (string.Equals(p.Name.Trim(), name, StringComparison.OrdinalIgnoreCase) || string.Equals(p.RegistrationNumber, name, StringComparison.OrdinalIgnoreCase))).ToList();
            other = fits.Count == 1 ? fits[0].StudentProfileId : null;
        }
        else
        {
            if (r.OtherStudentProfileId is not { } chosen || chosen == r.StudentProfileId || !members.Contains(chosen) || !may.Contains(chosen))
                return ActivityResult<bool>.Invalid("Choose two different students.");
            if (before.Any(x => x.OtherStudentProfileId == chosen)) return ActivityResult<bool>.Conflict("You have already made a request about these two students.");
            other = chosen;
            name = (await store.PeopleAsync([chosen], ct)).GetValueOrDefault(chosen)?.Name ?? "";
        }
        try
        {
            store.Add(new ClassRequest(id, r.StudentProfileId, other, name, kind,
                actor.Role == "Student" ? ClassRequestSource.Student : actor.Role == "Parent" ? ClassRequestSource.Parent : ClassRequestSource.Staff, actor.UserId, r.Note, !family && r.Must));
        }
        catch (ArgumentException ex) { return ActivityResult<bool>.Invalid(ex.Message); }
        await store.SaveAsync(ct);
        return ActivityResult<bool>.Success(true, 201);
    }

    /// <summary>People take back their own requests (families while requests are open); admins remove any.</summary>
    public async Task<ActivityResult<bool>> RemoveRequestAsync(ActivityActor actor, Guid id, Guid requestId, DateTime now, CancellationToken ct = default)
    {
        if (await store.PlanAsync(id, ct) is not { } plan || (await store.RequestsAsync([id], ct)).FirstOrDefault(r => r.Id == requestId) is not { } request
            || (request.ByUserId != actor.UserId && !await ManagesAsync(actor, plan.DepartmentId, plan.TenantId, ct)))
            return ActivityResult<bool>.NotFound("Request not found.");
        if (plan.Status == ClassPlanStatus.Published) return ActivityResult<bool>.Conflict("The classes are published.");
        if (actor.Role is "Student" or "Parent" && !plan.RequestsOpen(now)) return ActivityResult<bool>.Conflict("Requests are closed.");
        store.Remove(request);
        await store.SaveAsync(ct);
        return ActivityResult<bool>.Success(true);
    }

    // ── Teachers ─────────────────────────────────────────────────────────────

    /// <summary>The plans with students the teacher teaches: drafts to make requests for, and published classes.</summary>
    public async Task<ActivityResult<IReadOnlyList<TeacherClassPlanDto>>> TeachingAsync(ActivityActor actor, DateTime now, CancellationToken ct = default)
    {
        if (actor.Role != "Faculty") return ActivityResult<IReadOnlyList<TeacherClassPlanDto>>.Forbidden("This page is for teachers.");
        var taught = (await store.StudentsTaughtByAsync(actor.UserId, ct)).ToHashSet();
        if (taught.Count == 0) return ActivityResult<IReadOnlyList<TeacherClassPlanDto>>.Success([]);
        var plans = (await store.PlansWithAsync(taught, ct)).Where(p => p.Status == ClassPlanStatus.Draft || p.PublishedAt >= now - ShownFor).ToList();
        var ids = plans.Select(p => p.Id).ToList();
        var members = (await store.MembersAsync(ids, ct)).Where(m => taught.Contains(m.StudentProfileId)).ToLookup(m => m.PlanId);
        var classes = (await store.ClassesAsync(ids, ct)).ToDictionary(c => c.Id, c => c.Name);
        var requests = (await store.RequestsAsync(ids, ct)).Where(r => r.ByUserId == actor.UserId).ToLookup(r => r.PlanId);
        var persons = await store.PeopleAsync(members.SelectMany(g => g).Select(m => m.StudentProfileId)
            .Concat(requests.SelectMany(g => g).SelectMany(r => new[] { r.StudentProfileId, r.OtherStudentProfileId ?? r.StudentProfileId })).ToList(), ct);
        string Name(Guid s) => persons.GetValueOrDefault(s)?.Name ?? "";
        var list = new List<TeacherClassPlanDto>();
        foreach (var p in plans)
        {
            var type = (await store.ProgramAsync(p.ProgramId, ct))?.InstitutionType ?? 1;
            var published = p.Status == ClassPlanStatus.Published;
            list.Add(new TeacherClassPlanDto(p.Id, p.Name, LevelName(type, p.Level), LevelName(type, p.TargetLevel), p.Status.ToString(),
                members[p.Id].Select(m => new TeacherClassStudentDto(m.StudentProfileId, Name(m.StudentProfileId), published && m.ClassId is { } c ? classes.GetValueOrDefault(c) : null))
                    .OrderBy(s => s.Name).ToList(),
                requests[p.Id].Select(r => new ClassRequestDto(r.Id, r.StudentProfileId, Name(r.StudentProfileId), r.OtherStudentProfileId,
                    r.OtherStudentProfileId is { } o ? Name(o) : r.OtherName, r.Kind.ToString(), r.Source.ToString(), "", r.Note, r.Must, false, null)).ToList()));
        }
        return ActivityResult<IReadOnlyList<TeacherClassPlanDto>>.Success(list);
    }

    // ── The board ────────────────────────────────────────────────────────────

    private static decimal? Average(ClassPerson? p) => p is { Cgpa: > 0 } ? p.Cgpa : null;

    private async Task<ClassPlanBoardDto> BoardAsync(ClassPlan plan, DateTime now, CancellationToken ct)
    {
        var program = await store.ProgramAsync(plan.ProgramId, ct) ?? new ClassProgram(plan.ProgramId, "", plan.DepartmentId, "", plan.TenantId, 1, 0);
        var classes = await store.ClassesAsync([plan.Id], ct);
        var members = await store.MembersAsync([plan.Id], ct);
        var requests = await store.RequestsAsync([plan.Id], ct);
        var ids = members.Select(m => m.StudentProfileId).ToList();
        var persons = await store.PeopleAsync(ids, ct);
        var support = await store.WithSupportPlanAsync(ids, ct);
        var teachers = await store.TeachersAsync(plan.DepartmentId, ct);
        var names = await store.NamesAsync(requests.Select(r => r.ByUserId).Concat(classes.Select(c => c.TeacherUserId).OfType<Guid>()).ToList(), ct);
        var at = members.ToDictionary(m => m.StudentProfileId, m => m.ClassId);
        string Name(Guid s) => persons.GetValueOrDefault(s)?.Name ?? "";

        bool? Met(ClassRequest r) => r.Counts && at.GetValueOrDefault(r.StudentProfileId) is { } a && at.GetValueOrDefault(r.OtherStudentProfileId!.Value) is { } b
            ? (a == b) == (r.Kind == ClassRequestKind.Together) : null;

        // A friend named by the student and by a parent counts once.
        var friends = requests.Where(r => r.Counts && r.Kind == ClassRequestKind.Together).GroupBy(r => (r.StudentProfileId, r.OtherStudentProfileId))
            .Select(g => (Student: g.Key.StudentProfileId, Met: Met(g.First()))).ToLookup(x => x.Student, x => x.Met);
        var students = members.ToDictionary(m => m.StudentProfileId, m =>
        {
            var p = persons.GetValueOrDefault(m.StudentProfileId);
            return new ClassPlanStudentDto(m.StudentProfileId, p?.Name ?? "", p?.RegistrationNumber ?? "", Average(p), support.Contains(m.StudentProfileId), m.Label, m.Locked,
                friends[m.StudentProfileId].Count(), friends[m.StudentProfileId].Count(x => x == true));
        });
        List<ClassPlanStudentDto> In(Guid? classId) => members.Where(m => m.ClassId == classId).Select(m => students[m.StudentProfileId]).OrderBy(s => s.Name).ThenBy(s => s.RegistrationNumber).ToList();

        var rows = classes.OrderBy(c => c.Position).Select(c =>
        {
            var list = In(c.Id);
            var graded = list.Where(s => s.Average is not null).Select(s => s.Average!.Value).ToList();
            return new PlannedClassDto(c.Id, c.Name, c.TeacherUserId, c.TeacherUserId is { } t ? names.GetValueOrDefault(t) : null, graded.Count == 0 ? null : Math.Round(graded.Average(), 1),
                list.Count(s => s.SupportPlan), list.Where(s => s.Label is not null).GroupBy(s => s.Label!, StringComparer.OrdinalIgnoreCase).OrderBy(g => g.Key)
                    .Select(g => new ClassPlanLabelDto(g.Key, g.Count())).ToList(), list);
        }).ToList();

        var problems = new List<ClassPlanProblemDto>();
        problems.AddRange(rows.Where(c => c.Students.Count > plan.MaxSize).Select(c => new ClassPlanProblemDto("Full", true, null, null, c.Name)));
        problems.AddRange(requests.Where(r => r.Must && Met(r) == false)
            .DistinctBy(r => (r.Kind, r.StudentProfileId.CompareTo(r.OtherStudentProfileId!.Value) < 0 ? (r.StudentProfileId, r.OtherStudentProfileId.Value) : (r.OtherStudentProfileId.Value, r.StudentProfileId)))
            .Select(r => new ClassPlanProblemDto(r.Kind.ToString(), true, Name(r.StudentProfileId), Name(r.OtherStudentProfileId!.Value), null)));
        problems.AddRange(rows.SelectMany(c => c.Students.Where(s => s.FriendsAsked > 0 && friends[s.StudentProfileId].All(x => x == false))
            .Select(s => new ClassPlanProblemDto("NoFriend", false, s.Name, null, c.Name))));

        // After publishing, students move up: the level then holds other students.
        var here = plan.Status == ClassPlanStatus.Draft ? (await store.StudentsInAsync(plan.ProgramId, plan.Level, ct)).ToHashSet() : null;
        return new ClassPlanBoardDto(Summary(plan, program, classes.Count, members, requests.Count, now), plan.DepartmentId, plan.MaxSize, plan.FriendsEach, program.InstitutionType == 0 ? 4 : 100, rows, In(null),
            requests.Select(r => new ClassRequestDto(r.Id, r.StudentProfileId, Name(r.StudentProfileId), r.OtherStudentProfileId, r.OtherStudentProfileId is { } o ? Name(o) : r.OtherName,
                r.Kind.ToString(), r.Source.ToString(), names.GetValueOrDefault(r.ByUserId) ?? "", r.Note, r.Must, r.Declined, Met(r)))
                .OrderBy(r => r.Declined).ThenByDescending(r => r.OtherStudentProfileId is null).ThenByDescending(r => r.Must).ThenBy(r => r.Student).ToList(),
            problems, teachers, friends.Sum(g => g.Count()), friends.Sum(g => g.Count(x => x == true)),
            here?.Count(s => !at.ContainsKey(s)) ?? 0, here is null ? 0 : ids.Count(s => !here.Contains(s)));
    }

    private async Task LogAsync(string action, ClassPlan plan, ActivityActor actor, CancellationToken ct)
    {
        if (audit is not null) await audit.LogAsync(new AuditLog(action, "ClassPlan", plan.Id.ToString(), actorUserId: actor.UserId, actorRole: actor.Role), ct);
    }

    /// <summary>The plan is saved already: a notification that cannot be sent does not undo it.</summary>
    private async Task TellAsync(string title, string body, IReadOnlyList<Guid> to, CancellationToken ct)
    {
        if (notifications is null || to.Count == 0) return;
        try { await notifications.SendSystemAsync(title, body, NotificationType.Classes, to, ct); }
        catch (Exception ex) when (ex is not OperationCanceledException) { logger?.LogWarning(ex, "Class plan notification could not be sent."); }
    }
}
