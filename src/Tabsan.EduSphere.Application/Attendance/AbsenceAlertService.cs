using Microsoft.Extensions.Configuration;
using Tabsan.EduSphere.Application.Interfaces;
using Tabsan.EduSphere.Domain.Attendance;
using Tabsan.EduSphere.Domain.Notifications;

namespace Tabsan.EduSphere.Application.Attendance;

public sealed record AbsenceActor(Guid UserId, string Role, Guid? TenantId)
{
    public bool IsAdmin => Role is "SuperAdmin" or "Admin";
    public bool IsStaff => IsAdmin || Role == "Faculty";
}

/// <summary>A student's absences or late arrivals on one day that the family has not been told about yet.</summary>
public sealed record PendingAbsence(Guid StudentProfileId, DateTime Date, int Absent, int Late, IReadOnlyList<Guid> OfferingIds);

public sealed record AbsenceStudent(Guid StudentProfileId, string Name, string RegistrationNumber, Guid? TenantId);

public sealed record AbsenceNoticeDto(Guid Id, Guid StudentProfileId, string Student, string RegistrationNumber, DateTime Date, bool WasAbsent,
    int AbsentCount, int LateCount, string Courses, string Status, string? Reason, string? Note, string? ExplainedBy, DateTime? ExplainedAt,
    string? ReviewNote, string? ReviewedBy, DateTime? ReviewedAt, int ParentsTold, bool CanExplain, bool CanReview);

public sealed record ExplainAbsenceRequest(string? Reason, string? Note);
public sealed record ReviewAbsenceRequest(bool Accept, string? Note);

public sealed record AbsenceResult<T>(bool Ok, int Status, T? Value, string? Error)
{
    public static AbsenceResult<T> Success(T value) => new(true, 200, value, null);
    public static AbsenceResult<T> Invalid(string error) => new(false, 400, default, error);
    public static AbsenceResult<T> Forbidden(string error) => new(false, 403, default, error);
    public static AbsenceResult<T> NotFound(string error) => new(false, 404, default, error);
}

/// <summary>Reads and keeps absence notices (Infrastructure: the database). Reads by id are tracked.</summary>
public interface IAbsenceStore
{
    /// <summary>Absent/late marks made between <paramref name="since"/> and <paramref name="until"/> for days from
    /// <paramref name="fromDate"/>, grouped by student and day, that have no notice yet.</summary>
    Task<IReadOnlyList<PendingAbsence>> PendingAsync(DateTime since, DateTime until, DateTime fromDate, CancellationToken ct = default);
    Task<IReadOnlyDictionary<Guid, string>> CourseTitlesAsync(IReadOnlyCollection<Guid> offeringIds, CancellationToken ct = default);
    Task<IReadOnlyDictionary<Guid, AbsenceStudent>> StudentsAsync(IReadOnlyCollection<Guid> studentProfileIds, CancellationToken ct = default);
    Task<IReadOnlyList<Guid>> ParentUserIdsAsync(Guid studentProfileId, CancellationToken ct = default);
    /// <summary>A student themself, or a parent's linked children.</summary>
    Task<IReadOnlyList<Guid>> StudentsForAsync(Guid userId, string role, CancellationToken ct = default);
    /// <summary>The students a teacher teaches (enrolled in their courses).</summary>
    Task<IReadOnlyList<Guid>> StudentsTaughtByAsync(Guid facultyUserId, CancellationToken ct = default);
    Task<List<AbsenceNotice>> NoticesAsync(IReadOnlyCollection<Guid>? studentProfileIds, Guid? tenantId, DateTime fromDate, CancellationToken ct = default);
    Task<AbsenceNotice?> NoticeAsync(Guid id, CancellationToken ct = default);
    /// <summary>Turns the day's "Absent" marks of a student into "Excused" (an accepted explanation); returns how many.</summary>
    Task<int> ExcuseAsync(Guid studentProfileId, DateTime date, Guid byUserId, string remark, CancellationToken ct = default);
    Task<IReadOnlyDictionary<Guid, string>> NamesAsync(IReadOnlyCollection<Guid> userIds, CancellationToken ct = default);
    void Add(object entity);
    Task SaveAsync(CancellationToken ct = default);
}

/// <summary>
/// Absence alerts: parents are told the same day when their child is marked absent (or late) — once per child per day,
/// after a short wait so a teacher can correct a mistake — and explain the absence from the app. The school accepts the
/// explanation (the day's absences then count as excused) or not.
/// Settings: AbsenceAlerts:Enabled (true), AbsenceAlerts:DelayMinutes (30), AbsenceAlerts:IncludeLate (true).
/// </summary>
public sealed class AbsenceAlertService(IAbsenceStore store, INotificationService notifications, IConfiguration config)
{
    /// <summary>How far back the notices list goes.</summary>
    public const int ListDays = 60;

    private bool Enabled => !bool.TryParse(config["AbsenceAlerts:Enabled"], out var on) || on;
    private int DelayMinutes => int.TryParse(config["AbsenceAlerts:DelayMinutes"], out var m) && m >= 0 ? m : 30;
    private bool IncludeLate => !bool.TryParse(config["AbsenceAlerts:IncludeLate"], out var late) || late;

    /// <summary>Tells the parents of every student marked absent or late (and not told yet); returns how many notices.</summary>
    public async Task<int> NotifyDueAsync(DateTime now, CancellationToken ct = default)
    {
        if (!Enabled) return 0;
        // Only marks made in the last day count, so turning the alerts on never sends old absences.
        var pending = (await store.PendingAsync(now.AddDays(-1), now.AddMinutes(-DelayMinutes), now.Date.AddDays(-1), ct))
            .Where(p => p.Absent > 0 || (IncludeLate && p.Late > 0)).ToList();
        if (pending.Count == 0) return 0;

        var titles = await store.CourseTitlesAsync(pending.SelectMany(p => p.OfferingIds).Distinct().ToList(), ct);
        var students = await store.StudentsAsync(pending.Select(p => p.StudentProfileId).Distinct().ToList(), ct);
        var sent = 0;
        foreach (var p in pending)
        {
            var parents = await store.ParentUserIdsAsync(p.StudentProfileId, ct);
            var courses = p.OfferingIds.Select(o => titles.GetValueOrDefault(o)).Where(t => t is not null).Select(t => t!).ToList();
            var late = IncludeLate ? p.Late : 0;
            var notice = new AbsenceNotice(p.StudentProfileId, p.Date, p.Absent, late, courses, parents.Count, now);
            store.Add(notice);
            await store.SaveAsync(ct); // one notice per student and day, kept even when no parent is linked
            if (parents.Count > 0)
            {
                var name = students.TryGetValue(p.StudentProfileId, out var s) ? s.Name : "Your child";
                var (title, body) = Message(name, notice);
                await notifications.SendSystemAsync(title, body, NotificationType.AttendanceAlert, parents, ct);
            }
            sent++;
        }
        return sent;
    }

    /// <summary>The parent's message (English; the app shows notifications as the server writes them).</summary>
    public static (string Title, string Body) Message(string student, AbsenceNotice n)
    {
        var day = n.Date.ToString("ddd d MMM", System.Globalization.CultureInfo.InvariantCulture);
        var what = n.WasAbsent ? "absent" : "late";
        var where = n.Courses.Length > 0 ? $" ({n.Courses})" : "";
        var title = $"{student} was marked {what} on {day}";
        var body = n.WasAbsent
            ? $"{student} was marked absent from {n.AbsentCount} class(es){where} on {day}" + (n.LateCount > 0 ? $" and late to {n.LateCount}" : "") +
              ". If you know why, explain the absence in the EduSphere app: More › Attendance."
            : $"{student} arrived late to {n.LateCount} class(es){where} on {day}. You can explain it in the EduSphere app: More › Attendance.";
        return (title, body);
    }

    /// <summary>A parent's children's (or a student's own) notices from the last <see cref="ListDays"/> days.</summary>
    public async Task<AbsenceResult<IReadOnlyList<AbsenceNoticeDto>>> MineAsync(AbsenceActor actor, DateTime now, CancellationToken ct = default)
    {
        if (actor.Role is not ("Parent" or "Student")) return AbsenceResult<IReadOnlyList<AbsenceNoticeDto>>.Forbidden("This list is for families.");
        var students = await store.StudentsForAsync(actor.UserId, actor.Role, ct);
        if (students.Count == 0) return AbsenceResult<IReadOnlyList<AbsenceNoticeDto>>.Success([]);
        var notices = await store.NoticesAsync(students, null, now.Date.AddDays(-ListDays), ct);
        return AbsenceResult<IReadOnlyList<AbsenceNoticeDto>>.Success(await DtosAsync(actor, notices, ct));
    }

    /// <summary>Notices for staff: admins see their school's, teachers the students they teach. Optional status filter.</summary>
    public async Task<AbsenceResult<IReadOnlyList<AbsenceNoticeDto>>> ListAsync(AbsenceActor actor, string? status, DateTime now, CancellationToken ct = default)
    {
        if (!actor.IsStaff) return AbsenceResult<IReadOnlyList<AbsenceNoticeDto>>.Forbidden("This page is for staff.");
        AbsenceNoticeStatus? wanted = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<AbsenceNoticeStatus>(status, true, out var s)) return AbsenceResult<IReadOnlyList<AbsenceNoticeDto>>.Invalid("Unknown status.");
            wanted = s;
        }
        IReadOnlyList<Guid>? taught = actor.IsAdmin ? null : await store.StudentsTaughtByAsync(actor.UserId, ct);
        if (taught is { Count: 0 }) return AbsenceResult<IReadOnlyList<AbsenceNoticeDto>>.Success([]);
        var notices = await store.NoticesAsync(taught, actor.Role == "SuperAdmin" && actor.TenantId is null ? null : actor.TenantId, now.Date.AddDays(-ListDays), ct);
        if (wanted is not null) notices = notices.Where(n => n.Status == wanted).ToList();
        return AbsenceResult<IReadOnlyList<AbsenceNoticeDto>>.Success(await DtosAsync(actor, notices, ct));
    }

    /// <summary>A parent (of the student) explains an absence.</summary>
    public async Task<AbsenceResult<AbsenceNoticeDto>> ExplainAsync(AbsenceActor actor, Guid id, ExplainAbsenceRequest request, DateTime now, CancellationToken ct = default)
    {
        if (actor.Role != "Parent") return AbsenceResult<AbsenceNoticeDto>.Forbidden("Only a parent can explain an absence.");
        var notice = await store.NoticeAsync(id, ct);
        if (notice is null || !(await store.StudentsForAsync(actor.UserId, actor.Role, ct)).Contains(notice.StudentProfileId))
            return AbsenceResult<AbsenceNoticeDto>.NotFound("Absence not found.");
        if (!Enum.TryParse<AbsenceReason>(request.Reason, true, out var reason) || !Enum.IsDefined(reason))
            return AbsenceResult<AbsenceNoticeDto>.Invalid("Choose a reason.");
        try { notice.Explain(reason, request.Note, actor.UserId, now); }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException) { return AbsenceResult<AbsenceNoticeDto>.Invalid(ex.Message); }
        await store.SaveAsync(ct);
        return AbsenceResult<AbsenceNoticeDto>.Success((await DtosAsync(actor, [notice], ct))[0]);
    }

    /// <summary>Staff accept an explanation (the day's absences become excused) or not.</summary>
    public async Task<AbsenceResult<AbsenceNoticeDto>> ReviewAsync(AbsenceActor actor, Guid id, ReviewAbsenceRequest request, DateTime now, CancellationToken ct = default)
    {
        if (!actor.IsStaff) return AbsenceResult<AbsenceNoticeDto>.Forbidden("Only staff can decide on an explanation.");
        var notice = await store.NoticeAsync(id, ct);
        if (notice is null || !await CanSeeAsync(actor, notice, ct)) return AbsenceResult<AbsenceNoticeDto>.NotFound("Absence not found.");
        try { notice.Review(request.Accept, request.Note, actor.UserId, now); }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException) { return AbsenceResult<AbsenceNoticeDto>.Invalid(ex.Message); }
        await store.SaveAsync(ct);
        if (request.Accept)
            await store.ExcuseAsync(notice.StudentProfileId, notice.Date, actor.UserId, "Explanation accepted: " + (notice.Reason?.ToString() ?? ""), ct);
        return AbsenceResult<AbsenceNoticeDto>.Success((await DtosAsync(actor, [notice], ct))[0]);
    }

    private async Task<bool> CanSeeAsync(AbsenceActor actor, AbsenceNotice notice, CancellationToken ct)
    {
        if (actor.IsAdmin)
        {
            if (actor.Role == "SuperAdmin" && actor.TenantId is null) return true;
            var s = await store.StudentsAsync([notice.StudentProfileId], ct);
            return s.TryGetValue(notice.StudentProfileId, out var st) && (st.TenantId is null || st.TenantId == actor.TenantId);
        }
        return (await store.StudentsTaughtByAsync(actor.UserId, ct)).Contains(notice.StudentProfileId);
    }

    private async Task<IReadOnlyList<AbsenceNoticeDto>> DtosAsync(AbsenceActor actor, IReadOnlyList<AbsenceNotice> notices, CancellationToken ct)
    {
        var students = await store.StudentsAsync(notices.Select(n => n.StudentProfileId).Distinct().ToList(), ct);
        var names = await store.NamesAsync(notices.SelectMany(n => new[] { n.ExplainedByUserId, n.ReviewedByUserId }).Where(x => x is not null).Select(x => x!.Value).Distinct().ToList(), ct);
        return notices.OrderByDescending(n => n.Date).ThenBy(n => students.GetValueOrDefault(n.StudentProfileId)?.Name)
            .Select(n =>
            {
                var s = students.GetValueOrDefault(n.StudentProfileId);
                var decided = n.Status is AbsenceNoticeStatus.Accepted or AbsenceNoticeStatus.NotAccepted;
                return new AbsenceNoticeDto(n.Id, n.StudentProfileId, s?.Name ?? "", s?.RegistrationNumber ?? "", n.Date, n.WasAbsent, n.AbsentCount, n.LateCount,
                    n.Courses, n.Status.ToString(), n.Reason?.ToString(), n.Note,
                    n.ExplainedByUserId is { } e ? names.GetValueOrDefault(e) : null, n.ExplainedAt, n.ReviewNote,
                    n.ReviewedByUserId is { } r ? names.GetValueOrDefault(r) : null, n.ReviewedAt, n.ParentsTold,
                    CanExplain: actor.Role == "Parent" && !decided, CanReview: actor.IsStaff);
            }).ToList();
    }
}
