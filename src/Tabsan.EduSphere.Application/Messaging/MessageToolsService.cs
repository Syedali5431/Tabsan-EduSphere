using Tabsan.EduSphere.Domain.Messaging;

namespace Tabsan.EduSphere.Application.Messaging;

/// <summary>
/// Plan M19.11 — for staff: message texts to use again ({name} is the person's name, {student} the student it is about), and
/// groups of people: chosen one by one, or whoever is in a course or class now (its parents, students or both). Admins can share
/// both with the school's staff. A group never reaches anybody its user may not write to.
/// </summary>
public sealed class MessageToolsService(IMessageToolsStore store, IMessagingQueries queries, IDirectMessageSender? direct = null)
{
    public const int MaxEach = 100;
    public const int MaxMembers = 1000;

    public bool EmailReady => direct?.EmailReady == true;
    public bool SmsReady => direct?.SmsReady == true;

    private static bool IsAdmin(string role) => role is "Admin" or "SuperAdmin";
    private static MessagingResult<T> StaffOnly<T>() => MessagingResult<T>.Forbidden("Templates and groups are for staff.");

    public async Task<MessagingResult<MessageToolsDto>> GetAsync(Guid userId, string role, CancellationToken ct = default)
    {
        if (!MessagingService.IsStaff(role)) return StaffOnly<MessageToolsDto>();
        var tenant = await store.TenantOfAsync(userId, ct);
        var templates = (await store.TemplatesAsync(userId, tenant, ct)).Select(t => Dto(t, userId, role)).ToList();
        var groups = await store.GroupsAsync(userId, tenant, ct);
        return MessagingResult<MessageToolsDto>.Success(new MessageToolsDto(templates, await DtosAsync(groups, userId, role, ct), EmailReady, SmsReady, IsAdmin(role)));
    }

    public async Task<MessagingResult<MessageGroupOptionsDto>> OptionsAsync(Guid userId, string role, CancellationToken ct = default)
        => !MessagingService.IsStaff(role) ? StaffOnly<MessageGroupOptionsDto>()
            : MessagingResult<MessageGroupOptionsDto>.Success(new MessageGroupOptionsDto(await store.CoursesAsync(userId, role, ct), IsAdmin(role) ? await store.LevelsAsync(userId, role, ct) : []));

    // ── Templates ────────────────────────────────────────────────────────────

    private static MessageTemplateDto Dto(MessageTemplate t, Guid userId, string role) => new(t.Id, t.Name, t.Subject, t.Body, t.IsShared, CanChange(t.OwnerUserId, t.IsShared, userId, role));

    /// <summary>The owner; a shared one also the school's other admins.</summary>
    private static bool CanChange(Guid owner, bool shared, Guid userId, string role) => owner == userId || (shared && IsAdmin(role));

    public async Task<MessagingResult<MessageTemplateDto>> SaveTemplateAsync(Guid userId, string role, Guid? id, SaveMessageTemplateRequest r, CancellationToken ct = default)
    {
        if (!MessagingService.IsStaff(role)) return StaffOnly<MessageTemplateDto>();
        var tenant = await store.TenantOfAsync(userId, ct);
        MessageTemplate t;
        try
        {
            if (id is { } own)
            {
                if (await store.TemplateAsync(own, ct) is not { } found || !InReach(found.OwnerUserId, found.TenantId, found.IsShared, userId, role, tenant)) return new(null, 404, "Template not found.");
                t = found;
                t.Edit(r.Name, r.Subject, r.Body, r.IsShared && IsAdmin(role));
            }
            else
            {
                if ((await store.TemplatesAsync(userId, tenant, ct)).Count(x => x.OwnerUserId == userId) >= MaxEach) return MessagingResult<MessageTemplateDto>.Invalid($"You can keep up to {MaxEach} templates.");
                t = new MessageTemplate(tenant, userId, r.Name, r.Subject, r.Body, r.IsShared && IsAdmin(role));
                store.Add(t);
            }
        }
        catch (ArgumentException ex) { return MessagingResult<MessageTemplateDto>.Invalid(ex.Plain()); }
        await store.SaveAsync(ct);
        return MessagingResult<MessageTemplateDto>.Success(Dto(t, userId, role));
    }

    private static bool InReach(Guid owner, Guid? ownTenant, bool shared, Guid userId, string role, Guid? tenant)
        => CanChange(owner, shared, userId, role) && (owner == userId || ownTenant == tenant);

    public async Task<MessagingResult<bool>> DeleteTemplateAsync(Guid userId, string role, Guid id, CancellationToken ct = default)
    {
        if (await store.TemplateAsync(id, ct) is not { } t || !InReach(t.OwnerUserId, t.TenantId, t.IsShared, userId, role, await store.TenantOfAsync(userId, ct))) return new(false, 404, "Template not found.");
        store.Remove(t);
        await store.SaveAsync(ct);
        return MessagingResult<bool>.Success(true);
    }

    // ── Groups ───────────────────────────────────────────────────────────────

    private async Task<List<MessageGroupDto>> DtosAsync(IReadOnlyList<MessageGroup> groups, Guid userId, string role, CancellationToken ct)
    {
        if (groups.Count == 0) return [];
        var members = (await store.MembersAsync(groups.Where(g => g.Kind == MessageGroupKind.Chosen).Select(g => g.Id).ToList(), ct)).ToLookup(m => m.GroupId, m => m.UserId);
        var courses = await store.CourseNamesAsync(groups.Where(g => g.CourseOfferingId is not null).Select(g => g.CourseOfferingId!.Value).Distinct().ToList(), ct);
        var levels = groups.Any(g => g.Kind == MessageGroupKind.Level) ? await store.LevelsAsync(userId, role, ct) : [];
        var allowed = await AllowedAsync(userId, role, ct);
        var result = new List<MessageGroupDto>();
        foreach (var g in groups)
        {
            var people = (await PeopleAsync(g, members[g.Id], ct)).Where(allowed.Contains).ToList();
            var about = g.Kind switch
            {
                MessageGroupKind.Course => courses.GetValueOrDefault(g.CourseOfferingId!.Value) ?? "—",
                MessageGroupKind.Level => levels.FirstOrDefault(l => l.ProgramId == g.ProgramId && l.Level == g.Level)?.Name ?? "—",
                _ => null
            };
            result.Add(new MessageGroupDto(g.Id, g.Name, g.Kind.ToString(), g.Who.ToString(), g.CourseOfferingId, g.ProgramId, g.Level, about, g.IsShared,
                CanChange(g.OwnerUserId, g.IsShared, userId, role), people.Count, g.Kind == MessageGroupKind.Chosen ? people : []));
        }
        return result;
    }

    private async Task<HashSet<Guid>> AllowedAsync(Guid userId, string role, CancellationToken ct)
        => (await queries.ContactsAsync(userId, role, null, int.MaxValue, ct)).Select(c => c.UserId).ToHashSet();

    private async Task<IReadOnlyCollection<Guid>> PeopleAsync(MessageGroup g, IEnumerable<Guid> chosen, CancellationToken ct)
    {
        if (g.Kind == MessageGroupKind.Chosen) return chosen.Distinct().ToList();
        var (students, parents) = g.Kind == MessageGroupKind.Course ? await store.OfCourseAsync(g.CourseOfferingId!.Value, ct) : await store.OfLevelAsync(g.ProgramId!.Value, g.Level!.Value, ct);
        return (g.Who switch { MessageGroupWho.Parents => parents, MessageGroupWho.Students => students, _ => students.Concat(parents) }).Distinct().ToList();
    }

    public async Task<MessagingResult<MessageGroupDto>> SaveGroupAsync(Guid userId, string role, Guid? id, SaveMessageGroupRequest r, CancellationToken ct = default)
    {
        if (!MessagingService.IsStaff(role)) return StaffOnly<MessageGroupDto>();
        if (!Enum.TryParse<MessageGroupKind>(r.Kind ?? nameof(MessageGroupKind.Chosen), true, out var kind)) return MessagingResult<MessageGroupDto>.Invalid("Choose what the group is.");
        if (!Enum.TryParse<MessageGroupWho>(r.Who ?? nameof(MessageGroupWho.Parents), true, out var who)) return MessagingResult<MessageGroupDto>.Invalid("Choose parents, students or both.");
        if (kind == MessageGroupKind.Course && (await store.CoursesAsync(userId, role, ct)).All(c => c.Id != r.CourseOfferingId)) return MessagingResult<MessageGroupDto>.Invalid("Choose one of your courses.");
        if (kind == MessageGroupKind.Level && (!IsAdmin(role) || (await store.LevelsAsync(userId, role, ct)).All(l => l.ProgramId != r.ProgramId || l.Level != r.Level)))
            return MessagingResult<MessageGroupDto>.Invalid("Choose one of the classes you look after.");
        var tenant = await store.TenantOfAsync(userId, ct);
        List<Guid>? wanted = null;
        if (kind == MessageGroupKind.Chosen && (r.MemberIds is not null || id is null))
        {
            var allowed = await AllowedAsync(userId, role, ct);
            wanted = (r.MemberIds ?? []).Distinct().Where(allowed.Contains).ToList();
            if (wanted.Count == 0) return MessagingResult<MessageGroupDto>.Invalid("Choose at least one person.");
            if (wanted.Count > MaxMembers) return MessagingResult<MessageGroupDto>.Invalid($"A group can have up to {MaxMembers} people.");
        }
        MessageGroup g;
        List<MessageGroupMember> members = [];
        try
        {
            if (id is { } own)
            {
                if (await store.GroupAsync(own, ct) is not { } found || !InReach(found.OwnerUserId, found.TenantId, found.IsShared, userId, role, tenant)) return new(null, 404, "Group not found.");
                g = found;
                members = await store.MembersAsync([g.Id], ct);
                g.Edit(r.Name, kind, who, r.CourseOfferingId, r.ProgramId, r.Level, r.IsShared && IsAdmin(role));
            }
            else
            {
                if ((await store.GroupsAsync(userId, tenant, ct)).Count(x => x.OwnerUserId == userId) >= MaxEach) return MessagingResult<MessageGroupDto>.Invalid($"You can keep up to {MaxEach} groups.");
                g = new MessageGroup(tenant, userId, r.Name, kind, who, r.CourseOfferingId, r.ProgramId, r.Level, r.IsShared && IsAdmin(role));
                store.Add(g);
            }
        }
        catch (ArgumentException ex) { return MessagingResult<MessageGroupDto>.Invalid(ex.Plain()); }
        if (kind != MessageGroupKind.Chosen) foreach (var m in members) store.Remove(m);
        else if (wanted is not null)
        {
            foreach (var m in members.Where(m => !wanted.Contains(m.UserId))) store.Remove(m);
            foreach (var u in wanted.Except(members.Select(m => m.UserId))) store.Add(new MessageGroupMember(g.Id, u));
        }
        await store.SaveAsync(ct);
        return MessagingResult<MessageGroupDto>.Success((await DtosAsync([g], userId, role, ct))[0]);
    }

    public async Task<MessagingResult<bool>> DeleteGroupAsync(Guid userId, string role, Guid id, CancellationToken ct = default)
    {
        if (await store.GroupAsync(id, ct) is not { } g || !InReach(g.OwnerUserId, g.TenantId, g.IsShared, userId, role, await store.TenantOfAsync(userId, ct))) return new(false, 404, "Group not found.");
        store.Remove(g);
        await store.SaveAsync(ct);
        return MessagingResult<bool>.Success(true);
    }

    // ── For sending ──────────────────────────────────────────────────────────

    /// <summary>The people of the groups (the person's own or shared ones) whom the person may write to; null when a group is not theirs to use.</summary>
    public async Task<IReadOnlyList<Guid>?> ResolveAsync(Guid userId, string role, IReadOnlyCollection<Guid> groupIds, IReadOnlySet<Guid> allowed, CancellationToken ct = default)
    {
        if (!MessagingService.IsStaff(role)) return null;
        var usable = (await store.GroupsAsync(userId, await store.TenantOfAsync(userId, ct), ct)).Where(g => groupIds.Contains(g.Id)).ToList();
        if (usable.Count != groupIds.Distinct().Count()) return null;
        var members = (await store.MembersAsync(usable.Select(g => g.Id).ToList(), ct)).ToLookup(m => m.GroupId, m => m.UserId);
        var people = new List<Guid>();
        foreach (var g in usable) people.AddRange(await PeopleAsync(g, members[g.Id], ct));
        return people.Distinct().Where(allowed.Contains).ToList();
    }

    public static bool HasWords(string text) => text.Contains("{name}", StringComparison.OrdinalIgnoreCase) || text.Contains("{student}", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// What {name} and {student} mean for each person: for a parent, their children the sender may write to (those a teacher
    /// teaches), or all their children when none is; for anyone else their own name.
    /// </summary>
    public async Task<IReadOnlyDictionary<Guid, MessageWords>> WordsAsync(IReadOnlyCollection<ConversationPersonDto> people, IReadOnlySet<Guid> allowed, CancellationToken ct = default)
    {
        var parents = people.Where(p => p.Role == "Parent").Select(p => p.UserId).ToList();
        var children = (parents.Count == 0 ? [] : await store.ChildrenAsync(parents, ct)).ToLookup(c => c.ParentUserId);
        return people.ToDictionary(p => p.UserId, p =>
        {
            var own = children[p.UserId].Where(c => allowed.Contains(c.ChildUserId)).ToList();
            if (own.Count == 0) own = children[p.UserId].ToList();
            var names = own.DistinctBy(c => c.ChildUserId).Select(c => c.Child).OrderBy(n => n, StringComparer.CurrentCulture).ToList();
            return new MessageWords(p.Name, p.Role != "Parent" || names.Count == 0 ? p.Name : string.Join(", ", names));
        });
    }

    public static string Fill(string text, MessageWords? words)
        => words is null ? text : text.Replace("{name}", words.Name, StringComparison.OrdinalIgnoreCase).Replace("{student}", words.Student, StringComparison.OrdinalIgnoreCase);

    public async Task<(int Emails, int Phones)> AlsoSendAsync(IEnumerable<DirectDelivery> deliveries, CancellationToken ct = default)
    {
        var list = deliveries.Where(d => (d.Email && EmailReady) || (d.Sms && SmsReady)).ToList();
        if (direct is null || list.Count == 0) return (0, 0);
        foreach (var d in list) direct.Enqueue(d);
        var (emails, phones) = await direct.ReachAsync(list.SelectMany(d => d.UserIds).Distinct().ToList(), ct);
        return (list[0].Email && EmailReady ? emails : 0, list[0].Sms && SmsReady ? phones : 0);
    }
}
