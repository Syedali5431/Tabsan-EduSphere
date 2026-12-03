using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Tabsan.EduSphere.Application.Community;
using Tabsan.EduSphere.Web.Models.Portal;

namespace Tabsan.EduSphere.Web.Controllers;

/// <summary>
/// Bookings (parent–teacher interviews and office hours): teachers publish times for a course and see who booked; students
/// book office hours here (parents book interviews in the app). The API decides who may see and change what.
/// </summary>
public partial class PortalController
{
    private static readonly JsonSerializerOptions BookingJson = new(JsonSerializerDefaults.Web);

    private static T? ReadBooking<T>(Services.ApiRaw raw) => raw.Ok && !string.IsNullOrWhiteSpace(raw.Body) ? JsonSerializer.Deserialize<T>(raw.Body, BookingJson) : default;

    [HttpGet]
    public async Task<IActionResult> Bookings(Guid? offeringId, CancellationToken ct)
    {
        ViewData["Title"] = "Bookings";
        var identity = _api.GetSessionIdentity();
        var model = new BookingsPageModel
        {
            IsConnected = _api.IsConnected(), OfferingId = offeringId, Message = TempData["PortalMessage"]?.ToString(),
            IsStaff = CanManageQuizzes(identity)
        };
        if (!model.IsConnected) return View(model);
        try
        {
            if (model.IsStaff)
            {
                model.Offerings = await _api.GetMyOfferingsAsync(ct);
                model.OfferingId ??= model.Offerings.Count == 1 ? model.Offerings[0].Id : null;
                if (model.OfferingId is { } o)
                {
                    var raw = await _api.SendV1Async(HttpMethod.Get, $"bookings/courses/{o}", null, ct);
                    if (raw.Ok) model.Schedules = ReadBooking<List<BookingScheduleSummaryDto>>(raw) ?? [];
                    else model.Message ??= raw.Message ?? "The bookings could not be loaded.";
                }
            }
            else
            {
                var raw = await _api.SendV1Async(HttpMethod.Get, "bookings/open", null, ct);
                if (raw.Ok) model.Open = ReadBooking<OpenBookingsDto>(raw);
                else model.Message ??= raw.Message ?? "The bookings could not be loaded.";
            }
        }
        catch (Exception ex) { model.Message ??= ex.Message; }
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> BookingSchedule(Guid id, CancellationToken ct)
    {
        ViewData["Title"] = "Bookings";
        var model = new BookingSchedulePageModel { IsConnected = _api.IsConnected(), Message = TempData["PortalMessage"]?.ToString() };
        if (!model.IsConnected) return View(model);
        var raw = await _api.SendV1Async(HttpMethod.Get, $"bookings/schedules/{id}", null, ct);
        model.Schedule = ReadBooking<BookingScheduleDto>(raw);
        if (model.Schedule is null)
        {
            TempData["PortalMessage"] = raw.Message ?? "Bookings not found.";
            return RedirectToAction(nameof(Bookings));
        }
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveBookingSchedule(Guid? id, Guid offeringId, string? title, string? details, string? audience, string? location,
        string? meetingLink, string? closesAt, bool isOpen, CancellationToken ct)
    {
        var request = new SaveBookingScheduleRequest(offeringId, title, details, audience, location, meetingLink, CommunityFormat.Parse(closesAt), isOpen);
        var raw = id is { } existing
            ? await _api.SendV1Async(HttpMethod.Put, $"bookings/schedules/{existing}", request, ct)
            : await _api.SendV1Async(HttpMethod.Post, "bookings/schedules", request, ct);
        TempData["PortalMessage"] = raw.Ok ? (id is null ? "The bookings are made. Now add the times." : "The bookings are saved.") : raw.Message ?? "The bookings could not be saved.";
        var saved = ReadBooking<BookingScheduleDto>(raw);
        return saved is not null ? RedirectToAction(nameof(BookingSchedule), new { id = saved.Id }) : RedirectToAction(nameof(Bookings), new { offeringId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddBookingSlots(Guid id, string? from, string? until, int minutes, int gapMinutes, CancellationToken ct)
    {
        if (CommunityFormat.Parse(from) is not { } start || CommunityFormat.Parse(until) is not { } end)
            TempData["PortalMessage"] = "Choose when the first time starts and when the last one ends.";
        else
        {
            var raw = await _api.SendV1Async(HttpMethod.Post, $"bookings/schedules/{id}/slots", new AddBookingSlotsRequest(start, end, minutes, gapMinutes), ct);
            TempData["PortalMessage"] = raw.Ok ? $"{ReadBooking<int>(raw)} time(s) added." : raw.Message ?? "The times could not be added.";
        }
        return RedirectToAction(nameof(BookingSchedule), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveBookingSlot(Guid id, Guid slotId, CancellationToken ct)
    {
        var raw = await _api.SendV1Async(HttpMethod.Delete, $"bookings/slots/{slotId}", null, ct);
        TempData["PortalMessage"] = raw.Ok ? "The time was removed. Anyone who had booked it was told." : raw.Message ?? "The time could not be removed.";
        return RedirectToAction(nameof(BookingSchedule), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteBookingSchedule(Guid id, Guid offeringId, CancellationToken ct)
    {
        var raw = await _api.SendV1Async(HttpMethod.Delete, $"bookings/schedules/{id}", null, ct);
        TempData["PortalMessage"] = raw.Ok ? "The bookings were deleted. Everyone who had booked was told." : raw.Message ?? "The bookings could not be deleted.";
        return RedirectToAction(nameof(Bookings), new { offeringId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> BookSlot(Guid id, Guid slotId, Guid? studentProfileId, string? note, CancellationToken ct)
    {
        var raw = await _api.SendV1Async(HttpMethod.Post, $"bookings/slots/{slotId}/book", new BookSlotRequest(studentProfileId, note), ct);
        TempData["PortalMessage"] = raw.Ok ? "Booked. You will get a reminder the day before." : raw.Message ?? "The time could not be booked.";
        return RedirectToAction(nameof(BookingSchedule), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelBooking(Guid bookingId, Guid? id, CancellationToken ct)
    {
        var raw = await _api.SendV1Async(HttpMethod.Post, $"bookings/{bookingId}/cancel", null, ct);
        TempData["PortalMessage"] = raw.Ok ? "The booking was cancelled." : raw.Message ?? "The booking could not be cancelled.";
        return id is { } schedule ? RedirectToAction(nameof(BookingSchedule), new { id = schedule }) : RedirectToAction(nameof(Bookings));
    }
}
