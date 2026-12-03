using System.Text.Json;
using Tabsan.EduSphere.Application.Interfaces;

namespace Tabsan.EduSphere.Web.Services;

/// <summary>
/// Asks the API whether it has a valid licence, for the sign-in page and the banner on every page. The answer is kept for a few
/// seconds only, so the banner is there right after a licence expires and gone right after a new one is uploaded.
/// </summary>
public sealed class LicenseNoticeClient(IHttpClientFactory http, IConfiguration configuration, TimeProvider? clock = null)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly TimeProvider _clock = clock ?? TimeProvider.System;
    private (DateTimeOffset At, LicenseNotice? Notice)? _last;

    /// <summary>What is wrong with the licence, or null when nothing is (or the API did not answer: other messages say so).</summary>
    /// <param name="fresh">Do not use the last answer (somebody is signing in).</param>
    public async Task<LicenseNotice?> ProblemAsync(bool fresh = false, CancellationToken ct = default)
    {
        var now = _clock.GetUtcNow();
        if (!fresh && _last is { } last && now - last.At < TimeSpan.FromSeconds(last.Notice is null ? 20 : 3)) return last.Notice;
        LicenseNotice? notice = null;
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(4));
            using var response = await http.CreateClient("EduApi").GetAsync($"{configuration["EduApi:BaseUrl"]?.TrimEnd('/')}/api/v1/license/notice", timeout.Token);
            if (response.IsSuccessStatusCode) notice = JsonSerializer.Deserialize<LicenseNotice>(await response.Content.ReadAsStringAsync(timeout.Token), Json);
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException or InvalidOperationException) { ct.ThrowIfCancellationRequested(); }
        if (notice is { Status: null or "" or LicenseNotice.Active }) notice = null;
        _last = (now, notice);
        return notice;
    }
}
