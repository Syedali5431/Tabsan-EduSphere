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
/// Course discussions name people as everywhere else — "Mr. Ali Siddiqui", not "tmsgul.maths" (found in the app on
/// 2026-11-30) — and fall back to the username for an account without a full name.
/// </summary>
[Collection(EduSphereCollection.Name)]
public class DiscussionNamesIntegrationTests
{
    private readonly EduSphereWebFactory _factory;

    public DiscussionNamesIntegrationTests(EduSphereWebFactory factory) => _factory = factory;

    [Fact]
    public async Task ThreadsAndReplies_ShowFullNames()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var s = Guid.NewGuid().ToString("N")[..6];
        var facultyRole = await db.Roles.FirstAsync(r => r.Name == "Faculty");
        var studentRole = await db.Roles.FirstAsync(r => r.Name == "Student");
        var tenant = new Tenant($"DNT{s}", $"Names School {s}");
        var campus = new Campus(tenant.Id, $"DNC{s}", $"Names Campus {s}");
        var department = new Department($"Names Dept {s}", $"DND{s}", InstitutionType.School);
        department.SetTenantCampus(tenant.Id, campus.Id);
        var program = new AcademicProgram($"Names Program {s}", $"DNP{s}", department.Id, 8);
        var semester = new Semester($"Names Term {s}", DateTime.UtcNow.Date.AddDays(-10), DateTime.UtcNow.Date.AddDays(120));
        var course = new Course($"Names Course {s}", $"DN{s}", 3, department.Id);
        var teacher = new User($"dn_t_{s}", "integration-hash", facultyRole.Id, $"dn_t_{s}@tabsan.local");
        teacher.UpdateFullName("Mr. Ali Siddiqui");
        teacher.SetTenantCampus(tenant.Id, campus.Id);
        var student = new User($"dn_s_{s}", "integration-hash", studentRole.Id, $"dn_s_{s}@tabsan.local"); // no full name
        student.SetTenantCampus(tenant.Id, campus.Id);
        var profile = new StudentProfile(student.Id, $"DN-{s}", program.Id, department.Id, DateTime.UtcNow.Date);
        var offering = new CourseOffering(course.Id, semester.Id, 30, teacher.Id);
        offering.SetInstitutionScope(InstitutionType.School, tenant.Id, campus.Id);
        db.AddRange(tenant, campus, department, program, semester, course, teacher, student, profile, offering, new Enrollment(profile.Id, offering.Id));
        await db.SaveChangesAsync();

        HttpClient As(string role, Guid userId, Guid? studentProfileId = null)
        {
            var client = _factory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", JwtTestHelper.GenerateToken(role, userId.ToString(),
                studentProfileId: studentProfileId?.ToString(), tenantId: tenant.Id.ToString(), campusId: campus.Id.ToString()));
            return client;
        }

        var created = await As("Faculty", teacher.Id).PostAsJsonAsync("api/v1/discussion/thread",
            new { offeringId = offering.Id, authorId = Guid.Empty, title = "Questions about the test", threadType = "Discussion" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var thread = await created.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Mr. Ali Siddiqui", thread.GetProperty("authorName").GetString());
        var threadId = thread.GetProperty("id").GetGuid();

        var reply = await As("Student", student.Id, profile.Id).PostAsJsonAsync("api/v1/discussion/reply", new { threadId, authorId = Guid.Empty, body = "Is it open book?" });
        Assert.True(reply.IsSuccessStatusCode, $"reply: {(int)reply.StatusCode}");
        Assert.Equal(student.Username, (await reply.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("authorName").GetString());

        var list = await As("Student", student.Id, profile.Id).GetFromJsonAsync<JsonElement>($"api/v1/discussion/{offering.Id}/threads");
        Assert.Equal("Mr. Ali Siddiqui", list.EnumerateArray().Single(t => t.GetProperty("id").GetGuid() == threadId).GetProperty("authorName").GetString());
        var detail = await As("Faculty", teacher.Id).GetFromJsonAsync<JsonElement>($"api/v1/discussion/thread/{threadId}");
        Assert.Equal(student.Username, detail.GetProperty("replies")[0].GetProperty("authorName").GetString());
    }
}
