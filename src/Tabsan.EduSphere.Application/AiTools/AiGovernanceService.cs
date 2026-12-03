using Microsoft.Extensions.Logging;
using Tabsan.EduSphere.Application.Lms.Activities;
using Tabsan.EduSphere.Domain.AiChat;
using Tabsan.EduSphere.Domain.Auditing;
using Tabsan.EduSphere.Domain.Interfaces;

namespace Tabsan.EduSphere.Application.AiTools;

/// <summary>
/// Plan M19.8: teachers decide where students may use the AI assistant, and every use of AI is logged.
/// <list type="bullet">
///   <item>A course is on (the default) or off; each assignment, quiz and activity follows it, or is on or off itself.</item>
///   <item>On a page of a course or item where it is off, a student's question is refused before it reaches the AI. While
///   a student has an unfinished attempt at a quiz where it is off, it is refused everywhere.</item>
///   <item>The log keeps who, which feature, where, when, how it went and the tokens — never the words.</item>
/// </list>
/// </summary>
public sealed class AiGovernanceService(IAiGovernanceStore store, IActivityStore courses, CourseActivityService access, IAuditService? audit = null,
    ILogger<AiGovernanceService>? logger = null)
{
    public const int PageSize = 50;

    public Task<ActivityActor> ActorAsync(Guid userId, string role, Guid? tenantId, Guid? studentProfileId, CancellationToken ct = default)
        => access.ActorAsync(userId, role, tenantId, studentProfileId, ct);

    // ── May the person use the assistant? ────────────────────────────────────

    /// <param name="kind">The kind of page the question comes from ("Course", "Assignment", "Quiz", "Activity", "ModuleItem", "QuizAttempt"), if any.</param>
    public async Task<AiDecision> DecideAsync(ActivityActor actor, string? kind, Guid? id, DateTime now, CancellationToken ct = default)
    {
        var place = !string.IsNullOrWhiteSpace(kind) && id is { } given && given != Guid.Empty ? await store.PlaceAsync(kind.Trim(), given, ct) : null;
        if (actor.Role != "Student")
            return new AiDecision(true, null, place is not null && await access.CanManageOfferingAsync(actor, place.OfferingId, ct) ? place : null);

        // A student: only courses they are in count (an id of another course neither limits them nor reaches its log).
        if (actor.StudentProfileId is not { } student) return new AiDecision(true, null, null);
        if (place is not null && !await courses.IsEnrolledAsync(place.OfferingId, student, ct)) place = null;

        var open = await store.OpenQuizzesAsync(student, now, ct);
        var offerings = open.Select(q => q.OfferingId).Concat(place is null ? [] : [place.OfferingId]).Distinct().ToList();
        if (offerings.Count == 0) return new AiDecision(true, null, place);
        var rules = (await store.RulesAsync(offerings, ct)).ToLookup(r => r.CourseOfferingId);

        if (open.FirstOrDefault(q => !AiRule.IsAllowed(rules[q.OfferingId], AiPlaceKind.Quiz, q.TargetId)) is { } quiz)
            return new AiDecision(false, $"The AI assistant is off until you finish the quiz \"{quiz.Title}\".", quiz, "OpenQuiz");
        if (place is not null && !AiRule.IsAllowed(rules[place.OfferingId], place.Kind, place.TargetId))
            return new AiDecision(false, place.Kind == AiPlaceKind.Course
                ? "Your teacher has turned the AI assistant off in this course."
                : $"Your teacher has turned the AI assistant off for \"{place.Title}\".", place, place.Kind == AiPlaceKind.Course ? "Course" : "Item");
        return new AiDecision(true, null, place);
    }

    // ── The rules ────────────────────────────────────────────────────────────

    public async Task<ActivityResult<AiCourseRulesDto>> RulesAsync(ActivityActor actor, Guid offeringId, CancellationToken ct = default)
    {
        if (await courses.OfferingAsync(offeringId, ct) is not { } course) return ActivityResult<AiCourseRulesDto>.NotFound("Course not found.");
        if (!await access.CanManageOfferingAsync(actor, offeringId, ct)) return ActivityResult<AiCourseRulesDto>.Forbidden("You cannot change this course.");
        return ActivityResult<AiCourseRulesDto>.Success(await DtoAsync(course, ct));
    }

    public async Task<ActivityResult<AiCourseRulesDto>> SaveRulesAsync(ActivityActor actor, Guid offeringId, SaveAiRulesRequest request, CancellationToken ct = default)
    {
        if (await courses.OfferingAsync(offeringId, ct) is not { } course) return ActivityResult<AiCourseRulesDto>.NotFound("Course not found.");
        if (!await access.CanManageOfferingAsync(actor, offeringId, ct)) return ActivityResult<AiCourseRulesDto>.Forbidden("You cannot change this course.");

        // Everything is checked before anything changes.
        var items = (await store.ItemsAsync(offeringId, ct)).Select(i => (i.Kind, i.TargetId)).ToHashSet();
        var changes = new Dictionary<(AiPlaceKind Kind, Guid Id), bool?>();
        foreach (var r in request.Items ?? [])
        {
            if (!Enum.TryParse<AiPlaceKind>(r.Kind, true, out var kind) || kind == AiPlaceKind.Course || !items.Contains((kind, r.TargetId)))
                return ActivityResult<AiCourseRulesDto>.Invalid("One of the items is not part of this course.");
            switch (r.Rule?.Trim().ToLowerInvariant())
            {
                case "course": changes[(kind, r.TargetId)] = null; break;
                case "on": changes[(kind, r.TargetId)] = true; break;
                case "off": changes[(kind, r.TargetId)] = false; break;
                default: return ActivityResult<AiCourseRulesDto>.Invalid("Choose: as in the course, on or off.");
            }
        }

        var rules = await store.RulesAsync([offeringId], ct);
        Apply(rules, actor.UserId, offeringId, AiPlaceKind.Course, offeringId, request.CourseAllowed);
        foreach (var ((kind, id), allowed) in changes) Apply(rules, actor.UserId, offeringId, kind, id, allowed);
        await store.SaveAsync(ct);
        if (audit is not null)
            await audit.LogAsync(new AuditLog("AiRulesSaved", "CourseOffering", offeringId.ToString(), actorUserId: actor.UserId, actorRole: actor.Role), ct);
        return ActivityResult<AiCourseRulesDto>.Success(await DtoAsync(course, ct));
    }

    private void Apply(List<AiRule> rules, Guid by, Guid offeringId, AiPlaceKind kind, Guid targetId, bool? allowed)
    {
        var rule = rules.FirstOrDefault(r => r.Kind == kind && r.TargetId == targetId);
        if (allowed is not { } value)
        {
            if (rule is not null) store.Remove(rule);
        }
        else if (rule is not null) rule.Set(value, by);
        // An allowed course needs no rule: it is the default.
        else if (kind != AiPlaceKind.Course || !value) store.Add(new AiRule(offeringId, kind, targetId, value, by));
    }

    private async Task<AiCourseRulesDto> DtoAsync(ActivityOffering course, CancellationToken ct)
    {
        var rules = await store.RulesAsync([course.OfferingId], ct);
        var items = await store.ItemsAsync(course.OfferingId, ct);
        return new AiCourseRulesDto(course.OfferingId, course.Course, AiRule.IsAllowed(rules, AiPlaceKind.Course, course.OfferingId),
            items.Select(i => new AiItemRuleDto(i.Kind.ToString(), i.TargetId, i.Title,
                rules.FirstOrDefault(r => r.Kind == i.Kind && r.TargetId == i.TargetId) is { } own ? own.Allowed ? "On" : "Off" : "Course",
                AiRule.IsAllowed(rules, i.Kind, i.TargetId))).ToList());
    }

    /// <summary>For a student of the course: the rule and the items that differ. No titles, so hidden items stay hidden.</summary>
    public async Task<ActivityResult<AiMyCourseDto>> MyCourseAsync(ActivityActor actor, Guid offeringId, CancellationToken ct = default)
    {
        if (actor.StudentProfileId is not { } student || !await courses.IsEnrolledAsync(offeringId, student, ct))
            return ActivityResult<AiMyCourseDto>.Forbidden("You are not in this course.");
        var rules = await store.RulesAsync([offeringId], ct);
        var course = AiRule.IsAllowed(rules, AiPlaceKind.Course, offeringId);
        return ActivityResult<AiMyCourseDto>.Success(new AiMyCourseDto(course,
            rules.Where(r => r.Kind != AiPlaceKind.Course && r.Allowed != course).Select(r => new AiMyItemDto(r.Kind.ToString(), r.TargetId, r.Allowed)).ToList()));
    }

    // ── The log ──────────────────────────────────────────────────────────────

    /// <summary>Records one use. A log that cannot be written never takes the answer away.</summary>
    public async Task RecordAsync(ActivityActor actor, AiFeature feature, AiOutcome outcome, AiPlace? place, int tokens, DateTime now, CancellationToken ct = default)
    {
        try
        {
            var person = await store.PersonAsync(actor.UserId, ct);
            var course = place is null ? null : await courses.OfferingAsync(place.OfferingId, ct);
            store.Add(new AiUse(actor.UserId, actor.Role, course?.TenantId ?? person.TenantId ?? actor.TenantId, course?.DepartmentId ?? person.DepartmentId,
                feature, outcome, place?.OfferingId, place?.Kind, place?.TargetId, tokens, now));
            await store.SaveAsync(ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException) { logger?.LogWarning(ex, "AI use could not be logged."); }
    }

    /// <summary>
    /// The log: super admins every entry (of their school when limited to one), admins their departments', teachers one of
    /// their courses' — what students did there, and their own use.
    /// </summary>
    public async Task<ActivityResult<AiUseLogDto>> LogAsync(ActivityActor actor, Guid? offeringId, string? feature, string? outcome, int days, int page, DateTime now,
        CancellationToken ct = default)
    {
        if (actor.Role is not ("SuperAdmin" or "Admin" or "Faculty")) return ActivityResult<AiUseLogDto>.Forbidden("The AI use log is for staff.");
        if (offeringId is { } o && !await access.CanManageOfferingAsync(actor, o, ct)) return ActivityResult<AiUseLogDto>.Forbidden("You cannot see this course.");
        if (actor.Role == "Faculty" && offeringId is null) return ActivityResult<AiUseLogDto>.Invalid("Choose one of your courses.");
        AiFeature? f = null;
        AiOutcome? r = null;
        if (!string.IsNullOrWhiteSpace(feature))
        {
            if (!Enum.TryParse<AiFeature>(feature, true, out var parsed) || !Enum.IsDefined(parsed)) return ActivityResult<AiUseLogDto>.Invalid("Unknown AI feature.");
            f = parsed;
        }
        if (!string.IsNullOrWhiteSpace(outcome))
        {
            if (!Enum.TryParse<AiOutcome>(outcome, true, out var parsed) || !Enum.IsDefined(parsed)) return ActivityResult<AiUseLogDto>.Invalid("Unknown result.");
            r = parsed;
        }
        days = Math.Clamp(days <= 0 ? 30 : days, 1, 366);
        var departments = actor.Role == "Admin" && offeringId is null ? await courses.DepartmentsOfAsync(actor.UserId, actor.Role, ct) : null;
        var filter = new AiUseFilter(now.AddDays(-days), actor.TenantId, departments, offeringId, actor.Role == "Faculty" ? actor.UserId : null, f, r);
        var totals = await store.TotalsAsync(filter, ct);
        var pages = Math.Max(1, (int)Math.Ceiling(totals.Total / (double)PageSize));
        page = Math.Clamp(page, 1, pages);
        var rows = await store.UsesAsync(filter, (page - 1) * PageSize, PageSize, ct);
        return ActivityResult<AiUseLogDto>.Success(new AiUseLogDto(days, totals.Total, totals.Answered, totals.Refused, totals.Failed, totals.People, totals.Tokens,
            page, pages, rows));
    }
}
