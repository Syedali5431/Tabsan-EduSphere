using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Tabsan.EduSphere.Web.Models.Portal;

namespace Tabsan.EduSphere.Web.Controllers;

/// <summary>The course catalogue (students browse open courses, enrol, or join with a code) and teachers' join codes.</summary>
public partial class PortalController
{
    private static readonly JsonSerializerOptions CatalogJson = new(JsonSerializerDefaults.Web);

    [HttpGet]
    public async Task<IActionResult> CourseCatalog(string? search, CancellationToken ct)
    {
        if (_api.GetSessionIdentity()?.IsStudent != true) return AccessDenied("The course catalogue is for students.");
        ViewData["Title"] = "Course Catalogue";
        var model = new CourseCatalogPageModel { IsConnected = _api.IsConnected(), Search = search, Message = TempData["PortalMessage"]?.ToString() };
        if (!model.IsConnected) return View(model);
        try
        {
            var path = string.IsNullOrWhiteSpace(search) ? "enrollment/catalog" : $"enrollment/catalog?search={Uri.EscapeDataString(search.Trim())}";
            var raw = await _api.SendV1Async(HttpMethod.Get, path, null, ct);
            if (raw.Ok) model.Courses = JsonSerializer.Deserialize<List<CatalogCourse>>(raw.Body, CatalogJson) ?? [];
            else model.Message ??= raw.Message ?? "The course catalogue could not be loaded.";
        }
        catch (Exception ex) { model.Message ??= ex.Message; }
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CatalogEnroll(Guid courseOfferingId, string? search, CancellationToken ct)
    {
        if (_api.GetSessionIdentity()?.IsStudent != true) return AccessDenied("The course catalogue is for students.");
        try
        {
            await _api.StudentEnrollAsync(courseOfferingId, ct);
            TempData["PortalMessage"] = "You are enrolled. If the course was full, you are on its waiting list.";
        }
        catch (Exception ex) { TempData["PortalMessage"] = ex.Message; }
        return RedirectToAction(nameof(CourseCatalog), new { search });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> JoinCourse(string? code, CancellationToken ct)
    {
        if (_api.GetSessionIdentity()?.IsStudent != true) return AccessDenied("The course catalogue is for students.");
        var raw = await _api.SendV1Async(HttpMethod.Post, "enrollment/join", new { code }, ct);
        if (raw.Ok)
        {
            using var doc = JsonDocument.Parse(raw.Body);
            var course = doc.RootElement.TryGetProperty("course", out var c) ? c.GetString() : null;
            var waitlisted = doc.RootElement.TryGetProperty("status", out var st) && st.GetString() == "Waitlisted";
            TempData["PortalMessage"] = waitlisted ? $"The course is full: you are on the waiting list for {course}." : $"You joined {course}.";
        }
        else TempData["PortalMessage"] = raw.Message ?? "The course could not be joined.";
        return RedirectToAction(nameof(CourseCatalog));
    }

    /// <summary>Turns a course's join code on (a new one) or off; back to the page the teacher was on.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetJoinCode(Guid offeringId, bool on, string? returnUrl, CancellationToken ct)
    {
        var raw = await _api.SendV1Async(on ? HttpMethod.Post : HttpMethod.Delete, $"courses/{offeringId}/join-code", null, ct);
        TempData["PortalMessage"] = raw.Ok ? (on ? "The new join code is on. Share it with your students." : "The join code is off.") : raw.Message ?? "The join code could not be changed.";
        return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl! + "#join-code") : RedirectToAction(nameof(Enrollments), new { offeringId });
    }
}
