using System.Text;
using Microsoft.AspNetCore.Mvc;
using Tabsan.EduSphere.Application.Lms;
using Tabsan.EduSphere.Web.Models.Portal;

namespace Tabsan.EduSphere.Web.Controllers;

/// <summary>Plan M19.13 — My Notebook: a student's private notes, also from a panel on the pages of their courses (notebook.js).</summary>
public partial class PortalController
{
    private static string NotebookQuery(Guid? offeringId, string? page, string? search)
    {
        var q = new List<string>();
        if (offeringId is { } o) q.Add($"offeringId={o}");
        if (!string.IsNullOrWhiteSpace(page)) q.Add("page=" + Uri.EscapeDataString(page));
        if (!string.IsNullOrWhiteSpace(search)) q.Add("search=" + Uri.EscapeDataString(search.Trim()));
        return q.Count == 0 ? "notebook" : "notebook?" + string.Join('&', q);
    }

    [HttpGet]
    public async Task<IActionResult> Notebook(Guid? offeringId, string? search, Guid? note, CancellationToken ct)
    {
        ViewData["Title"] = "My Notebook";
        var model = new NotebookPageModel { IsConnected = _api.IsConnected(), Message = TempData["PortalMessage"]?.ToString(), OfferingId = offeringId, Search = search, NoteId = note };
        if (!model.IsConnected) return View(model);
        if (_api.GetSessionIdentity() is not { IsStudent: true }) return RedirectToAction(nameof(Dashboard));
        var raw = await _api.SendV1Async(HttpMethod.Get, NotebookQuery(offeringId, null, search), null, ct);
        if (raw.Ok) model.Notebook = ReadJson<NotebookDto>(raw.Body);
        else model.Message ??= raw.Message ?? "Your notes could not be loaded.";
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveNote(Guid? id, Guid? courseOfferingId, string? title, string? body, bool isPinned, DateTime? lastSeen, string? pageTitle, string? pagePath, bool pane, Guid? filter, CancellationToken ct)
    {
        var raw = await _api.SendV1Async(id is null ? HttpMethod.Post : HttpMethod.Put, id is null ? "notebook" : $"notebook/{id}",
            new SaveNoteRequest(courseOfferingId, title, body, pageTitle, pagePath, isPinned, lastSeen), ct);
        if (pane) return raw.Ok ? await NotebookPane(courseOfferingId, pagePath, pageTitle, ct) : NotebookError(raw);
        TempData["PortalMessage"] = raw.Ok ? "Note saved." : raw.Message ?? "That could not be saved.";
        return RedirectToAction(nameof(Notebook), new { offeringId = filter, note = raw.Ok ? ReadJson<NoteDto>(raw.Body)?.Id : id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteNote(Guid id, Guid? filter, CancellationToken ct)
    {
        var raw = await _api.SendV1Async(HttpMethod.Delete, $"notebook/{id}", null, ct);
        TempData["PortalMessage"] = raw.Ok ? "Note deleted." : raw.Message ?? "That could not be saved.";
        return RedirectToAction(nameof(Notebook), new { offeringId = filter });
    }

    /// <summary>The panel on a course's page: the notes of this page, then the course's other notes, and a new note.</summary>
    [HttpGet]
    public async Task<IActionResult> NotebookPane(Guid? offeringId, string? pagePath, string? pageTitle, CancellationToken ct)
    {
        var raw = await _api.SendV1Async(HttpMethod.Get, "notebook", null, ct);
        return raw.Ok && ReadJson<NotebookDto>(raw.Body) is { } notebook ? PartialView("_NotebookPane", new NotebookPaneModel(notebook, offeringId, pagePath, pageTitle)) : NotebookError(raw);
    }

    private IActionResult NotebookError(Services.ApiRaw raw)
        => StatusCode(raw.Ok ? 502 : 400, new { message = HttpContext.RequestServices.GetRequiredService<Localization.IPortalText>().Text(raw.Message ?? "That could not be saved.") });

    [HttpGet]
    public async Task<IActionResult> ExportNotebook(Guid? offeringId, CancellationToken ct)
    {
        var raw = await _api.SendV1Async(HttpMethod.Get, "notebook/export" + (offeringId is { } o ? $"?offeringId={o}" : ""), null, ct);
        if (!raw.Ok) { TempData["PortalMessage"] = raw.Message ?? "Your notes could not be loaded."; return RedirectToAction(nameof(Notebook)); }
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(raw.Body.TrimStart('﻿'))).ToArray(), "text/plain; charset=utf-8", "my-notebook.txt");
    }
}
