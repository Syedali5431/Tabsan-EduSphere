using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Tabsan.EduSphere.Application.Pastoral;
using Tabsan.EduSphere.Web.Models.Portal;

namespace Tabsan.EduSphere.Web.Controllers;

/// <summary>House points: the leaderboard for everyone; staff give points (to a class's students or a house); admins set up houses.</summary>
public partial class PortalController
{
    private static readonly JsonSerializerOptions HouseJson = new(JsonSerializerDefaults.Web);

    private static T? ReadHouse<T>(Services.ApiRaw raw) => raw.Ok && !string.IsNullOrWhiteSpace(raw.Body) ? JsonSerializer.Deserialize<T>(raw.Body, HouseJson) : default;

    [HttpGet]
    public async Task<IActionResult> HousePoints(Guid? offeringId, CancellationToken ct)
    {
        ViewData["Title"] = "House points";
        var identity = _api.GetSessionIdentity();
        var model = new HousePointsPageModel { IsConnected = _api.IsConnected(), OfferingId = offeringId, Message = TempData["PortalMessage"]?.ToString(), IsStudent = identity?.IsStudent == true };
        if (!model.IsConnected) return View(model);
        try
        {
            var raw = await _api.SendV1Async(HttpMethod.Get, "house-points", null, ct);
            if (raw.Ok) model.Board = ReadHouse<HouseBoardDto>(raw);
            else model.Message ??= raw.Message ?? "House points could not be loaded.";
            if (model.IsStudent)
                model.Mine = ReadHouse<List<MyHouseDto>>(await _api.SendV1Async(HttpMethod.Get, "house-points/mine", null, ct))?.FirstOrDefault();
            if (model.Board?.CanAward == true)
            {
                model.Offerings = await _api.GetMyOfferingsAsync(ct);
                if (offeringId is { } o) model.Roster = (await _api.GetEnrollmentRosterAsync(o, null, null, ct)).OrderBy(r => r.StudentName).ToList();
            }
        }
        catch (Exception ex) { model.Message ??= ex.Message; }
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AwardHousePoints(Guid? offeringId, List<Guid>? studentProfileIds, Guid? houseId, int points, string? reason, CancellationToken ct)
    {
        var raw = await _api.SendV1Async(HttpMethod.Post, "house-points/awards", new AwardPointsRequest(studentProfileIds ?? [], houseId, points, reason, offeringId), ct);
        var result = ReadHouse<AwardResultDto>(raw);
        TempData["PortalMessage"] = raw.Ok && result is not null
            ? $"Points given ({result.Awarded})." + (result.Skipped.Count > 0 ? " " + string.Join(" ", result.Skipped) : "")
            : raw.Message ?? "The points could not be given.";
        return RedirectToAction(nameof(HousePoints), new { offeringId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveHousePoints(Guid awardId, CancellationToken ct)
    {
        var raw = await _api.SendV1Async(HttpMethod.Delete, $"house-points/awards/{awardId}", null, ct);
        TempData["PortalMessage"] = raw.Ok ? "The points were taken back." : raw.Message ?? "The points could not be taken back.";
        return RedirectToAction(nameof(HousePoints));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveHouse(Guid? id, string? name, string? colour, string? motto, bool isActive, CancellationToken ct)
    {
        var request = new SaveHouseRequest(name, colour, motto, isActive);
        var raw = id is { } existing
            ? await _api.SendV1Async(HttpMethod.Put, $"house-points/houses/{existing}", request, ct)
            : await _api.SendV1Async(HttpMethod.Post, "house-points/houses", request, ct);
        TempData["PortalMessage"] = raw.Ok ? "The house is saved." : raw.Message ?? "The house could not be saved.";
        return RedirectToAction(nameof(HousePoints));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignHouse(Guid houseId, string? registrationNumbers, CancellationToken ct)
    {
        var numbers = (registrationNumbers ?? "").Split(['\n', '\r', ',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var raw = await _api.SendV1Async(HttpMethod.Post, "house-points/members", new AssignHouseRequest(houseId, null, numbers), ct);
        var result = ReadHouse<AwardResultDto>(raw);
        TempData["PortalMessage"] = raw.Ok && result is not null
            ? $"{result.Awarded} student(s) put in the house." + (result.Skipped.Count > 0 ? " " + string.Join("; ", result.Skipped) : "")
            : raw.Message ?? "The students could not be put in the house.";
        return RedirectToAction(nameof(HousePoints));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SortHouses(CancellationToken ct)
    {
        var raw = await _api.SendV1Async(HttpMethod.Post, "house-points/sort", null, ct);
        TempData["PortalMessage"] = raw.Ok ? $"{ReadHouse<int>(raw)} student(s) sorted into houses." : raw.Message ?? "The students could not be sorted.";
        return RedirectToAction(nameof(HousePoints));
    }
}
