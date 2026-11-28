using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Tabsan.EduSphere.Application.Interfaces;
using Tabsan.EduSphere.Application.Lms;
using Tabsan.EduSphere.Domain.Achievements;
using Tabsan.EduSphere.Domain.Auditing;
using Tabsan.EduSphere.Domain.Interfaces;
using Tabsan.EduSphere.Domain.Notifications;

namespace Tabsan.EduSphere.Application.Achievements;

/// <summary>
/// Badges, course certificates and portfolios. Teachers make badges for their courses (admins also for the whole school):
/// given by hand, or by the course itself when a student finishes it or one of its modules. A badge can come with a
/// certificate to download. Every award has a private link that shows anyone it is genuine (and whether it was taken back).
/// Students keep portfolios of their work, reflections, badges, files and links, for themselves, for the school's staff,
/// or for anyone with the portfolio's link.
/// </summary>
public sealed class AchievementService : ICourseProgressListener
{
    public const int CandidateLimit = 200, SharedLimit = 100;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly IAchievementStore _store;
    private readonly ICourseCertificatePdf? _pdf;
    private readonly INotificationService? _notifications;
    private readonly IAuditService? _audit;
    private readonly IConfiguration? _config;
    private readonly ILogger<AchievementService> _logger;

    public AchievementService(IAchievementStore store, ICourseCertificatePdf? pdf = null, INotificationService? notifications = null, IAuditService? audit = null,
        IConfiguration? config = null, ILogger<AchievementService>? logger = null)
    {
        _store = store;
        _pdf = pdf;
        _notifications = notifications;
        _audit = audit;
        _config = config;
        _logger = logger ?? NullLogger<AchievementService>.Instance;
    }

    private static bool IsSuperAdmin(string role) => role == "SuperAdmin";
    private static bool IsAdmin(string role) => role == "Admin";
    private static bool IsStaff(string role) => role is "SuperAdmin" or "Admin" or "Faculty";
    private static bool SameSchool(AchievementActor actor, Guid? tenantId) => IsSuperAdmin(actor.Role) && actor.TenantId is null || actor.TenantId == tenantId;

    /// <summary>The portal address printed on certificates and used in verification links.</summary>
    public string PortalBase => (new[] { _config?["Achievements:PortalBaseUrl"], _config?["Mobile:PortalBaseUrl"], _config?["LiveClasses:PortalBaseUrl"], _config?["Lti:PlatformUrl"] }
        .FirstOrDefault(u => !string.IsNullOrWhiteSpace(u)) ?? "").TrimEnd('/');

    private async Task<bool> CanManageCourseAsync(AchievementActor actor, AchievementOffering offering, CancellationToken ct)
    {
        if (!SameSchool(actor, offering.TenantId)) return false;
        if (IsSuperAdmin(actor.Role)) return true;
        if (actor.Role == "Faculty" && offering.TeacherUserId == actor.UserId) return true;
        if (!IsAdmin(actor.Role) && actor.Role != "Faculty") return false;
        return (await _store.DepartmentsOfAsync(actor.UserId, actor.Role, ct)).Contains(offering.DepartmentId);
    }

    private async Task<bool> CanManageAsync(AchievementActor actor, Badge badge, CancellationToken ct)
    {
        if (badge.OfferingId is { } offeringId)
            return await _store.OfferingAsync(offeringId, ct) is { } o && await CanManageCourseAsync(actor, o, ct);
        return (IsAdmin(actor.Role) || IsSuperAdmin(actor.Role)) && SameSchool(actor, badge.TenantId);
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Badges
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>A course's badges with the school's own, or (no course) the school's badges.</summary>
    public async Task<AchievementResult<CourseBadgesDto>> BadgesAsync(AchievementActor actor, Guid? offeringId, CancellationToken ct = default)
    {
        if (!IsStaff(actor.Role)) return AchievementResult<CourseBadgesDto>.Forbidden("Badges are made by teachers and admins.");
        AchievementOffering? offering = null;
        var canManage = IsAdmin(actor.Role) || IsSuperAdmin(actor.Role);
        if (offeringId is { } id)
        {
            offering = await _store.OfferingAsync(id, ct);
            if (offering is null) return AchievementResult<CourseBadgesDto>.NotFound("Course not found.");
            canManage = await CanManageCourseAsync(actor, offering, ct);
            if (!canManage) return AchievementResult<CourseBadgesDto>.Forbidden("You cannot change this course.");
        }
        var tenant = offering?.TenantId ?? actor.TenantId;
        var badges = (await _store.BadgesAsync(tenant, offeringId, ct)).ToList();
        var modules = offeringId is { } o2 ? await _store.ModulesAsync(o2, ct) : [];
        var counts = await _store.AwardCountsAsync(badges.Select(b => b.Id).ToList(), ct);
        return AchievementResult<CourseBadgesDto>.Success(new CourseBadgesDto(offeringId,
            offering is null ? null : $"{offering.CourseCode} — {offering.CourseTitle} · {offering.SemesterName}",
            badges.Select(b => ToDto(b, modules, counts.GetValueOrDefault(b.Id))).ToList(), modules, canManage));
    }

    private static BadgeDto ToDto(Badge b, IReadOnlyList<BadgeModuleDto> modules, int awarded)
        => new(b.Id, b.OfferingId, b.Name, b.Description, b.Criteria, b.Emblem, b.Color, b.Rule.ToString(), b.ModuleId,
            b.ModuleId is { } m ? modules.FirstOrDefault(x => x.Id == m)?.Title : null, b.IssuesCertificate, b.IsActive, awarded);

    public async Task<AchievementResult<BadgeDto>> SaveBadgeAsync(AchievementActor actor, Guid? badgeId, SaveBadgeRequest request, DateTime now, CancellationToken ct = default)
    {
        if (!IsStaff(actor.Role)) return AchievementResult<BadgeDto>.Forbidden("Badges are made by teachers and admins.");
        if (!Enum.TryParse<BadgeRule>(request?.Rule ?? "Manual", true, out var rule) || !Enum.IsDefined(rule)) return AchievementResult<BadgeDto>.Invalid("Choose how the badge is earned.");
        Badge badge;
        if (badgeId is { } id)
        {
            if (await _store.BadgeAsync(id, ct) is not { } existing) return AchievementResult<BadgeDto>.NotFound("Badge not found.");
            if (!await CanManageAsync(actor, existing, ct)) return AchievementResult<BadgeDto>.Forbidden("You cannot change this badge.");
            badge = existing;
        }
        else
        {
            Guid? tenant;
            if (request!.OfferingId is { } offeringId)
            {
                if (await _store.OfferingAsync(offeringId, ct) is not { } offering) return AchievementResult<BadgeDto>.NotFound("Course not found.");
                if (!await CanManageCourseAsync(actor, offering, ct)) return AchievementResult<BadgeDto>.Forbidden("You cannot change this course.");
                tenant = offering.TenantId;
            }
            else
            {
                if (!IsAdmin(actor.Role) && !IsSuperAdmin(actor.Role)) return AchievementResult<BadgeDto>.Forbidden("Only admins make badges for the whole school.");
                tenant = actor.TenantId;
            }
            badge = new Badge(tenant, request.OfferingId, actor.UserId);
        }
        var modules = badge.OfferingId is { } o ? await _store.ModulesAsync(o, ct) : [];
        if (rule == BadgeRule.ModuleCompletion && modules.All(m => m.Id != request!.ModuleId)) return AchievementResult<BadgeDto>.Invalid("Choose the module.");
        try { badge.Update(request!.Name ?? "", request.Description, request.Criteria, request.Emblem, request.Color, rule, request.ModuleId, request.IssuesCertificate); }
        catch (ArgumentException ex) { return AchievementResult<BadgeDto>.Invalid(ex.Plain()); }
        if (badgeId is null) _store.Add(badge);
        await _store.SaveChangesAsync(ct);
        await AuditAsync(actor, badgeId is null ? "BadgeCreated" : "BadgeUpdated", badge.Id, new { badge.Name, rule = badge.Rule.ToString(), badge.OfferingId }, ct);
        return AchievementResult<BadgeDto>.Success(ToDto(badge, modules, (await _store.AwardCountsAsync([badge.Id], ct)).GetValueOrDefault(badge.Id)), badgeId is null ? 201 : 200);
    }

    public async Task<AchievementResult<bool>> RetireBadgeAsync(AchievementActor actor, Guid badgeId, CancellationToken ct = default)
    {
        if (await _store.BadgeAsync(badgeId, ct) is not { } badge) return AchievementResult<bool>.NotFound("Badge not found.");
        if (!await CanManageAsync(actor, badge, ct)) return AchievementResult<bool>.Forbidden("You cannot change this badge.");
        badge.Retire();
        await _store.SaveChangesAsync(ct);
        await AuditAsync(actor, "BadgeRetired", badge.Id, new { badge.Name }, ct);
        return AchievementResult<bool>.Success(true);
    }

    /// <summary>Who has the badge, and who can be given it (the class; for a school badge, students found by <paramref name="search"/>).</summary>
    public async Task<AchievementResult<BadgeAwardsDto>> AwardsAsync(AchievementActor actor, Guid badgeId, string? search, CancellationToken ct = default)
    {
        if (await _store.BadgeAsync(badgeId, ct) is not { } badge) return AchievementResult<BadgeAwardsDto>.NotFound("Badge not found.");
        if (!await CanManageAsync(actor, badge, ct)) return AchievementResult<BadgeAwardsDto>.Forbidden("You cannot change this badge.");
        var awards = await _store.AwardsOfBadgeAsync(badgeId, ct);
        var names = await _store.NamesAsync(awards.SelectMany(a => new[] { a.UserId, a.AwardedByUserId ?? Guid.Empty }).Where(id => id != Guid.Empty).Distinct().ToList(), ct);
        var candidates = badge.OfferingId is { } offering ? await _store.RosterAsync(offering, ct)
            : string.IsNullOrWhiteSpace(search) ? [] : await _store.StudentsAsync(badge.TenantId, search.Trim(), CandidateLimit, ct);
        var modules = badge.OfferingId is { } o ? await _store.ModulesAsync(o, ct) : [];
        return AchievementResult<BadgeAwardsDto>.Success(new BadgeAwardsDto(ToDto(badge, modules, awards.Count(a => !a.IsRevoked)),
            awards.OrderByDescending(a => a.CreatedAt).Select(a => ToDto(a, names)).ToList(), candidates));
    }

    private static BadgeAwardDto ToDto(BadgeAward a, IReadOnlyDictionary<Guid, string> names)
        => new(a.Id, a.BadgeId, a.UserId, names.GetValueOrDefault(a.UserId) ?? "", a.CreatedAt, a.AwardedByUserId is { } by ? names.GetValueOrDefault(by) : null,
            a.Note, a.IsRevoked, a.VerificationCode);

    public async Task<AchievementResult<int>> AwardAsync(AchievementActor actor, Guid badgeId, AwardBadgeRequest request, DateTime now, CancellationToken ct = default)
    {
        if (await _store.BadgeAsync(badgeId, ct) is not { } badge) return AchievementResult<int>.NotFound("Badge not found.");
        if (!await CanManageAsync(actor, badge, ct)) return AchievementResult<int>.Forbidden("You cannot change this badge.");
        if (!badge.IsActive) return AchievementResult<int>.Invalid("This badge is no longer given.");
        var userIds = (request?.UserIds ?? []).Where(id => id != Guid.Empty).Distinct().ToList();
        if (userIds.Count == 0) return AchievementResult<int>.Invalid("Choose who gets the badge.");
        if (request!.Note is { Length: > BadgeAward.MaxNoteLength }) return AchievementResult<int>.Invalid($"A note has at most {BadgeAward.MaxNoteLength} characters.");

        // Only students of the course (or of the school, for a school badge).
        var allowed = badge.OfferingId is { } offering
            ? (await _store.RosterAsync(offering, ct)).Select(s => s.UserId).ToHashSet()
            : (await Task.WhenAll(userIds.Select(async id => (id, tenant: await _store.TenantOfAsync(id, ct))))).Where(x => x.tenant == badge.TenantId).Select(x => x.id).ToHashSet();
        if (userIds.Any(id => !allowed.Contains(id))) return AchievementResult<int>.Invalid("Some of these people are not students of this course.");
        var has = (await _store.AwardsOfBadgeAsync(badgeId, ct)).Where(a => !a.IsRevoked).Select(a => a.UserId).ToHashSet();
        var given = userIds.Where(id => !has.Contains(id)).ToList();
        foreach (var userId in given) _store.Add(new BadgeAward(badge.Id, userId, actor.UserId, request.Note, now));
        await _store.SaveChangesAsync(ct);
        await TellAsync(badge, given, ct);
        await AuditAsync(actor, "BadgeAwarded", badge.Id, new { users = given }, ct);
        return AchievementResult<int>.Success(given.Count);
    }

    public async Task<AchievementResult<bool>> RevokeAsync(AchievementActor actor, Guid awardId, DateTime now, CancellationToken ct = default)
    {
        if (await _store.AwardAsync(awardId, ct) is not { } award || await _store.BadgeAsync(award.BadgeId, ct) is not { } badge)
            return AchievementResult<bool>.NotFound("Badge not found.");
        if (!await CanManageAsync(actor, badge, ct)) return AchievementResult<bool>.Forbidden("You cannot change this badge.");
        award.Revoke(actor.UserId, now);
        await _store.SaveChangesAsync(ct);
        await AuditAsync(actor, "BadgeRevoked", award.Id, new { badge = badge.Id, user = award.UserId }, ct);
        return AchievementResult<bool>.Success(true);
    }

    private async Task TellAsync(Badge badge, IReadOnlyList<Guid> userIds, CancellationToken ct)
    {
        if (_notifications is null || userIds.Count == 0) return;
        try { await _notifications.SendSystemAsync($"You earned a badge: {badge.Name}", badge.Criteria ?? badge.Description ?? "See it on your badges page.", NotificationType.General, userIds, ct); }
        catch (Exception ex) when (ex is not OperationCanceledException) { _logger.LogWarning(ex, "Telling students about a badge failed."); }
    }

    /// <summary>The course gives its completion badges as students finish it or its modules.</summary>
    public async Task ProgressAsync(Guid offeringId, Guid studentProfileId, IReadOnlyList<(Guid ModuleId, bool Completed)> modules, bool courseComplete, DateTime now,
        CancellationToken ct = default)
    {
        try
        {
            var badges = (await _store.AutomaticBadgesAsync(offeringId, ct))
                .Where(b => b.Rule == BadgeRule.CourseCompletion ? courseComplete : modules.Any(m => m.ModuleId == b.ModuleId && m.Completed)).ToList();
            if (badges.Count == 0 || await _store.UserOfStudentAsync(studentProfileId, ct) is not { } userId) return;
            var mine = (await _store.AwardsOfUserAsync(userId, ct)).Select(a => a.BadgeId).ToHashSet(); // revoked ones are not given again by themselves
            var earned = badges.Where(b => !mine.Contains(b.Id)).ToList();
            if (earned.Count == 0) return;
            foreach (var badge in earned) _store.Add(new BadgeAward(badge.Id, userId, null, null, now));
            await _store.SaveChangesAsync(ct);
            foreach (var badge in earned) await TellAsync(badge, [userId], ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException) { _logger.LogWarning(ex, "Giving completion badges failed."); }
    }

    public async Task<IReadOnlyList<MyBadgeDto>> MyBadgesAsync(Guid userId, CancellationToken ct = default)
    {
        var awards = (await _store.AwardsOfUserAsync(userId, ct)).Where(a => !a.IsRevoked).ToList();
        return await ToMyBadgesAsync(awards, ct);
    }

    private async Task<List<MyBadgeDto>> ToMyBadgesAsync(IReadOnlyList<BadgeAward> awards, CancellationToken ct)
    {
        var badges = await _store.BadgesByIdAsync(awards.Select(a => a.BadgeId).Distinct().ToList(), ct);
        var courses = await _store.CourseNamesAsync(badges.Values.Where(b => b.OfferingId is not null).Select(b => b.OfferingId!.Value).Distinct().ToList(), ct);
        return awards.Where(a => badges.ContainsKey(a.BadgeId)).OrderByDescending(a => a.CreatedAt).Select(a =>
        {
            var b = badges[a.BadgeId];
            return new MyBadgeDto(a.Id, b.Name, b.Description, b.Criteria, b.Emblem, b.Color, b.OfferingId is { } o ? courses.GetValueOrDefault(o) : null,
                a.CreatedAt, a.Note, b.IssuesCertificate, a.VerificationCode);
        }).ToList();
    }

    /// <summary>What the award's private link shows (null when no award has that code).</summary>
    public async Task<BadgeVerificationDto?> VerifyAsync(string code, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(code) || code.Length != BadgeAward.CodeLength) return null;
        if (await _store.AwardByCodeAsync(code.Trim().ToLowerInvariant(), ct) is not { } award || await _store.BadgeAsync(award.BadgeId, ct) is not { } badge) return null;
        var name = (await _store.NamesAsync([award.UserId], ct)).GetValueOrDefault(award.UserId) ?? "";
        var course = badge.OfferingId is { } o ? (await _store.CourseNamesAsync([o], ct)).GetValueOrDefault(o) : null;
        return new BadgeVerificationDto(!award.IsRevoked, award.RevokedAt?.ToString("O"), name, badge.Name, badge.Description, badge.Criteria, badge.Emblem, badge.Color,
            course, await _store.SchoolNameAsync(badge.TenantId), award.CreatedAt, badge.IssuesCertificate && !award.IsRevoked);
    }

    /// <summary>The award as an Open Badges 2.0 assertion (hosted verification at the award's link).</summary>
    public async Task<object?> OpenBadgeAsync(string code, CancellationToken ct = default)
    {
        if (await VerifyAsync(code, ct) is not { } v) return null;
        var url = $"{PortalBase}/verify/{code}";
        return new Dictionary<string, object?>
        {
            ["@context"] = "https://w3id.org/openbadges/v2",
            ["type"] = "Assertion",
            ["id"] = url,
            ["recipient"] = new { type = "name", hashed = false, identity = v.StudentName },
            ["issuedOn"] = DateTime.SpecifyKind(v.AwardedAt, DateTimeKind.Utc).ToString("O"),
            ["revoked"] = !v.Valid,
            ["verification"] = new { type = "hosted" },
            ["badge"] = new Dictionary<string, object?>
            {
                ["type"] = "BadgeClass",
                ["name"] = v.BadgeName,
                ["description"] = v.Description ?? v.BadgeName,
                ["criteria"] = new { narrative = v.Criteria ?? v.Description ?? v.BadgeName },
                ["issuer"] = new { type = "Profile", name = v.School, url = PortalBase }
            }
        };
    }

    /// <summary>The certificate (PDF) of an award, for its owner, the course's staff, or anyone with the award's code.</summary>
    public async Task<AchievementResult<(byte[] Pdf, string FileName)>> CertificateAsync(AchievementActor? actor, Guid? awardId, string? code, CancellationToken ct = default)
    {
        if (_pdf is null) return AchievementResult<(byte[], string)>.NotFound();
        var award = awardId is { } id ? await _store.AwardAsync(id, ct) : code is { Length: BadgeAward.CodeLength } c ? await _store.AwardByCodeAsync(c.ToLowerInvariant(), ct) : null;
        if (award is null || award.IsRevoked || await _store.BadgeAsync(award.BadgeId, ct) is not { IssuesCertificate: true } badge)
            return AchievementResult<(byte[], string)>.NotFound("Certificate not found.");
        if (awardId is not null && (actor is null || (actor.UserId != award.UserId && !await CanManageAsync(actor, badge, ct))))
            return AchievementResult<(byte[], string)>.NotFound("Certificate not found.");
        var name = (await _store.NamesAsync([award.UserId], ct)).GetValueOrDefault(award.UserId) ?? "";
        var course = badge.OfferingId is { } o ? (await _store.CourseNamesAsync([o], ct)).GetValueOrDefault(o) : null;
        var pdf = _pdf.Create(name, badge.Name, course, await _store.SchoolNameAsync(badge.TenantId), badge.Criteria, award.CreatedAt, $"{PortalBase}/verify/{award.VerificationCode}");
        var file = string.Concat($"certificate-{badge.Name}".Select(ch => char.IsLetterOrDigit(ch) || ch == '-' ? ch : '-')).Trim('-');
        return AchievementResult<(byte[], string)>.Success((pdf, $"{file}.pdf"));
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Portfolios
    // ═════════════════════════════════════════════════════════════════════════

    public async Task<IReadOnlyList<PortfolioSummaryDto>> MyPortfoliosAsync(Guid userId, CancellationToken ct = default)
    {
        var list = await _store.PortfoliosOfAsync(userId, ct);
        var counts = await _store.EntryCountsAsync(list.Select(p => p.Id).ToList(), ct);
        return list.OrderByDescending(p => p.UpdatedAt ?? p.CreatedAt).Select(p => new PortfolioSummaryDto(p.Id, p.Title, p.Visibility.ToString(), p.ShareCode,
            counts.GetValueOrDefault(p.Id), p.UpdatedAt ?? p.CreatedAt)).ToList();
    }

    /// <summary>Portfolios the school's students shared with staff (teachers and admins of the school).</summary>
    public async Task<AchievementResult<IReadOnlyList<PortfolioSummaryDto>>> SharedAsync(AchievementActor actor, string? search, CancellationToken ct = default)
    {
        if (!IsStaff(actor.Role)) return AchievementResult<IReadOnlyList<PortfolioSummaryDto>>.Forbidden("Shared portfolios are for the school's staff.");
        var list = await _store.SharedPortfoliosAsync(actor.TenantId, IsSuperAdmin(actor.Role) && actor.TenantId is null, search, SharedLimit, ct);
        var counts = await _store.EntryCountsAsync(list.Select(p => p.Id).ToList(), ct);
        var names = await _store.NamesAsync(list.Select(p => p.OwnerUserId).Distinct().ToList(), ct);
        return AchievementResult<IReadOnlyList<PortfolioSummaryDto>>.Success(list.Select(p => new PortfolioSummaryDto(p.Id, p.Title, p.Visibility.ToString(), null,
            counts.GetValueOrDefault(p.Id), p.UpdatedAt ?? p.CreatedAt, names.GetValueOrDefault(p.OwnerUserId))).ToList());
    }

    private bool CanSee(AchievementActor actor, Portfolio p)
        => p.OwnerUserId == actor.UserId || (p.Visibility != PortfolioVisibility.Private && IsStaff(actor.Role) && SameSchool(actor, p.TenantId));

    public async Task<AchievementResult<PortfolioDto>> PortfolioAsync(AchievementActor actor, Guid portfolioId, CancellationToken ct = default)
    {
        if (await _store.PortfolioAsync(portfolioId, ct) is not { } p || !CanSee(actor, p)) return AchievementResult<PortfolioDto>.NotFound("Portfolio not found.");
        return AchievementResult<PortfolioDto>.Success(await ToDtoAsync(p, p.OwnerUserId == actor.UserId, ct));
    }

    /// <summary>A portfolio shared by link (null when the link is not, or no longer, valid).</summary>
    public async Task<PortfolioDto?> SharedPortfolioAsync(string code, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(code) || code.Length != BadgeAward.CodeLength) return null;
        var p = await _store.PortfolioByCodeAsync(code.Trim().ToLowerInvariant(), ct);
        return p is { Visibility: PortfolioVisibility.Link } ? await ToDtoAsync(p, false, ct) with { ShareCode = null } : null;
    }

    private async Task<PortfolioDto> ToDtoAsync(Portfolio p, bool mine, CancellationToken ct)
    {
        var entries = (await _store.EntriesAsync(p.Id, ct)).OrderBy(e => e.Position).ToList();
        var work = await _store.WorkAsync(entries.Where(e => e.SubmissionId is not null).Select(e => e.SubmissionId!.Value).ToList(), ct);
        var files = await _store.FilesAsync(entries.Where(e => e.FileId is not null).Select(e => e.FileId!.Value).ToList(), ct);
        var awards = new List<Domain.Achievements.BadgeAward>();
        foreach (var e in entries.Where(e => e.BadgeAwardId is not null))
            if (await _store.AwardAsync(e.BadgeAwardId!.Value, ct) is { IsRevoked: false } a && a.UserId == p.OwnerUserId) awards.Add(a);
        var badges = (await ToMyBadgesAsync(awards, ct)).ToDictionary(b => b.AwardId);
        var owner = (await _store.NamesAsync([p.OwnerUserId], ct)).GetValueOrDefault(p.OwnerUserId) ?? "";
        return new PortfolioDto(p.Id, p.OwnerUserId, owner, p.Title, p.Summary, p.Visibility.ToString(), mine ? p.ShareCode : null, mine,
            entries.Select(e =>
            {
                var file = e.FileId is { } f ? files.GetValueOrDefault(f) : null;
                return new PortfolioEntryDto(e.Id, e.Kind.ToString(), e.Title, e.Body, e.Position,
                    e.SubmissionId is { } s && work.TryGetValue(s, out var w) && w.UserId == p.OwnerUserId ? w : null,
                    e.BadgeAwardId is { } b ? badges.GetValueOrDefault(b) : null,
                    file is null ? null : $"/Portal/EditorImage/{file.Id}", file is null ? null : e.Title, file?.IsPicture == true, e.Url);
            }).ToList(), p.UpdatedAt ?? p.CreatedAt);
    }

    public async Task<AchievementResult<PortfolioSummaryDto>> CreatePortfolioAsync(AchievementActor actor, SavePortfolioRequest request, DateTime now, CancellationToken ct = default)
    {
        Portfolio p;
        try
        {
            p = new Portfolio(actor.UserId, await _store.TenantOfAsync(actor.UserId, ct), request?.Title ?? "", request?.Summary, now);
            if (Enum.TryParse<PortfolioVisibility>(request?.Visibility, true, out var v)) p.SetVisibility(v);
        }
        catch (ArgumentException ex) { return AchievementResult<PortfolioSummaryDto>.Invalid(ex.Plain()); }
        _store.Add(p);
        await _store.SaveChangesAsync(ct);
        return AchievementResult<PortfolioSummaryDto>.Success(new PortfolioSummaryDto(p.Id, p.Title, p.Visibility.ToString(), p.ShareCode, 0, now), 201);
    }

    private async Task<(Portfolio? Portfolio, AchievementResult<T>? Error)> OwnAsync<T>(AchievementActor actor, Guid portfolioId, CancellationToken ct)
    {
        var p = await _store.PortfolioAsync(portfolioId, ct);
        if (p is null || !CanSee(actor, p)) return (null, AchievementResult<T>.NotFound("Portfolio not found."));
        return p.OwnerUserId == actor.UserId ? (p, null) : (null, AchievementResult<T>.Forbidden("Only its owner changes a portfolio."));
    }

    public async Task<AchievementResult<PortfolioSummaryDto>> UpdatePortfolioAsync(AchievementActor actor, Guid portfolioId, SavePortfolioRequest request, CancellationToken ct = default)
    {
        var (p, error) = await OwnAsync<PortfolioSummaryDto>(actor, portfolioId, ct);
        if (error is not null) return error;
        try
        {
            p!.Update(request?.Title ?? "", request?.Summary);
            if (request?.Visibility is { } vis)
            {
                if (!Enum.TryParse<PortfolioVisibility>(vis, true, out var v)) return AchievementResult<PortfolioSummaryDto>.Invalid("Choose who sees the portfolio.");
                p.SetVisibility(v);
            }
        }
        catch (ArgumentException ex) { return AchievementResult<PortfolioSummaryDto>.Invalid(ex.Plain()); }
        await _store.SaveChangesAsync(ct);
        return AchievementResult<PortfolioSummaryDto>.Success(new PortfolioSummaryDto(p.Id, p.Title, p.Visibility.ToString(), p.ShareCode,
            (await _store.EntryCountsAsync([p.Id], ct)).GetValueOrDefault(p.Id), p.UpdatedAt ?? p.CreatedAt));
    }

    public async Task<AchievementResult<bool>> DeletePortfolioAsync(AchievementActor actor, Guid portfolioId, CancellationToken ct = default)
    {
        var (p, error) = await OwnAsync<bool>(actor, portfolioId, ct);
        if (error is not null) return error;
        _store.Remove(p!);
        await _store.SaveChangesAsync(ct);
        return AchievementResult<bool>.Success(true);
    }

    public async Task<AchievementResult<Guid>> AddEntryAsync(AchievementActor actor, Guid portfolioId, AddPortfolioEntryRequest request, DateTime now, CancellationToken ct = default)
    {
        var (p, error) = await OwnAsync<Guid>(actor, portfolioId, ct);
        if (error is not null) return error;
        if (!Enum.TryParse<PortfolioEntryKind>(request?.Kind, true, out var kind) || !Enum.IsDefined(kind)) return AchievementResult<Guid>.Invalid("Choose what to add.");
        // Only one's own work, badges and files.
        if (kind == PortfolioEntryKind.Work && (request!.SubmissionId is not { } s || !(await _store.WorkAsync([s], ct)).TryGetValue(s, out var w) || w.UserId != actor.UserId))
            return AchievementResult<Guid>.Invalid("Choose the work to add.");
        if (kind == PortfolioEntryKind.Badge && (request!.BadgeAwardId is not { } b || await _store.AwardAsync(b, ct) is not { IsRevoked: false } award || award.UserId != actor.UserId))
            return AchievementResult<Guid>.Invalid("Choose the badge to add.");
        if (kind == PortfolioEntryKind.File && (request!.FileId is not { } f || !(await _store.FilesAsync([f], ct)).TryGetValue(f, out var file) || file.UploadedByUserId != actor.UserId))
            return AchievementResult<Guid>.Invalid("Choose the file to add.");
        var entries = await _store.EntriesAsync(p!.Id, ct);
        PortfolioEntry entry;
        try
        {
            entry = new PortfolioEntry(p.Id, kind, request!.Title ?? "", request.Body, request.SubmissionId, request.BadgeAwardId, request.FileId, request.Url,
                entries.Count == 0 ? 1 : entries.Max(e => e.Position) + 1, now);
        }
        catch (ArgumentException ex) { return AchievementResult<Guid>.Invalid(ex.Plain()); }
        _store.Add(entry);
        p.Update(p.Title, p.Summary); // the portfolio was changed
        await _store.SaveChangesAsync(ct);
        return AchievementResult<Guid>.Success(entry.Id, 201);
    }

    private async Task<(PortfolioEntry? Entry, Portfolio? Portfolio, AchievementResult<T>? Error)> OwnEntryAsync<T>(AchievementActor actor, Guid entryId, CancellationToken ct)
    {
        if (await _store.EntryAsync(entryId, ct) is not { } entry) return (null, null, AchievementResult<T>.NotFound("Not found."));
        var (p, error) = await OwnAsync<T>(actor, entry.PortfolioId, ct);
        return (entry, p, error);
    }

    public async Task<AchievementResult<bool>> UpdateEntryAsync(AchievementActor actor, Guid entryId, UpdatePortfolioEntryRequest request, CancellationToken ct = default)
    {
        var (entry, p, error) = await OwnEntryAsync<bool>(actor, entryId, ct);
        if (error is not null) return error;
        try { entry!.Update(request?.Title ?? "", request?.Body); }
        catch (ArgumentException ex) { return AchievementResult<bool>.Invalid(ex.Plain()); }
        p!.Update(p.Title, p.Summary);
        await _store.SaveChangesAsync(ct);
        return AchievementResult<bool>.Success(true);
    }

    public async Task<AchievementResult<bool>> RemoveEntryAsync(AchievementActor actor, Guid entryId, CancellationToken ct = default)
    {
        var (entry, p, error) = await OwnEntryAsync<bool>(actor, entryId, ct);
        if (error is not null) return error;
        _store.Remove(entry!);
        p!.Update(p.Title, p.Summary);
        await _store.SaveChangesAsync(ct);
        return AchievementResult<bool>.Success(true);
    }

    /// <summary>Swaps the entry with the one before (or after) it.</summary>
    public async Task<AchievementResult<bool>> MoveEntryAsync(AchievementActor actor, Guid entryId, bool up, CancellationToken ct = default)
    {
        var (entry, p, error) = await OwnEntryAsync<bool>(actor, entryId, ct);
        if (error is not null) return error;
        var entries = (await _store.EntriesAsync(p!.Id, ct)).OrderBy(e => e.Position).ToList();
        var i = entries.FindIndex(e => e.Id == entry!.Id);
        var j = up ? i - 1 : i + 1;
        if (i < 0 || j < 0 || j >= entries.Count) return AchievementResult<bool>.Success(true);
        // Positions 1..n, then the two swap.
        for (var k = 0; k < entries.Count; k++) entries[k].MoveTo(k + 1);
        entries[i].MoveTo(j + 1);
        entries[j].MoveTo(i + 1);
        await _store.SaveChangesAsync(ct);
        return AchievementResult<bool>.Success(true);
    }

    /// <summary>What the student can add to a portfolio: work they handed in and their badges.</summary>
    public async Task<(IReadOnlyList<PortfolioWorkDto> Work, IReadOnlyList<MyBadgeDto> Badges)> AddableAsync(Guid userId, CancellationToken ct = default)
        => (await _store.WorkOfAsync(userId, ct), await MyBadgesAsync(userId, ct));

    private async Task AuditAsync(AchievementActor actor, string action, Guid id, object values, CancellationToken ct)
    {
        if (_audit is null) return;
        await _audit.LogAsync(new AuditLog(action, "Badge", id.ToString(), actorUserId: actor.UserId, actorRole: actor.Role,
            newValuesJson: JsonSerializer.Serialize(values, Json)), ct);
    }
}
