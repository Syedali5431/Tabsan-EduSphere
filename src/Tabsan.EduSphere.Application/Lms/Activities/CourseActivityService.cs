using Tabsan.EduSphere.Domain.Lms;

namespace Tabsan.EduSphere.Application.Lms.Activities;

/// <summary>
/// Course activities: a wiki the class writes together (every save kept as a revision, and two people saving at once are
/// told rather than one losing their work), a glossary of terms, a database whose entries have the teacher's fields, and a
/// lesson whose questions send students to different pages, with a score. The course's teachers (and its department's
/// admins) make and run them; enrolled students take part once an activity is published and its module is open.
/// Students' glossary and database entries can wait for a teacher's approval before the class sees them.
/// </summary>
public sealed class CourseActivityService
{
    private readonly IActivityStore _store;
    private readonly ModuleItemService? _modules;

    public CourseActivityService(IActivityStore store, ModuleItemService? modules = null)
    {
        _store = store;
        _modules = modules;
    }

    /// <summary>The actor with their student profile filled in (when the sign-in did not carry it).</summary>
    public async Task<ActivityActor> ActorAsync(Guid userId, string role, Guid? tenantId, Guid? studentProfileId, CancellationToken ct = default)
        => new(userId, role, tenantId, studentProfileId ?? (role == "Student" ? await _store.StudentOfUserAsync(userId, ct) : null));

    private static bool IsStaff(string role) => role is "SuperAdmin" or "Admin" or "Faculty";

    private async Task<bool> CanManageAsync(ActivityActor actor, ActivityOffering o, CancellationToken ct)
    {
        if (actor.Role == "SuperAdmin") return actor.TenantId is null || actor.TenantId == o.TenantId;
        if (actor.TenantId is { } t && o.TenantId is { } ot && t != ot) return false;
        if (actor.Role == "Faculty" && o.TeacherUserId == actor.UserId) return true;
        return actor.Role is "Admin" or "Faculty" && (await _store.DepartmentsOfAsync(actor.UserId, actor.Role, ct)).Contains(o.DepartmentId);
    }

    /// <summary>Whether the actor runs the course (its teacher, staff of its department, or the school's super admin).</summary>
    public async Task<bool> CanManageOfferingAsync(ActivityActor actor, Guid offeringId, CancellationToken ct = default)
        => IsStaff(actor.Role) && await _store.OfferingAsync(offeringId, ct) is { } offering && await CanManageAsync(actor, offering, ct);

    /// <summary>The activity, whether the actor runs it, and why they cannot open it (null when they can).</summary>
    private async Task<(CourseActivity? Activity, ActivityOffering? Offering, bool Manage, ActivityResult<T>? Error)> OpenAsync<T>(ActivityActor actor, Guid activityId,
        CancellationToken ct)
    {
        var activity = await _store.ActivityAsync(activityId, ct);
        var offering = activity is null ? null : await _store.OfferingAsync(activity.OfferingId, ct);
        if (activity is null || offering is null) return (null, null, false, ActivityResult<T>.NotFound("Activity not found."));
        if (IsStaff(actor.Role))
            return await CanManageAsync(actor, offering, ct) ? (activity, offering, true, null) : (null, null, false, ActivityResult<T>.Forbidden("You cannot change this course."));
        if (actor.StudentProfileId is not { } student || !activity.IsPublished || !await _store.IsEnrolledAsync(offering.OfferingId, student, ct))
            return (null, null, false, ActivityResult<T>.NotFound("Activity not found."));
        if (_modules is not null && await _modules.LockReasonAsync(student, ModuleItemType.Activity, activity.Id, ct) is { } locked)
            return (null, null, false, ActivityResult<T>.Forbidden(locked));
        return (activity, offering, false, null);
    }

    private static ActivityDto ToDto(CourseActivity a, ActivityOffering o, bool manage)
        => new(a.Id, a.OfferingId, o.Course, a.Kind.ToString(), a.Title, a.Description, a.IsPublished, a.StudentsContribute, a.NeedsApproval, manage,
            manage || a.StudentsContribute);

    // ═════════════════════════════════════════════════════════════════════════
    // Activities
    // ═════════════════════════════════════════════════════════════════════════

    public async Task<ActivityResult<IReadOnlyList<ActivitySummaryDto>>> ListAsync(ActivityActor actor, Guid offeringId, CancellationToken ct = default)
    {
        if (await _store.OfferingAsync(offeringId, ct) is not { } offering) return ActivityResult<IReadOnlyList<ActivitySummaryDto>>.NotFound("Course not found.");
        var manage = IsStaff(actor.Role) && await CanManageAsync(actor, offering, ct);
        if (IsStaff(actor.Role) && !manage) return ActivityResult<IReadOnlyList<ActivitySummaryDto>>.Forbidden("You cannot change this course.");
        if (!manage && (actor.StudentProfileId is not { } s || !await _store.IsEnrolledAsync(offeringId, s, ct)))
            return ActivityResult<IReadOnlyList<ActivitySummaryDto>>.Forbidden("You are not in this course.");
        var list = (await _store.ActivitiesAsync(offeringId, ct)).Where(a => manage || a.IsPublished).OrderBy(a => a.Title).ToList();
        var counts = await _store.CountsAsync(list, ct);
        return ActivityResult<IReadOnlyList<ActivitySummaryDto>>.Success(list.Select(a => new ActivitySummaryDto(a.Id, a.OfferingId, a.Kind.ToString(), a.Title, a.IsPublished,
            counts.GetValueOrDefault(a.Id))).ToList());
    }

    public async Task<ActivityResult<ActivityDto>> CreateAsync(ActivityActor actor, Guid offeringId, SaveActivityRequest request, DateTime now, CancellationToken ct = default)
    {
        if (await _store.OfferingAsync(offeringId, ct) is not { } offering) return ActivityResult<ActivityDto>.NotFound("Course not found.");
        if (!IsStaff(actor.Role) || !await CanManageAsync(actor, offering, ct)) return ActivityResult<ActivityDto>.Forbidden("You cannot change this course.");
        if (!Enum.TryParse<CourseActivityKind>(request?.Kind, true, out var kind) || !Enum.IsDefined(kind)) return ActivityResult<ActivityDto>.Invalid("Choose the kind of activity.");
        CourseActivity activity;
        try
        {
            activity = new CourseActivity(offeringId, kind, request!.Title ?? "", actor.UserId, now);
            activity.Update(request.Title ?? "", request.Description, request.StudentsContribute, request.NeedsApproval);
            activity.SetPublished(request.IsPublished);
        }
        catch (ArgumentException ex) { return ActivityResult<ActivityDto>.Invalid(ex.Plain()); }
        _store.Add(activity);
        await _store.SaveChangesAsync(ct);
        return ActivityResult<ActivityDto>.Success(ToDto(activity, offering, true), 201);
    }

    public async Task<ActivityResult<ActivityDetailDto>> DetailAsync(ActivityActor actor, Guid activityId, CancellationToken ct = default)
    {
        var (a, o, manage, error) = await OpenAsync<ActivityDetailDto>(actor, activityId, ct);
        if (error is not null) return error;
        var activity = a!;
        List<WikiPageSummaryDto> wiki = [];
        List<GlossaryEntryDto> glossary = [];
        List<DatabaseFieldDto> fields = [];
        List<DatabaseRecordDto> records = [];
        List<LessonPageDto> lesson = [];
        List<LessonAttemptDto> attempts = [];
        switch (activity.Kind)
        {
            case CourseActivityKind.Wiki:
                var pages = await _store.WikiPagesAsync(activity.Id, ct);
                var editors = await _store.NamesAsync(pages.Select(p => p.LastEditedByUserId).Distinct().ToList(), ct);
                wiki = pages.OrderBy(p => p.Title).Select(p => new WikiPageSummaryDto(p.Id, p.Title, p.Version, p.UpdatedAt ?? p.CreatedAt, editors.GetValueOrDefault(p.LastEditedByUserId) ?? "")).ToList();
                break;
            case CourseActivityKind.Glossary:
                var entries = (await _store.GlossaryAsync(activity.Id, ct)).Where(e => manage || e.Approved || e.AuthorUserId == actor.UserId).ToList();
                var authors = await _store.NamesAsync(entries.Select(e => e.AuthorUserId).Distinct().ToList(), ct);
                glossary = entries.OrderBy(e => e.Term, StringComparer.CurrentCultureIgnoreCase)
                    .Select(e => new GlossaryEntryDto(e.Id, e.Term, e.Definition, e.Aliases, authors.GetValueOrDefault(e.AuthorUserId) ?? "", e.Approved, e.AuthorUserId == actor.UserId)).ToList();
                break;
            case CourseActivityKind.Database:
                fields = (await _store.FieldsAsync(activity.Id, ct)).OrderBy(f => f.Position).Select(ToDto).ToList();
                var rows = (await _store.RecordsAsync(activity.Id, ct)).Where(r => manage || r.Approved || r.AuthorUserId == actor.UserId).ToList();
                var writers = await _store.NamesAsync(rows.Select(r => r.AuthorUserId).Distinct().ToList(), ct);
                records = rows.OrderByDescending(r => r.CreatedAt).Select(r => new DatabaseRecordDto(r.Id, writers.GetValueOrDefault(r.AuthorUserId) ?? "", r.CreatedAt, r.Approved,
                    r.AuthorUserId == actor.UserId, r.Values())).ToList();
                break;
            case CourseActivityKind.Lesson:
                if (manage)
                {
                    lesson = (await _store.LessonPagesAsync(activity.Id, ct)).OrderBy(p => p.Position).Select(p => ToDto(p, true)).ToList();
                    var all = await _store.AttemptsAsync(activity.Id, ct);
                    var names = await _store.StudentNamesAsync(all.Select(x => x.StudentProfileId).Distinct().ToList(), ct);
                    attempts = all.OrderBy(x => names.GetValueOrDefault(x.StudentProfileId)).Select(x => new LessonAttemptDto(x.StudentProfileId,
                        names.GetValueOrDefault(x.StudentProfileId) ?? "", x.FinishedAt is not null, x.ScorePercent, x.Answered, x.CreatedAt)).ToList();
                }
                break;
        }
        return ActivityResult<ActivityDetailDto>.Success(new ActivityDetailDto(ToDto(activity, o!, manage), wiki, glossary, fields, records, lesson, attempts));
    }

    public async Task<ActivityResult<ActivityDto>> UpdateAsync(ActivityActor actor, Guid activityId, SaveActivityRequest request, CancellationToken ct = default)
    {
        var (a, o, manage, error) = await OpenAsync<ActivityDto>(actor, activityId, ct);
        if (error is not null) return error;
        if (!manage) return ActivityResult<ActivityDto>.Forbidden("Only the course's teachers change the activity.");
        try
        {
            a!.Update(request?.Title ?? "", request?.Description, request?.StudentsContribute ?? true, request?.NeedsApproval ?? false);
            a.SetPublished(request?.IsPublished ?? a.IsPublished);
        }
        catch (ArgumentException ex) { return ActivityResult<ActivityDto>.Invalid(ex.Plain()); }
        await _store.SaveChangesAsync(ct);
        return ActivityResult<ActivityDto>.Success(ToDto(a, o!, true));
    }

    public async Task<ActivityResult<bool>> DeleteAsync(ActivityActor actor, Guid activityId, CancellationToken ct = default)
    {
        var (a, _, manage, error) = await OpenAsync<bool>(actor, activityId, ct);
        if (error is not null) return error;
        if (!manage) return ActivityResult<bool>.Forbidden("Only the course's teachers change the activity.");
        _store.Remove(a!);
        await _store.SaveChangesAsync(ct);
        return ActivityResult<bool>.Success(true);
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Wiki
    // ═════════════════════════════════════════════════════════════════════════

    private static ActivityResult<T>? CheckKind<T>(CourseActivity a, CourseActivityKind kind)
        => a.Kind == kind ? null : ActivityResult<T>.Invalid("That does not belong to this kind of activity.");

    public async Task<ActivityResult<WikiPageDto>> WikiPageAsync(ActivityActor actor, Guid pageId, CancellationToken ct = default)
    {
        if (await _store.WikiPageAsync(pageId, ct) is not { } page) return ActivityResult<WikiPageDto>.NotFound("Page not found.");
        var (_, _, _, error) = await OpenAsync<WikiPageDto>(actor, page.ActivityId, ct);
        if (error is not null) return error;
        return ActivityResult<WikiPageDto>.Success(await ToDtoAsync(page, ct));
    }

    private async Task<WikiPageDto> ToDtoAsync(WikiPage page, CancellationToken ct)
    {
        var revisions = await _store.RevisionsAsync(page.Id, ct);
        var names = await _store.NamesAsync(revisions.Select(r => r.EditedByUserId).Append(page.LastEditedByUserId).Distinct().ToList(), ct);
        return new WikiPageDto(page.Id, page.Title, page.Body, page.Version, page.UpdatedAt ?? page.CreatedAt, names.GetValueOrDefault(page.LastEditedByUserId) ?? "",
            revisions.OrderByDescending(r => r.Version).Select(r => new WikiRevisionDto(r.Version, names.GetValueOrDefault(r.EditedByUserId) ?? "", r.CreatedAt)).ToList());
    }

    /// <summary>An earlier version of a wiki page's text.</summary>
    public async Task<ActivityResult<string>> WikiRevisionAsync(ActivityActor actor, Guid pageId, int version, CancellationToken ct = default)
    {
        if (await _store.WikiPageAsync(pageId, ct) is not { } page) return ActivityResult<string>.NotFound("Page not found.");
        var (_, _, _, error) = await OpenAsync<string>(actor, page.ActivityId, ct);
        if (error is not null) return error;
        return (await _store.RevisionsAsync(pageId, ct)).FirstOrDefault(r => r.Version == version) is { } revision
            ? ActivityResult<string>.Success(revision.Body) : ActivityResult<string>.NotFound("That version was not found.");
    }

    public async Task<ActivityResult<WikiPageDto>> CreateWikiPageAsync(ActivityActor actor, Guid activityId, SaveWikiPageRequest request, DateTime now, CancellationToken ct = default)
    {
        var (a, _, manage, error) = await OpenAsync<WikiPageDto>(actor, activityId, ct);
        if (error is not null) return error;
        if (CheckKind<WikiPageDto>(a!, CourseActivityKind.Wiki) is { } wrong) return wrong;
        if (!manage && !a!.StudentsContribute) return ActivityResult<WikiPageDto>.Forbidden("Only teachers write in this wiki.");
        string title;
        try { title = WikiPage.CheckTitle(request?.Title); }
        catch (ArgumentException ex) { return ActivityResult<WikiPageDto>.Invalid(ex.Plain()); }
        if ((await _store.WikiPagesAsync(activityId, ct)).Any(p => string.Equals(p.Title, title, StringComparison.OrdinalIgnoreCase)))
            return ActivityResult<WikiPageDto>.Conflict("The wiki already has a page with that title.");
        WikiPage page;
        try { page = new WikiPage(activityId, title, request!.Body, actor.UserId, now); }
        catch (ArgumentException ex) { return ActivityResult<WikiPageDto>.Invalid(ex.Plain()); }
        _store.Add(page);
        _store.Add(new WikiRevision(page, now));
        await _store.SaveChangesAsync(ct);
        return ActivityResult<WikiPageDto>.Success(await ToDtoAsync(page, ct), 201);
    }

    /// <summary>Saves a page. <see cref="SaveWikiPageRequest.Version"/> is the version the person started from: when someone
    /// saved in between, nothing is saved and they are told (their text is not lost: the page shows it again).</summary>
    public async Task<ActivityResult<WikiPageDto>> SaveWikiPageAsync(ActivityActor actor, Guid pageId, SaveWikiPageRequest request, DateTime now, CancellationToken ct = default)
    {
        if (await _store.WikiPageAsync(pageId, ct) is not { } page) return ActivityResult<WikiPageDto>.NotFound("Page not found.");
        var (a, _, manage, error) = await OpenAsync<WikiPageDto>(actor, page.ActivityId, ct);
        if (error is not null) return error;
        if (!manage && !a!.StudentsContribute) return ActivityResult<WikiPageDto>.Forbidden("Only teachers write in this wiki.");
        if (request is null || request.Version != page.Version)
            return ActivityResult<WikiPageDto>.Conflict("Someone else saved this page while you were writing. Copy your text, open the page again and add your changes.");
        try { page.Edit(request.Body, actor.UserId, now); }
        catch (ArgumentException ex) { return ActivityResult<WikiPageDto>.Invalid(ex.Plain()); }
        _store.Add(new WikiRevision(page, now));
        await _store.SaveChangesAsync(ct);
        return ActivityResult<WikiPageDto>.Success(await ToDtoAsync(page, ct));
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Glossary
    // ═════════════════════════════════════════════════════════════════════════

    public async Task<ActivityResult<Guid>> AddGlossaryEntryAsync(ActivityActor actor, Guid activityId, SaveGlossaryEntryRequest request, DateTime now, CancellationToken ct = default)
    {
        var (a, _, manage, error) = await OpenAsync<Guid>(actor, activityId, ct);
        if (error is not null) return error;
        if (CheckKind<Guid>(a!, CourseActivityKind.Glossary) is { } wrong) return wrong;
        if (!manage && !a!.StudentsContribute) return ActivityResult<Guid>.Forbidden("Only teachers add to this glossary.");
        GlossaryEntry entry;
        try { entry = new GlossaryEntry(activityId, request?.Term ?? "", request?.Definition, request?.Aliases, actor.UserId, manage || !a!.NeedsApproval, now); }
        catch (ArgumentException ex) { return ActivityResult<Guid>.Invalid(ex.Plain()); }
        _store.Add(entry);
        await _store.SaveChangesAsync(ct);
        return ActivityResult<Guid>.Success(entry.Id, 201);
    }

    private async Task<(GlossaryEntry? Entry, bool Manage, ActivityResult<T>? Error)> OwnGlossaryAsync<T>(ActivityActor actor, Guid entryId, CancellationToken ct)
    {
        if (await _store.GlossaryEntryAsync(entryId, ct) is not { } entry) return (null, false, ActivityResult<T>.NotFound("Entry not found."));
        var (_, _, manage, error) = await OpenAsync<T>(actor, entry.ActivityId, ct);
        if (error is not null) return (null, false, error);
        return manage || entry.AuthorUserId == actor.UserId ? (entry, manage, null) : (null, false, ActivityResult<T>.Forbidden("Only its author or a teacher changes an entry."));
    }

    public async Task<ActivityResult<bool>> UpdateGlossaryEntryAsync(ActivityActor actor, Guid entryId, SaveGlossaryEntryRequest request, CancellationToken ct = default)
    {
        var (entry, _, error) = await OwnGlossaryAsync<bool>(actor, entryId, ct);
        if (error is not null) return error;
        try { entry!.Update(request?.Term ?? "", request?.Definition, request?.Aliases); }
        catch (ArgumentException ex) { return ActivityResult<bool>.Invalid(ex.Plain()); }
        await _store.SaveChangesAsync(ct);
        return ActivityResult<bool>.Success(true);
    }

    public async Task<ActivityResult<bool>> RemoveGlossaryEntryAsync(ActivityActor actor, Guid entryId, CancellationToken ct = default)
    {
        var (entry, _, error) = await OwnGlossaryAsync<bool>(actor, entryId, ct);
        if (error is not null) return error;
        _store.Remove(entry!);
        await _store.SaveChangesAsync(ct);
        return ActivityResult<bool>.Success(true);
    }

    public async Task<ActivityResult<bool>> ApproveGlossaryEntryAsync(ActivityActor actor, Guid entryId, CancellationToken ct = default)
    {
        var (entry, manage, error) = await OwnGlossaryAsync<bool>(actor, entryId, ct);
        if (error is not null) return error;
        if (!manage) return ActivityResult<bool>.Forbidden("Only teachers approve entries.");
        entry!.Approve();
        await _store.SaveChangesAsync(ct);
        return ActivityResult<bool>.Success(true);
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Database
    // ═════════════════════════════════════════════════════════════════════════

    private static DatabaseFieldDto ToDto(DatabaseField f) => new(f.Id, f.Name, f.FieldType.ToString(), f.Choices(), f.Required, f.Position);

    public async Task<ActivityResult<DatabaseFieldDto>> AddFieldAsync(ActivityActor actor, Guid activityId, SaveDatabaseFieldRequest request, CancellationToken ct = default)
    {
        var (a, _, manage, error) = await OpenAsync<DatabaseFieldDto>(actor, activityId, ct);
        if (error is not null) return error;
        if (CheckKind<DatabaseFieldDto>(a!, CourseActivityKind.Database) is { } wrong) return wrong;
        if (!manage) return ActivityResult<DatabaseFieldDto>.Forbidden("Only the course's teachers change the activity.");
        if (!Enum.TryParse<DatabaseFieldType>(request?.Type, true, out var type) || !Enum.IsDefined(type)) return ActivityResult<DatabaseFieldDto>.Invalid("Choose the kind of field.");
        var fields = await _store.FieldsAsync(activityId, ct);
        if (fields.Count >= 20) return ActivityResult<DatabaseFieldDto>.Invalid("A database has at most 20 fields.");
        DatabaseField field;
        try { field = new DatabaseField(activityId, request!.Name ?? "", type, request.Options, request.Required, fields.Count == 0 ? 1 : fields.Max(f => f.Position) + 1); }
        catch (ArgumentException ex) { return ActivityResult<DatabaseFieldDto>.Invalid(ex.Plain()); }
        _store.Add(field);
        await _store.SaveChangesAsync(ct);
        return ActivityResult<DatabaseFieldDto>.Success(ToDto(field), 201);
    }

    public async Task<ActivityResult<bool>> RemoveFieldAsync(ActivityActor actor, Guid fieldId, CancellationToken ct = default)
    {
        if (await _store.FieldAsync(fieldId, ct) is not { } field) return ActivityResult<bool>.NotFound("Field not found.");
        var (_, _, manage, error) = await OpenAsync<bool>(actor, field.ActivityId, ct);
        if (error is not null) return error;
        if (!manage) return ActivityResult<bool>.Forbidden("Only the course's teachers change the activity.");
        _store.Remove(field);
        await _store.SaveChangesAsync(ct);
        return ActivityResult<bool>.Success(true);
    }

    public async Task<ActivityResult<Guid>> AddRecordAsync(ActivityActor actor, Guid activityId, SaveDatabaseRecordRequest request, DateTime now, CancellationToken ct = default)
    {
        var (a, _, manage, error) = await OpenAsync<Guid>(actor, activityId, ct);
        if (error is not null) return error;
        if (CheckKind<Guid>(a!, CourseActivityKind.Database) is { } wrong) return wrong;
        if (!manage && !a!.StudentsContribute) return ActivityResult<Guid>.Forbidden("Only teachers add to this database.");
        var fields = await _store.FieldsAsync(activityId, ct);
        if (fields.Count == 0) return ActivityResult<Guid>.Invalid("The database has no fields yet.");
        var record = new DatabaseRecord(activityId, actor.UserId, manage || !a!.NeedsApproval, now);
        var problems = record.SetValues(fields, request?.Values ?? new Dictionary<Guid, string?>());
        if (problems.Count > 0) return ActivityResult<Guid>.Invalid(string.Join(" ", problems));
        _store.Add(record);
        await _store.SaveChangesAsync(ct);
        return ActivityResult<Guid>.Success(record.Id, 201);
    }

    private async Task<(DatabaseRecord? Record, bool Manage, ActivityResult<T>? Error)> OwnRecordAsync<T>(ActivityActor actor, Guid recordId, CancellationToken ct)
    {
        if (await _store.RecordAsync(recordId, ct) is not { } record) return (null, false, ActivityResult<T>.NotFound("Entry not found."));
        var (_, _, manage, error) = await OpenAsync<T>(actor, record.ActivityId, ct);
        if (error is not null) return (null, false, error);
        return manage || record.AuthorUserId == actor.UserId ? (record, manage, null) : (null, false, ActivityResult<T>.Forbidden("Only its author or a teacher changes an entry."));
    }

    public async Task<ActivityResult<bool>> UpdateRecordAsync(ActivityActor actor, Guid recordId, SaveDatabaseRecordRequest request, CancellationToken ct = default)
    {
        var (record, _, error) = await OwnRecordAsync<bool>(actor, recordId, ct);
        if (error is not null) return error;
        var problems = record!.SetValues(await _store.FieldsAsync(record.ActivityId, ct), request?.Values ?? new Dictionary<Guid, string?>());
        if (problems.Count > 0) return ActivityResult<bool>.Invalid(string.Join(" ", problems));
        await _store.SaveChangesAsync(ct);
        return ActivityResult<bool>.Success(true);
    }

    public async Task<ActivityResult<bool>> RemoveRecordAsync(ActivityActor actor, Guid recordId, CancellationToken ct = default)
    {
        var (record, _, error) = await OwnRecordAsync<bool>(actor, recordId, ct);
        if (error is not null) return error;
        _store.Remove(record!);
        await _store.SaveChangesAsync(ct);
        return ActivityResult<bool>.Success(true);
    }

    public async Task<ActivityResult<bool>> ApproveRecordAsync(ActivityActor actor, Guid recordId, CancellationToken ct = default)
    {
        var (record, manage, error) = await OwnRecordAsync<bool>(actor, recordId, ct);
        if (error is not null) return error;
        if (!manage) return ActivityResult<bool>.Forbidden("Only teachers approve entries.");
        record!.Approve();
        await _store.SaveChangesAsync(ct);
        return ActivityResult<bool>.Success(true);
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Lesson
    // ═════════════════════════════════════════════════════════════════════════

    private static LessonPageDto ToDto(LessonPage p, bool withAnswers)
        => new(p.Id, p.Title, p.Body, p.Question, p.Choices().Select((c, i) => new LessonChoiceDto(i, c.Text, withAnswers ? c.Correct : null,
            withAnswers ? c.NextPageId : null, withAnswers ? c.EndsLesson : null)).ToList(), p.Position);

    private static ActivityResult<T>? ParseChoices<T>(IReadOnlyList<LessonChoiceRequest>? requests, IReadOnlyCollection<Guid> pageIds, out List<LessonChoice> choices)
    {
        choices = [];
        foreach (var c in requests ?? [])
        {
            if (string.IsNullOrWhiteSpace(c.Text)) continue;
            var next = (c.Next ?? "next").Trim().ToLowerInvariant();
            if (next == "end") choices.Add(new LessonChoice(c.Text, c.Correct, null, true));
            else if (next == "next") choices.Add(new LessonChoice(c.Text, c.Correct, null, false));
            else if (Guid.TryParse(next, out var page) && pageIds.Contains(page)) choices.Add(new LessonChoice(c.Text, c.Correct, page, false));
            else return ActivityResult<T>.Invalid("An answer leads to a page that is not in this lesson.");
        }
        return null;
    }

    public async Task<ActivityResult<LessonPageDto>> AddLessonPageAsync(ActivityActor actor, Guid activityId, SaveLessonPageRequest request, CancellationToken ct = default)
    {
        var (a, _, manage, error) = await OpenAsync<LessonPageDto>(actor, activityId, ct);
        if (error is not null) return error;
        if (CheckKind<LessonPageDto>(a!, CourseActivityKind.Lesson) is { } wrong) return wrong;
        if (!manage) return ActivityResult<LessonPageDto>.Forbidden("Only the course's teachers change the activity.");
        var pages = await _store.LessonPagesAsync(activityId, ct);
        if (ParseChoices<LessonPageDto>(request?.Choices, pages.Select(p => p.Id).ToList(), out var choices) is { } bad) return bad;
        var page = new LessonPage(activityId, pages.Count == 0 ? 1 : pages.Max(p => p.Position) + 1);
        try { page.Update(request?.Title ?? "", request?.Body, request?.Question, choices); }
        catch (ArgumentException ex) { return ActivityResult<LessonPageDto>.Invalid(ex.Plain()); }
        _store.Add(page);
        await _store.SaveChangesAsync(ct);
        return ActivityResult<LessonPageDto>.Success(ToDto(page, true), 201);
    }

    public async Task<ActivityResult<LessonPageDto>> UpdateLessonPageAsync(ActivityActor actor, Guid pageId, SaveLessonPageRequest request, CancellationToken ct = default)
    {
        if (await _store.LessonPageAsync(pageId, ct) is not { } page) return ActivityResult<LessonPageDto>.NotFound("Page not found.");
        var (_, _, manage, error) = await OpenAsync<LessonPageDto>(actor, page.ActivityId, ct);
        if (error is not null) return error;
        if (!manage) return ActivityResult<LessonPageDto>.Forbidden("Only the course's teachers change the activity.");
        var pages = await _store.LessonPagesAsync(page.ActivityId, ct);
        if (ParseChoices<LessonPageDto>(request?.Choices, pages.Select(p => p.Id).ToList(), out var choices) is { } bad) return bad;
        try { page.Update(request?.Title ?? "", request?.Body, request?.Question, choices); }
        catch (ArgumentException ex) { return ActivityResult<LessonPageDto>.Invalid(ex.Plain()); }
        await _store.SaveChangesAsync(ct);
        return ActivityResult<LessonPageDto>.Success(ToDto(page, true));
    }

    public async Task<ActivityResult<bool>> RemoveLessonPageAsync(ActivityActor actor, Guid pageId, CancellationToken ct = default)
    {
        if (await _store.LessonPageAsync(pageId, ct) is not { } page) return ActivityResult<bool>.NotFound("Page not found.");
        var (_, _, manage, error) = await OpenAsync<bool>(actor, page.ActivityId, ct);
        if (error is not null) return error;
        if (!manage) return ActivityResult<bool>.Forbidden("Only the course's teachers change the activity.");
        // Answers that led to it now lead to the following page.
        foreach (var other in await _store.LessonPagesAsync(page.ActivityId, ct))
        {
            var choices = other.Choices();
            if (choices.Any(c => c.NextPageId == page.Id))
                other.Update(other.Title, other.Body, other.Question, choices.Select(c => c.NextPageId == page.Id ? c with { NextPageId = null } : c).ToList());
        }
        _store.Remove(page);
        await _store.SaveChangesAsync(ct);
        return ActivityResult<bool>.Success(true);
    }

    public async Task<ActivityResult<bool>> MoveLessonPageAsync(ActivityActor actor, Guid pageId, bool up, CancellationToken ct = default)
    {
        if (await _store.LessonPageAsync(pageId, ct) is not { } page) return ActivityResult<bool>.NotFound("Page not found.");
        var (_, _, manage, error) = await OpenAsync<bool>(actor, page.ActivityId, ct);
        if (error is not null) return error;
        if (!manage) return ActivityResult<bool>.Forbidden("Only the course's teachers change the activity.");
        var pages = (await _store.LessonPagesAsync(page.ActivityId, ct)).OrderBy(p => p.Position).ToList();
        var i = pages.FindIndex(p => p.Id == pageId);
        var j = up ? i - 1 : i + 1;
        if (j < 0 || j >= pages.Count) return ActivityResult<bool>.Success(true);
        for (var k = 0; k < pages.Count; k++) pages[k].MoveTo(k + 1);
        pages[i].MoveTo(j + 1);
        pages[j].MoveTo(i + 1);
        await _store.SaveChangesAsync(ct);
        return ActivityResult<bool>.Success(true);
    }

    private async Task<LessonPlayDto> PlayDtoAsync(CourseActivity a, LessonAttempt attempt, bool? lastCorrect, CancellationToken ct)
    {
        var pages = await _store.LessonPagesAsync(a.Id, ct);
        var page = attempt.CurrentPageId is { } id ? pages.FirstOrDefault(p => p.Id == id) : null;
        return new LessonPlayDto(a.Id, a.Title, attempt.FinishedAt is not null, attempt.ScorePercent, attempt.Answered, attempt.Correct,
            page is null ? null : ToDto(page, false), lastCorrect, pages.Count);
    }

    private async Task<(CourseActivity? Activity, Guid Student, ActivityResult<T>? Error)> LessonAsync<T>(ActivityActor actor, Guid activityId, CancellationToken ct)
    {
        var (a, _, _, error) = await OpenAsync<T>(actor, activityId, ct);
        if (error is not null) return (null, Guid.Empty, error);
        if (CheckKind<T>(a!, CourseActivityKind.Lesson) is { } wrong) return (null, Guid.Empty, wrong);
        if (actor.StudentProfileId is not { } student) return (null, Guid.Empty, ActivityResult<T>.Forbidden("Lessons are taken by students."));
        return (a, student, null);
    }

    /// <summary>The student's place in the lesson (starting it the first time).</summary>
    public async Task<ActivityResult<LessonPlayDto>> PlayAsync(ActivityActor actor, Guid activityId, DateTime now, CancellationToken ct = default)
    {
        var (a, student, error) = await LessonAsync<LessonPlayDto>(actor, activityId, ct);
        if (error is not null) return error;
        var attempt = await _store.AttemptAsync(a!.Id, student, ct);
        if (attempt is null)
        {
            var first = (await _store.LessonPagesAsync(a.Id, ct)).OrderBy(p => p.Position).FirstOrDefault();
            _store.Add(attempt = new LessonAttempt(a.Id, student, first?.Id, now));
            await _store.SaveChangesAsync(ct);
        }
        return ActivityResult<LessonPlayDto>.Success(await PlayDtoAsync(a, attempt, null, ct));
    }

    /// <summary>Goes on from a content page, or answers the question on the current page.</summary>
    public async Task<ActivityResult<LessonPlayDto>> StepAsync(ActivityActor actor, Guid activityId, int? choice, DateTime now, CancellationToken ct = default)
    {
        var (a, student, error) = await LessonAsync<LessonPlayDto>(actor, activityId, ct);
        if (error is not null) return error;
        var attempt = await _store.AttemptAsync(a!.Id, student, ct);
        if (attempt is null) return ActivityResult<LessonPlayDto>.Invalid("Start the lesson first.");
        if (attempt.FinishedAt is not null) return ActivityResult<LessonPlayDto>.Success(await PlayDtoAsync(a, attempt, null, ct));
        var pages = (await _store.LessonPagesAsync(a.Id, ct)).OrderBy(p => p.Position).ToList();
        var index = pages.FindIndex(p => p.Id == attempt.CurrentPageId);
        if (index < 0) { attempt.Move(null, null, now); await _store.SaveChangesAsync(ct); return ActivityResult<LessonPlayDto>.Success(await PlayDtoAsync(a, attempt, null, ct)); }
        var page = pages[index];
        Guid? following = index + 1 < pages.Count ? pages[index + 1].Id : null;
        bool? correct = null;
        if (page.IsQuestion)
        {
            var choices = page.Choices();
            if (choice is not { } c || c < 0 || c >= choices.Count) return ActivityResult<LessonPlayDto>.Invalid("Choose an answer.");
            var picked = choices[c];
            correct = picked.Correct;
            attempt.Move(picked.EndsLesson ? null : picked.NextPageId ?? following, correct, now);
        }
        else attempt.Move(following, null, now);
        await _store.SaveChangesAsync(ct);
        return ActivityResult<LessonPlayDto>.Success(await PlayDtoAsync(a, attempt, correct, ct));
    }

    /// <summary>Starts the lesson again (the new attempt replaces the old one's score).</summary>
    public async Task<ActivityResult<LessonPlayDto>> RestartAsync(ActivityActor actor, Guid activityId, DateTime now, CancellationToken ct = default)
    {
        var (a, student, error) = await LessonAsync<LessonPlayDto>(actor, activityId, ct);
        if (error is not null) return error;
        if (await _store.AttemptAsync(a!.Id, student, ct) is { } old) _store.Remove(old);
        var first = (await _store.LessonPagesAsync(a.Id, ct)).OrderBy(p => p.Position).FirstOrDefault();
        var attempt = new LessonAttempt(a.Id, student, first?.Id, now);
        _store.Add(attempt);
        await _store.SaveChangesAsync(ct);
        return ActivityResult<LessonPlayDto>.Success(await PlayDtoAsync(a, attempt, null, ct));
    }
}
