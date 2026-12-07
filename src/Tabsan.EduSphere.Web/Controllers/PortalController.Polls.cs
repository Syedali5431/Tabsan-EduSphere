using Microsoft.AspNetCore.Mvc;
using Tabsan.EduSphere.Application.Community;
using Tabsan.EduSphere.Web.Models.Portal;

namespace Tabsan.EduSphere.Web.Controllers;

/// <summary>
/// Plan M19.7 — polls: everyone votes in the polls for them (here, under news posts and in their courses); teachers ask their
/// classes and admins the school. Parents vote in the app. The API decides who sees, votes and changes what.
/// </summary>
public partial class PortalController
{
    [HttpGet]
    public async Task<IActionResult> Polls(string? tab, Guid? offeringId, CancellationToken ct)
    {
        ViewData["Title"] = "Polls";
        var model = new PollsPageModel { IsConnected = _api.IsConnected(), CanWrite = CanWriteForSchool(), OfferingId = offeringId, Message = TempData["PortalMessage"]?.ToString() };
        model.Tab = model.CanWrite && tab == "manage" ? "manage" : "vote";
        if (!model.IsConnected) return View(model);
        try
        {
            if (model.Tab == "manage")
            {
                var raw = await _api.SendV1Async(HttpMethod.Get, "polls/manage", null, ct);
                if (raw.Ok) model.Managed = ReadCommunity<List<PollDto>>(raw) ?? [];
                else model.Message ??= raw.Message ?? "The polls could not be loaded.";
                if (offeringId is { } o) model.Managed = model.Managed.Where(p => p.Audience.CourseOfferingId == o).ToList();
            }
            else
            {
                var raw = await _api.SendV1Async(HttpMethod.Get, "polls" + (offeringId is { } o ? $"?offeringId={o}" : ""), null, ct);
                if (raw.Ok) model.Polls = ReadCommunity<List<PollDto>>(raw) ?? [];
                else model.Message ??= raw.Message ?? "The polls could not be loaded.";
            }
        }
        catch (Exception ex) { model.Message ??= ex.Message; }
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> EditPoll(Guid? id, Guid? newsPostId, Guid? offeringId, CancellationToken ct)
    {
        ViewData["Title"] = id is null ? "New poll" : "Change poll";
        var model = new EditPollPageModel { IsConnected = _api.IsConnected(), Id = id };
        if (!model.IsConnected) return View(model);
        model.Options = await AudienceOptionsAsync(ct);
        if (model.Options is null) { TempData["PortalMessage"] = "Only teachers and admins make polls."; return RedirectToAction(nameof(Polls)); }
        model.NewsPosts = ReadCommunity<List<NewsManageDto>>(await _api.CommunitySendAsync(HttpMethod.Get, "news/manage", null, ct)) ?? [];
        if (id is { } existing)
        {
            var poll = ReadCommunity<PollDto>(await _api.SendV1Async(HttpMethod.Get, $"polls/{existing}", null, ct));
            if (poll is null || !poll.CanManage) { TempData["PortalMessage"] = "Poll not found."; return RedirectToAction(nameof(Polls)); }
            model.HasVotes = (poll.Voters ?? 0) > 0;
            model.Input = new PollInput
            {
                Question = poll.Question, Description = poll.Description, Answers = string.Join("\n", poll.Options.Select(o => o.Text)),
                AllowMultiple = poll.AllowMultiple, Anonymous = poll.Anonymous, Results = poll.Results, ClosesAt = CommunityFormat.Iso(poll.ClosesAt),
                NewsPostId = poll.NewsPostId, Audience = AudienceInput.From(poll.Audience)
            };
        }
        else
        {
            model.Input.NewsPostId = newsPostId;
            if (offeringId is { } o) model.Input.Audience = new AudienceInput { CourseOfferingId = o, Roles = ["Students"] };
        }
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SavePoll(Guid? id, PollInput input, string? submit, CancellationToken ct)
    {
        var request = new SavePollRequest(input.Question, input.Description, input.AnswerList(), input.AllowMultiple, input.Anonymous, input.Results,
            CommunityFormat.Parse(input.ClosesAt), input.NewsPostId, input.Audience.ToRequest(), submit != "draft");
        var raw = id is { } existing
            ? await _api.SendV1Async(HttpMethod.Put, $"polls/{existing}", request, ct)
            : await _api.SendV1Async(HttpMethod.Post, "polls", request, ct);
        if (raw.Ok && ReadCommunity<PollDto>(raw) is { } saved)
        {
            TempData["PortalMessage"] = submit == "draft" ? "Saved as a draft." : "The poll is open for voting.";
            return saved.NewsPostId is { } post
                ? Redirect(Url.Action(nameof(NewsPost), new { id = post }) + "#polls")
                : RedirectToAction(nameof(Polls), new { tab = "manage" });
        }
        ViewData["Title"] = id is null ? "New poll" : "Change poll";
        return View(nameof(EditPoll), new EditPollPageModel
        {
            IsConnected = true, Id = id, Input = input, Options = await AudienceOptionsAsync(ct),
            NewsPosts = ReadCommunity<List<NewsManageDto>>(await _api.CommunitySendAsync(HttpMethod.Get, "news/manage", null, ct)) ?? [],
            Message = raw.Message ?? "The poll could not be saved."
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> VotePoll(Guid id, List<Guid>? optionIds, string? returnUrl, CancellationToken ct)
    {
        var raw = await _api.SendV1Async(HttpMethod.Post, $"polls/{id}/vote", new PollVoteRequest(optionIds ?? []), ct);
        TempData["PortalMessage"] = raw.Ok ? "Thank you for voting." : raw.Message ?? "The vote could not be saved.";
        return PollBack(id, returnUrl);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> OpenPoll(Guid id, bool open, string? returnUrl, CancellationToken ct)
    {
        var raw = await _api.SendV1Async(HttpMethod.Post, $"polls/{id}/{(open ? "open" : "close")}", null, ct);
        TempData["PortalMessage"] = raw.Ok ? (open ? "The poll is open for voting." : "The poll is closed.") : raw.Message ?? "The poll could not be changed.";
        return PollBack(id, returnUrl);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeletePoll(Guid id, CancellationToken ct)
    {
        var raw = await _api.SendV1Async(HttpMethod.Delete, $"polls/{id}", null, ct);
        TempData["PortalMessage"] = raw.Ok ? "The poll was removed." : raw.Message ?? "The poll could not be removed.";
        return RedirectToAction(nameof(Polls), new { tab = "manage" });
    }

    /// <summary>Back to the page the poll was on (only a portal page), at the poll.</summary>
    private IActionResult PollBack(Guid id, string? returnUrl)
        => Redirect((!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) && returnUrl.StartsWith("/Portal/", StringComparison.OrdinalIgnoreCase)
            ? returnUrl.Split('#')[0] : Url.Action(nameof(Polls))) + "#poll-" + id);
}
