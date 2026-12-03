using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Tabsan.EduSphere.Application.DTOs.Academic;
using Tabsan.EduSphere.Application.Interfaces;
using Tabsan.EduSphere.Domain.Academic;
using Tabsan.EduSphere.Domain.Interfaces;

namespace Tabsan.EduSphere.API.Controllers;

/// <summary>
/// Manages student profiles and the self-registration flow.
/// Self-registration is open (AllowAnonymous). All other operations require authentication.
/// </summary>
[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class StudentController : ControllerBase
{
    private readonly IStudentRegistrationService _registrationService;
    private readonly IStudentProfileRepository _studentRepo;
    private readonly IRegistrationWhitelistRepository _whitelistRepo;
    private readonly IFacultyAssignmentRepository _facultyAssignments;
    private readonly IAdminAssignmentRepository _adminAssignments;
    private readonly IDepartmentRepository _departments;

    public StudentController(
        IStudentRegistrationService registrationService,
        IStudentProfileRepository studentRepo,
        IRegistrationWhitelistRepository whitelistRepo,
        IFacultyAssignmentRepository facultyAssignments,
        IAdminAssignmentRepository adminAssignments,
        IDepartmentRepository departments)
    {
        _registrationService = registrationService;
        _studentRepo = studentRepo;
        _whitelistRepo = whitelistRepo;
        _facultyAssignments = facultyAssignments;
        _adminAssignments = adminAssignments;
        _departments = departments;
    }

    // ── POST /api/v1/student/register (public) ────────────────────────────────

    /// <summary>
    /// Allows a new student to self-register using a pre-loaded whitelist identifier
    /// (email or registration number). Creates both the User account and the StudentProfile.
    /// </summary>
    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> SelfRegister([FromBody] StudentSelfRegisterRequest request, CancellationToken ct)
    {
        var userId = await _registrationService.SelfRegisterAsync(request, ct);
        return userId is null
            ? BadRequest("Registration identifier not found or already used. Contact your department administrator.")
            : Ok(new { UserId = userId.Value, Message = "Account created. Please log in." });
    }

    // ── GET /api/v1/student/profile ───────────────────────────────────────────

    /// <summary>Returns the student profile for the currently authenticated user.</summary>
    [HttpGet("profile")]
    [Authorize(Roles = "Student")]
    public async Task<IActionResult> GetMyProfile([FromServices] IUserRepository users, CancellationToken ct)
    {
        var userId = GetUserId();
        var profile = await _studentRepo.GetByUserIdAsync(userId, ct);
        if (profile is null) return NotFound("Student profile not found.");

        return Ok(new
        {
            profile.Id, profile.RegistrationNumber, FullName = (await users.GetDisplayNamesAsync([userId], ct)).GetValueOrDefault(userId), profile.ProgramId,
            ProgramName = profile.Program?.Name,
            TotalSemesters = profile.Program?.TotalSemesters ?? 0,
            profile.DepartmentId, DeptName = profile.Department?.Name,
            InstitutionType = (int)(profile.Department?.InstitutionType ?? Domain.Enums.InstitutionType.University),
            TenantId = profile.Department?.TenantId,
            CampusId = profile.Department?.CampusId,
            profile.AdmissionDate, profile.Cgpa, profile.CurrentSemesterNumber
        });
    }

    // ── GET /api/v1/student ───────────────────────────────────────────────────

    /// <summary>Returns all student profiles. Admin and SuperAdmin only.</summary>
    // Finance needs the student list to raise and record fee payments.
    [HttpGet]
    [Authorize(Roles = "SuperAdmin,Admin,Faculty,Finance")]
    public async Task<IActionResult> GetAll([FromServices] IUserRepository users, [FromQuery] Guid? departmentId, [FromQuery] int? institutionType, CancellationToken ct)
    {
        var callerInstitutionType = GetCurrentInstitutionType();

        if (departmentId.HasValue && callerInstitutionType.HasValue)
        {
            var requestedDepartment = await _departments.GetByIdAsync(departmentId.Value, ct);
            if (requestedDepartment is null)
                return NotFound("Department not found.");

            if ((int)requestedDepartment.InstitutionType != callerInstitutionType.Value)
                return Forbid();
        }

        var students = await _studentRepo.GetAllAsync(departmentId, ct);

        // Issue-Fix Phase 3 Stage 3.4 — Replace Forbid with scoped filter; faculty sees only their assigned-dept students.
        if (User.IsInRole("Faculty") && !User.IsInRole("Admin") && !User.IsInRole("SuperAdmin"))
        {
            var allowedDepartmentIds = await _facultyAssignments.GetDepartmentIdsForFacultyAsync(GetUserId(), ct);
            // If an explicit dept is requested that's outside allowed list, scope to allowed only (no 403).
            students = students.Where(sp => allowedDepartmentIds.Contains(sp.DepartmentId)).ToList();
        }

        if (User.IsInRole("Admin") && !User.IsInRole("SuperAdmin"))
        {
            var adminUserId = GetUserId();
            if (adminUserId == Guid.Empty)
                return Forbid();

            var allowedDepartmentIds = await _adminAssignments.GetDepartmentIdsForAdminAsync(adminUserId, ct);
            if (departmentId.HasValue && !allowedDepartmentIds.Contains(departmentId.Value))
                return Forbid();

            students = students.Where(sp => allowedDepartmentIds.Contains(sp.DepartmentId)).ToList();
        }

        // Finance: the students of their own school (and campus).
        if (!User.IsInRole("SuperAdmin") && Claim("tenant_id", "tenantId") is { } tenant)
            students = students.Where(sp => sp.Department?.TenantId is null || sp.Department.TenantId == tenant).ToList();
        if (User.IsInRole("Finance") && Claim("campus_id", "campusId") is { } campus)
            students = students.Where(sp => sp.Department?.CampusId is null || sp.Department.CampusId == campus).ToList();

        if (callerInstitutionType.HasValue)
        {
            students = students
                .Where(sp => sp.Department is not null && (int)sp.Department.InstitutionType == callerInstitutionType.Value)
                .ToList();
        }

        // Institute filter (School / College / University) chosen in the portal.
        if (institutionType.HasValue)
        {
            students = students
                .Where(sp => sp.Department is not null && (int)sp.Department.InstitutionType == institutionType.Value)
                .ToList();
        }

        var names = await users.GetDisplayNamesAsync(students.Select(sp => sp.UserId).ToList(), ct);
        return Ok(students.Select(sp => new
        {
            sp.Id, sp.UserId, sp.RegistrationNumber, FullName = names.GetValueOrDefault(sp.UserId), sp.ProgramId,
            ProgramName = sp.Program?.Name,
            sp.DepartmentId, DepartmentName = sp.Department?.Name ?? "",
            sp.Cgpa, sp.CurrentSemesterNumber, sp.AdmissionDate,
            Status = sp.Status.ToString()
        }));
    }

    // ── POST /api/v1/student (admin-managed) ──────────────────────────────────

    /// <summary>
    /// Admin-managed student profile creation for an existing User account.
    /// Used when the Admin created the user directly and now attaches the academic profile.
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "SuperAdmin,Admin")]
    public async Task<IActionResult> Create([FromBody] CreateStudentProfileRequest request, CancellationToken ct)
    {
        try
        {
            var profileId = await _registrationService.CreateProfileAsync(request, ct);
            return Created($"/api/v1/student/{profileId}", new { Id = profileId });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(ex.Message);
        }
    }

    // ── POST /api/v1/student/whitelist ────────────────────────────────────────

    /// <summary>Adds a single entry to the registration whitelist. Admin and SuperAdmin only.</summary>
    [HttpPost("whitelist")]
    [Authorize(Roles = "SuperAdmin,Admin")]
    public async Task<IActionResult> AddWhitelistEntry([FromBody] WhitelistEntryRequest request, CancellationToken ct)
    {
        if (!Enum.TryParse<WhitelistIdentifierType>(request.IdentifierType, ignoreCase: true, out var idType))
            return BadRequest($"Invalid identifier type '{request.IdentifierType}'. Use 'Email' or 'RegistrationNumber'.");

        var entry = new RegistrationWhitelist(idType, request.IdentifierValue, request.DepartmentId, request.ProgramId);
        await _whitelistRepo.AddAsync(entry, ct);
        await _whitelistRepo.SaveChangesAsync(ct);
        return Created(string.Empty, new { entry.Id });
    }

    // ── POST /api/v1/student/whitelist/bulk ───────────────────────────────────

    /// <summary>Bulk-loads whitelist entries (cohort import). Admin and SuperAdmin only.</summary>
    [HttpPost("whitelist/bulk")]
    [Authorize(Roles = "SuperAdmin,Admin")]
    public async Task<IActionResult> BulkAddWhitelistEntries([FromBody] IEnumerable<WhitelistEntryRequest> requests, CancellationToken ct)
    {
        var entries = new List<RegistrationWhitelist>();
        foreach (var r in requests)
        {
            if (!Enum.TryParse<WhitelistIdentifierType>(r.IdentifierType, ignoreCase: true, out var idType))
                return BadRequest($"Invalid identifier type '{r.IdentifierType}'.");
            entries.Add(new RegistrationWhitelist(idType, r.IdentifierValue, r.DepartmentId, r.ProgramId));
        }

        await _whitelistRepo.AddRangeAsync(entries, ct);
        await _whitelistRepo.SaveChangesAsync(ct);
        return Ok(new { Added = entries.Count });
    }

    // ── Helper ─────────────────────────────────────────────────────────────────
    private Guid? Claim(params string[] types) => types.Select(t => User.FindFirstValue(t)).FirstOrDefault(v => v is not null) is { } raw && Guid.TryParse(raw, out var id) ? id : null;

    private Guid GetUserId()
    {
        var raw = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(raw, out var id) ? id : Guid.Empty;
    }

    private int? GetCurrentInstitutionType()
    {
        var raw = User.FindFirst("institutionType")?.Value;
        return int.TryParse(raw, out var value) ? value : null;
    }
}
