using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Tabsan.EduSphere.Application.Interfaces;
using Tabsan.EduSphere.Infrastructure.Persistence;

namespace Tabsan.EduSphere.API.Services;

/// <summary>
/// Resolves role and tenant/campus scope from the current HTTP user claims.
/// </summary>
public sealed class HttpAccessScopeResolver : IAccessScopeResolver
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IServiceProvider _services;

    public HttpAccessScopeResolver(IHttpContextAccessor httpContextAccessor, IServiceProvider services)
    {
        _httpContextAccessor = httpContextAccessor;
        _services = services;
    }

    public bool IsSuperAdmin() => HasRole("SuperAdmin");

    public Guid? GetTenantId()
    {
        var user = _httpContextAccessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true)
            return null;

        return TryParseGuidClaim(user, "tenant_id", "tenantId", "tid");
    }

    public Guid? GetCampusId()
    {
        var user = _httpContextAccessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true)
            return null;

        return TryParseGuidClaim(user, "campus_id", "campusId", "cid");
    }

    /// <inheritdoc />
    public async Task<bool> CoversOfferingAsync(Guid offeringId, Guid? offeringCampusId, CancellationToken ct = default)
    {
        if (IsSuperAdmin() || GetCampusId() is not { } campus || campus == offeringCampusId) return true;
        // An admin of departments on several campuses (assigned by a SuperAdmin): the course's department decides.
        if (AdminUserId() is not { } userId) return false;
        var db = _services.GetRequiredService<ApplicationDbContext>(); // only resolved here: most checks never need it
        return await db.CourseOfferings.IgnoreQueryFilters().AsNoTracking()
            .Where(o => o.Id == offeringId)
            .AnyAsync(o => db.AdminDepartmentAssignments.Any(a => a.AdminUserId == userId && a.RemovedAt == null && a.DepartmentId == o.Course.DepartmentId), ct);
    }

    /// <inheritdoc />
    public async Task<bool> CoversDepartmentAsync(Guid departmentId, Guid? departmentCampusId, CancellationToken ct = default)
    {
        if (IsSuperAdmin() || GetCampusId() is not { } campus || campus == departmentCampusId) return true;
        if (AdminUserId() is not { } userId) return false;
        var db = _services.GetRequiredService<ApplicationDbContext>();
        return await db.AdminDepartmentAssignments.AsNoTracking()
            .AnyAsync(a => a.AdminUserId == userId && a.RemovedAt == null && a.DepartmentId == departmentId, ct);
    }

    /// <summary>The caller's user id when they are an Admin (only admins are assigned to departments across campuses).</summary>
    private Guid? AdminUserId()
    {
        if (!HasRole("Admin")) return null;
        var user = _httpContextAccessor.HttpContext?.User;
        return Guid.TryParse(user?.FindFirstValue(ClaimTypes.NameIdentifier) ?? user?.FindFirstValue("sub"), out var id) ? id : null;
    }

    private bool HasRole(string role)
    {
        var user = _httpContextAccessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true)
            return false;

        return user.IsInRole(role)
            || string.Equals(user.FindFirstValue(ClaimTypes.Role), role, StringComparison.OrdinalIgnoreCase)
            || string.Equals(user.FindFirstValue("role"), role, StringComparison.OrdinalIgnoreCase);
    }

    private static Guid? TryParseGuidClaim(ClaimsPrincipal user, params string[] claimTypes)
    {
        foreach (var claimType in claimTypes)
        {
            var raw = user.FindFirstValue(claimType);
            if (Guid.TryParse(raw, out var parsed))
                return parsed;
        }

        return null;
    }
}
