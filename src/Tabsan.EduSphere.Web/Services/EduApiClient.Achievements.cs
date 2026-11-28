using System.Text.Json;

namespace Tabsan.EduSphere.Web.Services;

// Badges, course certificates and portfolios.

public partial interface IEduApiClient
{
    /// <summary>JSON call under api/v1/achievements/ (null body = none).</summary>
    Task<ApiRaw> AchievementsSendAsync(HttpMethod method, string path, object? body, CancellationToken ct);

    /// <summary>A certificate (PDF) under api/v1/achievements/, or null with the API's message.</summary>
    Task<(ApiFile? File, string? Message)> AchievementsFileAsync(string path, CancellationToken ct);
}

public partial class EduApiClient
{
    public async Task<ApiRaw> AchievementsSendAsync(HttpMethod method, string path, object? body, CancellationToken ct)
    {
        var json = body is null ? null : JsonSerializer.Serialize(body, CamelCase);
        using var response = await SendWithAutoRefreshAsync(() =>
        {
            var request = CreateRequest(method, "api/v1/achievements/" + path.TrimStart('/'));
            if (json is not null) request.Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
            return request;
        }, ct);
        return new ApiRaw((int)response.StatusCode, await response.Content.ReadAsStringAsync(ct));
    }

    public async Task<(ApiFile? File, string? Message)> AchievementsFileAsync(string path, CancellationToken ct)
    {
        using var response = await SendWithAutoRefreshAsync(() => CreateRequest(HttpMethod.Get, "api/v1/achievements/" + path.TrimStart('/')), ct);
        if (!response.IsSuccessStatusCode) return (null, new ApiRaw((int)response.StatusCode, await response.Content.ReadAsStringAsync(ct)).Message ?? "The certificate could not be made.");
        var name = response.Content.Headers.ContentDisposition?.FileNameStar ?? response.Content.Headers.ContentDisposition?.FileName?.Trim('"') ?? "certificate.pdf";
        return (new ApiFile(await response.Content.ReadAsByteArrayAsync(ct), "application/pdf", name), null);
    }
}
