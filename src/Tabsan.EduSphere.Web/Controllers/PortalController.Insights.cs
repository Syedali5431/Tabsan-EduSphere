using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Tabsan.EduSphere.Application.Insights;
using Tabsan.EduSphere.Web.Models.Portal;
using Tabsan.EduSphere.Web.Services;

namespace Tabsan.EduSphere.Web.Controllers;

/// <summary>
/// Students at risk (an explained risk score per student and course, and follow-ups) and the report builder (custom reports
/// that are saved, shared with roles, scheduled and downloaded). Staff only; the API decides what each person sees.
/// </summary>
public partial class PortalController
{
    private static readonly JsonSerializerOptions InsightsJson = new(JsonSerializerDefaults.Web);

    private static T? ReadInsights<T>(ApiRaw raw) => raw.Ok && !string.IsNullOrWhiteSpace(raw.Body) ? JsonSerializer.Deserialize<T>(raw.Body, InsightsJson) : default;

    private IActionResult? RequireInsightStaff()
        => CanManageQuizzes(_api.GetSessionIdentity()) ? null : AccessDenied("Students at risk and the report builder are available to teachers and admins.");

    private string InsightRole()
    {
        var identity = _api.GetSessionIdentity();
        return identity?.IsSuperAdmin == true ? "SuperAdmin" : identity?.IsAdmin == true ? "Admin" : "Faculty";
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Students at risk
    // ═════════════════════════════════════════════════════════════════════════

    [HttpGet]
    public async Task<IActionResult> AtRisk(CancellationToken ct)
    {
        if (RequireInsightStaff() is { } denied) return denied;
        ViewData["Title"] = "Students at risk";
        var model = new AtRiskPageModel
        {
            IsConnected = _api.IsConnected(), Message = TempData["PortalMessage"]?.ToString(), IsAdmin = _api.GetSessionIdentity()?.IsAdmin == true,
            IsSuperAdmin = _api.GetSessionIdentity()?.IsSuperAdmin == true
        };
        if (!model.IsConnected) return View(model);
        try
        {
            var raw = await _api.InsightsSendAsync(HttpMethod.Get, "at-risk/overview", null, ct);
            if (raw.Ok) model.Overview = ReadInsights<RiskOverviewDto>(raw);
            else model.Message ??= raw.Message ?? "Students at risk could not be loaded.";
        }
        catch (Exception ex) { model.Message ??= ex.Message; }
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RefreshAtRisk(CancellationToken ct)
    {
        if (RequireInsightStaff() is { } denied) return denied;
        var raw = await _api.InsightsSendAsync(HttpMethod.Post, "at-risk/refresh", null, ct);
        TempData["PortalMessage"] = raw.Ok ? "Every course was checked again." : raw.Message ?? "The courses could not be checked.";
        return RedirectToAction(nameof(AtRisk));
    }

    [HttpGet]
    public async Task<IActionResult> AtRiskCourse(Guid offeringId, string? show, CancellationToken ct)
    {
        if (RequireInsightStaff() is { } denied) return denied;
        ViewData["Title"] = "Students at risk";
        var model = new AtRiskCoursePageModel
        {
            IsConnected = _api.IsConnected(), OfferingId = offeringId, Message = TempData["PortalMessage"]?.ToString(), Show = show == "all" ? "all" : "risk"
        };
        if (!model.IsConnected) return View(model);
        try
        {
            var raw = await _api.InsightsSendAsync(HttpMethod.Get, $"at-risk/offerings/{offeringId}", null, ct);
            if (raw.Ok) model.Course = ReadInsights<CourseRiskDto>(raw);
            else model.Message ??= raw.Message ?? "The course could not be checked.";
        }
        catch (Exception ex) { model.Message ??= ex.Message; }
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AcknowledgeRisk(Guid offeringId, Guid studentProfileId, string? note, string? show, CancellationToken ct)
    {
        if (RequireInsightStaff() is { } denied) return denied;
        var raw = await _api.InsightsSendAsync(HttpMethod.Post, $"at-risk/offerings/{offeringId}/students/{studentProfileId}/acknowledge", new AcknowledgeRiskRequest(note), ct);
        TempData["PortalMessage"] = raw.Ok ? "The follow-up is recorded. The student shows again if their risk rises." : raw.Message ?? "The follow-up could not be recorded.";
        return RedirectToAction(nameof(AtRiskCourse), new { offeringId, show });
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Report builder
    // ═════════════════════════════════════════════════════════════════════════

    [HttpGet]
    public async Task<IActionResult> ReportBuilder(CancellationToken ct)
    {
        if (RequireInsightStaff() is { } denied) return denied;
        ViewData["Title"] = "Report builder";
        var model = new ReportBuilderPageModel { IsConnected = _api.IsConnected(), Message = TempData["PortalMessage"]?.ToString() };
        if (!model.IsConnected) return View(model);
        try
        {
            var raw = await _api.InsightsSendAsync(HttpMethod.Get, "report-builder/reports", null, ct);
            if (raw.Ok) model.Reports = ReadInsights<List<CustomReportDto>>(raw) ?? [];
            else model.Message ??= raw.Message ?? "The reports could not be loaded.";
        }
        catch (Exception ex) { model.Message ??= ex.Message; }
        return View(model);
    }

    /// <summary>The builder: a saved report (<paramref name="id"/>) or a new one about <paramref name="source"/>.</summary>
    [HttpGet]
    public async Task<IActionResult> ReportBuilderEdit(Guid? id, string? source, CancellationToken ct)
    {
        if (RequireInsightStaff() is { } denied) return denied;
        ViewData["Title"] = "Report builder";
        var model = new ReportBuilderEditModel { IsConnected = _api.IsConnected(), Message = TempData["PortalMessage"]?.ToString(), Role = InsightRole() };
        if (id is { } reportId && model.IsConnected)
        {
            var raw = await _api.InsightsSendAsync(HttpMethod.Get, $"report-builder/reports/{reportId}", null, ct);
            var report = ReadInsights<CustomReportDto>(raw);
            if (report is null)
            {
                TempData["PortalMessage"] = raw.Message ?? "Report not found.";
                return RedirectToAction(nameof(ReportBuilder));
            }
            if (!report.IsOwner) return RedirectToAction(nameof(ReportBuilderRun), new { id = reportId });
            model.Id = report.Id;
            model.Source = ReportSources.Find(report.Source) ?? ReportSources.All[0];
            model.Name = report.Name;
            model.Description = report.Description;
            model.Columns = report.Columns.ToList();
            model.Filters = report.Filters.ToList();
            model.SortColumn = report.SortColumn;
            model.SortDescending = report.SortDescending;
            model.GroupBy = report.GroupBy;
            model.Aggregate = report.Aggregate;
            model.SharedWithRoles = report.SharedWithRoles.ToList();
            model.Schedule = report.Schedule;
        }
        else
        {
            model.Source = ReportSources.Find(source) ?? ReportSources.All[0];
            model.Name = model.Source.Label;
            model.Columns = model.Source.DefaultColumns.ToList();
        }
        return View(model);
    }

    /// <summary>The builder's buttons: preview the report, download it, or save it.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveCustomReport(Guid? id, string? source, string? name, string? description, List<string>? columns, List<ReportFilter>? filters,
        string? sortColumn, bool sortDescending, string? groupBy, string? aggregate, List<string>? sharedWithRoles, string? schedule, string? intent, CancellationToken ct)
    {
        if (RequireInsightStaff() is { } denied) return denied;
        var def = ReportSources.Find(source) ?? ReportSources.All[0];
        var kept = (filters ?? []).Where(f => !string.IsNullOrWhiteSpace(f.Column)).ToList();
        var run = new RunReportRequest(def.Key, columns ?? [], kept, sortColumn, sortDescending, groupBy, aggregate, name);

        if (intent is "csv" or "xlsx" or "pdf")
        {
            var (file, problem) = await _api.InsightsFileAsync(HttpMethod.Post, $"export?format={intent}", run, ct);
            if (file is not null) return File(file.Content, file.ContentType, file.FileName);
            return await BuilderAgainAsync(problem ?? "The report could not be downloaded.", null);
        }
        if (intent != "save")
        {
            var raw = await _api.InsightsSendAsync(HttpMethod.Post, "report-builder/run", run, ct);
            return await BuilderAgainAsync(raw.Ok ? null : raw.Message ?? "The report could not be run.", ReadInsights<ReportRunDto>(raw));
        }

        var request = new SaveCustomReportRequest(name, description, def.Key, columns ?? [], kept, sortColumn, sortDescending, groupBy, aggregate, sharedWithRoles ?? [], schedule);
        var saved = id is { } existing
            ? await _api.InsightsSendAsync(HttpMethod.Put, $"report-builder/reports/{existing}", request, ct)
            : await _api.InsightsSendAsync(HttpMethod.Post, "report-builder/reports", request, ct);
        if (!saved.Ok) return await BuilderAgainAsync(saved.Message ?? "The report could not be saved.", null);
        TempData["PortalMessage"] = "The report is saved.";
        return RedirectToAction(nameof(ReportBuilderRun), new { id = ReadInsights<CustomReportDto>(saved)?.Id ?? id });

        // The builder again with what was entered (and the preview, or what went wrong).
        Task<IActionResult> BuilderAgainAsync(string? message, ReportRunDto? preview)
        {
            ViewData["Title"] = "Report builder";
            var model = new ReportBuilderEditModel
            {
                IsConnected = _api.IsConnected(), Message = message, Id = id, Source = def, Name = name ?? "", Description = description, Columns = columns ?? [],
                Filters = kept, SortColumn = sortColumn, SortDescending = sortDescending, GroupBy = groupBy, Aggregate = aggregate ?? "avg",
                SharedWithRoles = sharedWithRoles ?? [], Schedule = schedule ?? "None", Preview = preview, Role = InsightRole()
            };
            return Task.FromResult<IActionResult>(View(nameof(ReportBuilderEdit), model));
        }
    }

    [HttpGet]
    public async Task<IActionResult> ReportBuilderRun(Guid id, CancellationToken ct)
    {
        if (RequireInsightStaff() is { } denied) return denied;
        ViewData["Title"] = "Report builder";
        var model = new ReportRunPageModel { IsConnected = _api.IsConnected(), Message = TempData["PortalMessage"]?.ToString() };
        if (!model.IsConnected) return View(model);
        try
        {
            var raw = await _api.InsightsSendAsync(HttpMethod.Get, $"report-builder/reports/{id}", null, ct);
            model.Report = ReadInsights<CustomReportDto>(raw);
            if (model.Report is null)
            {
                TempData["PortalMessage"] = raw.Message ?? "Report not found.";
                return RedirectToAction(nameof(ReportBuilder));
            }
            var run = await _api.InsightsSendAsync(HttpMethod.Get, $"report-builder/reports/{id}/run", null, ct);
            if (run.Ok) model.Run = ReadInsights<ReportRunDto>(run);
            else model.Message ??= run.Message ?? "The report could not be run.";
        }
        catch (Exception ex) { model.Message ??= ex.Message; }
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> ExportCustomReport(Guid id, string? format, CancellationToken ct)
    {
        if (RequireInsightStaff() is { } denied) return denied;
        var f = format is "xlsx" or "pdf" ? format : "csv";
        var (file, problem) = await _api.InsightsFileAsync(HttpMethod.Get, $"reports/{id}/export?format={f}", null, ct);
        if (file is not null) return File(file.Content, file.ContentType, file.FileName);
        TempData["PortalMessage"] = problem ?? "The report could not be downloaded.";
        return RedirectToAction(nameof(ReportBuilderRun), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CopyCustomReport(Guid id, CancellationToken ct)
    {
        if (RequireInsightStaff() is { } denied) return denied;
        var raw = await _api.InsightsSendAsync(HttpMethod.Post, $"report-builder/reports/{id}/copy", null, ct);
        var copy = ReadInsights<CustomReportDto>(raw);
        TempData["PortalMessage"] = copy is not null ? "This is your own copy: change it as you like." : raw.Message ?? "The report could not be copied.";
        return copy is not null ? RedirectToAction(nameof(ReportBuilderEdit), new { id = copy.Id }) : RedirectToAction(nameof(ReportBuilder));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteCustomReport(Guid id, CancellationToken ct)
    {
        if (RequireInsightStaff() is { } denied) return denied;
        var raw = await _api.InsightsSendAsync(HttpMethod.Delete, $"report-builder/reports/{id}", null, ct);
        TempData["PortalMessage"] = raw.Ok ? "The report was deleted." : raw.Message ?? "The report could not be deleted.";
        return RedirectToAction(nameof(ReportBuilder));
    }
}
