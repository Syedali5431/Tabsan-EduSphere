using Microsoft.AspNetCore.Mvc;
using Tabsan.EduSphere.Application.Messaging;
using Tabsan.EduSphere.Web.Models.Portal;

namespace Tabsan.EduSphere.Web.Controllers;

/// <summary>Plan M19.11 — message templates and groups of people (staff). Used on New message.</summary>
public partial class PortalController
{
    private bool WritesAsStaff() => _api.GetSessionIdentity() is { IsAdmin: true } or { IsSuperAdmin: true } or { IsFaculty: true } or { IsFinance: true };

    [HttpGet]
    public async Task<IActionResult> MessageTools(Guid? template, Guid? group, CancellationToken ct)
    {
        ViewData["Title"] = "Templates and groups";
        var model = new MessageToolsPageModel { IsConnected = _api.IsConnected(), Message = TempData["PortalMessage"]?.ToString(), EditTemplateId = template, EditGroupId = group };
        if (!model.IsConnected) return View(model);
        if (!WritesAsStaff()) return RedirectToAction(nameof(Messages));
        try
        {
            var raw = await _api.MessagesSendAsync(HttpMethod.Get, "tools", null, ct);
            if (raw.Ok) model.Tools = ReadMessages<MessageToolsDto>(raw);
            else model.Message ??= raw.Message ?? "The templates and groups could not be loaded.";
            model.Options = ReadMessages<MessageGroupOptionsDto>(await _api.MessagesSendAsync(HttpMethod.Get, "groups/options", null, ct));
            model.Contacts = ReadMessages<List<MessageContactDto>>(await _api.MessagesSendAsync(HttpMethod.Get, "contacts", null, ct)) ?? [];
        }
        catch (Exception ex) when (ex is not OperationCanceledException) { model.Message ??= ex.Message; }
        return View(model);
    }

    private async Task<IActionResult> MessageToolsSendAsync(HttpMethod method, string path, object? body, string done, CancellationToken ct)
    {
        var raw = await _api.MessagesSendAsync(method, path, body, ct);
        TempData["PortalMessage"] = raw.Ok ? done : raw.Message ?? "That could not be saved.";
        return RedirectToAction(nameof(MessageTools));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> SaveMessageTemplate(Guid? id, string? name, string? subject, string? body, bool isShared, CancellationToken ct)
        => MessageToolsSendAsync(id is null ? HttpMethod.Post : HttpMethod.Put, id is null ? "templates" : $"templates/{id}", new SaveMessageTemplateRequest(name, subject, body, isShared), "Template saved.", ct);

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> DeleteMessageTemplate(Guid id, CancellationToken ct) => MessageToolsSendAsync(HttpMethod.Delete, $"templates/{id}", null, "Template deleted.", ct);

    /// <param name="level">"programId|level" of a class group.</param>
    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> SaveMessageGroup(Guid? id, string? name, string? kind, string? who, Guid? courseOfferingId, string? level, List<Guid>? memberIds, bool isShared, CancellationToken ct)
    {
        Guid? program = null;
        int? number = null;
        if (level?.Split('|') is [var p, var n] && Guid.TryParse(p, out var programId) && int.TryParse(n, out var l)) (program, number) = (programId, l);
        return MessageToolsSendAsync(id is null ? HttpMethod.Post : HttpMethod.Put, id is null ? "groups" : $"groups/{id}",
            new SaveMessageGroupRequest(name, kind, who, courseOfferingId, program, number, memberIds ?? [], isShared), "Group saved.", ct);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> DeleteMessageGroup(Guid id, CancellationToken ct) => MessageToolsSendAsync(HttpMethod.Delete, $"groups/{id}", null, "Group deleted.", ct);
}
