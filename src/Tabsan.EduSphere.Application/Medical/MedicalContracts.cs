using Tabsan.EduSphere.Domain.Medical;

namespace Tabsan.EduSphere.Application.Medical;

public sealed record MedicalActor(Guid UserId, string Role, Guid? TenantId)
{
    public bool IsSuperAdmin => Role == "SuperAdmin";
    public bool IsAdmin => Role is "SuperAdmin" or "Admin";
    public bool IsFaculty => Role == "Faculty";
    public bool IsParent => Role == "Parent";
    /// <summary>A SuperAdmin not limited to one school.</summary>
    public bool AllSchools => IsSuperAdmin && TenantId is null;
}

public sealed record MedicalStudent(Guid StudentProfileId, Guid UserId, string Name, string RegistrationNumber, Guid? TenantId);

public sealed record MedicalConditionDto(Guid Id, string Kind, string Name, string Severity, string? Symptoms, string? CarePlan, string? Notes,
    bool FromParent, bool Checked, DateTime UpdatedAt, bool CanEdit);

public sealed record MedicationDto(Guid Id, string Name, string? Dosage, string? Instructions, bool HeldAtSchool, DateTime? ExpiresOn,
    bool ExpiringSoon, bool Expired, bool FromParent, bool Checked, bool CanEdit);

public sealed record SickBayVisitDto(Guid Id, DateTime VisitedAt, string Complaint, string? Treatment, string Outcome, string? RecordedBy, int ParentsTold);

public sealed record MedicalRecordDto(Guid StudentProfileId, string Student, string RegistrationNumber, string? DoctorName, string? DoctorPhone,
    string? Notes, IReadOnlyList<MedicalConditionDto> Conditions, IReadOnlyList<MedicationDto> Medications, IReadOnlyList<SickBayVisitDto> Visits,
    bool IsStaff, bool CanEdit);

/// <summary>What staff need to know about a student on a roll or excursion list: alerts only, no history.</summary>
public sealed record MedicalAlertItemDto(string Kind, string Name, string Severity, string? CarePlan);

public sealed record MedicalAlertDto(Guid StudentProfileId, string Student, string RegistrationNumber, IReadOnlyList<MedicalAlertItemDto> Alerts,
    IReadOnlyList<string> MedicinesAtSchool);

/// <summary>A student in the admin's list: how many alerts, and whether a parent added something to check.</summary>
public sealed record MedicalStudentDto(Guid StudentProfileId, string Name, string RegistrationNumber, int Alerts, int Medicines, bool ToCheck,
    string? TopSeverity);

public sealed record ExpiringMedicationDto(Guid StudentProfileId, string Student, Guid MedicationId, string Name, DateTime ExpiresOn, bool Expired);

public sealed record MedicalOverviewDto(IReadOnlyList<MedicalStudentDto> Students, IReadOnlyList<ExpiringMedicationDto> Expiring);

public sealed record SaveConditionRequest(string? Kind, string? Name, string? Severity, string? Symptoms, string? CarePlan, string? Notes);
public sealed record SaveMedicationRequest(string? Name, string? Dosage, string? Instructions, bool HeldAtSchool, DateTime? ExpiresOn);
public sealed record SaveMedicalProfileRequest(string? DoctorName, string? DoctorPhone, string? Notes);
public sealed record RecordSickBayRequest(DateTime? VisitedAt, string? Complaint, string? Treatment, string? Outcome);

public sealed record MedicalResult<T>(bool Ok, int Status, T? Value, string? Error)
{
    public static MedicalResult<T> Success(T value) => new(true, 200, value, null);
    public static MedicalResult<T> Invalid(string error) => new(false, 400, default, error);
    public static MedicalResult<T> Forbidden(string error) => new(false, 403, default, error);
    public static MedicalResult<T> NotFound(string error) => new(false, 404, default, error);
}

/// <summary>Medical records in the database. Reads by id are tracked.</summary>
public interface IMedicalStore
{
    Task<IReadOnlyDictionary<Guid, MedicalStudent>> StudentsAsync(IReadOnlyCollection<Guid> studentProfileIds, CancellationToken ct = default);
    /// <summary>Students of a school (null = every school) whose name or registration number contains the text.</summary>
    Task<IReadOnlyList<MedicalStudent>> SearchStudentsAsync(Guid? tenantId, string query, int take, CancellationToken ct = default);
    /// <summary>Students of a school (null = every school) who have any condition, allergy or medicine recorded.</summary>
    Task<IReadOnlyList<Guid>> StudentsWithRecordsAsync(Guid? tenantId, CancellationToken ct = default);
    Task<IReadOnlyList<Guid>> ChildrenOfAsync(Guid parentUserId, CancellationToken ct = default);
    Task<IReadOnlyList<Guid>> StudentsTaughtByAsync(Guid facultyUserId, CancellationToken ct = default);
    Task<IReadOnlyList<Guid>> ParentUserIdsAsync(Guid studentProfileId, CancellationToken ct = default);
    Task<List<MedicalCondition>> ConditionsAsync(IReadOnlyCollection<Guid> studentProfileIds, CancellationToken ct = default);
    Task<List<StudentMedication>> MedicationsAsync(IReadOnlyCollection<Guid> studentProfileIds, CancellationToken ct = default);
    Task<MedicalProfile?> ProfileAsync(Guid studentProfileId, CancellationToken ct = default);
    Task<List<SickBayVisit>> VisitsAsync(Guid studentProfileId, int take, CancellationToken ct = default);
    Task<MedicalCondition?> ConditionAsync(Guid id, CancellationToken ct = default);
    Task<StudentMedication?> MedicationAsync(Guid id, CancellationToken ct = default);
    /// <summary>Medicines the school keeps that expire on or before the date and whose family has not been told yet.</summary>
    Task<List<StudentMedication>> ExpiringToTellAsync(DateTime until, CancellationToken ct = default);
    Task<IReadOnlyDictionary<Guid, string>> NamesAsync(IReadOnlyCollection<Guid> userIds, CancellationToken ct = default);
    void Add(object entity);
    void Remove(object entity);
    Task SaveAsync(CancellationToken ct = default);
}
