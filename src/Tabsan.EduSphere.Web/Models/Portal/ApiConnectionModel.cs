using Tabsan.EduSphere.Application.DTOs.Analytics;

namespace Tabsan.EduSphere.Web.Models.Portal;

public class ApiConnectionModel
{
    public string ApiBaseUrl { get; set; } = string.Empty;
    public string AccessToken { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
    public Guid? DefaultDepartmentId { get; set; }
}

/// <summary>The course a page opens with when none is chosen, and where it belongs.</summary>
public sealed record SuggestedOfferingItem(Guid Id, Guid CourseId, Guid DepartmentId, Guid? TenantId, Guid? CampusId, Guid? FacultyUserId, string? SemesterName, Guid SemesterId = default, int InstitutionType = 0);

public class LookupItem
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int? InstitutionType { get; set; }
}

public class FacultyLookupItem
{
    public Guid Id { get; set; }
    public string DisplayName { get; set; } = string.Empty;
}

public class RoomLookupItem
{
    public Guid Id { get; set; }
    public Guid BuildingId { get; set; }
    public string BuildingName { get; set; } = string.Empty;
    public string Number { get; set; } = string.Empty;
}

public class TimetableSummaryItem
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public int SemesterNumber { get; set; }
    public bool IsPublished { get; set; }
}

public class TimetableEntryItem
{
    public Guid Id { get; set; }
    public int DayOfWeek { get; set; }
    public string DayName { get; set; } = string.Empty;
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public string SubjectName { get; set; } = string.Empty;
    public string? FacultyName { get; set; }
    public string? BuildingName { get; set; }
    public string? RoomNumber { get; set; }
}

public class TimetableDetailsItem
{
    public Guid Id { get; set; }
    public Guid DepartmentId { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public Guid AcademicProgramId { get; set; }
    public string ProgramName { get; set; } = string.Empty;
    public Guid SemesterId { get; set; }
    public string SemesterName { get; set; } = string.Empty;
    public int SemesterNumber { get; set; }
    public DateTime EffectiveDate { get; set; }
    public string Title { get; set; } = string.Empty;
    public bool IsPublished { get; set; }
    public List<TimetableEntryItem> Entries { get; set; } = new();
}

public class TeacherTimetableEntryItem
{
    public Guid TimetableId { get; set; }
    public Guid EntryId { get; set; }
    public string TimetableTitle { get; set; } = string.Empty;
    public int DayOfWeek { get; set; }
    public string DayName { get; set; } = string.Empty;
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public string ProgramCode { get; set; } = string.Empty;
    public string SemesterName { get; set; } = string.Empty;
    public int SemesterNumber { get; set; }
    public string SubjectName { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public string? BuildingName { get; set; }
    public string? RoomNumber { get; set; }
}

public class CreateTimetableForm
{
    public Guid DepartmentId { get; set; }
    public Guid AcademicProgramId { get; set; }
    public Guid SemesterId { get; set; }
    public int SemesterNumber { get; set; } = 1;
    public DateTime EffectiveDate { get; set; } = DateTime.Today;
}

public class AddTimetableEntryForm
{
    public Guid TimetableId { get; set; }
    public int DayOfWeek { get; set; } = 1;
    public TimeOnly StartTime { get; set; } = new(9, 0);
    public TimeOnly EndTime { get; set; } = new(10, 0);
    public Guid? CourseId { get; set; }
    public Guid? FacultyUserId { get; set; }
    public Guid? RoomId { get; set; }
    public Guid? BuildingId { get; set; }
    public string SubjectName { get; set; } = string.Empty;
    public string? FacultyName { get; set; }
    public string? RoomNumber { get; set; }
}

public class TimetableAdminPageModel
{
    public bool IsConnected { get; set; }
    public string? Message { get; set; }
    public ApiConnectionModel Connection { get; set; } = new();
    public SessionIdentity? Identity { get; set; }
    public CreateTimetableForm CreateForm { get; set; } = new();
    public AddTimetableEntryForm EntryForm { get; set; } = new();

    public Guid? SelectedTenantId { get; set; }
    public Guid? SelectedCampusId { get; set; }
    public Guid? SelectedDepartmentId { get; set; }

    public List<TenantItem> Tenants { get; set; } = new();
    public List<CampusItem> Campuses { get; set; } = new();

    public List<LookupItem> Departments { get; set; } = new();
    public List<LookupItem> Programs { get; set; } = new();
    public List<LookupItem> Semesters { get; set; } = new();
    public List<LookupItem> Courses { get; set; } = new();
    public List<FacultyLookupItem> Faculty { get; set; } = new();
    public List<LookupItem> Buildings { get; set; } = new();
    public List<RoomLookupItem> Rooms { get; set; } = new();

    public List<TimetableSummaryItem> Timetables { get; set; } = new();
    public TimetableDetailsItem? SelectedTimetable { get; set; }
}

public class TimetableStudentPageModel
{
    public bool IsConnected { get; set; }
    public string? Message { get; set; }
    public SessionIdentity? Identity { get; set; }
    public Guid? SelectedTenantId { get; set; }
    public Guid? SelectedCampusId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? SelectedTimetableId { get; set; }
    public int? SelectedDayOfWeek { get; set; }
    public List<TenantItem> Tenants { get; set; } = new();
    public List<CampusItem> Campuses { get; set; } = new();
    public List<LookupItem> Departments { get; set; } = new();
    public List<TimetableSummaryItem> Timetables { get; set; } = new();
    public TimetableDetailsItem? SelectedTimetable { get; set; }
}

public class TimetableTeacherPageModel
{
    public bool IsConnected { get; set; }
    public string? Message { get; set; }
    public SessionIdentity? Identity { get; set; }
    public Guid? SelectedTenantId { get; set; }
    public Guid? SelectedCampusId { get; set; }
    public Guid? SelectedDepartmentId { get; set; }
    public Guid? SelectedFacultyUserId { get; set; }
    public bool IncludeInactive { get; set; }
    public List<TenantItem> Tenants { get; set; } = new();
    public List<CampusItem> Campuses { get; set; } = new();
    public List<LookupItem> Departments { get; set; } = new();
    public List<FacultyLookupItem> Faculty { get; set; } = new();
    public List<TeacherTimetableEntryItem> Entries { get; set; } = new();
}

// =============================================================================
// Building / Room view models
// =============================================================================

public class BuildingItem
{
    public Guid Id { get; set; }
    public Guid? TenantId { get; set; }
    public Guid? CampusId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}

public class RoomItem
{
    public Guid Id { get; set; }
    public Guid? TenantId { get; set; }
    public Guid? CampusId { get; set; }
    public Guid BuildingId { get; set; }
    public string BuildingName { get; set; } = string.Empty;
    public string BuildingCode { get; set; } = string.Empty;
    public string Number { get; set; } = string.Empty;
    public int? Capacity { get; set; }
    public bool IsActive { get; set; }
}

public class BuildingFormModel
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public Guid? TenantId { get; set; }
    public Guid? CampusId { get; set; }
}

public class RoomFormModel
{
    public Guid BuildingId { get; set; }
    public string Number { get; set; } = string.Empty;
    public int? Capacity { get; set; }
}

public class BuildingsPageModel
{
    public bool IsConnected { get; set; }
    public string? Message { get; set; }
    public SessionIdentity? Identity { get; set; }
    public Guid? SelectedTenantId { get; set; }
    public Guid? SelectedCampusId { get; set; }
    public List<TenantItem> Tenants { get; set; } = new();
    public List<CampusItem> Campuses { get; set; } = new();
    public List<BuildingItem> Buildings { get; set; } = new();
    public BuildingFormModel CreateForm { get; set; } = new();
    public BuildingItem? SelectedBuilding { get; set; }
    public BuildingFormModel EditForm { get; set; } = new();
}

public class RoomsPageModel
{
    public bool IsConnected { get; set; }
    public string? Message { get; set; }
    public SessionIdentity? Identity { get; set; }
    public Guid? SelectedTenantId { get; set; }
    public Guid? SelectedCampusId { get; set; }
    public Guid? SelectedBuildingId { get; set; }
    public List<TenantItem> Tenants { get; set; } = new();
    public List<CampusItem> Campuses { get; set; } = new();
    public List<BuildingItem> Buildings { get; set; } = new();
    public List<RoomItem> Rooms { get; set; } = new();
    public RoomFormModel CreateForm { get; set; } = new();
    public RoomItem? SelectedRoom { get; set; }
    public RoomFormModel EditForm { get; set; } = new();
}

// =============================================================================
// Session identity (decoded from JWT on connection save)
// =============================================================================

public class SessionIdentity
{
    /// <summary>The signed-in user's id (the token's sub). Pages compare it with owners ("your ticket", "your reply").</summary>
    public Guid? UserId { get; set; }
    public string? UserName { get; set; }
    public string? Email { get; set; }
    public List<string> Roles { get; set; } = new();
    public int? InstitutionType { get; set; }
    public Guid? TenantId { get; set; }
    public Guid? CampusId { get; set; }
    public bool MustChangePassword { get; set; }
    public string? ProfilePicturePath { get; set; }

    public bool IsAdmin => Roles.Contains("Admin") || Roles.Contains("SuperAdmin");
    public bool IsSuperAdmin => Roles.Contains("SuperAdmin");
    public bool IsFinance => Roles.Contains("Finance");
    public bool IsFaculty => Roles.Contains("Faculty");
    public bool IsStudent => Roles.Contains("Student");
    /// <summary>Parents have no portal pages: they follow their children in the mobile app (Portal/Start tells them so).</summary>
    public bool IsParent => Roles.Contains("Parent");
}

/// <summary>Portal/Start: where users land when no menu page is open to them.</summary>
public class StartPageModel
{
    public bool IsParent { get; set; }
    /// <summary>Why the user was sent here (an access-denied or API-unavailable message), if any.</summary>
    public string? Message { get; set; }
}

public class ForceChangePasswordPageModel
{
    public bool IsConnected { get; set; }
    public string? Message { get; set; }
}

public class UserSettingsUserItem
{
    public Guid Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? FullName { get; set; }
    public string? FatherName { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Address { get; set; }
    public string? ProfilePicturePath { get; set; }
    public bool IsActive { get; set; }
    public Guid? TenantId { get; set; }
    public Guid? CampusId { get; set; }
    public Guid? DepartmentId { get; set; }
    public string? DepartmentName { get; set; }
    public Guid? CourseId { get; set; }
    public string? CourseName { get; set; }
}

public class UserSettingsFormModel
{
    public string? Email { get; set; }
    public string? FullName { get; set; }
    public string? FatherName { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Address { get; set; }
    public string CurrentPassword { get; set; } = string.Empty;
    public string NewPassword { get; set; } = string.Empty;
    public string ConfirmNewPassword { get; set; } = string.Empty;
}

public class UserSettingsPageModel
{
    public bool IsConnected { get; set; }
    public string? Message { get; set; }
    public SessionIdentity? Identity { get; set; }
    public Guid? CurrentUserId { get; set; }
    public bool IsSuperAdmin => Identity?.IsSuperAdmin ?? false;
    public bool IsAdmin => Identity?.IsAdmin ?? false;
    public bool CanManageUsers => IsAdmin || IsSuperAdmin;
    public bool CanResetPasswords => IsAdmin || IsSuperAdmin;
    public Guid? SelectedUserId { get; set; }
    public Guid? SelectedTenantId { get; set; }
    public Guid? SelectedCampusId { get; set; }
    public Guid? SelectedDepartmentId { get; set; }
    public Guid? SelectedCourseId { get; set; }
    public List<TenantItem> Tenants { get; set; } = new();
    public List<CampusItem> Campuses { get; set; } = new();
    public List<LookupItem> Departments { get; set; } = new();
    public List<LookupItem> Courses { get; set; } = new();
    public List<UserSettingsUserItem> Users { get; set; } = new();
    public UserSettingsUserItem? SelectedUser { get; set; }
    public UserSettingsFormModel Form { get; set; } = new();
}

public class TwoFactorSettingsPageModel
{
    public bool IsConnected { get; set; }
    public string? Message { get; set; }
    public Guid? CurrentUserId { get; set; }
    public bool TwoFactorEnabled { get; set; }
    public bool HasStoredSecret { get; set; }
    public string? Issuer { get; set; }
    public string? AccountName { get; set; }
    public string? ManualKey { get; set; }
    public string? ProvisioningUri { get; set; }
    public string? QrCodeDataUrl { get; set; }

    // Plan M1.5 — linked single sign-on accounts (shown only when the SSO module is available).
    public bool SsoAvailable { get; set; }
    public List<Tabsan.EduSphere.Web.Services.SsoLinkApiModel> SsoLinks { get; set; } = new();
}

// =============================================================================
// Phase 22: External Integrations
// =============================================================================

public class LibraryConfigPageModel
{
    public bool IsConnected { get; set; }
    public string? Message  { get; set; }
    public string? CatalogueUrl { get; set; }
    public string? ApiToken     { get; set; }
    public string? LoanApiUrl   { get; set; }
}

public class AccreditationTemplatesPageModel
{
    public bool IsConnected { get; set; }
    public string? Message  { get; set; }
    public List<AccreditationTemplateRow> Templates { get; set; } = new();
    public AccreditationTemplateFormModel CreateForm { get; set; } = new();
    public AccreditationTemplateFormModel? EditForm  { get; set; }
}

public class AccreditationTemplateRow
{
    public Guid     Id                { get; set; }
    public string   Name              { get; set; } = string.Empty;
    public string?  Description       { get; set; }
    public string   Format            { get; set; } = "CSV";
    public string?  FieldMappingsJson { get; set; }
    public bool     IsActive          { get; set; }
    public DateTime CreatedAt         { get; set; }
}

public class AccreditationTemplateFormModel
{
    public Guid?   Id                { get; set; }
    public string  Name              { get; set; } = string.Empty;
    public string? Description       { get; set; }
    public string  Format            { get; set; } = "CSV";
    public string? FieldMappingsJson { get; set; }
    public bool    IsActive          { get; set; } = true;
}

// ── Phase 23 — Institution Policy ────────────────────────────────────────────
public class InstitutionPolicyPageModel
{
    public bool    IsConnected      { get; set; }
    public string? Message          { get; set; }
    public bool    IncludeSchool     { get; set; }
    public bool    IncludeCollege    { get; set; }
    public bool    IncludeUniversity { get; set; } = true;
}

public class StudentProfileSummaryItem
{
    public Guid Id { get; set; }
    public string RegistrationNumber { get; set; } = "";
    public string? FullName { get; set; }
    public Guid DepartmentId { get; set; }
    public string DepartmentName { get; set; } = "";
    public int CurrentSemesterNumber { get; set; }
    public int TotalSemesters { get; set; }
    public int InstitutionType { get; set; }
    public Guid? TenantId { get; set; }
    public Guid? CampusId { get; set; }
}

// ── Sidebar Settings ──────────────────────────────────────────────────────────

public class SidebarMenuItemWebModel
{
    public Guid   Id            { get; set; }
    public string Key           { get; set; } = string.Empty;
    public string Name          { get; set; } = string.Empty;
    public string Purpose       { get; set; } = string.Empty;
    public Guid?  ParentId      { get; set; }
    public int    DisplayOrder  { get; set; }
    public bool   IsActive      { get; set; }
    public bool   IsSystemMenu  { get; set; }

    /// <summary>Keyed by role name.</summary>
    public Dictionary<string, bool> RoleAccesses { get; set; } = new();
    public List<SidebarMenuItemWebModel> SubMenus { get; set; } = new();
}

public class SidebarSettingsPageModel
{
    public bool IsConnected { get; set; }
    public string? Message  { get; set; }
    public List<SidebarMenuItemWebModel> TopLevelMenus { get; set; } = new();
}

public class AuditLogWebItem
{
    public long Id { get; set; }
    public DateTime OccurredAt { get; set; }
    public string Action { get; set; } = string.Empty;
    public string EntityName { get; set; } = string.Empty;
    public string? EntityId { get; set; }
    public Guid? ActorUserId { get; set; }
    public string? ActorRole { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public string? DeviceInfo { get; set; }
    public string? OldValuesJson { get; set; }
    public string? NewValuesJson { get; set; }
}

public class AuditLogSearchResultWebModel
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
    public int TotalCount { get; set; }
    public List<AuditLogWebItem> Items { get; set; } = new();
}

public class AuditLogsPageModel
{
    public bool IsConnected { get; set; }
    public string? Message { get; set; }

    public string? Query { get; set; }
    public Guid? ActorUserId { get; set; }
    public string? Action { get; set; }
    public string? EntityName { get; set; }
    public DateTime? FromUtc { get; set; }
    public DateTime? ToUtc { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;

    public int TotalCount { get; set; }
    public List<AuditLogWebItem> Logs { get; set; } = new();
}

// ── License Update ────────────────────────────────────────────────────────────

public class LicenseUpdatePageModel
{
    public bool    IsConnected   { get; set; }
    public string? Message       { get; set; }
    // Current license details (null when no license is loaded)
    public string? Status        { get; set; }
    public string? LicenseType   { get; set; }
    public DateTime? ActivatedAt { get; set; }
    public DateTime? ExpiresAt   { get; set; }
    public DateTime? UpdatedAt   { get; set; }
    public int?    RemainingDays { get; set; }
}

// ── Theme Settings ────────────────────────────────────────────────────────────

public class ThemeOption
{
    public string Key         { get; init; } = "";
    public string DisplayName { get; init; } = "";
    public string PreviewColor{ get; init; } = "#0d6efd"; // representative accent colour
}

public class ThemeSettingsPageModel
{
    public bool    IsConnected   { get; set; }
    public string? Message       { get; set; }
    public string? CurrentTheme  { get; set; }
    public List<ThemeOption> Themes { get; set; } = new()
    {
        new() { Key = "",              DisplayName = "Default (Bootstrap)",  PreviewColor = "#0d6efd" },
        new() { Key = "ocean_blue",    DisplayName = "Ocean Blue",           PreviewColor = "#0277bd" },
        new() { Key = "emerald_forest",DisplayName = "Emerald Forest",       PreviewColor = "#2e7d32" },
        new() { Key = "sunset_orange", DisplayName = "Sunset Orange",        PreviewColor = "#e64a19" },
        new() { Key = "royal_purple",  DisplayName = "Royal Purple",         PreviewColor = "#6a1b9a" },
        new() { Key = "midnight_dark", DisplayName = "Midnight Dark",        PreviewColor = "#1a1a2e" },
        new() { Key = "rose_gold",     DisplayName = "Rose Gold",            PreviewColor = "#c2185b" },
        new() { Key = "arctic_teal",   DisplayName = "Arctic Teal",          PreviewColor = "#00796b" },
        new() { Key = "sand_dune",     DisplayName = "Sand Dune",            PreviewColor = "#6d4c41" },
        new() { Key = "slate_grey",    DisplayName = "Slate Grey",           PreviewColor = "#455a64" },
        new() { Key = "crimson",       DisplayName = "Crimson",              PreviewColor = "#c62828" },
        new() { Key = "ivory_classic", DisplayName = "Ivory Classic",        PreviewColor = "#5d4037" },
        new() { Key = "cobalt_night",  DisplayName = "Cobalt Night",         PreviewColor = "#1565c0" },
        new() { Key = "olive_grove",   DisplayName = "Olive Grove",          PreviewColor = "#558b2f" },
        new() { Key = "cosmic_violet", DisplayName = "Cosmic Violet",        PreviewColor = "#7b1fa2" },
        // Final-Touches Phase 5 Stage 5.4 — 5 new themes added below
        new() { Key = "steel_blue",    DisplayName = "Steel Blue",           PreviewColor = "#2b6cb0" },
        new() { Key = "forest_green",  DisplayName = "Forest Green",         PreviewColor = "#15803d" },
        new() { Key = "amber_gold",    DisplayName = "Amber Gold",           PreviewColor = "#b45309" },
        new() { Key = "warm_copper",   DisplayName = "Warm Copper",          PreviewColor = "#c2410c" },
        new() { Key = "indigo_dusk",   DisplayName = "Indigo Dusk",          PreviewColor = "#4f46e5" },
        // P1-S6-01 — 10 additional themes
        new() { Key = "neon_mint",      DisplayName = "Neon Mint",           PreviewColor = "#059669" },
        new() { Key = "sakura_pink",    DisplayName = "Sakura Pink",         PreviewColor = "#db2777" },
        new() { Key = "golden_hour",    DisplayName = "Golden Hour",         PreviewColor = "#d97706" },
        new() { Key = "deep_navy",      DisplayName = "Deep Navy",           PreviewColor = "#0284c7" },
        new() { Key = "lavender_mist",  DisplayName = "Lavender Mist",       PreviewColor = "#7c3aed" },
        new() { Key = "rust_canyon",    DisplayName = "Rust Canyon",         PreviewColor = "#ea580c" },
        new() { Key = "glacier_ice",    DisplayName = "Glacier Ice",         PreviewColor = "#0891b2" },
        new() { Key = "graphite_pro",   DisplayName = "Graphite Pro",        PreviewColor = "#52525b" },
        new() { Key = "spring_blossom", DisplayName = "Spring Blossom",      PreviewColor = "#16a34a" },
        new() { Key = "dusk_fire",      DisplayName = "Dusk Fire",           PreviewColor = "#c2410c" },
    };
}

// ── Report Settings ───────────────────────────────────────────────────────────

public class ReportDefinitionWebModel
{
    public Guid          Id            { get; set; }
    public string        Key           { get; set; } = "";
    public string        Name          { get; set; } = "";
    public string        Purpose       { get; set; } = "";
    public bool          IsActive      { get; set; }
    public List<string>  AssignedRoles { get; set; } = new();
}

public class ReportSettingsPageModel
{
    public bool IsConnected { get; set; }
    public string? Message  { get; set; }
    public List<ReportDefinitionWebModel> Reports { get; set; } = new();
}

public class CreateReportForm
{
    public string Key     { get; set; } = "";
    public string Name    { get; set; } = "";
    public string Purpose { get; set; } = "";
}

// ── Module Settings ───────────────────────────────────────────────────────────

public class ModuleSettingsWebModel
{
    public Guid         Id            { get; set; }
    public string       Key           { get; set; } = "";
    public string       Name          { get; set; } = "";
    public bool         IsMandatory   { get; set; }
    public bool         IsActive      { get; set; }
    public List<string> AssignedRoles { get; set; } = new();
}

public class ModuleSettingsPageModel
{
    public bool IsConnected { get; set; }
    public string? Message  { get; set; }
    public List<ModuleSettingsWebModel> Modules { get; set; } = new();
}

// ── Result Calculation ───────────────────────────────────────────────────────

public class ResultCalculationGpaRuleItem
{
    public Guid? Id { get; set; }
    public decimal GradePoint { get; set; }
    public decimal MinimumScore { get; set; }
    public int DisplayOrder { get; set; }
}

public class ResultCalculationComponentRuleItem
{
    public Guid? Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Weightage { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; } = true;
}

public class ResultCalculationSettingsPageModel
{
    public bool IsConnected { get; set; }
    public string? Message { get; set; }
    public int SelectedInstitutionType { get; set; }
    public List<ResultCalculationGpaRuleItem> GpaRules { get; set; } = new();
    public List<ResultCalculationComponentRuleItem> ComponentRules { get; set; } = new();
}

// ── Notifications ─────────────────────────────────────────────────────────────

public class NotificationItem
{
    public Guid     Id               { get; set; }
    public string   Title            { get; set; } = "";
    public string?  Body             { get; set; }
    public string   NotificationType { get; set; } = "";
    public bool     IsRead           { get; set; }
    public DateTime CreatedAt        { get; set; }
}

public class NotificationsPageModel
{
    public bool   IsConnected  { get; set; }
    public string? Message     { get; set; }
    public List<NotificationItem> Notifications { get; set; } = new();
    public int    UnreadCount  { get; set; }
    /// <summary>Plan M19.6: the person's email summary (null when it could not be loaded).</summary>
    public Tabsan.EduSphere.Application.Notifications.EmailDigestDto? Digest { get; set; }
}

// ── Students ──────────────────────────────────────────────────────────────────

public class StudentItem
{
    public Guid   Id                 { get; set; }
    public string RegistrationNumber { get; set; } = "";
    public string FullName           { get; set; } = "";
    public string? Email             { get; set; }
    public string DepartmentName     { get; set; } = "";
    public string ProgramName        { get; set; } = "";
    public int    SemesterNumber     { get; set; }
    public string Status             { get; set; } = "Active";
}

public class StudentsPageModel
{
    public bool   IsConnected          { get; set; }
    public string? Message             { get; set; }
    public SessionIdentity? Identity     { get; set; }
    public List<TenantItem> Tenants                { get; set; } = new();
    public List<CampusItem> Campuses               { get; set; } = new();
    public List<CertificateInstitutionOption> AvailableInstitutionTypes { get; set; } = new();
    public int?  SelectedInstitutionType { get; set; }
    public Guid?  SelectedTenantId     { get; set; }
    public Guid?  SelectedCampusId     { get; set; }
    public List<StudentItem>  Students    { get; set; } = new();
    public List<LookupItem>   Departments { get; set; } = new();
    public Guid?  SelectedDepartmentId { get; set; }
}

// ── Departments ───────────────────────────────────────────────────────────────

public class DepartmentItem
{
    public Guid   Id       { get; set; }
    public Guid?  TenantId { get; set; }
    public Guid?  CampusId { get; set; }
    public string Name     { get; set; } = "";
    public string Code     { get; set; } = "";
    public bool   IsActive { get; set; }
    public int    InstitutionType { get; set; }
}

public class AdminUserLookupItem
{
    public Guid Id { get; set; }
    public string UserName { get; set; } = "";
    public string? Email { get; set; }
    public bool IsActive { get; set; }
    public int? InstitutionType { get; set; }
}

public class DepartmentsPageModel
{
    public bool   IsConnected { get; set; }
    public string? Message    { get; set; }
    public SessionIdentity? Identity { get; set; }
    public Guid? SelectedTenantId { get; set; }
    public Guid? SelectedCampusId { get; set; }
    public List<TenantItem> Tenants { get; set; } = new();
    public List<CampusItem> Campuses { get; set; } = new();
    public List<DepartmentItem> Departments { get; set; } = new();
    public List<AdminUserLookupItem> AdminUsers { get; set; } = new();
    public Guid? SelectedAdminUserId { get; set; }
    public List<Guid> AssignedDepartmentIds { get; set; } = new();
}

public class ProgramItem
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string Code { get; set; } = "";
    public Guid DepartmentId { get; set; }
    public Guid? TenantId { get; set; }
    public Guid? CampusId { get; set; }
    public string DepartmentName { get; set; } = "";
    public int TotalSemesters { get; set; }
    public bool IsActive { get; set; }
}

public class ProgramsPageModel
{
    public bool IsConnected { get; set; }
    public string? Message { get; set; }
    public SessionIdentity? Identity { get; set; }
    public Guid? SelectedTenantId { get; set; }
    public Guid? SelectedCampusId { get; set; }
    public Guid? SelectedDepartmentId { get; set; }
    public List<TenantItem> Tenants { get; set; } = new();
    public List<CampusItem> Campuses { get; set; } = new();
    public List<LookupItem> Departments { get; set; } = new();
    public List<ProgramItem> Programs { get; set; } = new();
}

public class AdminUsersPageModel
{
    public bool IsConnected { get; set; }
    public string? Message { get; set; }
    public List<AdminUserLookupItem> AdminUsers { get; set; } = new();
    public List<DepartmentItem> Departments { get; set; } = new();
    public Guid? SelectedAdminUserId { get; set; }
    public List<Guid> AssignedDepartmentIds { get; set; } = new();
}

public class TenantItem
{
    public Guid Id { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public bool IsActive { get; set; }
}

public class CampusItem
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public bool IsActive { get; set; }
}

public class TenantManagementPageModel
{
    public bool IsConnected { get; set; }
    public string? Message { get; set; }
    public List<TenantItem> Tenants { get; set; } = new();
}

public class CampusManagementPageModel
{
    public bool IsConnected { get; set; }
    public string? Message { get; set; }
    public Guid? SelectedTenantId { get; set; }
    public List<TenantItem> Tenants { get; set; } = new();
    public List<CampusItem> Campuses { get; set; } = new();
}

public class UserImportResultItem
{
    public int TotalRows { get; set; }
    public int Imported { get; set; }
    public int Duplicates { get; set; }
    public int Errors { get; set; }
    public List<string> ErrorDetails { get; set; } = new();
}

public class UserImportPageModel
{
    public bool IsConnected { get; set; }
    public string? Message { get; set; }
    public SessionIdentity? Identity { get; set; }
    public Guid? SelectedTenantId { get; set; }
    public Guid? SelectedCampusId { get; set; }
    public List<TenantItem> Tenants { get; set; } = new();
    public List<CampusItem> Campuses { get; set; } = new();
    public string? GeneratedSampleFileName { get; set; }
    public UserImportResultItem? Result { get; set; }
    public SingleUserFormModel SingleUserForm { get; set; } = new();
    public List<LookupItem> AvailableDepartments { get; set; } = new();
    public List<LookupItem> AvailableCourses { get; set; } = new();
    public List<ProgramItem> AvailablePrograms { get; set; } = new();
}

public class SingleUserFormModel
{
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Role { get; set; } = "Student";
    public string? DepartmentId { get; set; }
    public string? CourseId { get; set; }
    /// <summary>Student only: the program the student is admitted to (creates the student profile).</summary>
    public string? ProgramId { get; set; }
    /// <summary>Student only: optional; defaults to the username in capitals.</summary>
    public string? RegistrationNumber { get; set; }
    public string? InstitutionType { get; set; }
    public string? MobileNumber { get; set; }
    public string? CampusAssignments { get; set; }
    public string? Address { get; set; }
}

// ── Courses ───────────────────────────────────────────────────────────────────

public class CourseItem
{
    public Guid   Id             { get; set; }
    public string Title          { get; set; } = "";
    public string Code           { get; set; } = "";
    public Guid   DepartmentId   { get; set; }
    public Guid?  TenantId       { get; set; }
    public Guid?  CampusId       { get; set; }
    public int    InstitutionType { get; set; }
    public string DepartmentName { get; set; } = "";
    public int    CreditHours    { get; set; }
    // Final-Touches Phase 19 Stage 19.1/19.2 — extended course fields
    public bool   HasSemesters   { get; set; } = true;
    public int?   TotalSemesters { get; set; }
    public int?   DurationValue  { get; set; }
    public string? DurationUnit  { get; set; }
    public string GradingType    { get; set; } = "GPA";
}

public class CourseOfferingItem
{
    public Guid   Id          { get; set; }
    public Guid   CourseId    { get; set; }
    public Guid   SemesterId  { get; set; }
    public Guid   DepartmentId { get; set; }
    public Guid?  TenantId    { get; set; }
    public Guid?  CampusId    { get; set; }
    public int    InstitutionType { get; set; }
    public string CourseTitle { get; set; } = "";
    public string CourseCode  { get; set; } = "";
    public string FacultyName { get; set; } = "";
    public string SemesterName{ get; set; } = "";
    public bool   IsActive    { get; set; }
}

public class CoursesPageModel
{
    public bool   IsConnected { get; set; }
    public string? Message    { get; set; }
    public SessionIdentity? Identity { get; set; }
    public List<CourseItem>         Courses     { get; set; } = new();
    public List<CourseOfferingItem> Offerings   { get; set; } = new();
    public List<TenantItem>         Tenants     { get; set; } = new();
    public List<CampusItem>         Campuses    { get; set; } = new();
    public List<LookupItem>         Departments { get; set; } = new();
    public List<LookupItem>         Semesters   { get; set; } = new();
    public List<FacultyLookupItem>  Faculty     { get; set; } = new();
    public int? SelectedInstitutionType { get; set; }
    public string OfferingPeriodLabel { get; set; } = "Semester";
    public Guid?  SelectedTenantId { get; set; }
    public Guid?  SelectedCampusId { get; set; }
    public Guid?  SelectedDepartmentId { get; set; }
}

// ── Assignments ───────────────────────────────────────────────────────────────

public class AssignmentItem
{
    public Guid      Id                   { get; set; }
    public Guid?     TenantId             { get; set; }
    public Guid?     CampusId             { get; set; }
    public string    Title                { get; set; } = "";
    public string?   Description          { get; set; }
    public DateTime? DueDate              { get; set; }
    public decimal   TotalMarks           { get; set; }
    public bool      IsActive             { get; set; } = true;
    public bool      IsPublished          { get; set; }
    public string    CourseOfferingTitle  { get; set; } = "";
    public int       SubmissionCount      { get; set; }
    // For student view
    public bool      IsSubmitted          { get; set; }
    public decimal?  MarksAwarded         { get; set; }
}

public class SubmissionItem
{
    public Guid     Id                   { get; set; }
    public string   StudentName          { get; set; } = "";
    public string   RegistrationNumber   { get; set; } = "";
    public string?  Comments             { get; set; }
    public DateTime SubmittedAt          { get; set; }
    public bool     IsGraded             { get; set; }
    public decimal? MarksAwarded         { get; set; }
    public string?  FeedbackFromFaculty  { get; set; }
}

public class MyAssignmentSubmissionItem
{
    public Guid      AssignmentId   { get; set; }
    public string    Status         { get; set; } = "";
    public decimal?  MarksAwarded   { get; set; }
    public DateTime  SubmittedAt    { get; set; }
}

public class AssignmentsPageModel
{
    public bool   IsConnected          { get; set; }
    public string? Message             { get; set; }
    public SessionIdentity? Identity   { get; set; }
    public Guid? SelectedTenantId      { get; set; }
    public Guid? SelectedCampusId      { get; set; }
    public Guid? SelectedDepartmentId  { get; set; }
    public bool IncludeInactive        { get; set; }
    public List<TenantItem> Tenants    { get; set; } = new();
    public List<CampusItem> Campuses   { get; set; } = new();
    public List<LookupItem> Departments { get; set; } = new();
    public List<AssignmentItem>  Assignments     { get; set; } = new();
    public List<SubmissionItem>  Submissions     { get; set; } = new();
    public List<LookupItem>      CourseOfferings { get; set; } = new();
    public List<LookupItem>      SemesterOptions { get; set; } = new();
    public Guid?  SelectedAssignmentId  { get; set; }
    public Guid?  SelectedOfferingId   { get; set; }
    public string? SelectedSemesterName { get; set; }
}

// ── Attendance ────────────────────────────────────────────────────────────────

public class AttendanceRecordItem
{
    public Guid     Id                { get; set; }
    public Guid     StudentProfileId  { get; set; }
    public string   StudentName       { get; set; } = "";
    public string   RegistrationNumber { get; set; } = "";
    public DateTime Date              { get; set; }
    public string   Status            { get; set; } = ""; // Present / Absent / Late / Excused
    public bool     IsCorrected       { get; set; }
}

public class AttendanceSummaryItem
{
    public Guid   StudentId            { get; set; }
    public string StudentName          { get; set; } = "";
    public string RegistrationNumber   { get; set; } = "";
    public string CourseName           { get; set; } = "";
    public int    TotalClasses         { get; set; }
    public int    PresentCount         { get; set; }
    public double AttendancePercentage { get; set; }
}

public class AttendancePageModel
{
    public bool   IsConnected        { get; set; }
    public string? Message           { get; set; }
    public List<string> MessageDetails { get; set; } = new();
    public List<AttendanceRecordItem>  Records         { get; set; } = new();
    public List<AttendanceSummaryItem> Summary         { get; set; } = new();
    public List<AttendanceSummaryItem> LowAttendance   { get; set; } = new();
    public List<TenantItem> Tenants                    { get; set; } = new();
    public List<CampusItem> Campuses                   { get; set; } = new();
    public List<LookupItem> Departments                { get; set; } = new();
    public List<LookupItem> Courses                    { get; set; } = new();
    public List<LookupItem> SemesterOptions            { get; set; } = new();
    public List<LookupItem>            CourseOfferings { get; set; } = new();
    public List<LookupItem> Students                   { get; set; } = new();
    public List<EnrollmentRosterItem>  Roster          { get; set; } = new();
    public Guid?  SelectedOfferingId { get; set; }
    public Guid?  SelectedTenantId   { get; set; }
    public Guid?  SelectedCampusId   { get; set; }
    public Guid?  SelectedDepartmentId { get; set; }
    public Guid?  SelectedCourseId     { get; set; }
    public Guid?  SelectedStudentId    { get; set; }
    public string? SelectedSemesterName { get; set; }
    public string PeriodLabel { get; set; } = "Semester";
    public int? SelectedInstitutionType { get; set; }
    public List<CertificateInstitutionOption> AvailableInstitutionTypes { get; set; } = new();
    public string? ImportReportToken { get; set; }
    public bool CanSaveAttendance =>
        SelectedOfferingId.HasValue
        && SelectedDepartmentId.HasValue
        && SelectedCourseId.HasValue;

    public string SaveAttendanceDisabledReason =>
        "Select department, course, and subject offering before saving attendance.";
}

// ── Results ───────────────────────────────────────────────────────────────────

public class ResultItem
{
    public Guid   Id                 { get; set; }
    // Used by the per-row Promote button in the Results table to identify the student.
    public Guid   StudentProfileId   { get; set; }
    public Guid   CourseOfferingId   { get; set; }
    public string ResultType         { get; set; } = "";
    public string CourseName         { get; set; } = "";
    public string CourseCode         { get; set; } = "";
    public decimal? MarksObtained    { get; set; }
    public decimal MaxMarks          { get; set; }
    // GPA grade point (University results); School and College results have none.
    public decimal? GradePoint       { get; set; }
    // Only set for the synthetic FYP row (its final result); API results carry a grade point instead.
    public string? LetterGrade       { get; set; }
    public bool   IsPublished        { get; set; }
    public string SemesterName       { get; set; } = "";
    public string StudentName        { get; set; } = "";
    public string RegistrationNumber { get; set; } = "";
}

public class ResultsPageModel
{
    public bool   IsConnected { get; set; }
    public string? Message    { get; set; }
    public List<string> MessageDetails { get; set; } = new();
    public SessionIdentity? Identity { get; set; }
    public List<TenantItem> Tenants { get; set; } = new();
    public List<CampusItem> Campuses { get; set; } = new();
    public List<LookupItem> Departments { get; set; } = new();
    public List<LookupItem> Courses { get; set; } = new();
    public List<LookupItem> Subjects { get; set; } = new();
    public List<LookupItem> ExamTypeOptions { get; set; } = new();
    public List<ResultItem>              Results  { get; set; } = new();
    public List<LookupItem>              Offerings { get; set; } = new();
    public List<LookupItem>              SemesterOptions { get; set; } = new();
    public List<EnrollmentRosterItem>    Roster    { get; set; } = new();
    public List<ResultModificationRequestItem> PendingModificationRequests { get; set; } = new();
    public List<ResultModificationRequestItem> MyModificationRequests { get; set; } = new();
    public List<ChangeRequestItem> MyRecheckRequests { get; set; } = new();
    public double? Cgpa       { get; set; }
    public Guid?  SelectedOfferingId { get; set; }
    public Guid?  SelectedTenantId { get; set; }
    public Guid?  SelectedCampusId { get; set; }
    public Guid? SelectedDepartmentId { get; set; }
    public Guid? SelectedCourseId { get; set; }
    public Guid? SelectedSubjectOfferingId { get; set; }
    public string? SelectedExamType { get; set; }
    public Guid? SelectedStudentId { get; set; }
    public string? SelectedSection { get; set; }
    public string? SelectedBatch { get; set; }
    public string? SelectedSemesterName { get; set; }
    public string PeriodLabel { get; set; } = "Semester";
    public int? SelectedInstitutionType { get; set; }
    public List<CertificateInstitutionOption> AvailableInstitutionTypes { get; set; } = new();
    public string? ImportReportToken { get; set; }
    public bool CanWriteResults =>
        SelectedOfferingId.HasValue
        && SelectedDepartmentId.HasValue
        && SelectedCourseId.HasValue
        && SelectedSubjectOfferingId.HasValue;

    public bool CanPublishResults =>
        CanWriteResults
        && (Identity?.IsAdmin == true || Identity?.IsSuperAdmin == true);

    public string SaveResultDisabledReason =>
        "Select department, course and subject to enter results.";

    public string PublishResultDisabledReason =>
        CanWriteResults
            ? "Final publish requires Admin/SuperAdmin approval."
            : SaveResultDisabledReason;
}

public class ResultModificationRequestItem
{
    public Guid Id { get; set; }
    public string ModificationType { get; set; } = string.Empty;
    public Guid RecordId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string ProposedData { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public string? AdminNotes { get; set; }
    public DateTime? ReviewedAt { get; set; }
}

public class ChangeRequestItem
{
    public Guid Id { get; set; }
    public string ChangeDescription { get; set; } = string.Empty;
    public string NewData { get; set; } = string.Empty;
    public string? Reason { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public string? AdminNotes { get; set; }
    public DateTime? ReviewedAt { get; set; }
}

// ── Quizzes ───────────────────────────────────────────────────────────────────

public class QuizItem
{
    public Guid      Id                   { get; set; }
    public string    Title                { get; set; } = "";
    public string?   Description          { get; set; }
    public bool      IsPublished          { get; set; }
    public bool      IsActive             { get; set; }
    public DateTime? AvailableFrom        { get; set; }
    public DateTime? AvailableTo          { get; set; }
    public int       MaxAttempts          { get; set; }
    public int?      TimeLimitMinutes     { get; set; }
    public int       QuestionCount        { get; set; }
    public string    CourseOfferingTitle  { get; set; } = "";
    // Student view extras
    public int       MyAttemptCount       { get; set; }
    public int?      BestScore            { get; set; }
}

public class QuizAttemptItem
{
    public Guid      Id           { get; set; }
    public Guid      QuizId       { get; set; }
    public string    QuizTitle    { get; set; } = "";
    public DateTime  StartedAt    { get; set; }
    public DateTime? SubmittedAt  { get; set; }
    public string    Status       { get; set; } = "";
    public decimal?  TotalScore   { get; set; }
    public int       MaxScore     { get; set; }
}

public class QuizQuestionItem
{
    public Guid   QuestionId { get; set; }
    public string Type       { get; set; } = "";
}

public class QuizDetailItem
{
    public Guid QuizId { get; set; }
    public List<QuizQuestionItem> Questions { get; set; } = new();
}

public class StudentQuizViewItem
{
    public int       SrNo         { get; set; }
    public Guid      QuizId       { get; set; }
    public string    QuizName     { get; set; } = "";
    public DateTime? LastDate     { get; set; }
    public DateTime? SubmitDate   { get; set; }
    public string    Status       { get; set; } = "Pending";
    public decimal?  Marks        { get; set; }
    public int       MaxScore     { get; set; }
    public bool      CanSubmit    { get; set; }
    // Plan M2: quizzes with questions are taken on the TakeQuiz page.
    public int       QuestionCount   { get; set; }
    public Guid?     LatestAttemptId { get; set; }
    public bool      InProgress      { get; set; }
}

public class ViewQuizzesPageModel
{
    public bool   IsConnected { get; set; }
    public string? Message    { get; set; }
    public SessionIdentity? Identity { get; set; }
    public List<StudentQuizViewItem> Quizzes { get; set; } = new();
}

public class QuizzesPageModel
{
    public bool   IsConnected { get; set; }
    public string? Message    { get; set; }
    public SessionIdentity? Identity { get; set; }
    public List<TenantItem> Tenants { get; set; } = new();
    public List<CampusItem> Campuses { get; set; } = new();
    public List<QuizItem>        Quizzes        { get; set; } = new();
    public List<QuizAttemptItem> MyAttempts     { get; set; } = new();
    public List<LookupItem>      CourseOfferings { get; set; } = new();
    public List<LookupItem>      SemesterOptions { get; set; } = new();
    public Guid?  SelectedOfferingId { get; set; }
    public Guid?  SelectedTenantId { get; set; }
    public Guid?  SelectedCampusId { get; set; }
    public bool IncludeInactive { get; set; }
    public string? SelectedSemesterName { get; set; }
}

// ── FYP ───────────────────────────────────────────────────────────────────────

public class FypProjectItem
{
    public Guid   Id             { get; set; }
    public string Title          { get; set; } = "";
    public string? Description   { get; set; }
    public string Status         { get; set; } = "";
    public string StudentName    { get; set; } = "";
    public string? SupervisorName{ get; set; }
    public string DepartmentName { get; set; } = "";
    public string? FinalResult { get; set; }
    public decimal? FypGradePoint { get; set; }
    public decimal? FypMarks     { get; set; }
    public decimal? FypMaxMarks  { get; set; }
    public int    MeetingCount   { get; set; }
    public bool   IsCompletionRequested { get; set; }
    public int    CompletionApprovalCount { get; set; }
    public int    RequiredApprovalCount { get; set; }
    public List<Guid> CompletionApprovedByUserIds { get; set; } = new();
}

public class FypMeetingItem
{
    public Guid     Id          { get; set; }
    public string   Title       { get; set; } = "";
    public DateTime ScheduledAt { get; set; }
    public string   Status      { get; set; } = "";
    public string?  Location    { get; set; }
    public string?  Notes       { get; set; }
    public string   ProjectTitle { get; set; } = "";
}

public class FypPageModel
{
    public bool   IsConnected { get; set; }
    public string? Message    { get; set; }
    public SessionIdentity? Identity { get; set; }
    public List<FypProjectItem>    Projects         { get; set; } = new();
    public List<FypMeetingItem>    UpcomingMeetings { get; set; } = new();
    public List<TenantItem>        Tenants          { get; set; } = new();
    public List<CampusItem>        Campuses         { get; set; } = new();
    public List<LookupItem>        Departments      { get; set; } = new();
    public List<FacultyLookupItem> Faculty          { get; set; } = new();
    public List<StudentItem>       Students         { get; set; } = new();
    public Guid?  SelectedTenantId { get; set; }
    public Guid?  SelectedCampusId { get; set; }
    public Guid?  SelectedDepartmentId { get; set; }
}

// ── Analytics ─────────────────────────────────────────────────────────────────

public class AnalyticsSummaryCard
{
    public string  Label      { get; set; } = "";
    public string  Value      { get; set; } = "";
    public string? SubText    { get; set; }
    public string  ColorClass { get; set; } = "text-primary";
    public string  Icon       { get; set; } = "📊";
}

/// <summary>The SuperAdmin's first page: the figures of every school, and the connection to the API.</summary>
public class DashboardPageModel
{
    public ApiConnectionModel Connection { get; set; } = new();
    public DepartmentPerformanceReport? Performance { get; set; }
    public DepartmentAttendanceReport? Attendance { get; set; }
    public PaymentStatusReport? Payments { get; set; }
}

// Final-Touches Phase 6 Stage 6.2 — replaced JSON string fields with typed DTO properties
public class AnalyticsPageModel
{
    public bool   IsConnected { get; set; }
    public bool   IsFinanceOnly { get; set; }
    public bool   IsAnalyticsActive { get; set; } = true;
    public string? Message    { get; set; }
    public SessionIdentity? Identity { get; set; }
    public int? SelectedInstitutionType { get; set; }
    public Guid? SelectedTenantId { get; set; }
    public Guid? SelectedCampusId { get; set; }
    public Guid? SelectedDepartmentId { get; set; }
    public Guid? SelectedCourseId { get; set; }
    public Guid? SelectedSemesterId { get; set; }
    public List<TenantItem> Tenants { get; set; } = new();
    public List<CampusItem> Campuses { get; set; } = new();
    public List<CertificateInstitutionOption> AvailableInstitutionTypes { get; set; } = new();
    public List<LookupItem> Departments { get; set; } = new();
    public List<LookupItem> Courses { get; set; } = new();
    public List<LookupItem> Semesters { get; set; } = new();
    public string PeriodFilterLabel { get; set; } = "Semester";
    public string PeriodFilterPlaceholder { get; set; } = "All Semesters";
    public List<AnalyticsSummaryCard>   Cards       { get; set; } = new();
    public DepartmentPerformanceReport? Performance { get; set; }
    public DepartmentAttendanceReport?  Attendance  { get; set; }
    public AssignmentStatsReport?       Assignments { get; set; }
    public PaymentStatusReport?         PaymentStatus { get; set; }
}

// ── AI Chat ───────────────────────────────────────────────────────────────────

public class AiChatMessageItem
{
    public Guid     Id        { get; set; }
    public string   Role      { get; set; } = "user"; // "user" | "assistant"
    public string   Content   { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}

public class AiChatSendResultItem
{
    public Guid ConversationId { get; set; }
    public AiChatMessageItem AssistantMessage { get; set; } = new();
}

public class AiChatConversationItem
{
    public Guid      Id            { get; set; }
    public string    Title         { get; set; } = "";
    public DateTime  CreatedAt     { get; set; }
    public DateTime? LastMessageAt { get; set; }
}

public class AiChatPageModel
{
    public bool   IsConnected          { get; set; }
    public string? Message             { get; set; }
    public List<AiChatConversationItem> Conversations     { get; set; } = new();
    public List<AiChatMessageItem>      CurrentMessages   { get; set; } = new();
    public Guid?  ActiveConversationId { get; set; }
}

// ── Student Lifecycle ─────────────────────────────────────────────────────────

public class GraduationCandidateItem
{
    public Guid   Id                 { get; set; }
    public string FullName           { get; set; } = "";
    public string RegistrationNumber { get; set; } = "";
    public string ProgramName        { get; set; } = "";
    public int    SemesterNumber     { get; set; }
    public double? Cgpa              { get; set; }
}

public class StudentLifecyclePageModel
{
    public bool   IsConnected          { get; set; }
    public string? Message             { get; set; }
    public SessionIdentity? Identity   { get; set; }
    public List<TenantItem> Tenants    { get; set; } = new();
    public List<CampusItem> Campuses   { get; set; } = new();
    public string PeriodLabel          { get; set; } = "Semester";
    public List<GraduationCandidateItem> GraduationCandidates { get; set; } = new();
    public List<StudentItem>             StudentsBySemester   { get; set; } = new();
    public List<LookupItem>              Departments          { get; set; } = new();
    public Guid?  SelectedTenantId      { get; set; }
    public Guid?  SelectedCampusId      { get; set; }
    public Guid?  SelectedDepartmentId  { get; set; }
    public int    SelectedSemester      { get; set; } = 1;
    public int?   SelectedInstitutionType { get; set; }
    public int    MinAcademicLevel      { get; set; } = 1;
    public int    MaxAcademicLevel      { get; set; } = 8;
    public bool   ShowGraduationSection { get; set; }
}

// ── Payments ──────────────────────────────────────────────────────────────────

public class PaymentReceiptItem
{
    public Guid     Id                 { get; set; }
    public Guid     StudentProfileId   { get; set; }
    public string   StudentName        { get; set; } = "";
    public string   RegistrationNumber { get; set; } = "";
    public decimal  Amount             { get; set; }
    public string   ReceiptNo          { get; set; } = "";
    public string   FeeType            { get; set; } = "";
    public string   Status             { get; set; } = "";
    public DateTime DueDate            { get; set; }
    public DateTime? PaidDate          { get; set; }
    public DateTime? UpdatedAt         { get; set; }
    public string?  ProofOfPaymentPath { get; set; }
    public string?  Notes              { get; set; }
}

public class PaymentReceiptPageItem
{
    public List<PaymentReceiptItem> Items { get; set; } = new();
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public int TotalCount { get; set; }
    public int TotalPages => PageSize > 0 ? (int)Math.Ceiling((double)TotalCount / PageSize) : 0;
}

// Final-Touches Phase 7 Stage 7.2 — form for creating a new receipt
public class CreatePaymentForm
{
    public Guid     StudentProfileId { get; set; }
    public decimal  Amount           { get; set; }
    public string   ReceiptNo        { get; set; } = "";
    public string   Description      { get; set; } = "";
    public DateTime DueDate          { get; set; } = DateTime.Today.AddDays(30);
}

public class PaymentImportCsvRow
{
    public string ReceiptNo { get; set; } = "";
    public string RegistrationNumber { get; set; } = "";
    public decimal Amount { get; set; }
    public string Description { get; set; } = "";
    public DateTime DueDate { get; set; }
}

public class PaymentsPageModel
{
    public bool   IsConnected { get; set; }
    public string? Message    { get; set; }
    public SessionIdentity? Identity { get; set; }
    public List<PaymentReceiptItem> Payments    { get; set; } = new();
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public int TotalCount { get; set; }
    public int TotalPages => PageSize > 0 ? (int)Math.Ceiling((double)TotalCount / PageSize) : 0;
    public List<LookupItem>         Departments { get; set; } = new();
    public List<TenantItem> Tenants  { get; set; } = new();
    public List<CampusItem> Campuses { get; set; } = new();
    public List<StudentItem>         Students    { get; set; } = new();
    public List<CertificateInstitutionOption> AvailableInstitutionTypes { get; set; } = new();
    public Guid?  SelectedStudentId { get; set; }
    public Guid?  SelectedTenantId { get; set; }
    public Guid?  SelectedCampusId { get; set; }
    public int? SelectedInstitutionType { get; set; }
    public CreatePaymentForm CreateForm { get; set; } = new();
}

// ── Enrollments ───────────────────────────────────────────────────────────────

public class EnrollmentRosterItem
{
    public Guid   Id                 { get; set; }
    public Guid   StudentProfileId   { get; set; }
    public string StudentName        { get; set; } = "";
    public string RegistrationNumber { get; set; } = "";
    public string ProgramName        { get; set; } = "";
    public int    SemesterNumber     { get; set; }
}

// Final-Touches Phase 8 Stage 8.1 — student's own enrolled courses list
public class MyEnrollmentItem
{
    public Guid     EnrollmentId     { get; set; }
    public Guid     CourseOfferingId { get; set; }
    public string   CourseCode       { get; set; } = "";
    public string   CourseTitle      { get; set; } = "";
    public string   SemesterName     { get; set; } = "";
    public string   Status           { get; set; } = "";
    public DateTime EnrolledAt       { get; set; }
}

// Final-Touches Phase 8 Stage 8.2 — expanded with student list and student own-courses view
public class EnrollmentsPageModel
{
    /// <summary>The selected course's join code (null = off), when the user may manage it.</summary>
    public string? JoinCode          { get; set; }
    public bool   CanManageJoinCode  { get; set; }
    public bool   IsConnected        { get; set; }
    public string? Message           { get; set; }
    public bool   IsStudent          { get; set; }
    public bool   IsEnrollmentActive { get; set; } = true;
    public SessionIdentity? Identity { get; set; }
    public List<EnrollmentRosterItem> Roster         { get; set; } = new();
    public List<CourseOfferingItem>   Offerings      { get; set; } = new();
    public Guid?  SelectedOfferingId { get; set; }
    public Guid?  SelectedTenantId   { get; set; }
    public Guid?  SelectedCampusId   { get; set; }
    public List<TenantItem> Tenants  { get; set; } = new();
    public List<CampusItem> Campuses { get; set; } = new();
    public List<StudentItem>          Students       { get; set; } = new();
    public List<MyEnrollmentItem>     MyCourses      { get; set; } = new();

    // Staff enrollment workspace: department → class/semester → courses + students.
    public List<LookupItem> Departments { get; set; } = new();
    public Guid?   SelectedDepartmentId { get; set; }
    public Guid?   SelectedSemesterId   { get; set; }
    public bool    ShowAllLevels        { get; set; }
    public bool    CanManage            { get; set; }
    public bool    IsAdminUser          { get; set; }
    public EnrollmentWorkspace? Workspace { get; set; }
    public BulkEnrollmentResult? LastBulkResult { get; set; }

    /// <summary>Distinct classes / semesters that have offerings in the selected department.</summary>
    public List<(Guid Id, string Name, int Courses)> WorkspaceSemesters =>
        Workspace?.Offerings.GroupBy(o => (o.SemesterId, o.SemesterName))
            .Select(g => (g.Key.SemesterId, g.Key.SemesterName, g.Count()))
            .OrderBy(s => LevelOf(s.SemesterName) ?? int.MaxValue).ThenBy(s => s.SemesterName)
            .ToList() ?? new();

    public List<EnrollmentWorkspaceOffering> SemesterOfferings =>
        Workspace?.Offerings.Where(o => o.SemesterId == SelectedSemesterId).OrderBy(o => o.CourseCode).ToList() ?? new();

    public string? SelectedSemesterName => Workspace?.Offerings.FirstOrDefault(o => o.SemesterId == SelectedSemesterId)?.SemesterName;

    /// <summary>Level a class/semester represents ("Class 9" → 9, "BSCS Semester 3" → 3).</summary>
    public int? SelectedLevel => LevelOf(SelectedSemesterName);

    public static int? LevelOf(string? semesterName)
    {
        if (string.IsNullOrWhiteSpace(semesterName)) return null;
        var m = System.Text.RegularExpressions.Regex.Match(semesterName, @"(\d+)\s*$");
        return m.Success && int.TryParse(m.Groups[1].Value, out var n) ? n : null;
    }

    public List<EnrollmentWorkspaceEnrollment> RosterFor(Guid offeringId) =>
        Workspace?.Enrollments.Where(e => e.CourseOfferingId == offeringId)
            .OrderBy(e => e.Status == "Active" ? 0 : 1)
            .ThenBy(e => Workspace.Students.FirstOrDefault(s => s.Id == e.StudentProfileId)?.RegistrationNumber)
            .ToList() ?? new();
}

public class EnrollmentWorkspace
{
    public Guid   DepartmentId   { get; set; }
    public string DepartmentName { get; set; } = "";
    public int    InstitutionType { get; set; }
    public List<EnrollmentWorkspaceOffering>   Offerings   { get; set; } = new();
    public List<EnrollmentWorkspaceStudent>    Students    { get; set; } = new();
    public List<EnrollmentWorkspaceEnrollment> Enrollments { get; set; } = new();
}

public class EnrollmentWorkspaceOffering
{
    public Guid   Id             { get; set; }
    public string CourseCode     { get; set; } = "";
    public string CourseTitle    { get; set; } = "";
    public Guid   SemesterId     { get; set; }
    public string SemesterName   { get; set; } = "";
    public bool   SemesterClosed { get; set; }
    public bool   IsOpen         { get; set; }
    public int    MaxEnrollment  { get; set; }
    public string FacultyName    { get; set; } = "";
    public int    EnrolledCount  { get; set; }
    public int    WaitlistCount  { get; set; }
    public bool   CanEnroll => IsOpen && !SemesterClosed;
    public string StateLabel => SemesterClosed ? "Semester closed" : !IsOpen ? "Closed" : EnrolledCount >= MaxEnrollment ? "Full (waitlist)" : "Open";
}

public class EnrollmentWorkspaceStudent
{
    public Guid   Id                 { get; set; }
    public string RegistrationNumber { get; set; } = "";
    public string FullName           { get; set; } = "";
    public Guid   ProgramId          { get; set; }
    public string ProgramName        { get; set; } = "";
    public int    Level              { get; set; }
    public string Status             { get; set; } = "Active";
    public bool   AccountActive      { get; set; } = true;
}

public class EnrollmentWorkspaceEnrollment
{
    public Guid     Id               { get; set; }
    public Guid     StudentProfileId { get; set; }
    public Guid     CourseOfferingId { get; set; }
    public string   Status           { get; set; } = "";
    public DateTime EnrolledAt       { get; set; }
}

public class BulkEnrollmentResult
{
    public int Enrolled        { get; set; }
    public int Waitlisted      { get; set; }
    public int AlreadyEnrolled { get; set; }
    public int Skipped         { get; set; }
    public List<BulkEnrollmentOutcomeItem> Results { get; set; } = new();
}

public class BulkEnrollmentOutcomeItem
{
    public Guid   StudentProfileId   { get; set; }
    public string RegistrationNumber { get; set; } = "";
    public string StudentName        { get; set; } = "";
    public Guid   CourseOfferingId   { get; set; }
    public string Course             { get; set; } = "";
    public string Outcome            { get; set; } = "";
    public string Message            { get; set; } = "";
}

public class BulkDropResult
{
    public int Dropped             { get; set; }
    public int RemovedFromWaitlist { get; set; }
    public int NotEnrolled         { get; set; }
}

// ── Phase 12: Reports ─────────────────────────────────────────────────────────

public class ReportCatalogItem
{
    public Guid         Id           { get; set; }
    public string       Key          { get; set; } = "";
    public string       Name         { get; set; } = "";
    public string       Purpose      { get; set; } = "";
    public bool         IsActive     { get; set; }
    public List<string> AllowedRoles { get; set; } = new();
}

public class ReportCenterPageModel
{
    /// <summary>A success message (reports activated or deactivated), shown in green; <see cref="Message"/> is for errors.</summary>
    public string? Notice { get; set; }
    public bool   IsConnected { get; set; }
    public string? Message    { get; set; }
    public SessionIdentity? Identity { get; set; }
    public bool IsReportsActive { get; set; } = true;
    public Guid? SelectedTenantId { get; set; }
    public Guid? SelectedCampusId { get; set; }
    public List<TenantItem> Tenants { get; set; } = new();
    public List<CampusItem> Campuses { get; set; } = new();
    public List<ReportCatalogItem> Reports { get; set; } = new();
}

// Row types returned by EduApiClient for each report
public class AttendanceSummaryRowItem
{
    public string  RegistrationNumber   { get; set; } = "";
    public string  StudentName          { get; set; } = "";
    public string  CourseCode           { get; set; } = "";
    public string  CourseTitle          { get; set; } = "";
    public int     TotalSessions        { get; set; }
    public int     AttendedSessions     { get; set; }
    public decimal AttendancePercentage { get; set; }
}

public class AttendanceSummaryWebModel
{
    public int                          TotalStudents { get; set; }
    public DateTime                     GeneratedAt   { get; set; }
    public List<AttendanceSummaryRowItem> Rows         { get; set; } = new();
}

public class ReportAttendancePageModel
{
    public bool   IsConnected  { get; set; }
    public string? Message     { get; set; }
    public Guid?  SemesterId   { get; set; }
    public Guid?  DepartmentId { get; set; }
    public Guid?  OfferingId   { get; set; }
    public Guid?  StudentId    { get; set; }
    public int?   InstitutionType { get; set; }
    public List<CertificateInstitutionOption> AvailableInstitutionTypes { get; set; } = new();
    public string PeriodFilterLabel { get; set; } = "Semester";
    public string PeriodFilterPlaceholder { get; set; } = "All Semesters";
    public List<LookupItem>          Semesters   { get; set; } = new();
    public List<LookupItem>          Departments { get; set; } = new();
    public List<CourseOfferingItem>  Offerings   { get; set; } = new();
    public AttendanceSummaryWebModel? Report      { get; set; }
}

public class ResultSummaryRowItem
{
    public string   RegistrationNumber { get; set; } = "";
    public string   StudentName        { get; set; } = "";
    public string   CourseCode         { get; set; } = "";
    public string   CourseTitle        { get; set; } = "";
    public string   ResultType         { get; set; } = "";
    public decimal  MarksObtained      { get; set; }
    public decimal  MaxMarks           { get; set; }
    public decimal  Percentage         { get; set; }
    public decimal? GradePoint         { get; set; }
    public DateTime? PublishedAt       { get; set; }
}

public class ResultSummaryWebModel
{
    public int                        TotalRecords { get; set; }
    public DateTime                   GeneratedAt  { get; set; }
    public List<ResultSummaryRowItem> Rows         { get; set; } = new();
}

public class ReportResultsPageModel
{
    public bool   IsConnected  { get; set; }
    public string? Message     { get; set; }
    public Guid?  SemesterId   { get; set; }
    public Guid?  DepartmentId { get; set; }
    public Guid?  OfferingId   { get; set; }
    public Guid?  StudentId    { get; set; }
    public int?   InstitutionType { get; set; }
    public List<CertificateInstitutionOption> AvailableInstitutionTypes { get; set; } = new();
    public string PeriodFilterLabel { get; set; } = "Semester";
    public string PeriodFilterPlaceholder { get; set; } = "All Semesters";
    public List<LookupItem>         Semesters   { get; set; } = new();
    public List<LookupItem>         Departments { get; set; } = new();
    public List<CourseOfferingItem> Offerings   { get; set; } = new();
    public List<LookupItem>         Students    { get; set; } = new();
    public ResultSummaryWebModel?   Report      { get; set; }
}

public class AssignmentSummaryRowItem
{
    public string   RegistrationNumber { get; set; } = "";
    public string   StudentName        { get; set; } = "";
    public string   CourseCode         { get; set; } = "";
    public string   CourseTitle        { get; set; } = "";
    public string   AssignmentTitle    { get; set; } = "";
    public DateTime DueDate            { get; set; }
    public DateTime SubmittedAt        { get; set; }
    public string   Status             { get; set; } = "";
    public decimal? MarksAwarded       { get; set; }
}

public class AssignmentSummaryWebModel
{
    public int                            TotalSubmissions { get; set; }
    public DateTime                       GeneratedAt      { get; set; }
    public List<AssignmentSummaryRowItem> Rows             { get; set; } = new();
}

public class ReportAssignmentsPageModel
{
    public bool   IsConnected  { get; set; }
    public string? Message     { get; set; }
    public Guid?  SemesterId   { get; set; }
    public Guid?  DepartmentId { get; set; }
    public Guid?  OfferingId   { get; set; }
    public Guid?  StudentId    { get; set; }
    public int?   InstitutionType { get; set; }
    public List<CertificateInstitutionOption> AvailableInstitutionTypes { get; set; } = new();
    public string PeriodFilterLabel { get; set; } = "Semester";
    public string PeriodFilterPlaceholder { get; set; } = "All Semesters";
    public List<LookupItem>         Semesters   { get; set; } = new();
    public List<LookupItem>         Departments { get; set; } = new();
    public List<CourseOfferingItem> Offerings   { get; set; } = new();
    public AssignmentSummaryWebModel? Report    { get; set; }
}

public class QuizSummaryRowItem
{
    public string   RegistrationNumber { get; set; } = "";
    public string   StudentName        { get; set; } = "";
    public string   CourseCode         { get; set; } = "";
    public string   CourseTitle        { get; set; } = "";
    public string   QuizTitle          { get; set; } = "";
    public DateTime StartedAt          { get; set; }
    public DateTime? FinishedAt        { get; set; }
    public string   AttemptStatus      { get; set; } = "";
    public decimal? TotalScore         { get; set; }
}

public class QuizSummaryWebModel
{
    public int                      TotalAttempts { get; set; }
    public DateTime                 GeneratedAt   { get; set; }
    public List<QuizSummaryRowItem> Rows          { get; set; } = new();
}

public class ReportQuizzesPageModel
{
    public bool   IsConnected  { get; set; }
    public string? Message     { get; set; }
    public Guid?  SemesterId   { get; set; }
    public Guid?  DepartmentId { get; set; }
    public Guid?  OfferingId   { get; set; }
    public Guid?  StudentId    { get; set; }
    public int?   InstitutionType { get; set; }
    public List<CertificateInstitutionOption> AvailableInstitutionTypes { get; set; } = new();
    public string PeriodFilterLabel { get; set; } = "Semester";
    public string PeriodFilterPlaceholder { get; set; } = "All Semesters";
    public List<LookupItem>         Semesters   { get; set; } = new();
    public List<LookupItem>         Departments { get; set; } = new();
    public List<CourseOfferingItem> Offerings   { get; set; } = new();
    public QuizSummaryWebModel?     Report      { get; set; }
}

public class GpaReportRowItem
{
    public string  RegistrationNumber { get; set; } = "";
    public string  StudentName        { get; set; } = "";
    public string  ProgramName        { get; set; } = "";
    public string  DepartmentName     { get; set; } = "";
    public int     CurrentSemester    { get; set; }
    public decimal Cgpa               { get; set; }
    public decimal CurrentSemesterGpa { get; set; }
}

public class GpaReportWebModel
{
    public decimal               AverageCgpa   { get; set; }
    public int                   TotalStudents { get; set; }
    public DateTime              GeneratedAt   { get; set; }
    public List<GpaReportRowItem> Rows         { get; set; } = new();
}

public class ReportGpaPageModel
{
    public bool   IsConnected  { get; set; }
    public string? Message     { get; set; }
    public Guid?  DepartmentId { get; set; }
    public Guid?  ProgramId    { get; set; }
    public int?   InstitutionType { get; set; }
    public List<CertificateInstitutionOption> AvailableInstitutionTypes { get; set; } = new();
    public List<LookupItem>   Departments { get; set; } = new();
    public List<LookupItem>   Programs    { get; set; } = new();
    public GpaReportWebModel? Report      { get; set; }
}

public class EnrollmentSummaryRowItem
{
    public string CourseCode     { get; set; } = "";
    public string CourseTitle    { get; set; } = "";
    public string SemesterName   { get; set; } = "";
    public int    MaxEnrollment  { get; set; }
    public int    EnrolledCount  { get; set; }
    public int    AvailableSeats { get; set; }
}

public class EnrollmentSummaryWebModel
{
    public int                            TotalOfferings { get; set; }
    public DateTime                       GeneratedAt    { get; set; }
    public List<EnrollmentSummaryRowItem> Rows           { get; set; } = new();
}

public class ReportEnrollmentPageModel
{
    public bool   IsConnected  { get; set; }
    public string? Message     { get; set; }
    public Guid?  SemesterId   { get; set; }
    public Guid?  DepartmentId { get; set; }
    public int?   InstitutionType { get; set; }
    public List<CertificateInstitutionOption> AvailableInstitutionTypes { get; set; } = new();
    public string PeriodFilterLabel { get; set; } = "Semester";
    public string PeriodFilterPlaceholder { get; set; } = "All Semesters";
    public List<LookupItem>          Semesters   { get; set; } = new();
    public List<LookupItem>          Departments { get; set; } = new();
    public EnrollmentSummaryWebModel? Report      { get; set; }
}


// ── Semester Results Report ──────────────────────────────────────────────────

// One row in the semester results report: a student's result for a single course.
public class SemesterResultsRowItem
{
    public string  RegistrationNumber { get; set; } = "";
    public string  StudentName        { get; set; } = "";
    public string  CourseCode         { get; set; } = "";
    public string  CourseTitle        { get; set; } = "";
    public string  ResultType         { get; set; } = "";
    public decimal MarksObtained      { get; set; }
    public decimal MaxMarks           { get; set; }
    public decimal Percentage         { get; set; }
}

// Aggregated report returned by GET api/v1/reports/semester-results.
// TotalStudents is the count of distinct students (not the number of result rows).
public class SemesterResultsWebModel
{
    public int                           TotalStudents { get; set; }
    public DateTime                      GeneratedAt   { get; set; }
    public List<SemesterResultsRowItem>  Rows          { get; set; } = new();
}

// Page model for the ReportSemesterResults view.
// SemesterId is treated as required by the action — the report is only fetched
// when a semester is selected; otherwise only the filter dropdowns are rendered.
public class ReportSemesterResultsPageModel
{
    public bool   IsConnected  { get; set; }
    public string? Message     { get; set; }
    public Guid?  SemesterId   { get; set; }
    public Guid?  DepartmentId { get; set; }
    public int?   InstitutionType { get; set; }
    public List<CertificateInstitutionOption> AvailableInstitutionTypes { get; set; } = new();
    public string PeriodFilterLabel { get; set; } = "Semester";
    public string PeriodFilterPlaceholder { get; set; } = "All Semesters";
    public List<LookupItem> Semesters   { get; set; } = new();
    public List<LookupItem> Departments { get; set; } = new();
    public SemesterResultsWebModel? Report { get; set; }
}

// ── Stage 4.2: Additional Report Web Models ───────────────────────────────────

public class TranscriptRowItem
{
    public string    CourseCode    { get; set; } = "";
    public string    CourseTitle   { get; set; } = "";
    public string    SemesterName  { get; set; } = "";
    public string    ResultType    { get; set; } = "";
    public decimal   MarksObtained { get; set; }
    public decimal   MaxMarks      { get; set; }
    public decimal   Percentage    { get; set; }
    public decimal?  GradePoint    { get; set; }
    public DateTime? PublishedAt   { get; set; }
}
public class TranscriptWebModel
{
    public Guid     StudentProfileId   { get; set; }
    public string   RegistrationNumber { get; set; } = "";
    public string   StudentName        { get; set; } = "";
    public string   ProgramName        { get; set; } = "";
    public string   DepartmentName     { get; set; } = "";
    public decimal  Cgpa               { get; set; }
    public DateTime GeneratedAt        { get; set; }
    public List<TranscriptRowItem> Rows { get; set; } = new();
}
public class ReportTranscriptPageModel
{
    public bool             IsConnected      { get; set; }
    public string?          Message          { get; set; }
    public List<LookupItem> Students         { get; set; } = new();
    public Guid?            StudentProfileId { get; set; }
    public TranscriptWebModel? Report        { get; set; }
}

public class ReportDegreeCertificatePageModel
{
    public bool             IsConnected      { get; set; }
    public string?          Message          { get; set; }
    public List<LookupItem> Students         { get; set; } = new();
    public Guid?            StudentProfileId { get; set; }
}

public class LowAttendanceRowItem
{
    public string  RegistrationNumber   { get; set; } = "";
    public string  StudentName          { get; set; } = "";
    public string  CourseCode           { get; set; } = "";
    public string  CourseTitle          { get; set; } = "";
    public string  SemesterName         { get; set; } = "";
    public string  DepartmentName       { get; set; } = "";
    public int     TotalSessions        { get; set; }
    public int     AttendedSessions     { get; set; }
    public decimal AttendancePercentage { get; set; }
}
public class LowAttendanceWebModel
{
    public decimal  ThresholdPercent    { get; set; }
    public int      TotalStudentsAtRisk { get; set; }
    public DateTime GeneratedAt         { get; set; }
    public List<LowAttendanceRowItem> Rows { get; set; } = new();
}
public class ReportLowAttendancePageModel
{
    public bool             IsConnected      { get; set; }
    public string?          Message          { get; set; }
    public List<LookupItem> Departments      { get; set; } = new();
    public List<LookupItem> CourseOfferings  { get; set; } = new();
    public decimal          Threshold        { get; set; } = 75m;
    public Guid?            DepartmentId     { get; set; }
    public Guid?            CourseOfferingId { get; set; }
    public int?             InstitutionType  { get; set; }
    public List<CertificateInstitutionOption> AvailableInstitutionTypes { get; set; } = new();
    public LowAttendanceWebModel? Report     { get; set; }
}

public class FypStatusRowItem
{
    public string    Title              { get; set; } = "";
    public string    StudentName        { get; set; } = "";
    public string    RegistrationNumber { get; set; } = "";
    public string    DepartmentName     { get; set; } = "";
    public string?   SupervisorName     { get; set; }
    public string    Status             { get; set; } = "";
    public DateTime  ProposedAt         { get; set; }
    public int       MeetingCount       { get; set; }
}
public class FypStatusWebModel
{
    public int      TotalProjects { get; set; }
    public DateTime GeneratedAt   { get; set; }
    public List<FypStatusRowItem> Rows { get; set; } = new();
}

public class PaymentSummaryRowItem
{
    public Guid      ReceiptId           { get; set; }
    public Guid      StudentProfileId    { get; set; }
    public string    RegistrationNumber  { get; set; } = "";
    public string    StudentName         { get; set; } = "";
    public decimal   Amount              { get; set; }
    public string    Status              { get; set; } = "";
    public DateTime  DueDate             { get; set; }
    public DateTime? PaidDate            { get; set; }
    public string    DepartmentName      { get; set; } = "";
    public string?   CourseCode          { get; set; }
    public string?   CourseTitle         { get; set; }
    public string?   SemesterName        { get; set; }
    public int       CurrentLevel        { get; set; }
    public string    LevelLabel          { get; set; } = "";
}

public class PaymentSummaryWebModel
{
    public decimal TotalAmount   { get; set; }
    public decimal TotalPaid     { get; set; }
    public decimal TotalPending  { get; set; }
    public int     TotalReceipts { get; set; }
    public DateTime GeneratedAt  { get; set; }
    public List<PaymentSummaryRowItem> Rows { get; set; } = new();
}

public class ReportPaymentsPageModel
{
    public bool             IsConnected      { get; set; }
    public string?          Message          { get; set; }
    public int?             Year             { get; set; }
    public int?             Month            { get; set; }
    public Guid?            SemesterId       { get; set; }
    public Guid?            DepartmentId     { get; set; }
    public Guid?            CourseId         { get; set; }
    public int?             LevelNumber      { get; set; }
    public int?             InstitutionType  { get; set; }
    public List<CertificateInstitutionOption> AvailableInstitutionTypes { get; set; } = new();
    public string PeriodFilterLabel { get; set; } = "Semester";
    public string PeriodFilterPlaceholder { get; set; } = "All Semesters";
    public List<LookupItem> Semesters        { get; set; } = new();
    public List<LookupItem> Departments      { get; set; } = new();
    public List<LookupItem> Courses          { get; set; } = new();
    public PaymentSummaryWebModel? Report    { get; set; }
}

public class ReportFypStatusPageModel
{
    public bool             IsConnected    { get; set; }
    public string?          Message        { get; set; }
    public List<LookupItem> Departments    { get; set; } = new();
    public List<LookupItem> Students       { get; set; } = new();
    public string?          SelectedStatus { get; set; }
    public Guid?            DepartmentId   { get; set; }
    public Guid?            StudentId      { get; set; }
    public int?             InstitutionType { get; set; }
    public List<CertificateInstitutionOption> AvailableInstitutionTypes { get; set; } = new();
    public FypStatusWebModel? Report       { get; set; }
}

// ── Dashboard Settings ────────────────────────────────────────────────────────

public class PortalBrandingWebModel
{
    public string UniversityName  { get; set; } = "Tabsan EduSphere";
    public string PortalSubtitle  { get; set; } = "Campus Portal";
    public string FooterText      { get; set; } = "© 2026 Tabsan EduSphere";
    public string? LogoImage      { get; set; }
    public string? PrivacyPolicyUrl { get; set; }
    public string? PrivacyPolicyContent { get; set; }
    public string? FontFamily     { get; set; }
    public string? FontSize       { get; set; }
}

public class DashboardSettingsPageModel
{
    public bool   IsConnected      { get; set; }
    public string? Message         { get; set; }
    public PortalBrandingWebModel  Branding { get; set; } = new();
    public Microsoft.AspNetCore.Http.IFormFile? LogoFile { get; set; }
}

// ── Phase 12: Academic Calendar ────────────────────────────────────────────────

/// <summary>Flat DTO returned by the API calendar endpoints and used by Web views.</summary>
public class DeadlineWebItem
{
    public Guid     Id                 { get; set; }
    public Guid     SemesterId         { get; set; }
    public string   SemesterName       { get; set; } = string.Empty;
    public string   Title              { get; set; } = string.Empty;
    public string?  Description        { get; set; }
    public DateTime DeadlineDate       { get; set; }
    public int      ReminderDaysBefore { get; set; }
    public bool     IsActive           { get; set; }
    public int      DaysUntilDeadline  { get; set; }
}

/// <summary>Form posted when creating or editing a deadline.</summary>
public class DeadlineFormModel
{
    public Guid     SemesterId         { get; set; }
    public string   Title              { get; set; } = string.Empty;
    public string?  Description        { get; set; }
    public DateTime DeadlineDate       { get; set; } = DateTime.Today.AddDays(7);
    public int      ReminderDaysBefore { get; set; } = 3;
    public bool     IsActive           { get; set; } = true;
}

/// <summary>
/// View model for the Calendar page (all roles): a month of the person's homework, quizzes, live classes and key dates,
/// and their private link for Google Calendar, Outlook or a phone.
/// </summary>
public class AcademicCalendarPageModel
{
    public bool    IsConnected { get; set; }
    public string? Message     { get; set; }
    /// <summary>The first day of the month shown.</summary>
    public DateOnly Month      { get; set; }
    public List<Tabsan.EduSphere.Application.Calendar.CalendarEventDto> Events { get; set; } = new();
    public bool    CanManageKeyDates { get; set; }
    /// <summary>The person's calendar link through the portal (/calendar/&lt;token&gt;.ics), null when they have none.</summary>
    public string? FeedUrl     { get; set; }
    public DateTime? FeedCreatedAt { get; set; }
    public DateTime? FeedLastUsedAt { get; set; }

    public string? WebcalUrl => FeedUrl is null ? null : "webcal://" + FeedUrl[(FeedUrl.IndexOf("://", StringComparison.Ordinal) + 3)..];
    public string? GoogleUrl => WebcalUrl is null ? null : "https://calendar.google.com/calendar/render?cid=" + Uri.EscapeDataString(WebcalUrl);
    public string? OutlookUrl => FeedUrl is null ? null : "https://outlook.live.com/calendar/0/addfromweb?url=" + Uri.EscapeDataString(FeedUrl) + "&name=" + Uri.EscapeDataString("EduSphere");
}

/// <summary>View model for the Admin Deadline Management page.</summary>
public class AcademicDeadlinesPageModel
{
    public bool                 IsConnected  { get; set; }
    public string?              Message      { get; set; }
    public List<LookupItem>     Semesters    { get; set; } = new();
    public Guid?                SelectedSemesterId { get; set; }
    public List<DeadlineWebItem> Deadlines   { get; set; } = new();
    public DeadlineFormModel    Form         { get; set; } = new();
}

// ── Phase 13: Global Search ───────────────────────────────────────────────────

/// <summary>A single search result item returned from the API.</summary>
public class SearchWebItem
{
    public string Type     { get; set; } = "";
    public Guid   Id       { get; set; }
    public string Label    { get; set; } = "";
    public string SubLabel { get; set; } = "";
    public string Url      { get; set; } = "";
}

/// <summary>Full search response returned from the API.</summary>
public class SearchWebResponse
{
    public string             Term      { get; set; } = "";
    public int                TotalHits { get; set; }
    public List<SearchWebItem> Results  { get; set; } = new();

    public SearchWebResponse() { }

    public SearchWebResponse(string term, int totalHits, List<SearchWebItem> results)
    {
        Term      = term;
        TotalHits = totalHits;
        Results   = results;
    }
}

/// <summary>View model for the full Search Results page.</summary>
public class SearchPageModel
{
    public bool                IsConnected { get; set; }
    public string              Query       { get; set; } = "";
    public SearchWebResponse?  Response    { get; set; }

    /// <summary>Results grouped by Type for the category-tabs layout.</summary>
    public IReadOnlyDictionary<string, List<SearchWebItem>> ByCategory =>
        Response?.Results
            .GroupBy(r => r.Type)
            .ToDictionary(g => g.Key, g => g.ToList())
        ?? new Dictionary<string, List<SearchWebItem>>();

    public static readonly IReadOnlyList<string> CategoryOrder =
        new[] { "Student", "Course", "CourseOffering", "Faculty", "Department" };
}

// ── Phase 14: Helpdesk / Support Ticketing ────────────────────────────────────

public enum TicketCategoryWeb  { Academic = 1, Technical = 2, Administrative = 3 }
public enum TicketStatusWeb    { Open = 1, InProgress = 2, Resolved = 3, Closed = 4 }

public class TicketSummaryItem
{
    public Guid              Id            { get; set; }
    public string            Subject       { get; set; } = "";
    public TicketCategoryWeb Category      { get; set; }
    public TicketStatusWeb   Status        { get; set; }
    public Guid              SubmitterId   { get; set; }
    public string            SubmitterName { get; set; } = "";
    public Guid?             AssignedToId  { get; set; }
    public string?           AssigneeName  { get; set; }
    public Guid?             DepartmentId  { get; set; }
    public DateTime          CreatedAt     { get; set; }
    public DateTime?         ResolvedAt    { get; set; }
    public int               MessageCount  { get; set; }
}

public class TicketSummaryPageItem
{
    public List<TicketSummaryItem> Items { get; set; } = new();
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }
}

public class TicketMessageItem
{
    public Guid     Id             { get; set; }
    public Guid     AuthorId       { get; set; }
    public string   AuthorName     { get; set; } = "";
    public string   Body           { get; set; } = "";
    public bool     IsInternalNote { get; set; }
    public DateTime CreatedAt      { get; set; }
}

public class TicketDetailItem
{
    public Guid                    Id               { get; set; }
    public string                  Subject          { get; set; } = "";
    public string                  Body             { get; set; } = "";
    public TicketCategoryWeb        Category         { get; set; }
    public TicketStatusWeb          Status           { get; set; }
    public Guid                    SubmitterId      { get; set; }
    public string                  SubmitterName    { get; set; } = "";
    public Guid?                   AssignedToId     { get; set; }
    public string?                 AssigneeName     { get; set; }
    public Guid?                   DepartmentId     { get; set; }
    public DateTime                CreatedAt        { get; set; }
    public DateTime?               ResolvedAt       { get; set; }
    public int                     ReopenWindowDays { get; set; }
    public bool                    CanReopen        { get; set; }
    public List<TicketMessageItem> Messages         { get; set; } = new();
}

public class HelpdeskListPageModel
{
    public bool                      IsConnected   { get; set; }
    public string                    CallerRole    { get; set; } = "";
    public Guid                      CallerId      { get; set; }
    public TicketStatusWeb?          StatusFilter  { get; set; }
    public int                       Page          { get; set; } = 1;
    public int                       PageSize      { get; set; } = 20;
    public int                       TotalCount    { get; set; }
    public List<TicketSummaryItem>   Tickets       { get; set; } = new();
    public List<LookupItem>          StaffUsers    { get; set; } = new();

    public int TotalPages => PageSize <= 0 ? 1 : (int)Math.Max(1, Math.Ceiling((double)TotalCount / PageSize));
}

public class HelpdeskDetailPageModel
{
    public bool             IsConnected { get; set; }
    public string           CallerRole  { get; set; } = "";
    public Guid             CallerId    { get; set; }
    public TicketDetailItem? Ticket     { get; set; }
    public List<LookupItem> StaffUsers  { get; set; } = new();
}

public class HelpdeskCreatePageModel
{
    public bool                    IsConnected { get; set; }
    public List<LookupItem>        Departments { get; set; } = new();
    public TicketCategoryWeb        Category    { get; set; } = TicketCategoryWeb.Academic;
    public string                  Subject     { get; set; } = "";
    public string                  Body        { get; set; } = "";
    public Guid?                   DepartmentId { get; set; }
}

// ── Phase 15: Enrollment Rules — Prerequisites ────────────────────────────────

// Final-Touches Phase 15 Stage 15.1 — PrerequisiteWebItem: prerequisite DTO for Web layer
public class PrerequisiteWebItem
{
    public Guid   CourseId                { get; set; }
    public string CourseCode              { get; set; } = "";
    public string CourseTitle             { get; set; } = "";
    public Guid   PrerequisiteCourseId    { get; set; }
    public string PrerequisiteCourseCode  { get; set; } = "";
    public string PrerequisiteCourseTitle { get; set; } = "";
}

public class PrerequisitesPageModel
{
    public bool                       IsConnected  { get; set; }
    public string?                    Message      { get; set; }
    /// <summary>All courses in the filtered department, with their prerequisites grouped.</summary>
    public List<CoursePrerequisiteGroup> CourseGroups { get; set; } = new();
    public List<LookupItem>           Departments  { get; set; } = new();
    public List<CourseItem>           Courses      { get; set; } = new();
    public Guid?                      SelectedDepartmentId { get; set; }
}

public class CoursePrerequisiteGroup
{
    public Guid                       CourseId     { get; set; }
    public string                     CourseCode   { get; set; } = "";
    public string                     CourseTitle  { get; set; } = "";
    public List<PrerequisiteWebItem>  Prerequisites { get; set; } = new();
}

// ── Phase 16: Faculty Grading System ──────────────────────────────────────────

// Final-Touches Phase 16 Stage 16.1 — gradebook grid web models
public class GradebookGridWebModel
{
    public Guid                           CourseOfferingId { get; set; }
    public int                            InstitutionType  { get; set; }
    public bool                           UsesGpa          { get; set; }
    public List<GradebookColumnWebModel>  Columns          { get; set; } = new();
    public List<GradebookStudentRowWeb>   Rows             { get; set; } = new();
}

public class GradebookColumnWebModel
{
    public string  ComponentName { get; set; } = "";
    public decimal Weightage     { get; set; }
}

public class GradebookStudentRowWeb
{
    public Guid                        StudentProfileId   { get; set; }
    public string                      RegistrationNumber { get; set; } = "";
    public string                      StudentName        { get; set; } = "";
    public List<GradebookCellWebModel> Cells              { get; set; } = new();
    public decimal?                    WeightedTotal      { get; set; }
    public decimal?                    PercentageTotal    { get; set; }
    public decimal?                    Gpa                { get; set; }
    public decimal?                    Cgpa               { get; set; }
}

public class GradebookCellWebModel
{
    public string   ComponentName  { get; set; } = "";
    public decimal? MarksObtained  { get; set; }
    public decimal? MaxMarks       { get; set; }
    public bool     IsPublished    { get; set; }
}

public class GradebookPageModel
{
    public bool                  IsConnected      { get; set; }
    public string?               Message          { get; set; }
    public List<LookupItem>      Offerings        { get; set; } = new();
    public Guid?                 SelectedOffering { get; set; }
    public GradebookGridWebModel? Grid            { get; set; }
}

// Final-Touches Phase 16 Stage 16.3 — bulk CSV grade models
public class BulkGradePreviewWebModel
{
    public string                  ComponentName { get; set; } = "";
    public int                     TotalRows     { get; set; }
    public int                     ValidRows     { get; set; }
    public int                     ErrorRows     { get; set; }
    public List<BulkGradeRowWeb>   Rows          { get; set; } = new();
}

public class BulkGradeRowWeb
{
    public string   RegistrationNumber { get; set; } = "";
    public string   StudentName        { get; set; } = "";
    public Guid?    StudentProfileId   { get; set; }
    public decimal? MarksObtained      { get; set; }
    public decimal? MaxMarks           { get; set; }
    public string?  ValidationError    { get; set; }
}

public class BulkGradeConfirmWebRequest
{
    public Guid                  CourseOfferingId { get; set; }
    public string                ComponentName    { get; set; } = "";
    public decimal               MaxMarks         { get; set; }
    public List<BulkGradeRowWeb> ValidRows        { get; set; } = new();
}

// Final-Touches Phase 16 Stage 16.2 — rubric web models
public class RubricWebModel
{
    public Guid                         RubricId     { get; set; }
    public Guid                         AssignmentId { get; set; }
    public string                       Title        { get; set; } = "";
    public bool                         IsActive     { get; set; }
    public List<RubricCriterionWebModel> Criteria    { get; set; } = new();
}

public class RubricCriterionWebModel
{
    public Guid                      CriterionId  { get; set; }
    public string                    Name         { get; set; } = "";
    public decimal                   MaxPoints    { get; set; }
    public int                       DisplayOrder { get; set; }
    public List<RubricLevelWebModel> Levels       { get; set; } = new();
}

public class RubricLevelWebModel
{
    public Guid    LevelId       { get; set; }
    public string  Label         { get; set; } = "";
    public decimal PointsAwarded { get; set; }
    public int     DisplayOrder  { get; set; }
}

public class RubricManagePageModel
{
    public bool             IsConnected  { get; set; }
    public string?          Message      { get; set; }
    public List<LookupItem> Offerings    { get; set; } = new();
    public Guid?            SelectedOffering { get; set; }
    public RubricWebModel?  Rubric       { get; set; }
    public List<AssignmentItem> Assignments { get; set; } = new();
    public Guid?            SelectedAssignment { get; set; }
    public bool             AiAvailable  { get; set; }
    /// <summary>A rubric the AI drafted for the chosen assignment: it fills the create form.</summary>
    public Tabsan.EduSphere.Application.AiTools.DraftRubricDto? AiDraft { get; set; }
}

public class RubricViewPageModel
{
    public bool                IsConnected  { get; set; }
    public string?             Message      { get; set; }
    public RubricGradeWebModel? Grade       { get; set; }
    public RubricWebModel?     Rubric       { get; set; }
}

public class RubricGradeWebModel
{
    public Guid                               SubmissionId    { get; set; }
    public Guid                               RubricId        { get; set; }
    public string                             RubricTitle     { get; set; } = "";
    public decimal                            TotalPoints     { get; set; }
    public decimal                            MaxTotalPoints  { get; set; }
    public List<RubricCriterionGradeWebModel> CriteriaResults { get; set; } = new();
}

public class RubricCriterionGradeWebModel
{
    public Guid    CriterionId   { get; set; }
    public string  CriterionName { get; set; } = "";
    public decimal MaxPoints     { get; set; }
    public Guid?   ChosenLevelId { get; set; }
    public string? ChosenLabel   { get; set; }
    public decimal PointsAwarded { get; set; }
}

public class RubricGradeWebRequest
{
    public Guid                           SubmissionId { get; set; }
    public List<RubricCriterionGradeWeb>  Grades       { get; set; } = new();
}

public class RubricCriterionGradeWeb
{
    public Guid CriterionId { get; set; }
    public Guid LevelId     { get; set; }
}

public class CreateRubricWebRequest
{
    public Guid                         AssignmentId { get; set; }
    public string                       Title        { get; set; } = "";
    public List<CreateCriterionWebReq>  Criteria     { get; set; } = new();
}

public class CreateCriterionWebReq
{
    public string                    Name         { get; set; } = "";
    public decimal                   MaxPoints    { get; set; }
    public int                       DisplayOrder { get; set; }
    public List<CreateLevelWebReq>   Levels       { get; set; } = new();
}

public class CreateLevelWebReq
{
    public string  Label         { get; set; } = "";
    public decimal PointsAwarded { get; set; }
    public int     DisplayOrder  { get; set; }
}

// ── Phase 17: Degree Audit System ─────────────────────────────────────────────

// Final-Touches Phase 17 Stage 17.1 — degree audit web models
public class DegreeAuditWebModel
{
    public Guid    StudentProfileId      { get; set; }
    public string  StudentName           { get; set; } = "";
    public string  RegistrationNumber    { get; set; } = "";
    public string  ProgramName           { get; set; } = "";
    public decimal Cgpa                  { get; set; }
    public int     TotalCreditsEarned    { get; set; }
    public int     CoreCreditsEarned     { get; set; }
    public int     ElectiveCreditsEarned { get; set; }
    public bool    IsEligible            { get; set; }
    public List<string>               UnmetRequirements { get; set; } = new();
    public List<EarnedCourseRowWebItem> CompletedCourses { get; set; } = new();
}

public class EarnedCourseRowWebItem
{
    public Guid    CourseId    { get; set; }
    public string  CourseCode  { get; set; } = "";
    public string  CourseTitle { get; set; } = "";
    public int     CreditHours { get; set; }
    public string  CourseType  { get; set; } = "Core";
    public decimal? GradePoint { get; set; }
}

// Final-Touches Phase 17 Stage 17.2 — degree rule web models
public class DegreeRuleWebModel
{
    public Guid    RuleId             { get; set; }
    public Guid    AcademicProgramId  { get; set; }
    public string  ProgramName        { get; set; } = "";
    public int     MinTotalCredits    { get; set; }
    public int     MinCoreCredits     { get; set; }
    public int     MinElectiveCredits { get; set; }
    public decimal MinGpa             { get; set; }
    public List<RequiredCourseWebItem> RequiredCourses { get; set; } = new();
}

public class RequiredCourseWebItem
{
    public Guid   CourseId    { get; set; }
    public string CourseCode  { get; set; } = "";
    public string CourseTitle { get; set; } = "";
}

public class CreateDegreeRuleWebRequest
{
    public Guid   AcademicProgramId  { get; set; }
    public int    MinTotalCredits    { get; set; }
    public int    MinCoreCredits     { get; set; }
    public int    MinElectiveCredits { get; set; }
    public decimal MinGpa            { get; set; }
    public List<Guid> RequiredCourseIds { get; set; } = new();
}

public class UpdateDegreeRuleWebRequest
{
    public int    MinTotalCredits    { get; set; }
    public int    MinCoreCredits     { get; set; }
    public int    MinElectiveCredits { get; set; }
    public decimal MinGpa            { get; set; }
    public List<Guid> RequiredCourseIds { get; set; } = new();
}

public class EligibilityListWebItem
{
    public Guid    StudentProfileId   { get; set; }
    public string  StudentName        { get; set; } = "";
    public string  RegistrationNumber { get; set; } = "";
    public decimal Cgpa               { get; set; }
    public int     TotalCreditsEarned { get; set; }
    public bool    IsEligible         { get; set; }
    public int     UnmetCount         { get; set; }
}

// Final-Touches Phase 17 Stage 17.2/17.1 — page view models
public class DegreeAuditPageModel
{
    public DegreeAuditWebModel?         Audit       { get; set; }
    public List<StudentItem>            Students    { get; set; } = new();
    public Guid?                        SelectedStudentProfileId { get; set; }
}

public class DegreeRulesPageModel
{
    public List<DegreeRuleWebModel>     Rules           { get; set; } = new();
    public CreateDegreeRuleWebRequest   CreateRequest   { get; set; } = new();
    public List<LookupItem>             Programs        { get; set; } = new();
}

public class EligibilityPageModel
{
    public List<EligibilityListWebItem> Items          { get; set; } = new();
    public Guid?                        DepartmentId   { get; set; }
    public Guid?                        ProgramId      { get; set; }
}

// ── Phase 18: Graduation Workflow ─────────────────────────────────────────────
public class GraduationApplicationWebModel
{
    public Guid      Id                 { get; set; }
    public Guid      StudentProfileId   { get; set; }
    public string    StudentName        { get; set; } = "";
    public string    RegistrationNumber { get; set; } = "";
    public string    ProgramName        { get; set; } = "";
    public string    Status             { get; set; } = "";
    public DateTime? SubmittedAt        { get; set; }
    public DateTime? UpdatedAt          { get; set; }
    public bool      HasCertificate     { get; set; }
}

public class GraduationApplicationPageItem
{
    public List<GraduationApplicationWebModel> Items { get; set; } = new();
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public int TotalCount { get; set; }
    public int TotalPages => PageSize > 0 ? (int)Math.Ceiling((double)TotalCount / PageSize) : 0;
}

public class ApprovalHistoryWebItem
{
    public string   Stage        { get; set; } = "";
    public string   ApproverName { get; set; } = "";
    public bool     IsApproved   { get; set; }
    public string?  Note         { get; set; }
    public DateTime ActedAt      { get; set; }
}

public class GraduationApplicationDetailWebModel
{
    public Guid      Id                 { get; set; }
    public Guid      StudentProfileId   { get; set; }
    public string    StudentName        { get; set; } = "";
    public string    RegistrationNumber { get; set; } = "";
    public string    ProgramName        { get; set; } = "";
    public string    Status             { get; set; } = "";
    public string?   StudentNote        { get; set; }
    public DateTime? SubmittedAt        { get; set; }
    public DateTime? UpdatedAt          { get; set; }
    public bool      HasCertificate     { get; set; }
    public string?   CertificatePath    { get; set; }
    public List<ApprovalHistoryWebItem> ApprovalHistory { get; set; } = new();
}

public class GraduationApplyPageModel
{
    public List<GraduationApplicationWebModel> Applications   { get; set; } = new();
    public int                                 Page           { get; set; } = 1;
    public int                                 PageSize       { get; set; } = 20;
    public int                                 TotalCount     { get; set; }
    public int                                 TotalPages     => PageSize > 0 ? (int)Math.Ceiling((double)TotalCount / PageSize) : 0;
    public bool                                CanSubmitNew   { get; set; }
    public string?                             SuccessMessage { get; set; }
    public string?                             ErrorMessage   { get; set; }
}

public class GraduationApplicationsPageModel
{
    public List<GraduationApplicationWebModel> Applications { get; set; } = new();
    public string? StatusFilter                              { get; set; }
    public Guid?   DepartmentFilter                         { get; set; }
    public int     Page                                     { get; set; } = 1;
    public int     PageSize                                 { get; set; } = 20;
    public int     TotalCount                               { get; set; }
    public int     TotalPages                               => PageSize > 0 ? (int)Math.Ceiling((double)TotalCount / PageSize) : 0;
    public List<LookupItem> Departments                     { get; set; } = new();
}

public class GraduationApplicationDetailPageModel
{
    public GraduationApplicationDetailWebModel? Application { get; set; }
    public string?                              SuccessMessage { get; set; }
    public string?                              ErrorMessage   { get; set; }
}

public class GraduatedCertificateStudentItem
{
    public Guid StudentProfileId { get; set; }
    public Guid StudentUserId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public string RegistrationNumber { get; set; } = string.Empty;
    public Guid DepartmentId { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public Guid ProgramId { get; set; }
    public string ProgramName { get; set; } = string.Empty;
    public Guid? TenantId { get; set; }
    public Guid? CampusId { get; set; }
    public Guid? CourseId { get; set; }
    public decimal Cgpa { get; set; }
    public DateTime? GraduatedDate { get; set; }
    public Guid? LatestDegreeDocumentId { get; set; }
    public DateTime? LatestDegreeGeneratedAtUtc { get; set; }
    public Guid? LatestTranscriptDocumentId { get; set; }
    public DateTime? LatestTranscriptGeneratedAtUtc { get; set; }
    public List<StudentAdditionalCertificateItem> AdditionalCertificates { get; set; } = new();
}

public class StudentAdditionalCertificateItem
{
    public Guid DocumentId { get; set; }
    public Guid StudentProfileId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? DocumentType { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = "application/octet-stream";
    public DateTime UploadedAtUtc { get; set; }
}

public class CertificateDocumentTypeOption
{
    public string Value { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
}

public class CertificateInstitutionOption
{
    public int Value { get; set; }
    public string Label { get; set; } = string.Empty;
}

public class GenerateCertificatesPageModel
{
    public bool IsConnected { get; set; }
    public string? Message { get; set; }
    public SessionIdentity? Identity { get; set; }
    public bool CanManage { get; set; }
    public Guid? SelectedTenantId { get; set; }
    public Guid? SelectedCampusId { get; set; }
    public Guid? SelectedDepartmentId { get; set; }
    public Guid? SelectedCourseId { get; set; }
    public Guid? SelectedSemesterId { get; set; }
    public int? SelectedInstitutionType { get; set; }
    public bool CanSelectInstitution { get; set; }
    public bool ShowUniversityCertificates { get; set; }
    public bool CanUploadAdditionalCertificates { get; set; }
    public string PeriodFilterLabel { get; set; } = "Semester";
    public List<CertificateDocumentTypeOption> AvailableDocumentTypes { get; set; } = new();
    public List<CertificateInstitutionOption> AvailableInstitutionTypes { get; set; } = new();
    public List<TenantItem> Tenants { get; set; } = new();
    public List<CampusItem> Campuses { get; set; } = new();
    public List<LookupItem> Departments { get; set; } = new();
    public List<LookupItem> Courses { get; set; } = new();
    public List<LookupItem> Semesters { get; set; } = new();
    public List<GraduatedCertificateStudentItem> Students { get; set; } = new();
}

// ── Phase 19: Advanced Course Creation & Grading Config ───────────────────────
public class GradeRangeItem
{
    public int    From  { get; set; }
    public int    To    { get; set; }
    public string Label { get; set; } = "";
}

public class GradingConfigPageModel
{
    public List<CourseItem>     Courses       { get; set; } = new();
    public List<LookupItem>     Departments   { get; set; } = new();
    public List<TenantItem>     Tenants       { get; set; } = new();
    public List<CampusItem>     Campuses      { get; set; } = new();
    public List<LookupItem>     Semesters     { get; set; } = new();
    public List<LookupItem>     SubjectOfferings { get; set; } = new();
    public int?                 SelectedInstitutionType { get; set; }
    public Guid?                SelectedTenantId { get; set; }
    public Guid?                SelectedCampusId { get; set; }
    public Guid?                SelectedDepartmentId { get; set; }
    public Guid?                SelectedCourseId  { get; set; }
    public Guid?                SelectedSemesterId { get; set; }
    public Guid?                SelectedSubjectOfferingId { get; set; }
    public decimal              PassThreshold     { get; set; } = 50;
    public string               GradingType       { get; set; } = "GPA";
    public List<GradeRangeItem> GradeRanges       { get; set; } = new();
    public List<InstitutionGradingSectionItem> InstitutionSections { get; set; } = new();
    public bool                 CanManageInstitutionSections { get; set; }
    public bool                 CanSelectTenantCampus { get; set; }
    public bool                 IsUniversitySelected { get; set; }
    public string?              SuccessMessage     { get; set; }
    public string?              ErrorMessage       { get; set; }
    public bool                 IsConnected        { get; set; }
}

public class InstitutionGradingSectionItem
{
    public int      InstitutionType { get; set; }
    public string   Title           { get; set; } = string.Empty;
    public decimal  PassThreshold   { get; set; }
    public decimal  MinThreshold    { get; set; }
    public decimal  MaxThreshold    { get; set; }
    public bool     IsActive        { get; set; }
    public string?  GradeRangesJson { get; set; }
}

// ── Phase 20: Learning Management System (LMS) ─────────────────────────────────
public class LmsVideoItem
{
    public Guid    Id              { get; set; }
    public Guid    ModuleId        { get; set; }
    public string  Title           { get; set; } = string.Empty;
    public string? StorageUrl      { get; set; }
    public string? EmbedUrl        { get; set; }
    public int?    DurationSeconds { get; set; }
}

public class LmsModuleItem
{
    public Guid           Id          { get; set; }
    public Guid           OfferingId  { get; set; }
    public string         Title       { get; set; } = string.Empty;
    public int            WeekNumber  { get; set; }
    public string?        Body        { get; set; }
    public bool           IsPublished { get; set; }
    public DateTime?      PublishedAt { get; set; }
    public List<LmsVideoItem> Videos  { get; set; } = new();
}

public class CourseLmsPageModel
{
    public Guid               OfferingId    { get; set; }
    public string             OfferingTitle { get; set; } = string.Empty;
    public List<LmsModuleItem> Modules      { get; set; } = new();
    public bool               IsConnected   { get; set; }
    /// <summary>Plan M7: the student's modules with items, progress and locks (null for staff or when unavailable).</summary>
    public Tabsan.EduSphere.Application.Lms.StudentModulesResponse? Progress { get; set; }
    /// <summary>The student's courses, for choosing which course to open.</summary>
    public List<MyEnrollmentItem> Courses { get; set; } = new();
}

public class LmsManagePageModel
{
    public Guid               OfferingId    { get; set; }
    public string             OfferingTitle { get; set; } = string.Empty;
    public List<LmsModuleItem> Modules      { get; set; } = new();
    public string?            SuccessMessage { get; set; }
    public string?            ErrorMessage   { get; set; }
    public bool               IsConnected    { get; set; }
    /// <summary>Plan M7: module items, release settings and the course content they can point to (null when unavailable).</summary>
    public Tabsan.EduSphere.Application.Lms.ModuleStructureResponse? Structure { get; set; }
    public List<Tabsan.EduSphere.Application.Lms.LinkableResponse> Linkables { get; set; } = new();
}

public class DiscussionReplyItem
{
    public Guid     Id         { get; set; }
    public Guid     ThreadId   { get; set; }
    public Guid     AuthorId   { get; set; }
    public string   AuthorName { get; set; } = string.Empty;
    public string   Body       { get; set; } = string.Empty;
    public DateTime CreatedAt  { get; set; }
}

public class DiscussionThreadItem
{
    /// <summary>Plan M8.3: the student group the thread belongs to (null = whole course).</summary>
    public Guid?    GroupId    { get; set; }
    public string?  GroupName  { get; set; }
    public Guid     Id         { get; set; }
    public Guid     OfferingId { get; set; }
    public Guid     AuthorId   { get; set; }
    public string   Title      { get; set; } = string.Empty;
    public string   AuthorName { get; set; } = string.Empty;
    public bool     IsPinned   { get; set; }
    public bool     IsClosed   { get; set; }
    public bool     IsSolved   { get; set; }
    public string?  ResolvedByName { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public string   TicketNumber { get; set; } = string.Empty;
    public int      ReplyCount { get; set; }
    public DateTime CreatedAt  { get; set; }
    public List<DiscussionReplyItem> Replies { get; set; } = new();
}

public class DiscussionPageModel
{
    public Guid   OfferingId    { get; set; }
    public Guid?  CurrentUserId { get; set; }
    public bool   CanModerate   { get; set; }
    public string OfferingTitle { get; set; } = string.Empty;
    public List<DiscussionThreadItem> Threads { get; set; } = new();
    /// <summary>Plan M8.3: groups the user can post to (students: their own; staff: every group of the course).</summary>
    public List<(Guid Id, string Name)> Groups { get; set; } = new();
    public string? SuccessMessage { get; set; }
    public string? ErrorMessage   { get; set; }
    public bool    IsConnected    { get; set; }
}

public class DiscussionDetailPageModel
{
    public Guid                OfferingId { get; set; }
    public Guid?               CurrentUserId { get; set; }
    public bool                CanModerate { get; set; }
    public DiscussionThreadItem? Thread   { get; set; }
    public string?             SuccessMessage { get; set; }
    public string?             ErrorMessage   { get; set; }
    public bool                IsConnected    { get; set; }
}

public class AnnouncementItem
{
    public Guid     Id         { get; set; }
    public Guid?    OfferingId { get; set; }
    public string   Title      { get; set; } = string.Empty;
    public string   Body       { get; set; } = string.Empty;
    public string   AuthorName { get; set; } = string.Empty;
    public bool     IsActive   { get; set; }
    public DateTime PostedAt   { get; set; }
    /// <summary>All stored copies (one per offering for a department-wide post).</summary>
    public List<Guid> Ids      { get; set; } = new();
}

public class AnnouncementsPageModel
{
    public Guid   OfferingId    { get; set; }
    public Guid?  SelectedDepartmentId { get; set; }
    public string OfferingTitle { get; set; } = string.Empty;
    public List<TenantItem> Tenants { get; set; } = new();
    public List<CampusItem> Campuses { get; set; } = new();
    public List<LookupItem> Departments { get; set; } = new();
    public List<LookupItem> Offerings { get; set; } = new();
    public Guid? SelectedTenantId { get; set; }
    public Guid? SelectedCampusId { get; set; }
    public bool   IncludeInactive { get; set; }
    public bool   CanManage { get; set; }
    /// <summary>A student: the page lists their own courses only, shows every one of them until they pick one, and has no
    /// department filter, inactive switch or post form.</summary>
    public bool   IsStudentView { get; set; }
    public List<AnnouncementItem> Announcements { get; set; } = new();
    public string? SuccessMessage { get; set; }
    public string? ErrorMessage   { get; set; }
    public bool    IsConnected    { get; set; }
}

public class CourseMaterialItem
{
    public Guid     Id                { get; set; }
    public Guid     DepartmentId      { get; set; }
    public Guid     AcademicProgramId { get; set; }
    public Guid     SemesterId        { get; set; }
    public Guid     CourseId          { get; set; }
    public string   MaterialType      { get; set; } = string.Empty;
    public string   Title             { get; set; } = string.Empty;
    public string?  Description       { get; set; }
    public string?  ExternalUrl       { get; set; }
    public string?  BlobPath          { get; set; }
    public string?  FileName          { get; set; }
    public long?    FileSizeBytes     { get; set; }
    public bool     IsActive          { get; set; }
    public DateTime CreatedAt         { get; set; }
    public DateTime UpdatedAt         { get; set; }
}

public class CourseMaterialManagePageModel
{
    public bool IsConnected { get; set; }
    public string? Message { get; set; }
    public List<TenantItem> Tenants { get; set; } = new();
    public List<CampusItem> Campuses { get; set; } = new();
    public List<LookupItem> Departments { get; set; } = new();
    public List<LookupItem> Programs { get; set; } = new();
    public List<LookupItem> Semesters { get; set; } = new();
    public List<LookupItem> Courses { get; set; } = new();
    public List<CourseMaterialItem> Materials { get; set; } = new();
    public Guid? SelectedTenantId { get; set; }
    public Guid? SelectedCampusId { get; set; }
    public Guid? SelectedDepartmentId { get; set; }
    public Guid? SelectedAcademicProgramId { get; set; }
    public Guid? SelectedSemesterId { get; set; }
    public Guid? SelectedCourseId { get; set; }
    public string PeriodFilterLabel { get; set; } = "Semester";
    public string PeriodFilterPlaceholder { get; set; } = "All Semesters";
    public bool ActiveOnly { get; set; } = true;
    public bool CanManage { get; set; }
}

public class CourseMaterialStudentPageModel
{
    public bool IsConnected { get; set; }
    public string? Message { get; set; }
    public List<TenantItem> Tenants { get; set; } = new();
    public List<CampusItem> Campuses { get; set; } = new();
    public List<LookupItem> Departments { get; set; } = new();
    public List<LookupItem> Programs { get; set; } = new();
    public List<LookupItem> Semesters { get; set; } = new();
    public List<LookupItem> Courses { get; set; } = new();
    public List<CourseMaterialItem> Materials { get; set; } = new();
    public Guid? SelectedTenantId { get; set; }
    public Guid? SelectedCampusId { get; set; }
    public Guid? SelectedDepartmentId { get; set; }
    public Guid? SelectedAcademicProgramId { get; set; }
    public Guid? SelectedSemesterId { get; set; }
    public Guid? SelectedCourseId { get; set; }
    public string PeriodFilterLabel { get; set; } = "Semester";
    public string PeriodFilterPlaceholder { get; set; } = "All Semesters";
}

// ── Phase 21: Study Planner ─────────────────────────────────────────────────
public class StudyPlanCourseItem
{
    public Guid   CourseId    { get; set; }
    public string CourseCode  { get; set; } = string.Empty;
    public string CourseTitle { get; set; } = string.Empty;
    public int    CreditHours { get; set; }
    public string CourseType  { get; set; } = string.Empty;
}

public class StudyPlanItem
{
    public Guid                    Id                  { get; set; }
    public Guid                    StudentProfileId    { get; set; }
    public string                  PlannedSemesterName { get; set; } = string.Empty;
    public string?                 Notes               { get; set; }
    public string                  AdvisorStatus       { get; set; } = string.Empty;
    public string?                 AdvisorNotes        { get; set; }
    public Guid?                   ReviewedByUserId    { get; set; }
    public int                     TotalCreditHours    { get; set; }
    public List<StudyPlanCourseItem> Courses           { get; set; } = new();
    public DateTime                CreatedAt           { get; set; }
}

public class StudyPlanPageModel
{
    public Guid                    StudentProfileId      { get; set; }
    public Guid?                   SelectedTenantId      { get; set; }
    public Guid?                   SelectedCampusId      { get; set; }
    public Guid?                   SelectedDepartmentId  { get; set; }
    public Guid?                   SelectedStudentProfileId { get; set; }
    public List<LookupItem>        Tenants               { get; set; } = new();
    public List<LookupItem>        Campuses              { get; set; } = new();
    public List<LookupItem>        Departments           { get; set; } = new();
    public List<StudentItem>       Students              { get; set; } = new();
    public List<StudyPlanItem>     Plans                 { get; set; } = new();
    public string?                 Message               { get; set; }
    public string?                 SuccessMessage        { get; set; }
    public string?                 ErrorMessage          { get; set; }
    public bool                    IsConnected           { get; set; }
}

public class StudyPlanDetailPageModel
{
    public StudyPlanItem Plan                 { get; set; } = new();
    public Guid?         SelectedTenantId     { get; set; }
    public Guid?         SelectedCampusId     { get; set; }
    public Guid?         SelectedDepartmentId { get; set; }
    public Guid?         SelectedStudentProfileId { get; set; }
    public string?       SuccessMessage       { get; set; }
    public string?       ErrorMessage         { get; set; }
    public bool          IsConnected          { get; set; }
}

public class RecommendationItem
{
    public Guid   CourseId    { get; set; }
    public string CourseCode  { get; set; } = string.Empty;
    public string CourseTitle { get; set; } = string.Empty;
    public int    CreditHours { get; set; }
    public string CourseType  { get; set; } = string.Empty;
    public string Reason      { get; set; } = string.Empty;
}

public class RecommendationsPageModel
{
    public Guid                   StudentProfileId      { get; set; }
    public string                 PlannedSemesterName   { get; set; } = string.Empty;
    public int                    MaxCreditLoad         { get; set; }
    public int                    RecommendedTotalCredits { get; set; }
    public List<RecommendationItem> Recommendations     { get; set; } = new();
    public string?                SuccessMessage        { get; set; }
    public string?                ErrorMessage          { get; set; }
    public bool                   IsConnected           { get; set; }
}

// ── Phase 24 — Dynamic Module & UI Composition ────────────────────────────────
public class DashboardCompositionModel
{
    public bool                              IsConnected   { get; set; }
    public bool                              CanManageModules { get; set; }
    public string?                           Message       { get; set; }
    public List<ModuleVisibilityItem>        Modules       { get; set; } = new();
    public List<WidgetItem>                  Widgets       { get; set; } = new();
    public string PeriodLabel       { get; set; } = "Semester";
    public string ProgressionLabel  { get; set; } = "Progression";
    public string GradingLabel      { get; set; } = "GPA/CGPA";
    public string CourseLabel       { get; set; } = "Course";
    public string StudentGroupLabel { get; set; } = "Batch";
}

public class ModuleVisibilityItem
{
    public string Key          { get; set; } = "";
    public string Name         { get; set; } = "";
    public bool   IsActive     { get; set; }
    public bool   IsAccessible { get; set; }
}

public class WidgetItem
{
    public string Key   { get; set; } = "";
    public string Title { get; set; } = "";
    public string Icon  { get; set; } = "";
    public int    Order { get; set; }
}

// ── Phase 27 — Student Portal Capability Matrix ───────────────────────────────
public class PortalCapabilityMatrixPageModel
{
    public bool IsConnected { get; set; }
    public string? Message { get; set; }
    public bool IncludeSchool { get; set; }
    public bool IncludeCollege { get; set; }
    public bool IncludeUniversity { get; set; }
    public List<PortalCapabilityMatrixItem> Rows { get; set; } = new();
}

public class PortalCapabilityMatrixItem
{
    public string CapabilityKey { get; set; } = "";
    public string CapabilityName { get; set; } = "";
    public string ModuleKey { get; set; } = "";
    public string ModuleName { get; set; } = "";
    public string Route { get; set; } = "";
    public string Description { get; set; } = "";
    public bool IsModuleActive { get; set; }
    public bool IsLicenseGated { get; set; }
    public bool Student { get; set; }
    public bool Faculty { get; set; }
    public bool Admin { get; set; }
    public bool SuperAdmin { get; set; }
    public bool University { get; set; }
    public bool School { get; set; }
    public bool College { get; set; }
}