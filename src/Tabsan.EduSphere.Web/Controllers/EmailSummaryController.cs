using Microsoft.AspNetCore.Mvc;

namespace Tabsan.EduSphere.Web.Controllers;

/// <summary>
/// Plan M19.6 — the "stop these emails" link in every email summary. It works without signing in because the link is
/// signed for one person; the page asks before turning the summary off (mail scanners open links, they do not click buttons).
/// </summary>
public sealed class EmailSummaryController : Controller
{
    private readonly IHttpClientFactory _http;
    private readonly IConfiguration _config;

    public EmailSummaryController(IHttpClientFactory http, IConfiguration config)
    {
        _http = http;
        _config = config;
    }

    [HttpGet("email-summary/stop")]
    public IActionResult Stop(Guid u, string? t)
    {
        Private();
        ViewData["User"] = u;
        ViewData["Token"] = t;
        ViewData["State"] = u == Guid.Empty || string.IsNullOrWhiteSpace(t) ? "invalid" : "ask";
        return View();
    }

    [HttpPost("email-summary/stop"), ValidateAntiForgeryToken]
    public async Task<IActionResult> StopConfirmed(Guid u, string? t, CancellationToken ct)
    {
        Private();
        var state = "invalid";
        if (u != Guid.Empty && !string.IsNullOrWhiteSpace(t))
        {
            var url = $"{(_config["EduApi:BaseUrl"] ?? "").TrimEnd('/')}/api/v1/email-digest/stop?u={u}&t={Uri.EscapeDataString(t)}";
            using var response = await _http.CreateClient("EduApi").PostAsync(url, null, ct);
            state = response.IsSuccessStatusCode ? "stopped" : "invalid";
        }
        ViewData["State"] = state;
        return View("Stop");
    }

    private void Private()
    {
        Response.Headers["Referrer-Policy"] = "no-referrer";
        Response.Headers["X-Robots-Tag"] = "noindex";
    }
}
