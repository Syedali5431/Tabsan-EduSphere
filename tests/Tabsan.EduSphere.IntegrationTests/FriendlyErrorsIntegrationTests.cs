using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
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
/// Two forms answered with a raw database error ("An error occurred while saving the entity changes", found by submitting
/// every portal form on 2026-11-30); they now say what is wrong.
/// </summary>
[Collection(EduSphereCollection.Name)]
public class FriendlyErrorsIntegrationTests
{
    private readonly EduSphereWebFactory _factory;

    public FriendlyErrorsIntegrationTests(EduSphereWebFactory factory) => _factory = factory;

    private HttpClient As(string role, Guid? tenantId = null, Guid? campusId = null, Guid? userId = null)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            JwtTestHelper.GenerateToken(role, (userId ?? Guid.NewGuid()).ToString(), tenantId: tenantId?.ToString(), campusId: campusId?.ToString()));
        return client;
    }

    [Fact]
    public async Task Timetable_WithATermThatDoesNotExist_SaysChooseTheTerm()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var s = Guid.NewGuid().ToString("N")[..6];
        var department = new Department($"TT Dept {s}", $"TTD{s}", InstitutionType.School);
        var program = new AcademicProgram($"TT Program {s}", $"TTP{s}", department.Id, 4);
        db.AddRange(department, program);
        await db.SaveChangesAsync();

        var response = await As("SuperAdmin").PostAsJsonAsync("api/v1/timetable",
            new { departmentId = department.Id, academicProgramId = program.Id, semesterId = Guid.NewGuid(), semesterNumber = 1, effectiveDate = DateTime.UtcNow.Date });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Choose the term (semester) for the timetable.", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("message").GetString());
    }

    [Fact]
    public async Task ReceiptNumber_UsedByAnotherSchool_SaysItAlreadyExists()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var s = Guid.NewGuid().ToString("N")[..6];
        var studentRole = await db.Roles.FirstAsync(r => r.Name == "Student");
        var adminRole = await db.Roles.FirstAsync(r => r.Name == "Admin");
        (Tenant Tenant, Campus Campus, StudentProfile Student, User Admin) School(string code)
        {
            var tenant = new Tenant($"{code}{s}", $"Receipt School {code} {s}");
            var campus = new Campus(tenant.Id, $"{code}C{s}", $"Campus {code} {s}");
            var department = new Department($"Fees {code} {s}", $"{code}D{s}", InstitutionType.School);
            department.SetTenantCampus(tenant.Id, campus.Id);
            var program = new AcademicProgram($"Fees programme {code} {s}", $"{code}P{s}", department.Id, 4);
            var user = new User($"rc_{code}_{s}", "integration-hash", studentRole.Id, $"rc_{code}_{s}@tabsan.local");
            user.SetTenantCampus(tenant.Id, campus.Id);
            var profile = new StudentProfile(user.Id, $"RC-{code}-{s}", program.Id, department.Id, DateTime.UtcNow.Date);
            var admin = new User($"rc_a_{code}_{s}", "integration-hash", adminRole.Id, $"rc_a_{code}_{s}@tabsan.local");
            admin.SetTenantCampus(tenant.Id, campus.Id);
            db.AddRange(tenant, campus, department, program, user, profile, admin);
            return (tenant, campus, profile, admin);
        }
        var a = School("RA");
        var b = School("RB");
        await db.SaveChangesAsync();

        var number = $"FEE-{s}";
        var first = await As("Admin", a.Tenant.Id, a.Campus.Id, a.Admin.Id).PostAsJsonAsync("api/v1/payments",
            new { studentProfileId = a.Student.Id, amount = 1500m, receiptNo = number, description = "Tuition", dueDate = DateTime.UtcNow.Date.AddDays(10) });
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        var second = await As("Admin", b.Tenant.Id, b.Campus.Id, b.Admin.Id).PostAsJsonAsync("api/v1/payments",
            new { studentProfileId = b.Student.Id, amount = 1500m, receiptNo = number, description = "Tuition", dueDate = DateTime.UtcNow.Date.AddDays(10) });
        Assert.Equal(HttpStatusCode.BadRequest, second.StatusCode);
        Assert.Equal($"Receipt number '{number}' already exists.", (await second.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("message").GetString());
    }
}
