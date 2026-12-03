using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Tabsan.EduSphere.Application.Interfaces;
using Tabsan.EduSphere.Application.Lms.Activities;
using Tabsan.EduSphere.Domain.Insights;
using Tabsan.EduSphere.Domain.Notifications;

namespace Tabsan.EduSphere.Application.Insights;

/// <summary>
/// Custom reports: staff choose a source, columns, filters, a sort and an optional grouping with totals, save the report,
/// share it with other roles, download it (CSV, Excel, PDF) and have it sent on a schedule. Everyone who runs a report
/// sees only the rows they are allowed to see (teachers their courses, admins their departments, super admins every school).
/// </summary>
public sealed class ReportBuilderService
{
    public const int MaxRows = 10_000;
    public const int DefaultShown = 500;
    public const int MaxFilters = 10;
    private const int EmailRows = 50;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly IReportBuilderStore _store;
    private readonly IReportFileWriter? _files;
    private readonly INotificationService? _notifications;
    private readonly IEmailSender? _email;
    private readonly ILogger<ReportBuilderService> _logger;

    public ReportBuilderService(IReportBuilderStore store, IReportFileWriter? files = null, INotificationService? notifications = null, IEmailSender? email = null,
        ILogger<ReportBuilderService>? logger = null)
    {
        _store = store;
        _files = files;
        _notifications = notifications;
        _email = email;
        _logger = logger ?? NullLogger<ReportBuilderService>.Instance;
    }

    public IReadOnlyList<ReportSourceDef> Sources() => ReportSources.All;

    private static bool CanRun(InsightActor actor, CustomReport r)
        => r.OwnerUserId == actor.UserId
           || (r.IsSharedWith(actor.Role) && (actor.Role == "SuperAdmin" || actor.TenantId is null || r.TenantId is null || r.TenantId == actor.TenantId));

    // ═════════════════════════════════════════════════════════════════════════
    // Saved reports
    // ═════════════════════════════════════════════════════════════════════════

    public async Task<ActivityResult<IReadOnlyList<CustomReportDto>>> ListAsync(InsightActor actor, CancellationToken ct = default)
    {
        if (!actor.IsStaff) return ActivityResult<IReadOnlyList<CustomReportDto>>.Forbidden("Only staff can build reports.");
        var reports = await _store.ReportsForAsync(actor, ct);
        var owners = await _store.NamesAsync(reports.Select(r => r.OwnerUserId).Distinct().ToList(), ct);
        return ActivityResult<IReadOnlyList<CustomReportDto>>.Success(reports
            .OrderByDescending(r => r.OwnerUserId == actor.UserId).ThenBy(r => r.Name, StringComparer.OrdinalIgnoreCase)
            .Select(r => ToDto(r, actor, owners)).ToList());
    }

    public async Task<ActivityResult<CustomReportDto>> GetAsync(InsightActor actor, Guid id, CancellationToken ct = default)
    {
        var (report, error) = await OpenAsync<CustomReportDto>(actor, id, ct);
        if (report is null) return error!;
        var owners = await _store.NamesAsync([report.OwnerUserId], ct);
        return ActivityResult<CustomReportDto>.Success(ToDto(report, actor, owners));
    }

    /// <summary>Creates a report (<paramref name="id"/> null) or changes one the actor owns.</summary>
    public async Task<ActivityResult<CustomReportDto>> SaveAsync(InsightActor actor, Guid? id, SaveCustomReportRequest request, DateTime now, CancellationToken ct = default)
    {
        if (!actor.IsStaff) return ActivityResult<CustomReportDto>.Forbidden("Only staff can build reports.");
        var source = ReportSources.Find(request.Source);
        if (source is null) return ActivityResult<CustomReportDto>.Invalid("Choose what the report is about.");
        var (query, problem) = Validate(source, request.Columns, request.Filters, request.SortColumn, request.SortDescending, request.GroupBy, request.Aggregate);
        if (query is null) return ActivityResult<CustomReportDto>.Invalid(problem!);
        var schedule = ReportSchedule.None;
        if (!string.IsNullOrWhiteSpace(request.Schedule) && !Enum.TryParse(request.Schedule.Trim(), true, out schedule))
            return ActivityResult<CustomReportDto>.Invalid("Choose how often to send the report.");
        var shared = (request.SharedWithRoles ?? []).ToList();
        // Admins and teachers cannot hand their reports to super admins only by accident; anyone may share with their own role and below.
        if (actor.Role == "Faculty" && shared.Any(r => !string.Equals(r, "Faculty", StringComparison.OrdinalIgnoreCase)))
            return ActivityResult<CustomReportDto>.Invalid("Teachers can share reports with other teachers.");

        CustomReport report;
        if (id is { } existing)
        {
            report = (await _store.ReportAsync(existing, ct))!;
            if (report is null) return ActivityResult<CustomReportDto>.NotFound("Report not found.");
            if (report.OwnerUserId != actor.UserId) return ActivityResult<CustomReportDto>.Forbidden("Only the person who made this report can change it. Make a copy to change it.");
            if (!string.Equals(report.Source, source.Key, StringComparison.Ordinal)) return ActivityResult<CustomReportDto>.Invalid("A report's source cannot be changed. Start a new report instead.");
        }
        else report = null!;
        try
        {
            if (id is null)
            {
                report = new CustomReport(actor.TenantId, actor.UserId, request.Name ?? "", source.Key);
                _store.Add(report);
            }
            report.Rename(request.Name, request.Description);
            report.Define(JsonSerializer.Serialize(query.Columns, Json), JsonSerializer.Serialize(query.Filters, Json), query.SortColumn, query.SortDescending, query.GroupBy,
                query.Aggregate);
            report.Share(shared);
            if (schedule != report.Schedule || id is null) report.SetSchedule(schedule, now);
        }
        catch (ArgumentException ex) { return ActivityResult<CustomReportDto>.Invalid(ex.Plain()); }
        await _store.SaveAsync(ct);
        var owners = await _store.NamesAsync([actor.UserId], ct);
        return ActivityResult<CustomReportDto>.Success(ToDto(report, actor, owners), id is null ? 201 : 200);
    }

    public async Task<ActivityResult<bool>> DeleteAsync(InsightActor actor, Guid id, CancellationToken ct = default)
    {
        var (report, error) = await OpenAsync<bool>(actor, id, ct);
        if (report is null) return error!;
        if (report.OwnerUserId != actor.UserId) return ActivityResult<bool>.Forbidden("Only the person who made this report can delete it.");
        _store.Remove(report);
        await _store.SaveAsync(ct);
        return ActivityResult<bool>.Success(true);
    }

    /// <summary>Makes the actor their own copy of a report they can run (not shared, not scheduled).</summary>
    public async Task<ActivityResult<CustomReportDto>> CopyAsync(InsightActor actor, Guid id, DateTime now, CancellationToken ct = default)
    {
        var (report, error) = await OpenAsync<CustomReportDto>(actor, id, ct);
        if (report is null) return error!;
        var name = report.Name.Length > CustomReport.MaxNameLength - 10 ? report.Name[..(CustomReport.MaxNameLength - 10)] : report.Name;
        var copy = new CustomReport(actor.TenantId, actor.UserId, name + " (copy)", report.Source);
        copy.Rename(copy.Name, report.Description);
        copy.Define(report.ColumnsJson, report.FiltersJson, report.SortColumn, report.SortDescending, report.GroupByColumn, report.Aggregate);
        copy.SetSchedule(ReportSchedule.None, now);
        _store.Add(copy);
        await _store.SaveAsync(ct);
        var owners = await _store.NamesAsync([actor.UserId], ct);
        return ActivityResult<CustomReportDto>.Success(ToDto(copy, actor, owners), 201);
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Running
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>Runs a report that is not saved (the builder's preview).</summary>
    public async Task<ActivityResult<ReportRunDto>> PreviewAsync(InsightActor actor, RunReportRequest request, int shown, DateTime now, CancellationToken ct = default)
    {
        if (!actor.IsStaff) return ActivityResult<ReportRunDto>.Forbidden("Only staff can build reports.");
        var source = ReportSources.Find(request.Source);
        if (source is null) return ActivityResult<ReportRunDto>.Invalid("Choose what the report is about.");
        var (query, problem) = Validate(source, request.Columns, request.Filters, request.SortColumn, request.SortDescending, request.GroupBy, request.Aggregate);
        if (query is null) return ActivityResult<ReportRunDto>.Invalid(problem!);
        return ActivityResult<ReportRunDto>.Success(await RunCoreAsync(actor, string.IsNullOrWhiteSpace(request.Name) ? source.Label : request.Name.Trim(), source, query, shown, now, ct));
    }

    public async Task<ActivityResult<ReportRunDto>> RunAsync(InsightActor actor, Guid id, int shown, DateTime now, CancellationToken ct = default)
    {
        var (report, error) = await OpenAsync<ReportRunDto>(actor, id, ct);
        if (report is null) return error!;
        var (source, query, problem) = QueryOf(report);
        if (query is null) return ActivityResult<ReportRunDto>.Invalid(problem!);
        return ActivityResult<ReportRunDto>.Success(await RunCoreAsync(actor, report.Name, source!, query, shown, now, ct));
    }

    /// <summary>Downloads a saved report as CSV, Excel (xlsx) or PDF.</summary>
    public async Task<ActivityResult<ReportFile>> ExportAsync(InsightActor actor, Guid id, string? format, DateTime now, CancellationToken ct = default)
    {
        if (_files is null) return ActivityResult<ReportFile>.Invalid("Report files are not available.");
        var run = await RunAsync(actor, id, MaxRows, now, ct);
        if (!run.Ok) return new ActivityResult<ReportFile>(false, run.Status, null, run.Error);
        return ActivityResult<ReportFile>.Success(ToFile(run.Value!, format));
    }

    /// <summary>Downloads an unsaved report (the builder's preview) as CSV, Excel (xlsx) or PDF.</summary>
    public async Task<ActivityResult<ReportFile>> ExportPreviewAsync(InsightActor actor, RunReportRequest request, string? format, DateTime now, CancellationToken ct = default)
    {
        if (_files is null) return ActivityResult<ReportFile>.Invalid("Report files are not available.");
        var run = await PreviewAsync(actor, request, MaxRows, now, ct);
        if (!run.Ok) return new ActivityResult<ReportFile>(false, run.Status, null, run.Error);
        return ActivityResult<ReportFile>.Success(ToFile(run.Value!, format));
    }

    private ReportFile ToFile(ReportRunDto run, string? format)
    {
        var headers = run.Columns.Select(Heading).ToList();
        var name = FileName(run.Name);
        switch ((format ?? "csv").Trim().ToLowerInvariant())
        {
            case "xlsx":
            case "excel":
                return new ReportFile(_files!.Excel(run.Name, headers, run.Rows), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", name + ".xlsx");
            case "pdf":
                return new ReportFile(_files!.Pdf(run.Name, headers, run.Rows.Select(r => (IReadOnlyList<string>)r.Select(Text).ToList()).ToList()), "application/pdf", name + ".pdf");
            default:
                return new ReportFile(_files!.Csv(headers, run.Rows.Select(r => (IReadOnlyList<string>)r.Select(Text).ToList())), "text/csv", name + ".csv");
        }
    }

    private async Task<ReportRunDto> RunCoreAsync(InsightActor actor, string name, ReportSourceDef source, ReportQuery query, int shown, DateTime now, CancellationToken ct)
    {
        shown = Math.Clamp(shown <= 0 ? DefaultShown : shown, 1, MaxRows);
        var rows = await _store.RowsAsync(actor, source, query, query.GroupBy is null ? shown : MaxRows, now, ct);
        return Shape(name, source, query, rows, shown, now);
    }

    /// <summary>The run's rows: the chosen columns, or one row per group with its count and totals of the number columns.</summary>
    public static ReportRunDto Shape(string name, ReportSourceDef source, ReportQuery query, ReportRows rows, int shown, DateTime now)
    {
        if (query.GroupBy is null)
        {
            var heads = query.Columns.Select(k => source.Column(k)!).Select(c => new ReportColumnHeadDto(c.Key, c.Label, c.Type.ToString())).ToList();
            var data = rows.Rows.Take(shown).Select(r => (IReadOnlyList<object?>)query.Columns.Select(k => r.GetValueOrDefault(k)).ToList()).ToList();
            return new ReportRunDto(name, source.Key, heads, data, rows.Total, data.Count, rows.Truncated || rows.Total > data.Count, false, now);
        }

        var group = source.Column(query.GroupBy)!;
        var numbers = query.Columns.Select(k => source.Column(k)!).Where(c => c.Type == ReportColumnType.Number && c.Key != group.Key).ToList();
        var columns = new List<ReportColumnHeadDto> { new(group.Key, group.Label, group.Type == ReportColumnType.Date ? "Month" : group.Type.ToString()), new("Count", "Count", "Number", "count") };
        columns.AddRange(numbers.Select(c => new ReportColumnHeadDto(c.Key, c.Label, "Number", query.Aggregate, c.Label)));
        var groups = rows.Rows.GroupBy(r => GroupKey(r.GetValueOrDefault(group.Key), group.Type)).Select(g =>
        {
            var row = new List<object?> { g.Key, g.Count() };
            foreach (var c in numbers)
            {
                var values = g.Select(r => r.GetValueOrDefault(c.Key)).Where(v => v is not null).Select(v => Convert.ToDecimal(v, CultureInfo.InvariantCulture)).ToList();
                row.Add(values.Count == 0 ? null : query.Aggregate switch
                {
                    "sum" => values.Sum(),
                    "min" => values.Min(),
                    "max" => values.Max(),
                    _ => Math.Round(values.Average(), 2)
                });
            }
            return (Key: g.Key, Count: g.Count(), Row: (IReadOnlyList<object?>)row);
        });
        var ordered = string.Equals(query.SortColumn, group.Key, StringComparison.OrdinalIgnoreCase)
            ? (query.SortDescending ? groups.OrderByDescending(g => g.Key, StringComparer.OrdinalIgnoreCase) : groups.OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase))
            : groups.OrderByDescending(g => g.Count).ThenBy(g => g.Key, StringComparer.OrdinalIgnoreCase);
        var list = ordered.Select(g => g.Row).ToList();
        var visible = list.Take(shown).ToList();
        return new ReportRunDto(name, source.Key, columns, visible, rows.Total, visible.Count, rows.Truncated || list.Count > visible.Count, true, now);
    }

    private static string GroupKey(object? value, ReportColumnType type) => value switch
    {
        null => "",
        DateTime d => d.ToString("yyyy-MM", CultureInfo.InvariantCulture),
        bool b => b ? "Yes" : "No",
        _ => Text(value)
    };

    /// <summary>A value as text (for files and emails).</summary>
    public static string Text(object? value) => value switch
    {
        null => "",
        DateTime d => d.TimeOfDay == TimeSpan.Zero ? d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : d.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
        bool b => b ? "Yes" : "No",
        decimal m => m.ToString("0.##", CultureInfo.InvariantCulture),
        double f => f.ToString("0.##", CultureInfo.InvariantCulture),
        IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString() ?? ""
    };

    private static string Heading(ReportColumnHeadDto c) => c.Aggregate switch
    {
        null or "count" => c.Label,
        "sum" => $"Total of {c.Of}",
        "min" => $"Lowest {c.Of}",
        "max" => $"Highest {c.Of}",
        _ => $"Average {c.Of}"
    };

    private static string FileName(string name)
    {
        var safe = new string(name.Select(ch => char.IsLetterOrDigit(ch) ? char.ToLowerInvariant(ch) : '-').ToArray()).Trim('-');
        while (safe.Contains("--", StringComparison.Ordinal)) safe = safe.Replace("--", "-", StringComparison.Ordinal);
        return safe.Length == 0 ? "report" : safe.Length > 60 ? safe[..60] : safe;
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Schedules
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>Runs the scheduled reports whose time has come, as their owner, and sends them the results. Returns how many were sent.</summary>
    public async Task<int> SendDueAsync(DateTime now, CancellationToken ct = default)
    {
        var sent = 0;
        foreach (var report in await _store.DueAsync(now, 20, ct))
        {
            try
            {
                var owner = await _store.UserAsync(report.OwnerUserId, ct);
                if (owner is not { Active: true } o || o.Role is not ("SuperAdmin" or "Admin" or "Faculty"))
                {
                    report.SetSchedule(ReportSchedule.None, now); // the owner can no longer run it
                    continue;
                }
                var actor = new InsightActor(report.OwnerUserId, o.Role, o.TenantId);
                var (source, query, _) = QueryOf(report);
                if (query is null) { report.SetSchedule(ReportSchedule.None, now); continue; }
                var run = await RunCoreAsync(actor, report.Name, source!, query, EmailRows, now, ct);
                if (_notifications is not null)
                    await _notifications.SendSystemAsync($"Report: {report.Name}",
                        $"Your {report.Schedule.ToString().ToLowerInvariant()} report is ready: {run.TotalRows} row(s). Open Report builder to see it or download it.",
                        NotificationType.System, [report.OwnerUserId], ct);
                if (_email is not null && !string.IsNullOrWhiteSpace(o.Email))
                {
                    try { await _email.SendAsync(o.Email!, $"Report: {report.Name}", EmailBody(run), ct); }
                    catch (Exception ex) when (ex is not OperationCanceledException) { _logger.LogWarning(ex, "Scheduled report {Report} could not be emailed.", report.Id); }
                }
                report.MarkSent(now);
                sent++;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(ex, "Scheduled report {Report} failed.", report.Id);
                report.MarkSent(now); // try again next period rather than every minute
            }
        }
        await _store.SaveAsync(ct);
        return sent;
    }

    private static string EmailBody(ReportRunDto run)
    {
        static string E(string s) => WebUtility.HtmlEncode(s);
        var sb = new StringBuilder();
        sb.Append("<h2 style=\"font-family:sans-serif\">").Append(E(run.Name)).Append("</h2>");
        sb.Append("<p style=\"font-family:sans-serif\">").Append(run.TotalRows.ToString(CultureInfo.InvariantCulture)).Append(" row(s), run ")
          .Append(run.RanAt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)).Append(" UTC.</p>");
        sb.Append("<table style=\"border-collapse:collapse;font-family:sans-serif;font-size:13px\"><tr>");
        foreach (var c in run.Columns) sb.Append("<th style=\"border:1px solid #ccc;padding:4px;background:#f3f5f7;text-align:left\">").Append(E(Heading(c))).Append("</th>");
        sb.Append("</tr>");
        foreach (var row in run.Rows)
        {
            sb.Append("<tr>");
            foreach (var v in row) sb.Append("<td style=\"border:1px solid #ccc;padding:4px\">").Append(E(Text(v))).Append("</td>");
            sb.Append("</tr>");
        }
        sb.Append("</table>");
        if (run.Truncated) sb.Append("<p style=\"font-family:sans-serif\">Only the first ").Append(run.Shown).Append(" rows are shown. Open Report builder in EduSphere to see them all or download the report.</p>");
        return sb.ToString();
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Checks
    // ═════════════════════════════════════════════════════════════════════════

    private async Task<(CustomReport? Report, ActivityResult<T>? Error)> OpenAsync<T>(InsightActor actor, Guid id, CancellationToken ct)
    {
        if (!actor.IsStaff) return (null, ActivityResult<T>.Forbidden("Only staff can build reports."));
        var report = await _store.ReportAsync(id, ct);
        if (report is null || !CanRun(actor, report)) return (null, ActivityResult<T>.NotFound("Report not found."));
        return (report, null);
    }

    private static (ReportSourceDef? Source, ReportQuery? Query, string? Error) QueryOf(CustomReport report)
    {
        var source = ReportSources.Find(report.Source);
        if (source is null) return (null, null, "This report's source is no longer available.");
        var columns = JsonSerializer.Deserialize<List<string>>(report.ColumnsJson, Json) ?? [];
        var filters = JsonSerializer.Deserialize<List<ReportFilter>>(report.FiltersJson, Json) ?? [];
        var (query, error) = Validate(source, columns, filters, report.SortColumn, report.SortDescending, report.GroupByColumn, report.Aggregate);
        return (source, query, error);
    }

    /// <summary>Checks a report's columns, filters, sort and grouping against its source (keys come back spelled as the source spells them).</summary>
    public static (ReportQuery? Query, string? Error) Validate(ReportSourceDef source, IReadOnlyList<string>? columns, IReadOnlyList<ReportFilter>? filters,
        string? sortColumn, bool sortDescending, string? groupBy, string? aggregate)
    {
        var chosen = new List<string>();
        foreach (var key in columns ?? [])
        {
            var c = source.Column(key);
            if (c is null) return (null, $"The report has a column that \"{source.Label}\" does not offer.");
            if (!chosen.Contains(c.Key)) chosen.Add(c.Key);
        }
        if (chosen.Count == 0) return (null, "Choose at least one column.");

        var checkedFilters = new List<ReportFilter>();
        foreach (var f in filters ?? [])
        {
            if (string.IsNullOrWhiteSpace(f.Column) && string.IsNullOrWhiteSpace(f.Value)) continue; // an empty filter row
            var c = source.Column(f.Column);
            if (c is null) return (null, "Choose a column for each filter.");
            var op = (f.Op ?? "").Trim().ToLowerInvariant();
            var filter = new ReportFilter(c.Key, op, ReportOperators.NeedsValue(op) ? f.Value?.Trim() : null);
            if (ReportQueryBuilder.Check(c, filter) is { } problem) return (null, problem);
            checkedFilters.Add(filter);
        }
        if (checkedFilters.Count > MaxFilters) return (null, $"A report can have up to {MaxFilters} filters.");

        string? sort = null;
        if (!string.IsNullOrWhiteSpace(sortColumn))
        {
            sort = source.Column(sortColumn)?.Key;
            if (sort is null) return (null, "Choose a column to sort by.");
        }
        string? group = null;
        if (!string.IsNullOrWhiteSpace(groupBy))
        {
            group = source.Column(groupBy)?.Key;
            if (group is null) return (null, "Choose a column to group by.");
        }
        var agg = string.IsNullOrWhiteSpace(aggregate) ? "avg" : aggregate.Trim().ToLowerInvariant();
        if (!CustomReport.Aggregates.Contains(agg)) return (null, "Choose average, total, lowest or highest for the totals.");
        return (new ReportQuery(source.Key, chosen, checkedFilters, sort, sortDescending, group, agg), null);
    }

    private static CustomReportDto ToDto(CustomReport r, InsightActor actor, IReadOnlyDictionary<Guid, string> owners)
        => new(r.Id, r.Name, r.Description, r.Source,
            JsonSerializer.Deserialize<List<string>>(r.ColumnsJson, Json) ?? [],
            JsonSerializer.Deserialize<List<ReportFilter>>(r.FiltersJson, Json) ?? [],
            r.SortColumn, r.SortDescending, r.GroupByColumn, r.Aggregate, r.SharedRoles, r.Schedule.ToString(), r.NextSendAt, r.LastSentAt,
            r.OwnerUserId == actor.UserId, owners.TryGetValue(r.OwnerUserId, out var n) ? n : null, r.UpdatedAt ?? r.CreatedAt);
}
