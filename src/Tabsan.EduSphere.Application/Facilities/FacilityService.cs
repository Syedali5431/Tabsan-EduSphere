using System.Globalization;
using Microsoft.Extensions.Logging;
using Tabsan.EduSphere.Application.Community;
using Tabsan.EduSphere.Application.Interfaces;
using Tabsan.EduSphere.Domain.Facilities;
using Tabsan.EduSphere.Domain.Notifications;

namespace Tabsan.EduSphere.Application.Facilities;

/// <summary>
/// Plan M19.10 — booking rooms and equipment. Admins say what can be booked (rooms of the timetable, other places, equipment with
/// how many there are) and whether it needs their approval. Staff see each day with the timetable's lessons and everybody's
/// bookings, and book what is free, once or every week. Nothing is booked over a lesson or over more than there is.
/// Days and times are the school's own, as in the timetable.
/// </summary>
public sealed class FacilityService(IFacilityStore store, ICommunityStore community, INotificationService? notifications = null, ILogger<FacilityService>? logger = null)
{
    public const int MaxWeeks = 60;
    public const int MaxDaysAhead = 400;

    public Task<CommunityMember?> MemberAsync(Guid userId, string role, CancellationToken ct = default) => community.MemberAsync(userId, role, ct);

    private static bool IsStaff(CommunityMember m) => m.Role is "SuperAdmin" or "Admin" or "Faculty" or "Finance";

    private static bool InSchool(BookableResource r, CommunityMember m) => m.TenantId is null ? m.IsSuperAdmin : r.TenantId == m.TenantId;

    private static bool Sees(BookableResource r, CommunityMember m)
        => InSchool(r, m) && (Manages(r, m) || r.CampusId is null || m.Campuses.Count == 0 || m.Campuses.Contains(r.CampusId.Value));

    private static bool Manages(BookableResource r, CommunityMember m)
        => InSchool(r, m) && (m.IsSuperAdmin || (m.IsAdmin && (m.AdminCampuses is null || (r.CampusId is { } c && m.AdminCampuses.Contains(c)))));

    private static CommunityResult<T> StaffOnly<T>() => CommunityResult<T>.Forbidden("Only staff book rooms and equipment.");

    /// <summary>The earliest day that can still be today somewhere (the school's time zone is not recorded).</summary>
    private static DateOnly Today(DateTime now) => DateOnly.FromDateTime(now.AddHours(-12));

    /// <summary>"Room 10" after "Room 9".</summary>
    private static string NaturalKey(string name) => System.Text.RegularExpressions.Regex.Replace(name, @"\d+", d => d.Value.PadLeft(8, '0'));

    // ── Seeing what is free ──────────────────────────────────────────────────

    public async Task<CommunityResult<FacilityDayDto>> DayAsync(CommunityMember m, DateOnly date, CancellationToken ct = default)
    {
        if (!IsStaff(m)) return StaffOnly<FacilityDayDto>();
        var resources = (await store.ResourcesAsync(m.TenantId, ct)).Where(r => r.IsActive && Sees(r, m)).OrderBy(r => r.Kind).ThenBy(r => NaturalKey(r.Name), StringComparer.CurrentCultureIgnoreCase).ToList();
        var dtos = await DtosAsync(resources, m, ct);
        var lessons = (await LessonsOnAsync(resources, date, ct)).ToLookup(l => l.RoomId);
        var held = (await store.HeldAsync(resources.Select(r => r.Id).ToList(), date, date, ct)).ToLookup(b => b.ResourceId);
        var names = await store.NamesAsync(held.SelectMany(g => g).Select(b => b.ByUserId).Distinct().ToList(), ct);
        var days = resources.Select((r, i) => new ResourceDayDto(dtos[i],
            (r.RoomId is { } room ? lessons[room] : []).Select(l => new ResourceUseDto("Lesson", l.Start, l.End, l.Subject, l.Teacher, 1, false, null, false))
            .Concat(held[r.Id].Select(b => new ResourceUseDto("Booking", b.StartTime, b.EndTime, b.Purpose, names.GetValueOrDefault(b.ByUserId), b.Quantity,
                b.Status == ResourceBookingStatus.Requested, b.Id, b.ByUserId == m.UserId)))
            .OrderBy(u => u.Start).ThenBy(u => u.End).ToList())).ToList();
        return CommunityResult<FacilityDayDto>.Success(new FacilityDayDto(date, days, m.IsManager));
    }

    private async Task<IReadOnlyList<RoomLesson>> LessonsOnAsync(IEnumerable<BookableResource> resources, DateOnly date, CancellationToken ct)
    {
        var rooms = resources.Where(r => r.RoomId is not null).Select(r => r.RoomId!.Value).Distinct().ToList();
        return rooms.Count == 0 ? [] : (await store.LessonsAsync(rooms, ct)).Where(l => On(l, date)).DistinctBy(l => (l.RoomId, l.Start, l.End, l.Subject, l.Teacher)).ToList();
    }

    private static bool On(RoomLesson l, DateOnly date) => l.DayOfWeek == (int)date.DayOfWeek && l.From <= date && date <= l.To;

    /// <summary>How many are free for the whole time, given what is on that day (a lesson takes the room).</summary>
    public static int Free(int quantity, IEnumerable<ResourceUseDto> uses, TimeOnly start, TimeOnly end)
    {
        var within = uses.Where(u => u.Start < end && start < u.End).ToList();
        if (within.Any(u => u.Kind == "Lesson")) return 0;
        // The most in use at once: it changes only where a booking starts.
        var most = within.Select(u => u.Start < start ? start : u.Start).Distinct()
            .Select(at => within.Where(u => u.Start <= at && at < u.End).Sum(u => u.Quantity)).DefaultIfEmpty(0).Max();
        return Math.Max(0, quantity - most);
    }

    private async Task<List<ResourceDto>> DtosAsync(IReadOnlyList<BookableResource> resources, CommunityMember m, CancellationToken ct)
    {
        var campuses = (await store.CampusesAsync(m.TenantId, ct)).ToDictionary(c => c.Id, c => c.Name);
        var seats = await store.SeatsAsync(resources.Where(r => r.RoomId is not null).Select(r => r.RoomId!.Value).Distinct().ToList(), ct);
        return resources.Select(r => new ResourceDto(r.Id, r.Kind.ToString(), r.Name, r.Details, r.Quantity, r.RoomId is { } room ? seats.GetValueOrDefault(room) : null,
            r.NeedsApproval, r.IsActive, r.CampusId, r.CampusId is { } c ? campuses.GetValueOrDefault(c) : null, r.RoomId, Manages(r, m))).ToList();
    }

    // ── Booking ──────────────────────────────────────────────────────────────

    public async Task<CommunityResult<BookedDto>> BookAsync(CommunityMember m, BookResourceRequest r, DateTime now, CancellationToken ct = default)
    {
        if (!IsStaff(m)) return StaffOnly<BookedDto>();
        if (await store.ResourceAsync(r.ResourceId, ct) is not { IsActive: true } resource || !Sees(resource, m)) return CommunityResult<BookedDto>.NotFound("That room or equipment cannot be booked.");
        if (r.End <= r.Start) return CommunityResult<BookedDto>.Invalid("The end must be after the start.");
        if (r.Date < Today(now)) return CommunityResult<BookedDto>.Invalid("That day has passed.");
        var last = r.RepeatUntil ?? r.Date;
        if (last < r.Date) return CommunityResult<BookedDto>.Invalid("The last day must be after the first.");
        if (last.DayNumber - DateOnly.FromDateTime(now).DayNumber > MaxDaysAhead) return CommunityResult<BookedDto>.Invalid("Book at most a year ahead.");
        var quantity = resource.Kind == ResourceKind.Room ? 1 : r.Quantity;
        if (quantity < 1 || quantity > resource.Quantity) return CommunityResult<BookedDto>.Invalid($"There are {resource.Quantity}: choose 1 to {resource.Quantity}.");
        var dates = new List<DateOnly>();
        for (var d = r.Date; d <= last && dates.Count < MaxWeeks; d = d.AddDays(7)) dates.Add(d);

        var approval = resource.NeedsApproval && !Manages(resource, m);
        var result = await store.AloneAsync(resource.Id, async () =>
        {
            var lessons = resource.RoomId is { } room ? await store.LessonsAsync([room], ct) : [];
            var held = await store.HeldAsync([resource.Id], dates[0], dates[^1], ct);
            var taken = dates.Where(d => Free(resource.Quantity,
                lessons.Where(l => On(l, d)).Select(l => new ResourceUseDto("Lesson", l.Start, l.End, l.Subject, null, 1, false, null, false))
                    .Concat(held.Where(b => b.Date == d).Select(b => new ResourceUseDto("Booking", b.StartTime, b.EndTime, b.Purpose, null, b.Quantity, false, b.Id, false))),
                r.Start, r.End) < quantity).ToList();
            if (taken.Count == dates.Count || (taken.Count > 0 && !r.SkipTaken))
                return CommunityResult<BookedDto>.Conflict(dates.Count == 1
                    ? resource.Kind == ResourceKind.Room ? "The room is taken at that time." : "There are not enough free at that time."
                    : "It is taken on: " + string.Join(", ", taken.Take(12).Select(d => d.ToString("d MMM yyyy", CultureInfo.InvariantCulture))) + (taken.Count > 12 ? " …" : "") + ".");
            Guid? series = dates.Count > 1 ? Guid.NewGuid() : null;
            List<ResourceBooking> made;
            try { made = dates.Except(taken).Select(d => new ResourceBooking(resource.Id, m.UserId, d, r.Start, r.End, quantity, r.Purpose, series, approval)).ToList(); }
            catch (ArgumentException ex) { return CommunityResult<BookedDto>.Invalid(ex.Plain()); }
            foreach (var b in made) store.Add(b);
            await store.SaveAsync(ct);
            return CommunityResult<BookedDto>.Success(new BookedDto(made.Select(b => Dto(b, resource, m, m.Name)).ToList(), taken), 201);
        }, ct);

        if (result.Ok && approval)
            await TellAsync((await store.AdminsAsync(resource.TenantId, resource.CampusId, ct)).Where(a => a != m.UserId).ToList(), $"Booking to approve: {resource.Name}",
                $"{m.Name}: {r.Purpose?.Trim()}, {When(result.Value!.Bookings[0])}{(result.Value.Bookings.Count > 1 ? $" and {result.Value.Bookings.Count - 1} more weeks" : "")}.", ct);
        return result;
    }

    private static string When(ResourceBookingDto b) => When(b.Date, b.Start, b.End);
    private static string When(DateOnly date, TimeOnly start, TimeOnly end)
        => $"{date.ToString("ddd d MMM", CultureInfo.InvariantCulture)} {start.ToString("HH:mm", CultureInfo.InvariantCulture)}–{end.ToString("HH:mm", CultureInfo.InvariantCulture)}";

    private static ResourceBookingDto Dto(ResourceBooking b, BookableResource? r, CommunityMember m, string? by)
        => new(b.Id, b.ResourceId, r?.Name ?? "—", (r?.Kind ?? ResourceKind.Room).ToString(), b.Date, b.StartTime, b.EndTime, b.Quantity, b.Purpose, b.Status.ToString(), by ?? "",
            b.ByUserId == m.UserId, b.DecisionNote, b.SeriesId is not null, b.Holds && (b.ByUserId == m.UserId || (r is not null && Manages(r, m))));

    /// <summary>The person's own bookings from today.</summary>
    public async Task<CommunityResult<IReadOnlyList<ResourceBookingDto>>> MineAsync(CommunityMember m, DateTime now, CancellationToken ct = default)
    {
        if (!IsStaff(m)) return StaffOnly<IReadOnlyList<ResourceBookingDto>>();
        var mine = await store.OfUserAsync(m.UserId, Today(now), ct);
        var resources = (await store.ResourcesAsync(m.TenantId, ct)).ToDictionary(r => r.Id);
        return CommunityResult<IReadOnlyList<ResourceBookingDto>>.Success(mine.Select(b => Dto(b, resources.GetValueOrDefault(b.ResourceId), m, m.Name)).ToList());
    }

    /// <summary>Admins: bookings that wait for a decision.</summary>
    public async Task<CommunityResult<IReadOnlyList<ResourceBookingDto>>> WaitingAsync(CommunityMember m, DateTime now, CancellationToken ct = default)
    {
        if (!m.IsManager) return CommunityResult<IReadOnlyList<ResourceBookingDto>>.Forbidden("Only admins approve bookings.");
        var resources = (await store.ResourcesAsync(m.TenantId, ct)).Where(r => Manages(r, m)).ToDictionary(r => r.Id);
        var waiting = await store.WaitingAsync(resources.Keys.ToList(), Today(now), ct);
        var names = await store.NamesAsync(waiting.Select(b => b.ByUserId).Distinct().ToList(), ct);
        return CommunityResult<IReadOnlyList<ResourceBookingDto>>.Success(waiting.Select(b => Dto(b, resources[b.ResourceId], m, names.GetValueOrDefault(b.ByUserId))).ToList());
    }

    /// <summary>Approves or declines a booking, with the others made together with it that still wait.</summary>
    public async Task<CommunityResult<bool>> DecideAsync(CommunityMember m, Guid id, DecideResourceBookingRequest r, CancellationToken ct = default)
    {
        if (await store.BookingAsync(id, ct) is not { } booking || await store.ResourceAsync(booking.ResourceId, ct) is not { } resource || !Manages(resource, m))
            return CommunityResult<bool>.NotFound("Booking not found.");
        if (booking.Status != ResourceBookingStatus.Requested) return CommunityResult<bool>.Conflict("This booking is not waiting for approval.");
        var all = booking.SeriesId is { } s ? (await store.SeriesAsync(s, ct)).Where(b => b.Status == ResourceBookingStatus.Requested).ToList() : [booking];
        try { foreach (var b in all) b.Decide(r.Approve, r.Note, m.UserId); }
        catch (ArgumentException ex) { return CommunityResult<bool>.Invalid(ex.Plain()); }
        await store.SaveAsync(ct);
        if (booking.ByUserId != m.UserId)
            await TellAsync([booking.ByUserId], r.Approve ? $"Booking approved: {resource.Name}" : $"Booking declined: {resource.Name}",
                $"{booking.Purpose}, {When(booking.Date, booking.StartTime, booking.EndTime)}{(all.Count > 1 ? $" and {all.Count - 1} more weeks" : "")}." + (booking.DecisionNote is null ? "" : " " + booking.DecisionNote), ct);
        return CommunityResult<bool>.Success(true);
    }

    public async Task<CommunityResult<bool>> CancelAsync(CommunityMember m, Guid id, CancelResourceBookingRequest r, CancellationToken ct = default)
    {
        if (!IsStaff(m)) return StaffOnly<bool>();
        var booking = await store.BookingAsync(id, ct);
        var resource = booking is null ? null : await store.ResourceAsync(booking.ResourceId, ct);
        if (booking is null || resource is null || !(booking.ByUserId == m.UserId || Manages(resource, m))) return CommunityResult<bool>.NotFound("Booking not found.");
        if (!booking.Holds) return CommunityResult<bool>.Conflict("This booking has already been cancelled or declined.");
        var all = r.Following && booking.SeriesId is { } s ? (await store.SeriesAsync(s, ct)).Where(b => b.Holds && b.Date >= booking.Date).ToList() : [booking];
        try { foreach (var b in all) b.Cancel(r.Note, m.UserId); }
        catch (ArgumentException ex) { return CommunityResult<bool>.Invalid(ex.Plain()); }
        await store.SaveAsync(ct);
        if (booking.ByUserId != m.UserId)
            await TellAsync([booking.ByUserId], $"Booking cancelled: {resource.Name}",
                $"{booking.Purpose}, {When(booking.Date, booking.StartTime, booking.EndTime)}{(all.Count > 1 ? $" and {all.Count - 1} more weeks" : "")}." + (booking.DecisionNote is null ? "" : " " + booking.DecisionNote), ct);
        return CommunityResult<bool>.Success(true);
    }

    // ── What can be booked (admins) ──────────────────────────────────────────

    public async Task<CommunityResult<FacilityManageDto>> ManageAsync(CommunityMember m, CancellationToken ct = default)
    {
        if (!m.IsManager) return CommunityResult<FacilityManageDto>.Forbidden("Only admins change what can be booked.");
        var resources = (await store.ResourcesAsync(m.TenantId, ct)).Where(r => Manages(r, m)).ToList();
        var known = resources.Where(r => r.RoomId is not null).Select(r => r.RoomId!.Value).ToHashSet();
        var rooms = (await store.TimetableRoomsAsync(m.TenantId, ct)).Where(r => !known.Contains(r.RoomId) && OwnCampus(m, r.CampusId)).ToList();
        return CommunityResult<FacilityManageDto>.Success(new FacilityManageDto((await DtosAsync(resources, m, ct)).OrderBy(r => r.Campus ?? "", StringComparer.CurrentCulture).ThenBy(r => r.Kind == nameof(ResourceKind.Room) ? 0 : 1)
            .ThenBy(r => NaturalKey(r.Name), StringComparer.CurrentCultureIgnoreCase).ToList(), rooms,
            (await store.CampusesAsync(m.TenantId, ct)).Where(c => OwnCampus(m, c.Id)).ToList(), m.AdminCampuses is null));
    }

    private static bool OwnCampus(CommunityMember m, Guid? campusId) => m.AdminCampuses is null || (campusId is { } c && m.AdminCampuses.Contains(c));

    public async Task<CommunityResult<ResourceDto>> SaveResourceAsync(CommunityMember m, Guid? id, SaveResourceRequest r, CancellationToken ct = default)
    {
        if (!m.IsManager) return CommunityResult<ResourceDto>.Forbidden("Only admins change what can be booked.");
        BookableResource resource;
        try
        {
            if (id is { } own)
            {
                if (await store.ResourceAsync(own, ct) is not { } found || !Manages(found, m)) return CommunityResult<ResourceDto>.NotFound("Room or equipment not found.");
                resource = found;
                resource.Edit(r.Name, r.Details, r.Quantity, r.NeedsApproval, r.IsActive);
            }
            else
            {
                if (!Enum.TryParse<ResourceKind>(r.Kind, true, out var kind)) return CommunityResult<ResourceDto>.Invalid("Choose a room or equipment.");
                var (campusId, name, tenantId) = (r.CampusId, r.Name, m.TenantId);
                if (kind == ResourceKind.Room && r.RoomId is { } roomId)
                {
                    if ((await store.TimetableRoomsAsync(m.TenantId, ct)).FirstOrDefault(x => x.RoomId == roomId) is not { } room) return CommunityResult<ResourceDto>.NotFound("Room not found.");
                    if ((await store.ResourcesAsync(m.TenantId, ct)).Any(x => x.RoomId == roomId)) return CommunityResult<ResourceDto>.Conflict("That room can be booked already.");
                    campusId = room.CampusId;
                    if (string.IsNullOrWhiteSpace(name)) name = room.Name;
                }
                if (campusId is { } c)
                {
                    if (await community.CampusAsync(c, ct) is not { } campus || (m.TenantId is { } t && campus.TenantId != t)) return CommunityResult<ResourceDto>.Invalid("Campus not found.");
                    tenantId ??= campus.TenantId;
                }
                if (!OwnCampus(m, campusId)) return CommunityResult<ResourceDto>.Invalid("Choose one of your campuses.");
                if (tenantId is null) return CommunityResult<ResourceDto>.Invalid("Choose a campus.");
                resource = new BookableResource(tenantId, campusId, kind, r.RoomId, name, r.Details, r.Quantity, r.NeedsApproval);
                store.Add(resource);
            }
        }
        catch (ArgumentException ex) { return CommunityResult<ResourceDto>.Invalid(ex.Plain()); }
        await store.SaveAsync(ct);
        return CommunityResult<ResourceDto>.Success((await DtosAsync([resource], m, ct))[0], id is null ? 201 : 200);
    }

    /// <summary>Makes every room of the timetable (of one campus, or all the admin's) bookable. Returns how many were added.</summary>
    public async Task<CommunityResult<int>> AddTimetableRoomsAsync(CommunityMember m, AddTimetableRoomsRequest r, CancellationToken ct = default)
    {
        var manage = await ManageAsync(m, ct);
        if (!manage.Ok) return CommunityResult<int>.Forbidden(manage.Error!);
        var added = 0;
        var tenants = new Dictionary<Guid, Guid?>();
        foreach (var room in manage.Value!.OtherRooms.Where(x => r.CampusId is null || x.CampusId == r.CampusId))
        {
            var tenantId = m.TenantId;
            if (tenantId is null && room.CampusId is { } c)
            {
                if (!tenants.TryGetValue(c, out tenantId)) tenants[c] = tenantId = (await community.CampusAsync(c, ct))?.TenantId;
            }
            if (tenantId is null) continue;
            store.Add(new BookableResource(tenantId, room.CampusId, ResourceKind.Room, room.RoomId, room.Name.Length > BookableResource.MaxNameLength ? room.Name[..BookableResource.MaxNameLength] : room.Name, null, 1, r.NeedsApproval));
            added++;
        }
        await store.SaveAsync(ct);
        return CommunityResult<int>.Success(added);
    }

    private async Task TellAsync(IReadOnlyList<Guid> userIds, string title, string body, CancellationToken ct)
    {
        if (notifications is null || userIds.Count == 0) return;
        try { await notifications.SendSystemAsync(title, body, NotificationType.Facilities, userIds.Distinct().ToList(), ct); }
        catch (Exception ex) when (ex is not OperationCanceledException) { logger?.LogWarning(ex, "A booking notification could not be sent."); }
    }
}
