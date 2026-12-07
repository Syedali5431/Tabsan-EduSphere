using System.Text.Json;

namespace Tabsan.EduSphere.Web.Services;

// Microsoft Teams link: attendance from Teams classes and the saved Teams chat.

public partial interface IEduApiClient
{
    /// <summary>JSON call under api/v1/teams/ (null body = none).</summary>
    Task<ApiRaw> TeamsSendAsync(HttpMethod method, string path, object? body, CancellationToken ct);

    /// <summary>Uploads a Teams attendance file for a class.</summary>
    Task<ApiRaw> TeamsAttendanceFileAsync(Guid sessionId, UploadPart file, CancellationToken ct);
}

public partial class EduApiClient
{
    public async Task<ApiRaw> TeamsSendAsync(HttpMethod method, string path, object? body, CancellationToken ct)
    {
        var json = body is null ? null : JsonSerializer.Serialize(body, CamelCase);
        using var response = await SendWithAutoRefreshAsync(() =>
        {
            var request = CreateRequest(method, "api/v1/teams/" + path.TrimStart('/'));
            if (json is not null) request.Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
            return request;
        }, ct);
        return new ApiRaw((int)response.StatusCode, await response.Content.ReadAsStringAsync(ct));
    }

    public async Task<ApiRaw> TeamsAttendanceFileAsync(Guid sessionId, UploadPart file, CancellationToken ct)
    {
        using var response = await SendWithAutoRefreshAsync(() =>
        {
            var request = CreateRequest(HttpMethod.Post, $"api/v1/teams/sessions/{sessionId}/attendance-file");
            var part = new ByteArrayContent(file.Content);
            part.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/octet-stream");
            request.Content = new MultipartFormDataContent { { part, "file", file.FileName } };
            return request;
        }, ct);
        return new ApiRaw((int)response.StatusCode, await response.Content.ReadAsStringAsync(ct));
    }
}
