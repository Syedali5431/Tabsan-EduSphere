using System.Text.Json;

namespace Tabsan.EduSphere.Web.Services;

// Course activities: wikis, glossaries, databases and branching lessons.

public partial interface IEduApiClient
{
    /// <summary>JSON call under api/v1/activities/ (null body = none).</summary>
    Task<ApiRaw> ActivitiesSendAsync(HttpMethod method, string path, object? body, CancellationToken ct);

    /// <summary>JSON call under api/v1/videos/ (captions and in-video questions).</summary>
    Task<ApiRaw> VideosSendAsync(HttpMethod method, string path, object? body, CancellationToken ct);

    /// <summary>Sends a caption file (.vtt or .srt) for a video.</summary>
    Task<ApiRaw> VideoCaptionUploadAsync(Guid videoId, UploadPart file, string? language, string? label, bool isDefault, CancellationToken ct);

    /// <summary>A caption track's WebVTT text, or null.</summary>
    Task<string?> VideoCaptionAsync(Guid captionId, CancellationToken ct);
}

public partial class EduApiClient
{
    public async Task<ApiRaw> ActivitiesSendAsync(HttpMethod method, string path, object? body, CancellationToken ct)
    {
        var json = body is null ? null : JsonSerializer.Serialize(body, CamelCase);
        using var response = await SendWithAutoRefreshAsync(() =>
        {
            var request = CreateRequest(method, "api/v1/activities/" + path.TrimStart('/'));
            if (json is not null) request.Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
            return request;
        }, ct);
        return new ApiRaw((int)response.StatusCode, await response.Content.ReadAsStringAsync(ct));
    }

    public async Task<ApiRaw> VideosSendAsync(HttpMethod method, string path, object? body, CancellationToken ct)
    {
        var json = body is null ? null : JsonSerializer.Serialize(body, CamelCase);
        using var response = await SendWithAutoRefreshAsync(() =>
        {
            var request = CreateRequest(method, "api/v1/videos/" + path.TrimStart('/'));
            if (json is not null) request.Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
            return request;
        }, ct);
        return new ApiRaw((int)response.StatusCode, await response.Content.ReadAsStringAsync(ct));
    }

    public async Task<ApiRaw> VideoCaptionUploadAsync(Guid videoId, UploadPart file, string? language, string? label, bool isDefault, CancellationToken ct)
    {
        using var response = await SendWithAutoRefreshAsync(() =>
        {
            var request = CreateRequest(HttpMethod.Post, $"api/v1/videos/{videoId}/captions");
            var part = new ByteArrayContent(file.Content);
            part.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("text/plain");
            request.Content = new MultipartFormDataContent
            {
                { part, "file", file.FileName }, { new StringContent(language ?? ""), "language" }, { new StringContent(label ?? ""), "label" },
                { new StringContent(isDefault ? "true" : "false"), "isDefault" }
            };
            return request;
        }, ct);
        return new ApiRaw((int)response.StatusCode, await response.Content.ReadAsStringAsync(ct));
    }

    public async Task<string?> VideoCaptionAsync(Guid captionId, CancellationToken ct)
    {
        using var response = await SendWithAutoRefreshAsync(() => CreateRequest(HttpMethod.Get, $"api/v1/videos/captions/{captionId}.vtt"), ct);
        return response.IsSuccessStatusCode ? await response.Content.ReadAsStringAsync(ct) : null;
    }
}
