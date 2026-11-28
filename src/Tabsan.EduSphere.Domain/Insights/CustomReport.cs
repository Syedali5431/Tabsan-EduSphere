using Tabsan.EduSphere.Domain.Common;

namespace Tabsan.EduSphere.Domain.Insights;

/// <summary>How often a saved report is sent to the people who get it.</summary>
public enum ReportSchedule
{
    None = 0,
    Daily = 1,
    Weekly = 2,
    Monthly = 3
}

/// <summary>
/// A report someone built: a source (students, enrolments, attendance, work, quizzes, results, courses or students at risk),
/// the columns to show, filters, a sort, an optional grouping with totals, who else may run it, and an optional schedule.
/// Whoever runs it only sees the data they are allowed to see.
/// </summary>
public class CustomReport : BaseEntity
{
    public const int MaxNameLength = 120;
    public const int MaxDescriptionLength = 500;
    public static readonly string[] ShareableRoles = ["SuperAdmin", "Admin", "Faculty"];
    public static readonly string[] Aggregates = ["avg", "sum", "min", "max"];

    public Guid? TenantId { get; private set; }
    public Guid OwnerUserId { get; private set; }
    public string Name { get; private set; } = default!;
    public string? Description { get; private set; }
    public string Source { get; private set; } = default!;
    /// <summary>The column keys to show, as a JSON array.</summary>
    public string ColumnsJson { get; private set; } = "[]";
    /// <summary>The filters, as a JSON array of { column, op, value }.</summary>
    public string FiltersJson { get; private set; } = "[]";
    public string? SortColumn { get; private set; }
    public bool SortDescending { get; private set; }
    public string? GroupByColumn { get; private set; }
    public string Aggregate { get; private set; } = "avg";
    /// <summary>Roles (besides the owner) who may run the report, comma separated.</summary>
    public string SharedWithRoles { get; private set; } = "";
    public ReportSchedule Schedule { get; private set; }
    public DateTime? NextSendAt { get; private set; }
    public DateTime? LastSentAt { get; private set; }

    private CustomReport() { }

    public CustomReport(Guid? tenantId, Guid ownerUserId, string name, string source)
    {
        TenantId = tenantId;
        OwnerUserId = ownerUserId;
        Source = string.IsNullOrWhiteSpace(source) ? throw new ArgumentException("Choose what the report is about.", nameof(source)) : source.Trim();
        Rename(name, null);
    }

    public void Rename(string? name, string? description)
    {
        var n = (name ?? "").Trim();
        if (n.Length == 0 || n.Length > MaxNameLength) throw new ArgumentException($"Give the report a name (up to {MaxNameLength} characters).", nameof(name));
        var d = (description ?? "").Trim();
        if (d.Length > MaxDescriptionLength) throw new ArgumentException($"Keep the description to {MaxDescriptionLength} characters.", nameof(description));
        Name = n;
        Description = d.Length == 0 ? null : d;
        Touch();
    }

    public void Define(string columnsJson, string filtersJson, string? sortColumn, bool sortDescending, string? groupByColumn, string? aggregate)
    {
        if (columnsJson.Length > 2000 || filtersJson.Length > 4000) throw new ArgumentException("The report has too many columns or filters.");
        var agg = (aggregate ?? "avg").Trim().ToLowerInvariant();
        if (!Aggregates.Contains(agg)) throw new ArgumentException("Choose average, total, lowest or highest for the totals.", nameof(aggregate));
        ColumnsJson = columnsJson;
        FiltersJson = filtersJson;
        SortColumn = string.IsNullOrWhiteSpace(sortColumn) ? null : sortColumn.Trim();
        SortDescending = sortDescending;
        GroupByColumn = string.IsNullOrWhiteSpace(groupByColumn) ? null : groupByColumn.Trim();
        Aggregate = agg;
        Touch();
    }

    public void Share(IEnumerable<string>? roles)
    {
        var chosen = (roles ?? []).Select(r => r.Trim()).Where(r => r.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var unknown = chosen.FirstOrDefault(r => !ShareableRoles.Contains(r, StringComparer.OrdinalIgnoreCase));
        if (unknown is not null) throw new ArgumentException("Reports can be shared with super admins, admins and teachers.", nameof(roles));
        SharedWithRoles = string.Join(",", ShareableRoles.Where(r => chosen.Contains(r, StringComparer.OrdinalIgnoreCase)));
        Touch();
    }

    public IReadOnlyList<string> SharedRoles => SharedWithRoles.Split(',', StringSplitOptions.RemoveEmptyEntries);

    public bool IsSharedWith(string role) => SharedRoles.Contains(role, StringComparer.OrdinalIgnoreCase);

    public void SetSchedule(ReportSchedule schedule, DateTime now)
    {
        if (!Enum.IsDefined(schedule)) throw new ArgumentException("Choose how often to send the report.", nameof(schedule));
        Schedule = schedule;
        NextSendAt = schedule == ReportSchedule.None ? null : Next(schedule, now);
        Touch();
    }

    /// <summary>The report was sent: the next time is one period on (and never in the past).</summary>
    public void MarkSent(DateTime now)
    {
        LastSentAt = now;
        if (Schedule != ReportSchedule.None)
        {
            var next = NextSendAt ?? now;
            while (next <= now) next = Next(Schedule, next);
            NextSendAt = next;
        }
        Touch();
    }

    private static DateTime Next(ReportSchedule schedule, DateTime from) => schedule switch
    {
        ReportSchedule.Daily => from.AddDays(1),
        ReportSchedule.Weekly => from.AddDays(7),
        ReportSchedule.Monthly => from.AddMonths(1),
        _ => from
    };
}
