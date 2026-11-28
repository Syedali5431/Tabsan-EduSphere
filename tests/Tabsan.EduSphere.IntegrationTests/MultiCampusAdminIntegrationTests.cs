using System.Net;
using System.Net.Http.Headers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tabsan.EduSphere.Domain.Academic;
using Tabsan.EduSphere.Domain.Enums;
using Tabsan.EduSphere.Domain.Identity;
using Tabsan.EduSphere.Domain.Tenancy;
using Tabsan.EduSphere.Infrastructure.Persistence;
using Tabsan.EduSphere.IntegrationTests.Infrastructure;

namespace Tabsan.EduSphere.IntegrationTests;

/// <summary>
/// An admin based on one campus whom a SuperAdmin assigned to a department on another campus (decided 2026-11-30): the
/// course lists already show that department's courses, and the course pages that check the campus now open them too.
/// Admins without the assignment, teachers of the first campus and removed assignments are still refused.
/// </summary>
[Collection(EduSphereCollection.Name)]
public class MultiCampusAdminIntegrationTests
{
    private readonly EduSphereWebFactory _factory;

    public MultiCampusAdminIntegrationTests(EduSphereWebFactory factory) => _factory = factory;

    private sealed record Seed(Guid TenantId, Guid HomeCampusId, Guid OfferingId, Guid AssignedAdminId, Guid OtherAdminId, Guid RemovedAdminId);

    public static IEnumerable<object[]> CoursePages() =>
    [
        ["api/v1/lms/offerings/{0}/progress"],              // module progress
        ["api/v1/live/offerings/{0}/sessions"],             // live classes
        ["api/v1/quiz/by-offering/{0}"],                    // quizzes
        ["api/v1/assignment/by-offering/{0}"],              // assignments
        ["api/v1/assignment/offerings/{0}/late-policy"],    // assignment policies
        ["api/v1/result/by-offering/{0}"],                  // results
        ["api/v1/enrollment/roster/{0}"],                   // enrolment
        ["api/v1/outcomes/mastery/offerings/{0}"],          // learning outcomes
        ["api/v1/scorm/offerings/{0}/packages"],            // SCORM
        ["api/v1/lti/offerings/{0}/links"],                 // external tools
    ];

    [Theory]
    [MemberData(nameof(CoursePages))]
    public async Task AdminOfTheCoursesDepartment_OnAnotherCampus_OpensIt_OthersAreRefused(string page)
    {
        var seed = await SeedAsync();
        var url = string.Format(page, seed.OfferingId);

        var assigned = await Client(seed, "Admin", seed.AssignedAdminId).GetAsync(url);
        Assert.True(assigned.StatusCode is not (HttpStatusCode.Forbidden or HttpStatusCode.Unauthorized or HttpStatusCode.NotFound),
            $"{url}: the admin of the course's department got {(int)assigned.StatusCode}");

        Assert.Equal(HttpStatusCode.Forbidden, (await Client(seed, "Admin", seed.OtherAdminId).GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Client(seed, "Admin", seed.RemovedAdminId).GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Client(seed, "Faculty", Guid.NewGuid()).GetAsync(url)).StatusCode);
    }

    private HttpClient Client(Seed seed, string role, Guid userId)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            JwtTestHelper.GenerateToken(role, userId.ToString(), tenantId: seed.TenantId.ToString(), campusId: seed.HomeCampusId.ToString()));
        return client;
    }

    private async Task<Seed> SeedAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var s = Guid.NewGuid().ToString("N")[..6];
        var adminRole = await db.Roles.FirstAsync(r => r.Name == "Admin");
        var facultyRole = await db.Roles.FirstAsync(r => r.Name == "Faculty");
        var tenant = new Tenant($"MCT{s}", $"Two-campus School {s}");
        var home = new Campus(tenant.Id, $"MCA{s}", $"Campus A {s}");
        var other = new Campus(tenant.Id, $"MCB{s}", $"Campus B {s}");
        // The course is in a department on campus B.
        var department = new Department($"Campus B Dept {s}", $"MCD{s}", InstitutionType.School);
        department.SetTenantCampus(tenant.Id, other.Id);
        var semester = new Semester($"MC Term {s}", DateTime.UtcNow.Date.AddDays(-10), DateTime.UtcNow.Date.AddDays(120));
        var course = new Course($"MC Course {s}", $"MC{s}", 3, department.Id);
        var teacher = new User($"mc_t_{s}", "integration-hash", facultyRole.Id, $"mc_t_{s}@tabsan.local");
        var offering = new CourseOffering(course.Id, semester.Id, 30, teacher.Id);
        offering.SetInstitutionScope(InstitutionType.School, tenant.Id, other.Id);
        // Three admins based on campus A: one assigned to the department, one not, one whose assignment was removed.
        var assignedAdmin = new User($"mc_a1_{s}", "integration-hash", adminRole.Id, $"mc_a1_{s}@tabsan.local");
        var otherAdmin = new User($"mc_a2_{s}", "integration-hash", adminRole.Id, $"mc_a2_{s}@tabsan.local");
        var removedAdmin = new User($"mc_a3_{s}", "integration-hash", adminRole.Id, $"mc_a3_{s}@tabsan.local");
        var removed = new AdminDepartmentAssignment(removedAdmin.Id, department.Id);
        removed.Remove();
        db.AddRange(tenant, home, other, department, semester, course, teacher, offering, assignedAdmin, otherAdmin, removedAdmin,
            new AdminDepartmentAssignment(assignedAdmin.Id, department.Id), removed);
        await db.SaveChangesAsync();
        return new Seed(tenant.Id, home.Id, offering.Id, assignedAdmin.Id, otherAdmin.Id, removedAdmin.Id);
    }
}
