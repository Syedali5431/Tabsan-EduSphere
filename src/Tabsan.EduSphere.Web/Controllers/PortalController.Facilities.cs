using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Tabsan.EduSphere.Application.Facilities;
using Tabsan.EduSphere.Web.Models.Portal;

namespace Tabsan.EduSphere.Web.Controllers;

/// <summary>
/// Plan M19.10 — Rooms &amp; Equipment: a day with the timetable's lessons and everybody's bookings, booking what is free (once or
/// every week), the person's own bookings; admins approve bookings and say what can be booked.
/// </summary>
public partial class PortalController
{
    /// <param name="date">The day shown (today when empty).</param>
    /// <param name="free">With <paramref name="from"/> and <paramref name="to"/>: only what is free the whole time.</param>
    [HttpGet]
    public async Task<IActionResult> RoomBookings(DateOnly? date, string? kind, Guid? campusId, TimeOnly? from, TimeOnly? to, bool free, string? tab, CancellationToken ct)
    {
        ViewData["Title"] = "Rooms & Equipment";
        var model = new RoomBookingsPageModel
        {
            IsConnected = _api.IsConnected(), Message = TempData["PortalMessage"]?.ToString(), Date = date ?? DateOnly.FromDateTime(DateTime.Now), Kind = kind == "Equipment" ? "Equipment" : "Room",
            CampusId = campusId, From = from, To = to, OnlyFree = free && from < to, Tab = tab is "mine" or "waiting" or "manage" ? tab : "day"
        };
        if (!model.IsConnected) return View(model);
        var who = _api.GetSessionIdentity();
        if (who is not ({ IsAdmin: true } or { IsSuperAdmin: true } or { IsFaculty: true } or { IsFinance: true })) return RedirectToAction(nameof(Dashboard));
        model.IsAdmin = who.IsAdmin || who.IsSuperAdmin;
        if (!model.IsAdmin && model.Tab is "waiting" or "manage" && !model.IsAdmin) model.Tab = "day";
        try
        {
            if (model.Tab == "manage")
            {
                var raw = await _api.SendV1Async(HttpMethod.Get, "facilities/resources", null, ct);
                if (raw.Ok) model.Manage = ReadJson<FacilityManageDto>(raw.Body);
                else model.Message ??= raw.Message ?? "The rooms and equipment could not be loaded.";
            }
            else if (model.Tab == "day")
            {
                var raw = await _api.SendV1Async(HttpMethod.Get, $"facilities/day?date={model.Date:yyyy-MM-dd}", null, ct);
                if (raw.Ok) model.Day = ReadJson<FacilityDayDto>(raw.Body);
                else model.Message ??= raw.Message ?? "The rooms and equipment could not be loaded.";
            }
            if (model.Tab == "mine")
            {
                var mine = await _api.SendV1Async(HttpMethod.Get, "facilities/bookings/mine", null, ct);
                if (mine.Ok) model.Mine = ReadJson<List<ResourceBookingDto>>(mine.Body) ?? [];
            }
            if (model.IsAdmin)
            {
                var waiting = await _api.SendV1Async(HttpMethod.Get, "facilities/bookings/waiting", null, ct);
                if (waiting.Ok) model.Waiting = ReadJson<List<ResourceBookingDto>>(waiting.Body) ?? [];
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException) { model.Message ??= ex.Message; }
        return View(model);
    }

    private IActionResult RoomsDone(string message, object? route = null)
    {
        TempData["PortalMessage"] = message;
        return RedirectToAction(nameof(RoomBookings), route);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> BookRoom(Guid resourceId, DateOnly date, TimeOnly? start, TimeOnly? end, int? quantity, string? purpose, DateOnly? repeatUntil, bool skipTaken, string? kind, Guid? campusId, CancellationToken ct)
    {
        var back = new { date = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), kind, campusId };
        if (start is not { } s || end is not { } e) return RoomsDone("Choose a start and an end.", back);
        var raw = await _api.SendV1Async(HttpMethod.Post, "facilities/bookings", new BookResourceRequest(resourceId, date, s, e, quantity ?? 1, purpose, repeatUntil, skipTaken), ct);
        if (!raw.Ok || ReadJson<BookedDto>(raw.Body) is not { Bookings.Count: > 0 } made) return RoomsDone(raw.Message ?? "That could not be booked.", back);
        var waiting = made.Bookings[0].Status == "Requested";
        var text = waiting ? "Sent to an admin for approval. The time is held for you." : "Booked.";
        if (made.Bookings.Count + made.Skipped.Count > 1) text = $"{made.Bookings.Count} weeks booked{(made.Skipped.Count > 0 ? $", {made.Skipped.Count} left out because it was taken" : "")}{(waiting ? " (waiting for approval)" : "")}.";
        return RoomsDone(text, back);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelRoomBooking(Guid id, bool following, string? note, string? tab, string? date, string? kind, CancellationToken ct)
    {
        var raw = await _api.SendV1Async(HttpMethod.Post, $"facilities/bookings/{id}/cancel", new CancelResourceBookingRequest(note, following), ct);
        return RoomsDone(raw.Ok ? "Booking cancelled." : raw.Message ?? "That could not be saved.", new { tab, date, kind });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DecideRoomBooking(Guid id, bool approve, string? note, CancellationToken ct)
    {
        var raw = await _api.SendV1Async(HttpMethod.Post, $"facilities/bookings/{id}/decide", new DecideResourceBookingRequest(approve, note), ct);
        return RoomsDone(raw.Ok ? approve ? "Booking approved." : "Booking declined." : raw.Message ?? "That could not be saved.", new { tab = "waiting" });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveResource(Guid? id, string? kind, Guid? roomId, Guid? campusId, string? name, string? details, int? quantity, bool needsApproval, bool isActive, CancellationToken ct)
    {
        var raw = await _api.SendV1Async(id is null ? HttpMethod.Post : HttpMethod.Put, id is null ? "facilities/resources" : $"facilities/resources/{id}",
            new SaveResourceRequest(kind, roomId, campusId, name, details, quantity ?? 1, needsApproval, id is null || isActive), ct);
        return RoomsDone(raw.Ok ? "Saved." : raw.Message ?? "That could not be saved.", new { tab = "manage" });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddTimetableRooms(Guid? campusId, bool needsApproval, CancellationToken ct)
    {
        var raw = await _api.SendV1Async(HttpMethod.Post, "facilities/resources/timetable-rooms", new AddTimetableRoomsRequest(campusId, needsApproval), ct);
        return RoomsDone(raw.Ok ? $"{raw.Body.Trim()} rooms added." : raw.Message ?? "That could not be saved.", new { tab = "manage" });
    }
}
