using Tabsan.EduSphere.Domain.Insights;

namespace Tabsan.EduSphere.Application.Insights;

public enum ReportColumnType
{
    Text,
    Number,
    Date,
    YesNo
}

/// <summary>A column a report source offers. <see cref="Key"/> is the name of the row's property.</summary>
public sealed record ReportColumnDef(string Key, string Label, ReportColumnType Type);

/// <summary>What a report can be about, and its columns.</summary>
public sealed record ReportSourceDef(string Key, string Label, string Description, IReadOnlyList<ReportColumnDef> Columns, IReadOnlyList<string> DefaultColumns)
{
    public ReportColumnDef? Column(string? key) => Columns.FirstOrDefault(c => string.Equals(c.Key, key, StringComparison.OrdinalIgnoreCase));
}

/// <summary>A filter: a column, an operator (see <see cref="ReportOperators"/>) and a value.</summary>
public sealed record ReportFilter(string Column, string Op, string? Value);

/// <summary>A report's query, checked against its source (column keys as the source spells them).</summary>
public sealed record ReportQuery(
    string Source,
    IReadOnlyList<string> Columns,
    IReadOnlyList<ReportFilter> Filters,
    string? SortColumn,
    bool SortDescending,
    string? GroupBy,
    string Aggregate);

/// <summary>Rows a store read for a report (every column of the source, by key), how many matched, and whether there were more.</summary>
public sealed record ReportRows(IReadOnlyList<IReadOnlyDictionary<string, object?>> Rows, int Total, bool Truncated);

public sealed record ReportColumnHeadDto(string Key, string Label, string Type, string? Aggregate = null, string? Of = null);

/// <summary>A report's results. Grouped reports have a row per group with its count and totals.</summary>
public sealed record ReportRunDto(
    string Name,
    string Source,
    IReadOnlyList<ReportColumnHeadDto> Columns,
    IReadOnlyList<IReadOnlyList<object?>> Rows,
    int TotalRows,
    int Shown,
    bool Truncated,
    bool Grouped,
    DateTime RanAt);

public sealed record CustomReportDto(
    Guid Id,
    string Name,
    string? Description,
    string Source,
    IReadOnlyList<string> Columns,
    IReadOnlyList<ReportFilter> Filters,
    string? SortColumn,
    bool SortDescending,
    string? GroupBy,
    string Aggregate,
    IReadOnlyList<string> SharedWithRoles,
    string Schedule,
    DateTime? NextSendAt,
    DateTime? LastSentAt,
    bool IsOwner,
    string? OwnerName,
    DateTime? UpdatedAt);

public sealed record SaveCustomReportRequest(
    string? Name,
    string? Description,
    string? Source,
    IReadOnlyList<string>? Columns,
    IReadOnlyList<ReportFilter>? Filters,
    string? SortColumn,
    bool SortDescending,
    string? GroupBy,
    string? Aggregate,
    IReadOnlyList<string>? SharedWithRoles,
    string? Schedule);

public sealed record RunReportRequest(
    string? Source,
    IReadOnlyList<string>? Columns,
    IReadOnlyList<ReportFilter>? Filters,
    string? SortColumn,
    bool SortDescending,
    string? GroupBy,
    string? Aggregate,
    string? Name = null);

/// <summary>A report file to download.</summary>
public sealed record ReportFile(byte[] Content, string ContentType, string FileName);

/// <summary>Reads report rows (only what the actor may see) and keeps saved reports (Infrastructure: the database).</summary>
public interface IReportBuilderStore
{
    /// <summary>The source's rows the actor may see, filtered and sorted, at most <paramref name="limit"/>.</summary>
    Task<ReportRows> RowsAsync(InsightActor actor, ReportSourceDef source, ReportQuery query, int limit, DateTime now, CancellationToken ct = default);

    /// <summary>Reports the actor owns, and reports shared with their role (in their school).</summary>
    Task<IReadOnlyList<CustomReport>> ReportsForAsync(InsightActor actor, CancellationToken ct = default);

    /// <summary>A saved report (tracked).</summary>
    Task<CustomReport?> ReportAsync(Guid id, CancellationToken ct = default);

    /// <summary>Scheduled reports whose time has come (tracked).</summary>
    Task<IReadOnlyList<CustomReport>> DueAsync(DateTime now, int max, CancellationToken ct = default);

    /// <summary>A user's role, school and email (for running and sending their scheduled reports).</summary>
    Task<(string Role, Guid? TenantId, string? Email, bool Active)?> UserAsync(Guid userId, CancellationToken ct = default);

    Task<IReadOnlyDictionary<Guid, string>> NamesAsync(IReadOnlyCollection<Guid> userIds, CancellationToken ct = default);

    void Add(CustomReport report);
    void Remove(CustomReport report);
    Task SaveAsync(CancellationToken ct = default);
}

/// <summary>Writes report files (Infrastructure: CSV, Excel and PDF).</summary>
public interface IReportFileWriter
{
    byte[] Csv(IReadOnlyList<string> headers, IEnumerable<IReadOnlyList<string>> rows);
    byte[] Excel(string title, IReadOnlyList<string> headers, IReadOnlyList<IReadOnlyList<object?>> rows);
    byte[] Pdf(string title, IReadOnlyList<string> headers, IReadOnlyList<IReadOnlyList<string>> rows);
}
