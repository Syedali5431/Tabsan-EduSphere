using System.Text.Json;

namespace Tabsan.EduSphere.Web.Services;

// Students at risk (api/v1/at-risk) and the report builder (api/v1/report-builder).

public partial interface IEduApiClient
{
    /// <summary>JSON call under api/v1/ (null body = none).</summary>
    Task<ApiRaw> SendV1Async(HttpMethod method, string path, object? body, CancellationToken ct);

    /// <summary>JSON call under api/v1/ for students at risk and the report builder (null body = none).</summary>
    Task<ApiRaw> InsightsSendAsync(HttpMethod method, string path, object? body, CancellationToken ct);

    /// <summary>A report file under api/v1/report-builder/, or null with the API's message.</summary>
    Task<(ApiFile? File, string? Message)> InsightsFileAsync(HttpMethod method, string path, object? body, CancellationToken ct);
}

public partial class EduApiClient
{
    public Task<ApiRaw> InsightsSendAsync(HttpMethod method, string path, object? body, CancellationToken ct) => SendV1Async(method, path, body, ct);

    public async Task<ApiRaw> SendV1Async(HttpMethod method, string path, object? body, CancellationToken ct)
    {
        var json = body is null ? null : JsonSerializer.Serialize(body, CamelCase);
        using var response = await SendWithAutoRefreshAsync(() =>
        {
            var request = CreateRequest(method, "api/v1/" + path.TrimStart('/'));
            if (json is not null) request.Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
            return request;
        }, ct);
        return new ApiRaw((int)response.StatusCode, await response.Content.ReadAsStringAsync(ct));
    }

    public async Task<(ApiFile? File, string? Message)> InsightsFileAsync(HttpMethod method, string path, object? body, CancellationToken ct)
    {
        var json = body is null ? null : JsonSerializer.Serialize(body, CamelCase);
        using var response = await SendWithAutoRefreshAsync(() =>
        {
            var request = CreateRequest(method, "api/v1/report-builder/" + path.TrimStart('/'));
            if (json is not null) request.Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
            return request;
        }, ct);
        if (!response.IsSuccessStatusCode) return (null, new ApiRaw((int)response.StatusCode, await response.Content.ReadAsStringAsync(ct)).Message ?? "The report could not be downloaded.");
        var name = response.Content.Headers.ContentDisposition?.FileNameStar ?? response.Content.Headers.ContentDisposition?.FileName?.Trim('"') ?? "report.csv";
        var type = response.Content.Headers.ContentType?.ToString() ?? "application/octet-stream";
        return (new ApiFile(await response.Content.ReadAsByteArrayAsync(ct), type, name), null);
    }
}
