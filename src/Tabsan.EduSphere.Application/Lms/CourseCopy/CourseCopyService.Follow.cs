using System.Text.Json;
using Tabsan.EduSphere.Domain.Assignments;
using Tabsan.EduSphere.Domain.Auditing;
using Tabsan.EduSphere.Domain.Lms;
using Tabsan.EduSphere.Domain.Quizzes;
using K = Tabsan.EduSphere.Domain.Lms.CourseCopyLinkKinds;
using N = Tabsan.EduSphere.Application.Lms.TemplateSyncNotes;
using P = Tabsan.EduSphere.Application.Lms.CourseCopyParts;

namespace Tabsan.EduSphere.Application.Lms;

/// <summary>
/// Courses that follow a template. A course copied from a template can follow it: the template's later changes then reach
/// it when the template's owner sends them, or when the course's teacher asks for them. For each module, module item,
/// assignment and quiz the course took from the template, a sync compares fingerprints: what the template changed and the
/// course did not is updated; what the course changed is kept (and reported); what the template added arrives as new
/// content; what the template removed stays in the course (and is reported). A quiz that students have started keeps its
/// questions, and an assignment with work handed in keeps its marks. Dates move by the days chosen at the first copy.
/// </summary>
public sealed partial class CourseCopyService
{
    // ═════════════════════════════════════════════════════════════════════════
    // Following, when copying from a template
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>Starts (or refreshes) <paramref name="target"/> following the template it was just copied from: what was
    /// copied is linked to its original, and what was left out is marked so a sync does not add it later.</summary>
    private async Task FollowAsync(CourseCopyOffering template, CourseCopyOffering target, CourseContent src, CourseCopyOutcome outcome, CourseCopyRequest request,
        DateTime now, CancellationToken ct)
    {
        var follower = await _store.FollowerAsync(template.OfferingId, target.OfferingId, ct);
        if (follower is null) _store.AddFollower(follower = new CourseTemplateFollower(template.OfferingId, target.OfferingId, request.ShiftDays, request.KeepPublished, now));
        else follower.Follow(request.ShiftDays, request.KeepPublished);

        var existing = await _store.LinksAsync(follower.Id, ct);
        var copied = outcome.Links.Select(l => (l.Kind, l.SourceId)).ToHashSet();
        _store.RemoveLinks(existing.Where(l => copied.Contains((l.Kind, l.SourceId))).ToList());
        var known = existing.Where(l => !copied.Contains((l.Kind, l.SourceId))).Select(l => (l.Kind, l.SourceId)).Concat(copied).ToHashSet();

        var links = outcome.Links.Select(l => NewLink(follower.Id, l.Kind, l.SourceId, l.TargetId, src, outcome.Copy)).OfType<CourseCopyLink>().ToList();
        // Left out on purpose: a later sync must not bring it in.
        foreach (var m in src.Modules.Where(m => !known.Contains((K.Module, m.Id))))
            links.Add(new CourseCopyLink(follower.Id, K.Module, m.Id, Guid.Empty, CourseFingerprint.Of(m), ""));
        foreach (var a in src.Assignments.Where(a => Syncable(a) && !known.Contains((K.Assignment, a.Id))))
            links.Add(new CourseCopyLink(follower.Id, K.Assignment, a.Id, Guid.Empty, CourseFingerprint.Of(a), ""));
        foreach (var q in src.Quizzes.Where(q => !known.Contains((K.Quiz, q.Id))))
            links.Add(new CourseCopyLink(follower.Id, K.Quiz, q.Id, Guid.Empty, CourseFingerprint.Of(q, src.Questions, src.Options), ""));
        _store.AddLinks(links);
    }

    /// <summary>Assignments a template keeps in step (those made in the course, not by an external tool or SCORM package).</summary>
    private static bool Syncable(Assignment a) => !a.IsCompletedElsewhere && a.ExternalToolId is null && a.ScormPackageId is null;

    private static CourseCopyLink? NewLink(Guid followerId, string kind, Guid sourceId, Guid targetId, CourseContent src, CourseContent dst)
    {
        var hashes = kind switch
        {
            K.Module => Pair(src.Modules.FirstOrDefault(x => x.Id == sourceId), dst.Modules.FirstOrDefault(x => x.Id == targetId), CourseFingerprint.Of),
            K.Item => Pair(src.Items.FirstOrDefault(x => x.Id == sourceId), dst.Items.FirstOrDefault(x => x.Id == targetId), CourseFingerprint.Of),
            K.Assignment => Pair(src.Assignments.FirstOrDefault(x => x.Id == sourceId), dst.Assignments.FirstOrDefault(x => x.Id == targetId), CourseFingerprint.Of),
            K.Quiz => Pair(src.Quizzes.FirstOrDefault(x => x.Id == sourceId), dst.Quizzes.FirstOrDefault(x => x.Id == targetId),
                q => q.Id == sourceId ? CourseFingerprint.Of(q, src.Questions, src.Options) : CourseFingerprint.Of(q, dst.Questions, dst.Options)),
            K.Bank => Pair(src.Banks.FirstOrDefault(x => x.Id == sourceId), dst.Banks.FirstOrDefault(x => x.Id == targetId), CourseFingerprint.Of),
            _ => null
        };
        return hashes is { } h ? new CourseCopyLink(followerId, kind, sourceId, targetId, h.Source, h.Target) : null;

        static (string Source, string Target)? Pair<T>(T? s, T? t, Func<T, string> of) where T : class
            => s is null || t is null ? null : (of(s), of(t));
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Who follows, and what is followed
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>The courses that follow the template (for those who look after the template).</summary>
    public async Task<CourseCopyResult<IReadOnlyList<TemplateFollowerDto>>> FollowersAsync(CourseCopyActor actor, Guid templateOfferingId, CancellationToken ct = default)
    {
        var access = await AccessAsync(actor, ct);
        var template = await _store.OfferingAsync(templateOfferingId, ct);
        if (template is null) return CourseCopyResult<IReadOnlyList<TemplateFollowerDto>>.NotFound();
        if (!access.CanManage(template)) return CourseCopyResult<IReadOnlyList<TemplateFollowerDto>>.Forbidden("You cannot change this course.");

        var list = new List<TemplateFollowerDto>();
        foreach (var f in await _store.FollowersAsync(templateOfferingId, ct))
            if (await _store.OfferingAsync(f.OfferingId, ct) is { } o)
                list.Add(new TemplateFollowerDto(o.OfferingId, o.CourseCode, o.CourseTitle, o.SemesterName, o.TeacherName, f.IsFollowing, f.CreatedAt, f.LastSyncedAt, f.DateShiftDays));
        return CourseCopyResult<IReadOnlyList<TemplateFollowerDto>>.Success(list.OrderByDescending(x => x.Following).ThenBy(x => x.CourseCode).ThenBy(x => x.SemesterName).ToList());
    }

    /// <summary>The templates the course follows (for those who look after the course).</summary>
    public async Task<CourseCopyResult<IReadOnlyList<FollowedTemplateDto>>> FollowedAsync(CourseCopyActor actor, Guid offeringId, CancellationToken ct = default)
    {
        var access = await AccessAsync(actor, ct);
        var course = await _store.OfferingAsync(offeringId, ct);
        if (course is null) return CourseCopyResult<IReadOnlyList<FollowedTemplateDto>>.NotFound();
        if (!access.CanManage(course)) return CourseCopyResult<IReadOnlyList<FollowedTemplateDto>>.Forbidden("You cannot change this course.");

        var list = new List<FollowedTemplateDto>();
        foreach (var f in await _store.FollowedAsync(offeringId, ct))
        {
            if (await _store.OfferingAsync(f.TemplateOfferingId, ct) is not { } o) continue;
            var template = await _store.TemplateAsync(f.TemplateOfferingId, ct);
            list.Add(new FollowedTemplateDto(o.OfferingId, template?.Name ?? $"{o.CourseCode} — {o.CourseTitle}", o.CourseCode, o.CourseTitle, o.SemesterName,
                f.IsFollowing, template is not null, f.CreatedAt, f.LastSyncedAt));
        }
        return CourseCopyResult<IReadOnlyList<FollowedTemplateDto>>.Success(list);
    }

    /// <summary>Stops (or starts again) the course following a template. Nothing in the course changes.</summary>
    public async Task<CourseCopyResult<bool>> SetFollowingAsync(CourseCopyActor actor, Guid offeringId, Guid templateOfferingId, bool following, CancellationToken ct = default)
    {
        var access = await AccessAsync(actor, ct);
        var course = await _store.OfferingAsync(offeringId, ct);
        if (course is null) return CourseCopyResult<bool>.NotFound();
        if (!access.CanManage(course)) return CourseCopyResult<bool>.Forbidden("You cannot change this course.");
        if (await _store.FollowerAsync(templateOfferingId, offeringId, ct) is not { } follower)
            return CourseCopyResult<bool>.NotFound("This course does not follow that template.");
        follower.SetFollowing(following);
        await _store.SaveChangesAsync(ct);
        if (_audit is not null)
            await _audit.LogAsync(new AuditLog(following ? "CourseTemplateFollowed" : "CourseTemplateUnfollowed", "CourseOffering", offeringId.ToString(),
                actorUserId: actor.UserId, actorRole: actor.Role, newValuesJson: JsonSerializer.Serialize(new { template = templateOfferingId }, Json)), ct);
        return CourseCopyResult<bool>.Success(true);
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Syncing
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>Sends the template's changes to every course that follows it.</summary>
    public async Task<CourseCopyResult<IReadOnlyList<TemplateSyncResultDto>>> SyncFollowersAsync(CourseCopyActor actor, Guid templateOfferingId, DateTime now,
        CancellationToken ct = default)
    {
        var access = await AccessAsync(actor, ct);
        var template = await _store.OfferingAsync(templateOfferingId, ct);
        if (template is null) return CourseCopyResult<IReadOnlyList<TemplateSyncResultDto>>.NotFound();
        if (!access.CanManage(template)) return CourseCopyResult<IReadOnlyList<TemplateSyncResultDto>>.Forbidden("You cannot change this course.");
        if (await _store.TemplateAsync(templateOfferingId, ct) is null)
            return CourseCopyResult<IReadOnlyList<TemplateSyncResultDto>>.Invalid("The course is not shared as a template.");

        var followers = (await _store.FollowersAsync(templateOfferingId, ct)).Where(f => f.IsFollowing).ToList();
        if (followers.Count == 0) return CourseCopyResult<IReadOnlyList<TemplateSyncResultDto>>.Invalid("No course follows this template.");
        var src = await _store.ReadAsync(template, ct);
        var results = new List<TemplateSyncResultDto>();
        foreach (var f in followers)
        {
            // Fetched again: a failed course before this one has cleared what was loaded.
            var follower = await _store.FollowerAsync(f.TemplateOfferingId, f.OfferingId, ct) ?? f;
            results.Add(await SyncAsync(actor, template, src, follower, now, ct));
        }
        if (_audit is not null)
            await _audit.LogAsync(new AuditLog("CourseTemplateSynced", "CourseOffering", templateOfferingId.ToString(), actorUserId: actor.UserId, actorRole: actor.Role,
                newValuesJson: JsonSerializer.Serialize(new { courses = results.Select(r => new { r.OfferingId, r.Updated, r.Added, r.Kept, r.Error }) }, Json)), ct);
        return CourseCopyResult<IReadOnlyList<TemplateSyncResultDto>>.Success(results);
    }

    /// <summary>Brings the template's changes into one course that follows it (asked for by those who look after the course).</summary>
    public async Task<CourseCopyResult<TemplateSyncResultDto>> SyncFromTemplateAsync(CourseCopyActor actor, Guid offeringId, Guid templateOfferingId, DateTime now,
        CancellationToken ct = default)
    {
        var (template, _, templateRow, error) = await ResolveAsync<TemplateSyncResultDto>(actor, offeringId, templateOfferingId, ct);
        if (error is not null) return error;
        if (templateRow is null) return CourseCopyResult<TemplateSyncResultDto>.Invalid("That course is no longer shared as a template.");
        if (await _store.FollowerAsync(templateOfferingId, offeringId, ct) is not { IsFollowing: true } follower)
            return CourseCopyResult<TemplateSyncResultDto>.Invalid("This course does not follow that template.");

        var result = await SyncAsync(actor, template!, await _store.ReadAsync(template!, ct), follower, now, ct);
        if (result.Error is not null) return CourseCopyResult<TemplateSyncResultDto>.Invalid(result.Error);
        if (_audit is not null)
            await _audit.LogAsync(new AuditLog("CourseTemplateSynced", "CourseOffering", offeringId.ToString(), actorUserId: actor.UserId, actorRole: actor.Role,
                newValuesJson: JsonSerializer.Serialize(new { template = templateOfferingId, result.Updated, result.Added, result.Kept }, Json)), ct);
        return CourseCopyResult<TemplateSyncResultDto>.Success(result);
    }

    private async Task<TemplateSyncResultDto> SyncAsync(CourseCopyActor actor, CourseCopyOffering template, CourseContent src, CourseTemplateFollower follower,
        DateTime now, CancellationToken ct)
    {
        var course = await _store.OfferingAsync(follower.OfferingId, ct);
        if (course is null) return new TemplateSyncResultDto(follower.OfferingId, "", 0, 0, 0, 0, [], "The course was not found.");
        var name = $"{course.CourseCode} — {course.CourseTitle} · {course.SemesterName}";
        try
        {
            var sync = new Sync(this, actor, template, course, src, follower, await _store.LinksAsync(follower.Id, ct), await _store.ReadForUpdateAsync(course, ct));
            await sync.RunAsync(now, ct);
            var summary = JsonSerializer.Serialize(new RunSummary(sync.Counts, sync.Notes), Json);
            var run = new CourseCopyRun(template.OfferingId, course.OfferingId, actor.UserId, follower.DateShiftDays, follower.KeepPublished, summary, now);
            follower.Synced(actor.UserId, now);
            await _store.SaveSyncAsync(sync.Added, run, ct);
            return new TemplateSyncResultDto(course.OfferingId, name, sync.Updated, sync.AddedCount, sync.Kept, sync.Removed, sync.Notes);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _store.DiscardChanges();
            return new TemplateSyncResultDto(course.OfferingId, name, 0, 0, 0, 0, [], "The changes could not be saved in this course.");
        }
    }

    /// <summary>One sync of one course.</summary>
    private sealed class Sync(CourseCopyService service, CourseCopyActor actor, CourseCopyOffering template, CourseCopyOffering course, CourseContent src,
        CourseTemplateFollower follower, List<CourseCopyLink> links, CourseContent dst)
    {
        public CourseContent Added { get; private set; } = new();
        public List<CourseCopyNoteDto> Notes { get; } = [];
        public Dictionary<string, int> Counts { get; } = [];
        public int Updated { get; private set; }
        public int AddedCount { get; private set; }
        public int Kept { get; private set; }
        public int Removed { get; private set; }

        private DateTime Shift(DateTime d) => d.AddDays(follower.DateShiftDays);
        private DateTime? Shift(DateTime? d) => d?.AddDays(follower.DateShiftDays);

        private Dictionary<Guid, CourseCopyLink> Linked(string kind)
            => links.Where(l => l.Kind == kind).GroupBy(l => l.SourceId).ToDictionary(g => g.Key, g => g.OrderByDescending(l => l.TargetId != Guid.Empty).First());

        public async Task RunAsync(DateTime now, CancellationToken ct)
        {
            var removedLinks = new List<CourseCopyLink>();

            // ── Changes to what the course already took ──
            UpdateEach(K.Module, src.Modules, dst.Modules, m => m.Id, CourseFingerprint.Of, m => m.Title, (s, t) =>
            {
                t.Update(s.Title, s.WeekNumber, s.Body);
                t.ConfigureRelease(Shift(s.UnlockAt), s.RequireSequentialProgress, s.CompletionMode);
            }, removedLinks);
            UpdateEach(K.Item, src.Items, dst.Items, i => i.Id, CourseFingerprint.Of, i => i.Title, (s, t) =>
            {
                t.Update(s.Title, s.Url, s.Body, s.IndentLevel);
                t.SetRequirement(s.RequirementType, s.MinScorePercent);
                t.MoveTo(s.Position);
            }, removedLinks);

            var linkedAssignments = Linked(K.Assignment).Values.Where(l => l.TargetId != Guid.Empty).Select(l => l.TargetId).ToList();
            var submitted = await service._store.AssignmentsWithSubmissionsAsync(linkedAssignments, ct);
            UpdateEach(K.Assignment, src.Assignments.Where(Syncable).ToList(), dst.Assignments, a => a.Id, CourseFingerprint.Of, a => a.Title, (s, t) =>
            {
                var keepMarks = submitted.Contains(t.Id) && s.MaxMarks != t.MaxMarks;
                t.ApplyTemplateChanges(s.Title, s.Description, Shift(s.DueDate), s.MaxMarks, keepMarks);
                t.ConfigureSubmissions(s.AllowedAttempts, Assignment.ParseFileTypes(s.AllowedFileTypes), s.MaxFileSizeMb);
                t.ConfigureAvailability(Shift(s.AvailableFrom), Shift(s.AvailableUntil));
                if (keepMarks) Notes.Add(new CourseCopyNoteDto(N.Submitted, t.Title));
            }, removedLinks);

            var linkedQuizzes = Linked(K.Quiz).Values.Where(l => l.TargetId != Guid.Empty).Select(l => l.TargetId).ToList();
            var attempted = await service._store.QuizzesWithAttemptsAsync(linkedQuizzes, ct);
            UpdateEach(K.Quiz, src.Quizzes, dst.Quizzes, q => q.Id, q => src.Quizzes.Contains(q) ? CourseFingerprint.Of(q, src.Questions, src.Options) : QuizHash(q),
                q => q.Title, (s, t) =>
                {
                    t.Update(s.Title, s.Instructions, s.TimeLimitMinutes, s.MaxAttempts, Shift(s.AvailableFrom), Shift(s.AvailableUntil));
                    t.ConfigureDelivery(s.ShuffleQuestions, s.ShuffleOptions, s.OneQuestionAtATime, s.LockAnsweredQuestions, s.AccessCode, s.AllowedIpRanges,
                        s.ReviewVisibility, s.ReviewAfterCloseOnly);
                    if (CourseFingerprint.Questions(s.Id, src.Questions, src.Options) == CourseFingerprint.Questions(t.Id, dst.Questions.Concat(Added.Questions), dst.Options.Concat(Added.Options)))
                        return;
                    if (attempted.Contains(t.Id)) { Notes.Add(new CourseCopyNoteDto(N.Attempted, t.Title)); return; }
                    // Nobody has started it: its questions become the template's (the old ones are archived, as when deleted).
                    foreach (var old in dst.Questions.Where(x => x.QuizId == t.Id && !x.IsArchived)) old.Archive();
                    foreach (var q in src.Questions.Where(x => x.QuizId == s.Id && !x.IsArchived).OrderBy(x => x.OrderIndex))
                    {
                        var clone = q.CloneToQuiz(t.Id, q.OrderIndex);
                        Added.Questions.Add(clone);
                        foreach (var o in src.Options.Where(o => o.QuizQuestionId == q.Id).OrderBy(o => o.OrderIndex))
                            Added.Options.Add(new QuizOption(clone.Id, o.Text, o.IsCorrect, o.OrderIndex));
                    }
                }, removedLinks);
            service._store.RemoveLinks(removedLinks);

            // ── What the template added ──
            AddNew(now);
        }

        private string QuizHash(Quiz q) => CourseFingerprint.Of(q, dst.Questions.Concat(Added.Questions), dst.Options.Concat(Added.Options));

        private void UpdateEach<T>(string kind, IReadOnlyCollection<T> sources, IReadOnlyCollection<T> targets, Func<T, Guid> id, Func<T, string> hash,
            Func<T, string> title, Action<T, T> apply, List<CourseCopyLink> removedLinks) where T : class
        {
            foreach (var link in Linked(kind).Values.Where(l => l.TargetId != Guid.Empty))
            {
                var t = targets.FirstOrDefault(x => id(x) == link.TargetId);
                if (t is null) continue; // the course removed it: its choice
                var s = sources.FirstOrDefault(x => id(x) == link.SourceId);
                if (s is null)
                {
                    Notes.Add(new CourseCopyNoteDto(N.Removed, title(t)));
                    Removed++;
                    removedLinks.Add(link);
                    continue;
                }
                var sourceHash = hash(s);
                if (sourceHash == link.SourceHash) continue;
                if (hash(t) != link.TargetHash)
                {
                    // Changed in both: the course's own version is kept, and reported once for this change of the template.
                    Notes.Add(new CourseCopyNoteDto(N.Kept, title(t)));
                    Kept++;
                    link.Synced(sourceHash, link.TargetHash);
                    continue;
                }
                try
                {
                    apply(s, t);
                    link.Synced(sourceHash, hash(t));
                    Updated++;
                }
                catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
                {
                    Notes.Add(new CourseCopyNoteDto(CourseCopyNotes.Invalid, title(t)));
                }
            }
        }

        private void AddNew(DateTime now)
        {
            var known = links.Select(l => (l.Kind, l.SourceId)).ToHashSet();
            bool IsNew(string kind, Guid id) => !known.Contains((kind, id));

            // Earlier copies the new content can use instead of copying them again.
            var existing = new Dictionary<Guid, Guid>();
            foreach (var l in links.Where(l => l.TargetId != Guid.Empty))
                if (l.Kind == K.Bank || (l.Kind == K.Assignment && dst.Assignments.Any(a => a.Id == l.TargetId)) || (l.Kind == K.Quiz && dst.Quizzes.Any(q => q.Id == l.TargetId)))
                    existing[l.SourceId] = l.TargetId;

            var chosen = new HashSet<Guid>();
            chosen.UnionWith(src.Modules.Where(m => IsNew(K.Module, m.Id)).Select(m => m.Id));
            chosen.UnionWith(src.Assignments.Where(a => Syncable(a) && IsNew(K.Assignment, a.Id)).Select(a => a.Id));
            chosen.UnionWith(src.Quizzes.Where(q => IsNew(K.Quiz, q.Id)).Select(q => q.Id));

            var outcome = new CourseCopyOutcome();
            if (chosen.Count > 0)
            {
                var plan = new CourseCopyPlan(template, course, new HashSet<string> { P.Modules, P.Assignments, P.Quizzes, P.QuestionBanks, P.Files, P.ExternalTools },
                    chosen, follower.DateShiftDays, follower.KeepPublished, actor.UserId, existing);
                outcome = CourseContentCloner.Clone(src, plan);
                Added = Merge(Added, outcome.Copy);
                Notes.AddRange(outcome.NotCopied.Where(n => n.Reason != CourseCopyNotes.Scorm));
            }

            // New items in modules the course already has.
            var modules = Linked(K.Module).Values.Where(l => l.TargetId != Guid.Empty && dst.Modules.Any(m => m.Id == l.TargetId)).ToDictionary(l => l.SourceId, l => l.TargetId);
            var map = new Dictionary<Guid, Guid>(existing);
            foreach (var (kind, source, target) in outcome.Links) map[source] = target;
            var newLinks = outcome.Links.Select(l => NewLink(follower.Id, l.Kind, l.SourceId, l.TargetId, src, Added)).OfType<CourseCopyLink>().ToList();
            // Something left out at the first copy that a new module needs is copied after all: it is no longer "left out".
            var nowCopied = outcome.Links.Select(l => (l.Kind, l.SourceId)).ToHashSet();
            service._store.RemoveLinks(links.Where(l => l.TargetId == Guid.Empty && nowCopied.Contains((l.Kind, l.SourceId))).ToList());
            foreach (var item in src.Items.Where(i => modules.ContainsKey(i.ModuleId) && IsNew(K.Item, i.Id)).OrderBy(i => i.Position))
            {
                Guid? target = null;
                if (item.TargetId is { } t)
                {
                    if (item.ItemType is ModuleItemType.Assignment or ModuleItemType.Quiz && map.TryGetValue(t, out var mapped)) target = mapped;
                    else { Notes.Add(new CourseCopyNoteDto(N.NotAdded, item.Title)); continue; }
                }
                try
                {
                    var copy = new ModuleItem(modules[item.ModuleId], course.OfferingId, item.ItemType, target, item.Title, item.Url, item.Body, item.Position, actor.UserId);
                    copy.Update(item.Title, item.Url, item.Body, item.IndentLevel);
                    copy.SetRequirement(item.RequirementType, item.MinScorePercent);
                    copy.SetPublished(item.IsPublished && follower.KeepPublished);
                    Added.Items.Add(copy);
                    newLinks.Add(new CourseCopyLink(follower.Id, K.Item, item.Id, copy.Id, CourseFingerprint.Of(item), CourseFingerprint.Of(copy)));
                }
                catch (ArgumentException) { Notes.Add(new CourseCopyNoteDto(CourseCopyNotes.Invalid, item.Title)); }
            }
            service._store.AddLinks(newLinks);

            foreach (var (key, n) in outcome.Copied) Counts[key] = n;
            var looseItems = newLinks.Count(l => l.Kind == K.Item) - outcome.Links.Count(l => l.Kind == K.Item);
            if (looseItems > 0) Counts["items"] = Counts.GetValueOrDefault("items") + looseItems;
            AddedCount = newLinks.Count(l => l.Kind != K.Bank); // modules, their items, assignments and quizzes
            if (Updated > 0) Counts["updated"] = Updated;
        }

        private static CourseContent Merge(CourseContent into, CourseContent more)
        {
            more.Questions.AddRange(into.Questions);
            more.Options.AddRange(into.Options);
            more.Items.AddRange(into.Items);
            return more;
        }
    }
}
