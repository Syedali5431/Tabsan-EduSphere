using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Tabsan.EduSphere.Application.Achievements;

namespace Tabsan.EduSphere.Web.Controllers;

/// <summary>
/// Pages anyone can open without signing in, because their private code is the permission: a badge's or certificate's
/// verification (/verify/&lt;code&gt;) and a portfolio shared by link (/shared-portfolio/&lt;code&gt;). The API decides
/// what the code shows.
/// </summary>
public sealed partial class CredentialsController : Controller
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly IHttpClientFactory _http;
    private readonly IConfiguration _config;

    public CredentialsController(IHttpClientFactory http, IConfiguration config)
    {
        _http = http;
        _config = config;
    }

    private string Api(string path) => $"{(_config["EduApi:BaseUrl"] ?? "").TrimEnd('/')}/api/v1/achievements/{path}";

    private void Private()
    {
        Response.Headers["Referrer-Policy"] = "no-referrer";
        Response.Headers["X-Robots-Tag"] = "noindex";
    }

    [HttpGet("verify/{code}")]
    public async Task<IActionResult> Verify(string code, CancellationToken ct)
    {
        Private();
        if (!Code().IsMatch(code)) return View(model: (BadgeVerificationDto?)null);
        using var response = await _http.CreateClient("EduApi").GetAsync(Api($"verify/{code}"), ct);
        var model = response.IsSuccessStatusCode ? JsonSerializer.Deserialize<BadgeVerificationDto>(await response.Content.ReadAsStringAsync(ct), Json) : null;
        ViewData["Code"] = code;
        if (model is null) Response.StatusCode = (int)HttpStatusCode.NotFound;
        return View(model);
    }

    [HttpGet("verify/{code}/certificate")]
    public async Task<IActionResult> Certificate(string code, CancellationToken ct)
    {
        Private();
        if (!Code().IsMatch(code)) return NotFound();
        using var response = await _http.CreateClient("EduApi").GetAsync(Api($"verify/{code}/certificate"), ct);
        if (!response.IsSuccessStatusCode) return NotFound();
        var name = response.Content.Headers.ContentDisposition?.FileNameStar ?? response.Content.Headers.ContentDisposition?.FileName?.Trim('"') ?? "certificate.pdf";
        return File(await response.Content.ReadAsByteArrayAsync(ct), "application/pdf", name);
    }

    [HttpGet("shared-portfolio/{code}")]
    public async Task<IActionResult> Portfolio(string code, CancellationToken ct)
    {
        Private();
        if (!Code().IsMatch(code)) return View(model: (PortfolioDto?)null);
        using var response = await _http.CreateClient("EduApi").GetAsync(Api($"shared/{code}"), ct);
        var model = response.IsSuccessStatusCode ? JsonSerializer.Deserialize<PortfolioDto>(await response.Content.ReadAsStringAsync(ct), Json) : null;
        if (model is null) Response.StatusCode = (int)HttpStatusCode.NotFound;
        return View(model);
    }

    [GeneratedRegex("^[a-z0-9]{16}$")]
    private static partial Regex Code();
}
