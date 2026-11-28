using System.Net;
using Tabsan.EduSphere.Web.Localization;

namespace Tabsan.EduSphere.Web.Services;

/// <summary>The API answered 429: this user (or token) made too many requests in the last minute.</summary>
public sealed class ApiRateLimitedException() : InvalidOperationException("Too many requests. Please wait a moment and try again.");

/// <summary>
/// Turns <see cref="ApiRateLimitedException"/> into a 429 answer the person can act on — a short page (or JSON for
/// scripts) asking them to wait — instead of the error page. Found on 2026-11-29: a user hitting the API's per-minute limit
/// (two devices busy at once) got a server error on the next portal page.
/// </summary>
public static class ApiRateLimitedResponse
{
    public const int RetryAfterSeconds = 30;

    public static IApplicationBuilder UseApiRateLimitedResponse(this IApplicationBuilder app) => app.Use(async (context, next) =>
    {
        try
        {
            await next();
        }
        catch (ApiRateLimitedException) when (!context.Response.HasStarted)
        {
            var text = context.RequestServices.GetService<IPortalText>();
            var message = text?.Text("Too many requests. Please wait a moment and try again.") ?? "Too many requests. Please wait a moment and try again.";
            context.Response.Clear();
            context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
            context.Response.Headers.RetryAfter = RetryAfterSeconds.ToString();
            var accept = context.Request.Headers.Accept.ToString();
            if (accept.Contains("application/json", StringComparison.OrdinalIgnoreCase) || context.Request.Headers.XRequestedWith == "XMLHttpRequest")
            {
                await context.Response.WriteAsJsonAsync(new { message });
                return;
            }
            var again = text?.Text("Try again") ?? "Try again";
            var href = WebUtility.HtmlEncode(context.Request.Path + context.Request.QueryString);
            context.Response.ContentType = "text/html; charset=utf-8";
            await context.Response.WriteAsync($$"""
                <!doctype html><html><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
                <title>{{WebUtility.HtmlEncode(message)}}</title>
                <style>body{font-family:system-ui,sans-serif;background:#f1f5f9;color:#1f2937;display:grid;place-items:center;min-height:100vh;margin:0}main{background:#fff;border-radius:12px;padding:32px;max-width:420px;box-shadow:0 2px 12px rgba(0,0,0,.08)}a{color:#0d6efd}</style>
                </head><body><main role="alert"><p>{{WebUtility.HtmlEncode(message)}}</p><p><a href="{{href}}">{{WebUtility.HtmlEncode(again)}}</a></p></main></body></html>
                """);
        }
    });
}
