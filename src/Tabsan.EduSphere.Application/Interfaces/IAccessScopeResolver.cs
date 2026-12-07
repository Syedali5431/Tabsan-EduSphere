namespace Tabsan.EduSphere.Application.Interfaces;

/// <summary>
/// Resolves caller access scope from the current request identity.
/// SuperAdmin callers bypass tenant/campus scoping.
/// </summary>
public interface IAccessScopeResolver
{
    bool IsSuperAdmin();
    Guid? GetTenantId();
    Guid? GetCampusId();

    /// <summary>
    /// Whether the caller's campus covers a course offering on <paramref name="offeringCampusId"/>: a SuperAdmin, a caller
    /// without a campus, a caller on the same campus — or an Admin assigned to the course's department, since a school's
    /// admin can run departments on several campuses (the course lists already follow those assignments). The tenant is
    /// checked separately by the caller.
    /// </summary>
    Task<bool> CoversOfferingAsync(Guid offeringId, Guid? offeringCampusId, CancellationToken ct = default)
        => Task.FromResult(IsSuperAdmin() || GetCampusId() is not { } campus || campus == offeringCampusId);

    /// <summary>As <see cref="CoversOfferingAsync"/> for a department (for example a student's): the same campus, or an Admin assigned to it.</summary>
    Task<bool> CoversDepartmentAsync(Guid departmentId, Guid? departmentCampusId, CancellationToken ct = default)
        => Task.FromResult(IsSuperAdmin() || GetCampusId() is not { } campus || campus == departmentCampusId);
}
