namespace Tabsan.EduSphere.Web.Services;

public partial interface IEduApiClient
{
    /// <summary>Plan M20.1: a PDF under api/v1/school-reports/, or null with the API's message.</summary>
    Task<(ApiFile? File, string? Message)> SchoolReportFileAsync(string path, CancellationToken ct);
}

public partial class EduApiClient
{
    public async Task<(ApiFile? File, string? Message)> SchoolReportFileAsync(string path, CancellationToken ct)
    {
        using var response = await SendWithAutoRefreshAsync(() => CreateRequest(HttpMethod.Get, "api/v1/school-reports/" + path), ct);
        if (!response.IsSuccessStatusCode) return (null, new ApiRaw((int)response.StatusCode, await response.Content.ReadAsStringAsync(ct)).Message ?? "The report could not be downloaded.");
        var name = response.Content.Headers.ContentDisposition?.FileNameStar ?? response.Content.Headers.ContentDisposition?.FileName?.Trim('"') ?? "report.pdf";
        return (new ApiFile(await response.Content.ReadAsByteArrayAsync(ct), "application/pdf", name), null);
    }
}
