using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Tabsan.EduSphere.Application.Achievements;
using Tabsan.EduSphere.Web.Models.Portal;
using Tabsan.EduSphere.Web.Services;

namespace Tabsan.EduSphere.Web.Controllers;

/// <summary>
/// Badges (teachers and admins make and give them), the student's badges and certificates, and portfolios. The API decides
/// who may change and see what.
/// </summary>
public partial class PortalController
{
    private static readonly JsonSerializerOptions AchievementsJson = new(JsonSerializerDefaults.Web);

    private static T? ReadAchievements<T>(ApiRaw raw) => raw.Ok && !string.IsNullOrWhiteSpace(raw.Body) ? JsonSerializer.Deserialize<T>(raw.Body, AchievementsJson) : default;

    // ═════════════════════════════════════════════════════════════════════════
    // Badges (staff)
    // ═════════════════════════════════════════════════════════════════════════

    [HttpGet]
    public async Task<IActionResult> Badges(Guid? offeringId, Guid? badgeId, string? search, CancellationToken ct)
    {
        ViewData["Title"] = "Badges";
        var identity = _api.GetSessionIdentity();
        var model = new BadgesPageModel
        {
            IsConnected = _api.IsConnected(), OfferingId = offeringId, BadgeId = badgeId, Search = search, Message = TempData["PortalMessage"]?.ToString(),
            IsAdmin = identity?.IsAdmin == true || identity?.IsSuperAdmin == true
        };
        if (!model.IsConnected) return View(model);
        try
        {
            model.Offerings = await _api.GetMyOfferingsAsync(ct);
            if (offeringId is not null || model.IsAdmin)
            {
                var raw = await _api.AchievementsSendAsync(HttpMethod.Get, offeringId is { } o ? $"badges?offeringId={o}" : "badges", null, ct);
                if (raw.Ok) model.Badges = ReadAchievements<CourseBadgesDto>(raw);
                else model.Message ??= raw.Message ?? "The badges could not be loaded.";
            }
            if (badgeId is { } b)
            {
                var path = string.IsNullOrWhiteSpace(search) ? $"badges/{b}/awards" : $"badges/{b}/awards?search={Uri.EscapeDataString(search.Trim())}";
                var raw = await _api.AchievementsSendAsync(HttpMethod.Get, path, null, ct);
                if (raw.Ok) model.Awards = ReadAchievements<BadgeAwardsDto>(raw);
                else model.Message ??= raw.Message ?? "The badge could not be loaded.";
            }
        }
        catch (Exception ex) { model.Message ??= ex.Message; }
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveBadge(Guid? badgeId, Guid? offeringId, string? name, string? description, string? criteria, string? emblem, string? color,
        string? rule, Guid? moduleId, bool issuesCertificate, CancellationToken ct)
    {
        var request = new SaveBadgeRequest(offeringId, name, description, criteria, emblem, color, rule, moduleId, issuesCertificate);
        var raw = badgeId is { } id
            ? await _api.AchievementsSendAsync(HttpMethod.Put, $"badges/{id}", request, ct)
            : await _api.AchievementsSendAsync(HttpMethod.Post, "badges", request, ct);
        TempData["PortalMessage"] = raw.Ok ? "The badge is saved." : raw.Message ?? "The badge could not be saved.";
        var saved = ReadAchievements<BadgeDto>(raw);
        return RedirectToAction(nameof(Badges), new { offeringId, badgeId = saved?.Id ?? badgeId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RetireBadge(Guid badgeId, Guid? offeringId, CancellationToken ct)
    {
        var raw = await _api.AchievementsSendAsync(HttpMethod.Post, $"badges/{badgeId}/retire", null, ct);
        TempData["PortalMessage"] = raw.Ok ? "The badge is no longer given. Students keep the ones they have." : raw.Message ?? "The badge could not be changed.";
        return RedirectToAction(nameof(Badges), new { offeringId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AwardBadge(Guid badgeId, Guid? offeringId, List<Guid>? userIds, string? note, string? search, CancellationToken ct)
    {
        var raw = await _api.AchievementsSendAsync(HttpMethod.Post, $"badges/{badgeId}/awards", new AwardBadgeRequest(userIds ?? [], note), ct);
        TempData["PortalMessage"] = raw.Ok ? $"{ReadAchievements<int>(raw)} student(s) got the badge." : raw.Message ?? "The badge could not be given.";
        return Redirect(Url.Action(nameof(Badges), new { offeringId, badgeId, search })! + "#awards");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RevokeBadge(Guid awardId, Guid badgeId, Guid? offeringId, CancellationToken ct)
    {
        var raw = await _api.AchievementsSendAsync(HttpMethod.Post, $"awards/{awardId}/revoke", null, ct);
        TempData["PortalMessage"] = raw.Ok ? "The badge was taken back. Its link now says so." : raw.Message ?? "The badge could not be taken back.";
        return Redirect(Url.Action(nameof(Badges), new { offeringId, badgeId })! + "#awards");
    }

    // ═════════════════════════════════════════════════════════════════════════
    // The student's badges
    // ═════════════════════════════════════════════════════════════════════════

    [HttpGet]
    public async Task<IActionResult> MyBadges(CancellationToken ct)
    {
        ViewData["Title"] = "My badges";
        var model = new MyBadgesPageModel { IsConnected = _api.IsConnected(), Message = TempData["PortalMessage"]?.ToString() };
        if (!model.IsConnected) return View(model);
        try
        {
            var raw = await _api.AchievementsSendAsync(HttpMethod.Get, "my/badges", null, ct);
            if (raw.Ok) model.Badges = ReadAchievements<List<MyBadgeDto>>(raw) ?? [];
            else model.Message ??= raw.Message ?? "Your badges could not be loaded.";
        }
        catch (Exception ex) { model.Message ??= ex.Message; }
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> BadgeCertificate(Guid awardId, CancellationToken ct)
    {
        var (file, message) = await _api.AchievementsFileAsync($"awards/{awardId}/certificate", ct);
        if (file is not null) return File(file.Content, file.ContentType, file.FileName);
        TempData["PortalMessage"] = message ?? "The certificate could not be made.";
        return RedirectToAction(nameof(MyBadges));
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Portfolios
    // ═════════════════════════════════════════════════════════════════════════

    [HttpGet]
    public async Task<IActionResult> Portfolios(string? search, CancellationToken ct)
    {
        ViewData["Title"] = "Portfolios";
        var identity = _api.GetSessionIdentity();
        var model = new PortfoliosPageModel
        {
            IsConnected = _api.IsConnected(), Search = search, Message = TempData["PortalMessage"]?.ToString(),
            IsStaff = identity is not null && (identity.IsFaculty || identity.IsAdmin || identity.IsSuperAdmin)
        };
        if (!model.IsConnected) return View(model);
        try
        {
            if (model.IsStaff)
            {
                var path = string.IsNullOrWhiteSpace(search) ? "portfolios" : $"portfolios?search={Uri.EscapeDataString(search.Trim())}";
                model.Shared = ReadAchievements<List<PortfolioSummaryDto>>(await _api.AchievementsSendAsync(HttpMethod.Get, path, null, ct)) ?? [];
            }
            else model.Mine = ReadAchievements<List<PortfolioSummaryDto>>(await _api.AchievementsSendAsync(HttpMethod.Get, "my/portfolios", null, ct)) ?? [];
        }
        catch (Exception ex) { model.Message ??= ex.Message; }
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreatePortfolio(string? title, string? summary, CancellationToken ct)
    {
        var raw = await _api.AchievementsSendAsync(HttpMethod.Post, "portfolios", new SavePortfolioRequest(title, summary, "Private"), ct);
        if (raw.Ok && ReadAchievements<PortfolioSummaryDto>(raw) is { } made) return RedirectToAction(nameof(Portfolio), new { id = made.Id });
        TempData["PortalMessage"] = raw.Message ?? "The portfolio could not be made.";
        return RedirectToAction(nameof(Portfolios));
    }

    [HttpGet]
    public async Task<IActionResult> Portfolio(Guid id, CancellationToken ct)
    {
        ViewData["Title"] = "Portfolio";
        var model = new PortfolioPageModel { IsConnected = _api.IsConnected(), Message = TempData["PortalMessage"]?.ToString(), BaseUrl = $"{Request.Scheme}://{Request.Host}" };
        if (!model.IsConnected) return View(model);
        try
        {
            var raw = await _api.AchievementsSendAsync(HttpMethod.Get, $"portfolios/{id}", null, ct);
            if (raw.Status == 404) { TempData["PortalMessage"] = "Portfolio not found."; return RedirectToAction(nameof(Portfolios)); }
            model.Portfolio = ReadAchievements<PortfolioDto>(raw);
            if (model.Portfolio?.Mine == true && ReadAchievements<AddableDto>(await _api.AchievementsSendAsync(HttpMethod.Get, "my/addable", null, ct)) is { } addable)
            {
                model.Work = addable.Work.ToList();
                model.Badges = addable.Badges.ToList();
            }
        }
        catch (Exception ex) { model.Message ??= ex.Message; }
        return View(model);
    }

    private sealed record AddableDto(IReadOnlyList<PortfolioWorkDto> Work, IReadOnlyList<MyBadgeDto> Badges);

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SavePortfolio(Guid id, string? title, string? summary, string? visibility, CancellationToken ct)
    {
        var raw = await _api.AchievementsSendAsync(HttpMethod.Put, $"portfolios/{id}", new SavePortfolioRequest(title, summary, visibility), ct);
        TempData["PortalMessage"] = raw.Ok ? "The portfolio is saved." : raw.Message ?? "The portfolio could not be saved.";
        return RedirectToAction(nameof(Portfolio), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeletePortfolio(Guid id, CancellationToken ct)
    {
        var raw = await _api.AchievementsSendAsync(HttpMethod.Delete, $"portfolios/{id}", null, ct);
        TempData["PortalMessage"] = raw.Ok ? "The portfolio was deleted." : raw.Message ?? "The portfolio could not be deleted.";
        return RedirectToAction(nameof(Portfolios));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddPortfolioEntry(Guid id, string? kind, string? title, string? body, Guid? submissionId, Guid? badgeAwardId, Guid? fileId, string? url,
        CancellationToken ct)
    {
        var raw = await _api.AchievementsSendAsync(HttpMethod.Post, $"portfolios/{id}/entries", new AddPortfolioEntryRequest(kind, title, body, submissionId, badgeAwardId, fileId, url), ct);
        TempData["PortalMessage"] = raw.Ok ? "Added to the portfolio." : raw.Message ?? "It could not be added.";
        return Redirect(Url.Action(nameof(Portfolio), new { id })! + (raw.Ok ? "#entries" : "#add"));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdatePortfolioEntry(Guid id, Guid entryId, string? title, string? body, CancellationToken ct)
    {
        var raw = await _api.AchievementsSendAsync(HttpMethod.Put, $"entries/{entryId}", new UpdatePortfolioEntryRequest(title, body), ct);
        if (!raw.Ok) TempData["PortalMessage"] = raw.Message ?? "The change could not be saved.";
        return Redirect(Url.Action(nameof(Portfolio), new { id })! + $"#entry-{entryId}");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RemovePortfolioEntry(Guid id, Guid entryId, CancellationToken ct)
    {
        var raw = await _api.AchievementsSendAsync(HttpMethod.Delete, $"entries/{entryId}", null, ct);
        if (!raw.Ok) TempData["PortalMessage"] = raw.Message ?? "It could not be removed.";
        return Redirect(Url.Action(nameof(Portfolio), new { id })! + "#entries");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> MovePortfolioEntry(Guid id, Guid entryId, bool up, CancellationToken ct)
    {
        await _api.AchievementsSendAsync(HttpMethod.Post, $"entries/{entryId}/move", new MovePortfolioEntryRequest(up), ct);
        return Redirect(Url.Action(nameof(Portfolio), new { id })! + $"#entry-{entryId}");
    }
}
