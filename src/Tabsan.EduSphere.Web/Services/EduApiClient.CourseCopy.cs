using System.Text.Json;

namespace Tabsan.EduSphere.Web.Services;

// Course copy and course templates.

public partial interface IEduApiClient
{
    /// <summary>JSON call under api/v1/course-copy/ (null body = none).</summary>
    Task<ApiRaw> CourseCopySendAsync(HttpMethod method, string path, object? body, CancellationToken ct);
}

public partial class EduApiClient
{
    public async Task<ApiRaw> CourseCopySendAsync(HttpMethod method, string path, object? body, CancellationToken ct)
    {
        var json = body is null ? null : JsonSerializer.Serialize(body, CamelCase);
        using var response = await SendWithAutoRefreshAsync(() =>
        {
            var request = CreateRequest(method, "api/v1/course-copy/" + path.TrimStart('/'));
            if (json is not null) request.Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
            return request;
        }, ct);
        return new ApiRaw((int)response.StatusCode, await response.Content.ReadAsStringAsync(ct));
    }
}

// Course import and export (Common Cartridge, Moodle backups, QTI).

public partial interface IEduApiClient
{
    /// <summary>The course as a Common Cartridge package, or null with the API's message.</summary>
    Task<(ApiFile? File, string? Message)> CourseExportAsync(Guid offeringId, CancellationToken ct);

    /// <summary>Sends a course file to import; the body has what was brought in.</summary>
    Task<ApiRaw> CourseImportAsync(Guid offeringId, UploadPart file, CancellationToken ct);
}

public partial class EduApiClient
{
    public async Task<(ApiFile? File, string? Message)> CourseExportAsync(Guid offeringId, CancellationToken ct)
    {
        using var response = await SendWithAutoRefreshAsync(() => CreateRequest(HttpMethod.Get, $"api/v1/course-copy/offerings/{offeringId}/export"), ct);
        if (!response.IsSuccessStatusCode) return (null, new ApiRaw((int)response.StatusCode, await response.Content.ReadAsStringAsync(ct)).Message ?? "The course could not be exported.");
        var name = response.Content.Headers.ContentDisposition?.FileNameStar ?? response.Content.Headers.ContentDisposition?.FileName?.Trim('"') ?? "course.imscc";
        return (new ApiFile(await response.Content.ReadAsByteArrayAsync(ct), "application/zip", name), null);
    }

    public async Task<ApiRaw> CourseImportAsync(Guid offeringId, UploadPart file, CancellationToken ct)
    {
        using var response = await SendWithAutoRefreshAsync(() =>
        {
            var request = CreateRequest(HttpMethod.Post, $"api/v1/course-copy/offerings/{offeringId}/import");
            var part = new ByteArrayContent(file.Content);
            part.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/octet-stream");
            request.Content = new MultipartFormDataContent { { part, "file", file.FileName } };
            return request;
        }, ct);
        return new ApiRaw((int)response.StatusCode, await response.Content.ReadAsStringAsync(ct));
    }
}
