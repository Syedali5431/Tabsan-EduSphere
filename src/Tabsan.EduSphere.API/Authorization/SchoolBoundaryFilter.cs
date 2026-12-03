using System.Collections;
using System.Collections.Concurrent;
using System.Reflection;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using Tabsan.EduSphere.Application.Interfaces;
using Tabsan.EduSphere.Domain.Academic;
using Tabsan.EduSphere.Infrastructure.Persistence;

namespace Tabsan.EduSphere.API.Authorization;

/// <summary>
/// The border between schools on one server, checked in one place for every address of the API. Whatever an address does itself,
/// a caller never opens or changes something of another school: every id in the address, the query and the body that names a
/// student, course, class, assignment, department, account and so on (by the parameter's name) must be of the caller's school.
/// Students reach only their own record, parents only their linked children's, and staff of one campus only that campus's students
/// (an admin also the departments assigned to them). SuperAdmins pass; so do things that belong to no school and unknown ids
/// (the address itself answers "not found").
/// </summary>
public sealed class SchoolBoundaryFilter(ApplicationDbContext db, IAccessScopeResolver scope) : IAsyncActionFilter
{
    private enum Kind { Student, Offering, Course, Assignment, Submission, Quiz, Program, Department, User, Module, Video, Rubric, Plan, Tenant, Campus }

    private static readonly Dictionary<string, Kind> Names = new(StringComparer.OrdinalIgnoreCase)
    {
        ["studentProfileId"] = Kind.Student, ["studentProfileIds"] = Kind.Student, ["studentId"] = Kind.Student, ["studentIds"] = Kind.Student,
        ["offeringId"] = Kind.Offering, ["courseOfferingId"] = Kind.Offering, ["offeringIds"] = Kind.Offering, ["courseOfferingIds"] = Kind.Offering,
        ["courseId"] = Kind.Course, ["courseIds"] = Kind.Course, ["prereqCourseId"] = Kind.Course, ["prerequisiteCourseId"] = Kind.Course,
        ["assignmentId"] = Kind.Assignment, ["submissionId"] = Kind.Submission, ["assignmentSubmissionId"] = Kind.Submission, ["quizId"] = Kind.Quiz,
        ["programId"] = Kind.Program, ["departmentId"] = Kind.Department, ["departmentIds"] = Kind.Department,
        ["userId"] = Kind.User, ["userIds"] = Kind.User, ["parentUserId"] = Kind.User, ["facultyUserId"] = Kind.User, ["adminUserId"] = Kind.User,
        ["studentUserId"] = Kind.User, ["teacherUserId"] = Kind.User, ["recipientUserId"] = Kind.User, ["recipientUserIds"] = Kind.User,
        ["moduleId"] = Kind.Module, ["videoId"] = Kind.Video, ["rubricId"] = Kind.Rubric, ["planId"] = Kind.Plan,
        ["tenantId"] = Kind.Tenant, ["campusId"] = Kind.Campus
    };

    /// <summary>Addresses whose plain {id} is one of these.</summary>
    private static readonly Dictionary<string, Kind[]> PlainIds = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Student"] = [Kind.Student], ["Course"] = [Kind.Course, Kind.Offering], ["Department"] = [Kind.Department], ["Program"] = [Kind.Program],
        ["Assignment"] = [Kind.Assignment, Kind.Submission], ["Quiz"] = [Kind.Quiz], ["Campus"] = [Kind.Campus]
    };

    /// <summary>Course pages that check nothing themselves: a student must be enrolled, staff of a campus need the course's campus.</summary>
    private static readonly HashSet<string> CourseMembersOnly = new(StringComparer.OrdinalIgnoreCase) { "Lms", "Gradebook", "Rubric", "Attendance" };

    private static readonly ConcurrentDictionary<Type, (PropertyInfo Property, Kind? Kind)[]> Properties = new();

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var user = context.HttpContext.User;
        if (user.Identity?.IsAuthenticated == true && !scope.IsSuperAdmin() && scope.GetTenantId() is { } tenant
            && !await AllowedAsync(context, user, tenant, context.HttpContext.RequestAborted))
        {
            context.Result = new ObjectResult(new { message = "You do not have access to this record." }) { StatusCode = StatusCodes.Status403Forbidden };
            return;
        }
        await next();
    }

    private async Task<bool> AllowedAsync(ActionExecutingContext context, ClaimsPrincipal user, Guid tenant, CancellationToken ct)
    {
        var controller = (context.ActionDescriptor as ControllerActionDescriptor)?.ControllerName ?? "";
        var found = new Dictionary<Kind, HashSet<Guid>>();
        foreach (var (name, value) in context.ActionArguments)
        {
            if (name.Equals("id", StringComparison.OrdinalIgnoreCase) && PlainIds.TryGetValue(controller, out var kinds)) foreach (var kind in kinds) Add(found, kind, value);
            else if (Names.TryGetValue(name, out var kind)) Add(found, kind, value);
            else Scan(found, value, 0);
        }
        if (found.Count == 0) return true;

        foreach (var (kind, ids) in found)
            if (await OutsideAsync(kind, ids.ToList(), tenant, ct)) return false;

        if (found.TryGetValue(Kind.Student, out var students) && !await MayReachStudentsAsync(user, students.ToList(), ct)) return false;
        return await MayReachCourseAsync(controller, user, found, ct);
    }

    private static void Add(Dictionary<Kind, HashSet<Guid>> found, Kind kind, object? value)
    {
        switch (value)
        {
            case Guid id when id != Guid.Empty: (found.TryGetValue(kind, out var set) ? set : found[kind] = []).Add(id); break;
            case string text when Guid.TryParse(text, out var id): Add(found, kind, id); break;
            case IEnumerable<Guid> many: foreach (var id in many) Add(found, kind, id); break;
        }
    }

    /// <summary>The ids in a body: its own properties and those of the rows in it.</summary>
    private static void Scan(Dictionary<Kind, HashSet<Guid>> found, object? value, int depth)
    {
        if (value is null or string or CancellationToken or IFormFile or Stream || depth > 2) return;
        var type = value.GetType();
        if (value is IEnumerable rows and not IDictionary) { foreach (var row in rows) { if (row is null || row.GetType().IsPrimitive || row is string or Guid) return; Scan(found, row, depth + 1); } return; }
        if (type.Namespace?.StartsWith("Tabsan.", StringComparison.Ordinal) != true || type.IsEnum) return;
        foreach (var (property, kind) in Properties.GetOrAdd(type, static t => t.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                     .Where(p => p.CanRead && p.GetIndexParameters().Length == 0 && !p.PropertyType.IsPrimitive)
                     .Select(p => (p, Names.TryGetValue(p.Name, out var k) ? k : (Kind?)null)).ToArray()))
        {
            if (kind is { } k) Add(found, k, property.GetValue(value));
            else if (property.PropertyType != typeof(string) && (typeof(IEnumerable).IsAssignableFrom(property.PropertyType) || property.PropertyType.Namespace?.StartsWith("Tabsan.", StringComparison.Ordinal) == true))
                Scan(found, property.GetValue(value), depth + 1);
        }
    }

    /// <summary>One of the ids belongs to another school.</summary>
    private Task<bool> OutsideAsync(Kind kind, List<Guid> ids, Guid tenant, CancellationToken ct)
    {
        var offerings = db.CourseOfferings.IgnoreQueryFilters().AsNoTracking().Where(o => (o.TenantId ?? o.Course.TenantId ?? o.Course.Department.TenantId ?? tenant) != tenant);
        var modules = db.CourseContentModules.IgnoreQueryFilters().AsNoTracking().Where(m => offerings.Any(o => o.Id == m.OfferingId));
        var assignments = db.Assignments.IgnoreQueryFilters().AsNoTracking().Where(a => offerings.Any(o => o.Id == a.CourseOfferingId));
        var students = db.StudentProfiles.IgnoreQueryFilters().AsNoTracking().Where(s => (s.Department.TenantId ?? tenant) != tenant);
        return kind switch
        {
            Kind.Student => students.AnyAsync(s => ids.Contains(s.Id), ct),
            Kind.Offering => offerings.AnyAsync(o => ids.Contains(o.Id), ct),
            Kind.Course => db.Courses.IgnoreQueryFilters().AsNoTracking().AnyAsync(c => ids.Contains(c.Id) && (c.TenantId ?? c.Department.TenantId ?? tenant) != tenant, ct),
            Kind.Assignment => assignments.AnyAsync(a => ids.Contains(a.Id), ct),
            Kind.Submission => db.AssignmentSubmissions.IgnoreQueryFilters().AsNoTracking().AnyAsync(s => ids.Contains(s.Id) && assignments.Any(a => a.Id == s.AssignmentId), ct),
            Kind.Quiz => db.Quizzes.IgnoreQueryFilters().AsNoTracking().AnyAsync(q => ids.Contains(q.Id) && offerings.Any(o => o.Id == q.CourseOfferingId), ct),
            Kind.Program => db.AcademicPrograms.IgnoreQueryFilters().AsNoTracking().AnyAsync(p => ids.Contains(p.Id) && (p.Department.TenantId ?? tenant) != tenant, ct),
            Kind.Department => db.Departments.IgnoreQueryFilters().AsNoTracking().AnyAsync(d => ids.Contains(d.Id) && (d.TenantId ?? tenant) != tenant, ct),
            Kind.User => db.Users.IgnoreQueryFilters().AsNoTracking().AnyAsync(u => ids.Contains(u.Id) && (u.TenantId ?? tenant) != tenant, ct),
            Kind.Module => modules.AnyAsync(m => ids.Contains(m.Id), ct),
            Kind.Video => db.ContentVideos.IgnoreQueryFilters().AsNoTracking().AnyAsync(v => ids.Contains(v.Id) && modules.Any(m => m.Id == v.ModuleId), ct),
            Kind.Rubric => db.Rubrics.IgnoreQueryFilters().AsNoTracking().AnyAsync(r => ids.Contains(r.Id) && assignments.Any(a => a.Id == r.AssignmentId), ct),
            Kind.Plan => db.StudyPlans.IgnoreQueryFilters().AsNoTracking().AnyAsync(p => ids.Contains(p.Id) && students.Any(s => s.Id == p.StudentProfileId), ct),
            Kind.Tenant => Task.FromResult(ids.Any(id => id != tenant)),
            Kind.Campus => db.Campuses.IgnoreQueryFilters().AsNoTracking().AnyAsync(c => ids.Contains(c.Id) && c.TenantId != tenant, ct),
            _ => Task.FromResult(false)
        };
    }

    private async Task<bool> MayReachStudentsAsync(ClaimsPrincipal user, List<Guid> ids, CancellationToken ct)
    {
        var userId = UserId(user);
        var profiles = db.StudentProfiles.IgnoreQueryFilters().AsNoTracking().Where(s => ids.Contains(s.Id));
        if (user.IsInRole("Student")) return !await profiles.AnyAsync(s => s.UserId != userId, ct);
        if (user.IsInRole("Parent")) return !await profiles.AnyAsync(s => !db.ParentStudentLinks.Any(l => l.ParentUserId == userId && l.StudentProfileId == s.Id && l.IsActive), ct);
        if (scope.GetCampusId() is null) return true;
        foreach (var d in await profiles.Select(s => new { s.DepartmentId, s.Department.CampusId }).Distinct().ToListAsync(ct))
            if (d.CampusId is not null && !await scope.CoversDepartmentAsync(d.DepartmentId, d.CampusId, ct)) return false;
        return true;
    }

    private async Task<bool> MayReachCourseAsync(string controller, ClaimsPrincipal user, Dictionary<Kind, HashSet<Guid>> found, CancellationToken ct)
    {
        var userId = UserId(user);
        if (found.TryGetValue(Kind.Plan, out var plans) && controller == "StudyPlan")
        {
            var owners = await db.StudyPlans.IgnoreQueryFilters().AsNoTracking().Where(p => plans.Contains(p.Id)).Select(p => p.StudentProfileId).ToListAsync(ct);
            if (!await MayReachStudentsAsync(user, owners, ct)) return false;
        }
        if (!CourseMembersOnly.Contains(controller)) return true;

        if (user.IsInRole("Student") && found.TryGetValue(Kind.Submission, out var work)
            && await db.AssignmentSubmissions.IgnoreQueryFilters().AsNoTracking().AnyAsync(s => work.Contains(s.Id) && !db.StudentProfiles.Any(p => p.Id == s.StudentProfileId && p.UserId == userId), ct))
            return false;

        var offerings = new HashSet<Guid>(found.GetValueOrDefault(Kind.Offering) ?? []);
        if (found.TryGetValue(Kind.Module, out var modules)) offerings.UnionWith(await db.CourseContentModules.IgnoreQueryFilters().AsNoTracking().Where(m => modules.Contains(m.Id)).Select(m => m.OfferingId).ToListAsync(ct));
        if (found.TryGetValue(Kind.Video, out var videos)) offerings.UnionWith(await db.ContentVideos.IgnoreQueryFilters().AsNoTracking().Where(v => videos.Contains(v.Id))
            .Join(db.CourseContentModules.IgnoreQueryFilters(), v => v.ModuleId, m => m.Id, (_, m) => m.OfferingId).ToListAsync(ct));
        var assignments = new HashSet<Guid>(found.GetValueOrDefault(Kind.Assignment) ?? []);
        if (found.TryGetValue(Kind.Rubric, out var rubrics)) assignments.UnionWith(await db.Rubrics.IgnoreQueryFilters().AsNoTracking().Where(r => rubrics.Contains(r.Id)).Select(r => r.AssignmentId).ToListAsync(ct));
        if (assignments.Count > 0) offerings.UnionWith(await db.Assignments.IgnoreQueryFilters().AsNoTracking().Where(a => assignments.Contains(a.Id)).Select(a => a.CourseOfferingId).ToListAsync(ct));
        if (offerings.Count == 0) return true;

        if (user.IsInRole("Student"))
            return await db.Enrollments.IgnoreQueryFilters().AsNoTracking()
                .Where(e => offerings.Contains(e.CourseOfferingId) && e.Status == EnrollmentStatus.Active
                    && db.StudentProfiles.Any(p => p.Id == e.StudentProfileId && p.UserId == userId))
                .Select(e => e.CourseOfferingId).Distinct().CountAsync(ct) == await db.CourseOfferings.IgnoreQueryFilters().CountAsync(o => offerings.Contains(o.Id), ct);

        if (scope.GetCampusId() is null) return true;
        foreach (var o in await db.CourseOfferings.IgnoreQueryFilters().AsNoTracking().Where(o => offerings.Contains(o.Id)).Select(o => new { o.Id, o.CampusId }).ToListAsync(ct))
            if (o.CampusId is not null && !await scope.CoversOfferingAsync(o.Id, o.CampusId, ct)) return false;
        return true;
    }

    private static Guid UserId(ClaimsPrincipal user)
        => Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub"), out var id) ? id : Guid.Empty;
}
