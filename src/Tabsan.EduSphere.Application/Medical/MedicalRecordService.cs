using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Tabsan.EduSphere.Application.Interfaces;
using Tabsan.EduSphere.Domain.Auditing;
using Tabsan.EduSphere.Domain.Interfaces;
using Tabsan.EduSphere.Domain.Medical;
using Tabsan.EduSphere.Domain.Notifications;

namespace Tabsan.EduSphere.Application.Medical;

/// <summary>
/// Student medical records. Who sees what:
/// <list type="bullet">
/// <item>Admins (their school; SuperAdmins every school): the whole record; they add, change and remove anything, check what
/// parents added, and record sick-bay visits (the family is told). Every look at a record and every change is audited.</item>
/// <item>Teachers: only the alerts (allergies and moderate or worse conditions, what to do, medicines kept at school) of
/// the students they teach — never the history.</item>
/// <item>Parents: their own children's whole record; they add conditions and medicines (marked "from parent" until the
/// school checks them) and keep the doctor's details up to date.</item>
/// </list>
/// Medical data is never given to the AI features.
/// </summary>
public sealed class MedicalRecordService(IMedicalStore store, INotificationService? notifications = null, IAuditService? audit = null,
    ILogger<MedicalRecordService>? logger = null)
{
    /// <summary>A medicine the school keeps counts as "expiring soon" this many days before its expiry date.</summary>
    public const int ExpiringDays = 30;
    /// <summary>The family is told this many days before the school's supply expires.</summary>
    public const int TellFamilyDays = 14;

    private readonly ILogger _logger = logger ?? NullLogger<MedicalRecordService>.Instance;

    // ── Who may see a student ─────────────────────────────────────────────────────────────────

    private async Task<(MedicalStudent? Student, bool Staff)> AccessAsync(MedicalActor actor, Guid studentProfileId, CancellationToken ct)
    {
        var students = await store.StudentsAsync([studentProfileId], ct);
        if (!students.TryGetValue(studentProfileId, out var s)) return (null, false);
        if (actor.IsAdmin) return (actor.AllSchools || s.TenantId is null || s.TenantId == actor.TenantId ? s : null, true);
        if (actor.IsParent) return ((await store.ChildrenOfAsync(actor.UserId, ct)).Contains(studentProfileId) ? s : null, false);
        return (null, false);
    }

    // ── Admin: the school's students with medical information ─────────────────────────────────

    /// <summary>Admins: students with anything recorded (or, with a search, any matching student) and the medicines the school
    /// keeps that expire within <see cref="ExpiringDays"/> days.</summary>
    public async Task<MedicalResult<MedicalOverviewDto>> OverviewAsync(MedicalActor actor, string? query, DateTime now, CancellationToken ct = default)
    {
        if (!actor.IsAdmin) return MedicalResult<MedicalOverviewDto>.Forbidden("Medical records are kept by the school's administrators.");
        var tenant = actor.AllSchools ? null : actor.TenantId;
        var q = (query ?? "").Trim();
        IReadOnlyList<Guid> ids = q.Length > 0
            ? (await store.SearchStudentsAsync(tenant, q, 50, ct)).Select(s => s.StudentProfileId).ToList()
            : await store.StudentsWithRecordsAsync(tenant, ct);
        var students = await store.StudentsAsync(ids, ct);
        var conditions = await store.ConditionsAsync(ids, ct);
        var medicines = await store.MedicationsAsync(ids, ct);
        var rows = ids.Where(students.ContainsKey).Select(id =>
        {
            var s = students[id];
            var mine = conditions.Where(c => c.StudentProfileId == id).ToList();
            var meds = medicines.Where(m => m.StudentProfileId == id).ToList();
            var top = mine.Count == 0 ? null : mine.Max(c => c.Severity).ToString();
            return new MedicalStudentDto(id, s.Name, s.RegistrationNumber, mine.Count(c => c.IsAlert), meds.Count,
                mine.Any(c => !c.Checked) || meds.Any(m => !m.Checked), top);
        }).OrderByDescending(r => r.ToCheck).ThenByDescending(r => r.TopSeverity is null ? 0 : (int)Enum.Parse<MedicalSeverity>(r.TopSeverity)).ThenBy(r => r.Name).ToList();

        // Expiring medicines: across the school, not only the search.
        var all = q.Length > 0 ? await store.StudentsWithRecordsAsync(tenant, ct) : ids;
        var allMeds = q.Length > 0 ? await store.MedicationsAsync(all, ct) : medicines;
        var expiringMeds = allMeds.Where(m => m.HeldAtSchool && m.ExpiresWithin(now, ExpiringDays)).OrderBy(m => m.ExpiresOn).ToList();
        var names = await store.StudentsAsync(expiringMeds.Select(m => m.StudentProfileId).Distinct().ToList(), ct);
        var expiring = expiringMeds.Select(m => new ExpiringMedicationDto(m.StudentProfileId, names.GetValueOrDefault(m.StudentProfileId)?.Name ?? "",
            m.Id, m.Name, m.ExpiresOn!.Value, m.ExpiresOn.Value < now.Date)).ToList();
        return MedicalResult<MedicalOverviewDto>.Success(new MedicalOverviewDto(rows, expiring));
    }

    /// <summary>A parent's children (to choose whose record to open).</summary>
    public async Task<MedicalResult<IReadOnlyList<MedicalStudentDto>>> ChildrenAsync(MedicalActor actor, CancellationToken ct = default)
    {
        if (!actor.IsParent) return MedicalResult<IReadOnlyList<MedicalStudentDto>>.Forbidden("This list is for parents.");
        var ids = await store.ChildrenOfAsync(actor.UserId, ct);
        var students = await store.StudentsAsync(ids, ct);
        var conditions = await store.ConditionsAsync(ids, ct);
        var medicines = await store.MedicationsAsync(ids, ct);
        return MedicalResult<IReadOnlyList<MedicalStudentDto>>.Success(ids.Where(students.ContainsKey).Select(id => new MedicalStudentDto(id, students[id].Name,
            students[id].RegistrationNumber, conditions.Count(c => c.StudentProfileId == id && c.IsAlert), medicines.Count(m => m.StudentProfileId == id),
            conditions.Any(c => c.StudentProfileId == id && !c.Checked) || medicines.Any(m => m.StudentProfileId == id && !m.Checked), null)).OrderBy(r => r.Name).ToList());
    }

    // ── One student's record ──────────────────────────────────────────────────────────────────

    public async Task<MedicalResult<MedicalRecordDto>> RecordAsync(MedicalActor actor, Guid studentProfileId, DateTime now, CancellationToken ct = default)
    {
        if (actor.IsFaculty) return MedicalResult<MedicalRecordDto>.Forbidden("Teachers see the medical alerts of the students they teach (Medical Alerts).");
        var (student, staff) = await AccessAsync(actor, studentProfileId, ct);
        if (student is null) return MedicalResult<MedicalRecordDto>.NotFound("Student not found.");
        if (staff) await AuditAsync("MedicalRecordViewed", "MedicalRecord", studentProfileId, actor, ct);
        return MedicalResult<MedicalRecordDto>.Success(await BuildAsync(actor, student, staff, now, ct));
    }

    private async Task<MedicalRecordDto> BuildAsync(MedicalActor actor, MedicalStudent s, bool staff, DateTime now, CancellationToken ct)
    {
        var profile = await store.ProfileAsync(s.StudentProfileId, ct);
        var conditions = await store.ConditionsAsync([s.StudentProfileId], ct);
        var medicines = await store.MedicationsAsync([s.StudentProfileId], ct);
        var visits = await store.VisitsAsync(s.StudentProfileId, 50, ct);
        var names = await store.NamesAsync(visits.Select(v => v.RecordedByUserId).Distinct().ToList(), ct);
        return new MedicalRecordDto(s.StudentProfileId, s.Name, s.RegistrationNumber, profile?.DoctorName, profile?.DoctorPhone, profile?.Notes,
            conditions.OrderByDescending(c => c.Severity).ThenBy(c => c.Name).Select(c => new MedicalConditionDto(c.Id, c.Kind.ToString(), c.Name,
                c.Severity.ToString(), c.Symptoms, c.CarePlan, c.Notes, c.FromParent, c.Checked, c.UpdatedAt ?? c.CreatedAt, staff || (c.FromParent && !c.Checked))).ToList(),
            medicines.OrderBy(m => m.Name).Select(m => new MedicationDto(m.Id, m.Name, m.Dosage, m.Instructions, m.HeldAtSchool, m.ExpiresOn,
                m.ExpiresWithin(now, ExpiringDays) && !(m.ExpiresOn < now.Date), m.ExpiresOn < now.Date, m.FromParent, m.Checked, staff || (m.FromParent && !m.Checked))).ToList(),
            visits.Select(v => new SickBayVisitDto(v.Id, v.VisitedAt, v.Complaint, v.Treatment, v.Outcome.ToString(), names.GetValueOrDefault(v.RecordedByUserId), v.ParentsTold)).ToList(),
            staff, true);
    }

    public async Task<MedicalResult<MedicalRecordDto>> SaveProfileAsync(MedicalActor actor, Guid studentProfileId, SaveMedicalProfileRequest r, DateTime now, CancellationToken ct = default)
    {
        var (student, staff) = await AccessAsync(actor, studentProfileId, ct);
        if (student is null) return MedicalResult<MedicalRecordDto>.NotFound("Student not found.");
        var profile = await store.ProfileAsync(studentProfileId, ct);
        if (profile is null) { profile = new MedicalProfile(studentProfileId); store.Add(profile); }
        try { profile.Edit(r.DoctorName, r.DoctorPhone, r.Notes, actor.UserId); }
        catch (ArgumentException ex) { return MedicalResult<MedicalRecordDto>.Invalid(ex.Plain()); }
        await store.SaveAsync(ct);
        await AuditAsync("MedicalProfileSaved", "MedicalRecord", studentProfileId, actor, ct);
        return MedicalResult<MedicalRecordDto>.Success(await BuildAsync(actor, student, staff, now, ct));
    }

    // ── Conditions and allergies ──────────────────────────────────────────────────────────────

    public async Task<MedicalResult<MedicalRecordDto>> SaveConditionAsync(MedicalActor actor, Guid studentProfileId, Guid? id, SaveConditionRequest r, DateTime now, CancellationToken ct = default)
    {
        var (student, staff) = await AccessAsync(actor, studentProfileId, ct);
        if (student is null) return MedicalResult<MedicalRecordDto>.NotFound("Student not found.");
        if (!Enum.TryParse<MedicalKind>(r.Kind, true, out var kind) || !Enum.IsDefined(kind)) return MedicalResult<MedicalRecordDto>.Invalid("Choose a condition or an allergy.");
        if (!Enum.TryParse<MedicalSeverity>(r.Severity, true, out var severity) || !Enum.IsDefined(severity)) return MedicalResult<MedicalRecordDto>.Invalid("Choose how serious it is.");
        try
        {
            if (id is { } existingId)
            {
                var c = await store.ConditionAsync(existingId, ct);
                if (c is null || c.StudentProfileId != studentProfileId) return MedicalResult<MedicalRecordDto>.NotFound("Condition not found.");
                if (!staff && !(c.FromParent && !c.Checked)) return MedicalResult<MedicalRecordDto>.Forbidden("Only the school can change what it has checked. Send the school a message.");
                c.Edit(kind, r.Name ?? "", severity, r.Symptoms, r.CarePlan, r.Notes, actor.UserId);
            }
            else store.Add(new MedicalCondition(studentProfileId, kind, r.Name ?? "", severity, r.Symptoms, r.CarePlan, r.Notes, actor.UserId, fromParent: !staff));
        }
        catch (ArgumentException ex) { return MedicalResult<MedicalRecordDto>.Invalid(ex.Plain()); }
        await store.SaveAsync(ct);
        await AuditAsync("MedicalConditionSaved", "MedicalRecord", studentProfileId, actor, ct);
        return MedicalResult<MedicalRecordDto>.Success(await BuildAsync(actor, student, staff, now, ct));
    }

    public async Task<MedicalResult<MedicalRecordDto>> RemoveConditionAsync(MedicalActor actor, Guid studentProfileId, Guid id, DateTime now, CancellationToken ct = default)
    {
        var (student, staff) = await AccessAsync(actor, studentProfileId, ct);
        if (student is null) return MedicalResult<MedicalRecordDto>.NotFound("Student not found.");
        var c = await store.ConditionAsync(id, ct);
        if (c is null || c.StudentProfileId != studentProfileId) return MedicalResult<MedicalRecordDto>.NotFound("Condition not found.");
        if (!staff && !(c.FromParent && !c.Checked)) return MedicalResult<MedicalRecordDto>.Forbidden("Only the school can remove what it has checked. Send the school a message.");
        store.Remove(c);
        await store.SaveAsync(ct);
        await AuditAsync("MedicalConditionRemoved", "MedicalRecord", studentProfileId, actor, ct);
        return MedicalResult<MedicalRecordDto>.Success(await BuildAsync(actor, student, staff, now, ct));
    }

    // ── Medicines ─────────────────────────────────────────────────────────────────────────────

    public async Task<MedicalResult<MedicalRecordDto>> SaveMedicationAsync(MedicalActor actor, Guid studentProfileId, Guid? id, SaveMedicationRequest r, DateTime now, CancellationToken ct = default)
    {
        var (student, staff) = await AccessAsync(actor, studentProfileId, ct);
        if (student is null) return MedicalResult<MedicalRecordDto>.NotFound("Student not found.");
        try
        {
            if (id is { } existingId)
            {
                var m = await store.MedicationAsync(existingId, ct);
                if (m is null || m.StudentProfileId != studentProfileId) return MedicalResult<MedicalRecordDto>.NotFound("Medicine not found.");
                if (!staff && !(m.FromParent && !m.Checked)) return MedicalResult<MedicalRecordDto>.Forbidden("Only the school can change what it has checked. Send the school a message.");
                m.Edit(r.Name ?? "", r.Dosage, r.Instructions, r.HeldAtSchool, r.ExpiresOn, actor.UserId);
            }
            else store.Add(new StudentMedication(studentProfileId, r.Name ?? "", r.Dosage, r.Instructions, r.HeldAtSchool, r.ExpiresOn, actor.UserId, fromParent: !staff));
        }
        catch (ArgumentException ex) { return MedicalResult<MedicalRecordDto>.Invalid(ex.Plain()); }
        await store.SaveAsync(ct);
        await AuditAsync("MedicationSaved", "MedicalRecord", studentProfileId, actor, ct);
        return MedicalResult<MedicalRecordDto>.Success(await BuildAsync(actor, student, staff, now, ct));
    }

    public async Task<MedicalResult<MedicalRecordDto>> RemoveMedicationAsync(MedicalActor actor, Guid studentProfileId, Guid id, DateTime now, CancellationToken ct = default)
    {
        var (student, staff) = await AccessAsync(actor, studentProfileId, ct);
        if (student is null) return MedicalResult<MedicalRecordDto>.NotFound("Student not found.");
        var m = await store.MedicationAsync(id, ct);
        if (m is null || m.StudentProfileId != studentProfileId) return MedicalResult<MedicalRecordDto>.NotFound("Medicine not found.");
        if (!staff && !(m.FromParent && !m.Checked)) return MedicalResult<MedicalRecordDto>.Forbidden("Only the school can remove what it has checked. Send the school a message.");
        store.Remove(m);
        await store.SaveAsync(ct);
        await AuditAsync("MedicationRemoved", "MedicalRecord", studentProfileId, actor, ct);
        return MedicalResult<MedicalRecordDto>.Success(await BuildAsync(actor, student, staff, now, ct));
    }

    /// <summary>Admins: mark what a parent added as checked.</summary>
    public async Task<MedicalResult<MedicalRecordDto>> CheckAsync(MedicalActor actor, Guid studentProfileId, Guid id, DateTime now, CancellationToken ct = default)
    {
        var (student, staff) = await AccessAsync(actor, studentProfileId, ct);
        if (student is null) return MedicalResult<MedicalRecordDto>.NotFound("Student not found.");
        if (!staff) return MedicalResult<MedicalRecordDto>.Forbidden("Only the school checks medical details.");
        if (await store.ConditionAsync(id, ct) is { } c && c.StudentProfileId == studentProfileId) c.MarkChecked(actor.UserId);
        else if (await store.MedicationAsync(id, ct) is { } m && m.StudentProfileId == studentProfileId) m.MarkChecked(actor.UserId);
        else return MedicalResult<MedicalRecordDto>.NotFound("Not found.");
        await store.SaveAsync(ct);
        await AuditAsync("MedicalEntryChecked", "MedicalRecord", studentProfileId, actor, ct);
        return MedicalResult<MedicalRecordDto>.Success(await BuildAsync(actor, student, staff, now, ct));
    }

    // ── Sick bay ──────────────────────────────────────────────────────────────────────────────

    /// <summary>Admins record a sick-bay visit; the student's parents are told.</summary>
    public async Task<MedicalResult<MedicalRecordDto>> RecordVisitAsync(MedicalActor actor, Guid studentProfileId, RecordSickBayRequest r, DateTime now, CancellationToken ct = default)
    {
        var (student, staff) = await AccessAsync(actor, studentProfileId, ct);
        if (student is null) return MedicalResult<MedicalRecordDto>.NotFound("Student not found.");
        if (!staff) return MedicalResult<MedicalRecordDto>.Forbidden("Only the school records sick-bay visits.");
        if (!Enum.TryParse<SickBayOutcome>(r.Outcome, true, out var outcome) || !Enum.IsDefined(outcome)) return MedicalResult<MedicalRecordDto>.Invalid("Choose how the visit ended.");
        SickBayVisit visit;
        try { visit = new SickBayVisit(studentProfileId, r.VisitedAt ?? now, r.Complaint ?? "", r.Treatment, outcome, actor.UserId, now); }
        catch (ArgumentException ex) { return MedicalResult<MedicalRecordDto>.Invalid(ex.Plain()); }
        store.Add(visit);
        await store.SaveAsync(ct);
        var parents = await store.ParentUserIdsAsync(studentProfileId, ct);
        if (parents.Count > 0 && notifications is not null)
        {
            var (title, body) = VisitMessage(student.Name, visit);
            try { await notifications.SendSystemAsync(title, body, NotificationType.Health, parents, ct); visit.MarkTold(parents.Count); await store.SaveAsync(ct); }
            catch (Exception ex) when (ex is not OperationCanceledException) { _logger.LogWarning(ex, "Sick-bay notification failed."); }
        }
        await AuditAsync("SickBayVisitRecorded", "MedicalRecord", studentProfileId, actor, ct);
        return MedicalResult<MedicalRecordDto>.Success(await BuildAsync(actor, student, staff, now, ct));
    }

    public static (string Title, string Body) VisitMessage(string student, SickBayVisit v)
    {
        var outcome = v.Outcome switch
        {
            SickBayOutcome.ReturnedToClass => "went back to class",
            SickBayOutcome.RestedThenReturned => "rested and then went back to class",
            SickBayOutcome.CollectedByFamily => "was collected by the family",
            _ => "was sent to hospital"
        };
        var what = v.Treatment is null ? "" : $" What we did: {v.Treatment}.";
        return ($"{student} visited the sick bay", $"{student} came to the sick bay on {v.VisitedAt.ToString("ddd d MMM", System.Globalization.CultureInfo.InvariantCulture)} ({v.Complaint}).{what} {student} {outcome}. " +
            "See More › Children › Medical details in the EduSphere app.");
    }

    // ── Alerts for teachers and excursion lists ───────────────────────────────────────────────

    /// <summary>Teachers: alerts for the students they teach; admins: for every student of their school with an alert.</summary>
    public async Task<MedicalResult<IReadOnlyList<MedicalAlertDto>>> AlertsAsync(MedicalActor actor, CancellationToken ct = default)
    {
        IReadOnlyList<Guid> ids;
        if (actor.IsAdmin) ids = await store.StudentsWithRecordsAsync(actor.AllSchools ? null : actor.TenantId, ct);
        else if (actor.IsFaculty) ids = await store.StudentsTaughtByAsync(actor.UserId, ct);
        else return MedicalResult<IReadOnlyList<MedicalAlertDto>>.Forbidden("Medical alerts are for staff.");
        return MedicalResult<IReadOnlyList<MedicalAlertDto>>.Success(await AlertsForAsync(ids, ct));
    }

    /// <summary>The alerts of the given students (only those with any): for rolls and excursion lists the caller may already see.</summary>
    public async Task<IReadOnlyList<MedicalAlertDto>> AlertsForAsync(IReadOnlyCollection<Guid> studentProfileIds, CancellationToken ct = default)
    {
        if (studentProfileIds.Count == 0) return [];
        var conditions = (await store.ConditionsAsync(studentProfileIds, ct)).Where(c => c.IsAlert).ToList();
        var medicines = (await store.MedicationsAsync(studentProfileIds, ct)).Where(m => m.HeldAtSchool).ToList();
        var ids = conditions.Select(c => c.StudentProfileId).Concat(medicines.Select(m => m.StudentProfileId)).Distinct().ToList();
        var students = await store.StudentsAsync(ids, ct);
        return ids.Where(students.ContainsKey).Select(id => new MedicalAlertDto(id, students[id].Name, students[id].RegistrationNumber,
                conditions.Where(c => c.StudentProfileId == id).OrderByDescending(c => c.Severity)
                    .Select(c => new MedicalAlertItemDto(c.Kind.ToString(), c.Name, c.Severity.ToString(), c.CarePlan)).ToList(),
                medicines.Where(m => m.StudentProfileId == id).Select(m => m.Name + (m.Dosage is null ? "" : $" ({m.Dosage})")).ToList()))
            .OrderByDescending(a => a.Alerts.Count == 0 ? 0 : a.Alerts.Max(x => (int)Enum.Parse<MedicalSeverity>(x.Severity))).ThenBy(a => a.Student).ToList();
    }

    // ── Daily: medicines running out ──────────────────────────────────────────────────────────

    /// <summary>Tells families once when a medicine the school keeps expires within <see cref="TellFamilyDays"/> days.</summary>
    public async Task<int> NotifyExpiringAsync(DateTime now, CancellationToken ct = default)
    {
        var due = await store.ExpiringToTellAsync(now.Date.AddDays(TellFamilyDays), ct);
        if (due.Count == 0) return 0;
        var students = await store.StudentsAsync(due.Select(m => m.StudentProfileId).Distinct().ToList(), ct);
        foreach (var m in due)
        {
            var parents = await store.ParentUserIdsAsync(m.StudentProfileId, ct);
            if (parents.Count > 0 && notifications is not null)
            {
                var name = students.GetValueOrDefault(m.StudentProfileId)?.Name ?? "Your child";
                var when = m.ExpiresOn!.Value.ToString("d MMM yyyy", System.Globalization.CultureInfo.InvariantCulture);
                try
                {
                    await notifications.SendSystemAsync($"{name}'s {m.Name} at school expires soon",
                        $"The {m.Name} the school keeps for {name} expires on {when}. Please send a new supply and update the date in the EduSphere app (More › Children › Medical details).",
                        NotificationType.Health, parents, ct);
                }
                catch (Exception ex) when (ex is not OperationCanceledException) { _logger.LogWarning(ex, "Medicine expiry notification failed."); continue; }
            }
            m.MarkExpiryNotified(now);
        }
        await store.SaveAsync(ct);
        return due.Count;
    }

    private Task AuditAsync(string action, string entity, Guid id, MedicalActor actor, CancellationToken ct)
        => audit is null ? Task.CompletedTask : audit.LogAsync(new AuditLog(action, entity, id.ToString(), actorUserId: actor.UserId, actorRole: actor.Role), ct);
}
