using System.Net.Http.Headers;

namespace Tabsan.EduSphere.Web.Services;

// Pictures added in the content editor.

public partial interface IEduApiClient
{
    /// <summary>Stores a picture (the API checks its type and size); the body has its id and portal address.</summary>
    Task<ApiRaw> EditorImageUploadAsync(UploadPart file, CancellationToken ct);

    /// <summary>A stored picture, or null when it is not found.</summary>
    Task<ApiFile?> EditorImageAsync(Guid id, CancellationToken ct);
}

public partial class EduApiClient
{
    public async Task<ApiRaw> EditorImageUploadAsync(UploadPart file, CancellationToken ct)
    {
        using var response = await SendWithAutoRefreshAsync(() =>
        {
            var request = CreateRequest(HttpMethod.Post, "api/v1/editor/images");
            var part = new ByteArrayContent(file.Content);
            part.Headers.ContentType = new MediaTypeHeaderValue(string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType);
            request.Content = new MultipartFormDataContent { { part, "file", file.FileName } };
            return request;
        }, ct);
        return new ApiRaw((int)response.StatusCode, await response.Content.ReadAsStringAsync(ct));
    }

    public async Task<ApiFile?> EditorImageAsync(Guid id, CancellationToken ct)
    {
        using var response = await SendWithAutoRefreshAsync(() => CreateRequest(HttpMethod.Get, $"api/v1/editor/images/{id}"), ct);
        if (!response.IsSuccessStatusCode) return null;
        var name = response.Content.Headers.ContentDisposition?.FileNameStar ?? response.Content.Headers.ContentDisposition?.FileName?.Trim('"');
        return new ApiFile(await response.Content.ReadAsByteArrayAsync(ct), response.Content.Headers.ContentType?.MediaType ?? "application/octet-stream", name ?? "");
    }
}
