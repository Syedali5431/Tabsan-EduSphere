using Microsoft.AspNetCore.Mvc;
using QRCoder;
using Tabsan.EduSphere.Application.Auth;
using Tabsan.EduSphere.Web.Models.Portal;

namespace Tabsan.EduSphere.Web.Controllers;

/// <summary>
/// Plan M19.14 — Sign-in Cards: a teacher (their courses) or admin (their departments) prints cards with a QR code for young
/// students, opens signing in with them for a lesson, and gives a code for right now to a student who forgot their password.
/// The pages that show codes are never kept by the browser.
/// </summary>
public partial class PortalController
{
    [HttpGet]
    public async Task<IActionResult> SignInCards(Guid? id, CancellationToken ct)
    {
        ViewData["Title"] = "Sign-in Cards";
        var model = new SignInCardsPageModel { IsConnected = _api.IsConnected(), Message = TempData["PortalMessage"]?.ToString() };
        if (!model.IsConnected) return View(model);
        if (_api.GetSessionIdentity() is not ({ IsAdmin: true } or { IsSuperAdmin: true } or { IsFaculty: true })) return RedirectToAction(nameof(Dashboard));
        try
        {
            if (id is { } course)
            {
                var raw = await _api.SendV1Async(HttpMethod.Get, $"sign-in-cards/{course}", null, ct);
                model.Course = raw.Ok ? ReadJson<CardCourseDetailDto>(raw.Body) : null;
                if (model.Course is null) model.Message ??= raw.Message ?? "The course could not be loaded.";
            }
            if (model.Course is null)
            {
                var raw = await _api.SendV1Async(HttpMethod.Get, "sign-in-cards", null, ct);
                if (raw.Ok) model.Courses = ReadJson<List<CardCourseDto>>(raw.Body) ?? [];
                else model.Message ??= raw.Message ?? "The courses could not be loaded.";
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException) { model.Message ??= ex.Message; }
        return View(model);
    }

    private IActionResult CardsDone(Guid id, string message)
    {
        TempData["PortalMessage"] = message;
        return RedirectToAction(nameof(SignInCards), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> OpenCardSignIn(Guid id, int minutes, CancellationToken ct)
    {
        var raw = await _api.SendV1Async(HttpMethod.Post, $"sign-in-cards/{id}/open", new OpenCardSignInRequest(minutes), ct);
        return CardsDone(id, raw.Ok ? minutes == 0 ? "Signing in with cards is closed." : "The students can sign in with their cards now." : raw.Message ?? "That could not be saved.");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> StopSignInCard(Guid id, Guid studentProfileId, CancellationToken ct)
    {
        var raw = await _api.SendV1Async(HttpMethod.Delete, $"sign-in-cards/{id}/students/{studentProfileId}", null, ct);
        return CardsDone(id, raw.Ok ? "The card does not work any more." : raw.Message ?? "That could not be saved.");
    }

    /// <summary>The cards to print, straight from the answer: the codes are not kept anywhere.</summary>
    [HttpPost, ValidateAntiForgeryToken, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> MakeSignInCards(Guid id, List<Guid>? studentProfileIds, int days, bool anyTime, CancellationToken ct)
    {
        var raw = await _api.SendV1Async(HttpMethod.Post, $"sign-in-cards/{id}", new MakeCardsRequest(studentProfileIds ?? [], days, anyTime), ct);
        return raw.Ok && ReadJson<MadeCardsDto>(raw.Body) is { } made ? PrintCards(id, made.Course, made.Cards, made.Skipped, now: false) : CardsDone(id, raw.Message ?? "The cards could not be made.");
    }

    [HttpPost, ValidateAntiForgeryToken, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> SignInCodeNow(Guid id, Guid studentProfileId, CancellationToken ct)
    {
        var raw = await _api.SendV1Async(HttpMethod.Post, $"sign-in-cards/{id}/students/{studentProfileId}/now", null, ct);
        return raw.Ok && ReadJson<MadeCardDto>(raw.Body) is { } made ? PrintCards(id, "", [made], 0, now: true) : CardsDone(id, raw.Message ?? "The code could not be made.");
    }

    private IActionResult PrintCards(Guid offeringId, string course, IEnumerable<MadeCardDto> cards, int skipped, bool now)
    {
        // The code is after #: browsers do not send it to any server when the address is opened.
        var address = Helpers.SsoPublicUrls.Build(Request, HttpContext.RequestServices.GetRequiredService<IConfiguration>(), "/Login/Card");
        ViewData["Title"] = "Sign-in Cards";
        return View("PrintSignInCards", new PrintSignInCardsPageModel
        {
            Course = course, Address = address, Skipped = skipped, Now = now, OfferingId = offeringId,
            Cards = cards.Select(c => (c, QrSvg($"{address}#{c.Code}"))).ToList()
        });
    }

    private static string QrSvg(string text)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(text, QRCodeGenerator.ECCLevel.M);
        // Drawn as one path of squares (QRCoder's SVG writer is not in its .NET build); the matrix has the white border.
        var rows = data.ModuleMatrix;
        var path = new System.Text.StringBuilder();
        for (var y = 0; y < rows.Count; y++)
            for (var x = 0; x < rows[y].Count; x++)
                if (rows[y][x]) path.Append($"M{x} {y}h1v1h-1z");
        return $"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 {rows.Count} {rows.Count}\" shape-rendering=\"crispEdges\"><rect width=\"100%\" height=\"100%\" fill=\"#fff\"/><path d=\"{path}\" fill=\"#000\"/></svg>";
    }
}
