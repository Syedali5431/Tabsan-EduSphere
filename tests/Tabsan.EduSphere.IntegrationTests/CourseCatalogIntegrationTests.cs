using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Tabsan.EduSphere.Domain.Academic;
using Tabsan.EduSphere.Domain.Enums;
using Tabsan.EduSphere.Domain.Identity;
using Tabsan.EduSphere.Domain.Tenancy;
using Tabsan.EduSphere.Infrastructure.Persistence;
using Tabsan.EduSphere.IntegrationTests.Infrastructure;

namespace Tabsan.EduSphere.IntegrationTests;

/// <summary>The course catalogue and join codes through the real API and database.</summary>
[Collection(EduSphereCollection.Name)]
public class CourseCatalogIntegrationTests
{
    private readonly EduSphereWebFactory _factory;

    public CourseCatalogIntegrationTests(EduSphereWebFactory factory) => _factory = factory;

    private sealed record Seed(Guid OfferingId, string Code, Guid TeacherId, Guid[] StudentUsers, Guid[] StudentProfiles);

    /// <summary>A course closed for enrolment with one place, its teacher, and three students.</summary>
    private async Task<Seed> SeedAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var suffix = Guid.NewGuid().ToString("N")[..6];
        var now = DateTime.UtcNow;
        var department = new Department($"CC Dept {suffix}", $"CCD{suffix}", InstitutionType.School);
        var program = new AcademicProgram($"CC Program {suffix}", $"CCP{suffix}", department.Id, 4);
        var semester = new Semester($"CC Term {suffix}", now.Date.AddDays(-5), now.Date.AddDays(80));
        var course = new Course($"CC Robotics club {suffix}", $"CCC{suffix}", 1, department.Id);
        var offering = new CourseOffering(course.Id, semester.Id, 1);
        offering.SetInstitutionScope(InstitutionType.School, null, null);
        offering.Close();
        var teacher = new User($"cc_t_{suffix}", "integration-hash", db.Roles.First(r => r.Name == "Faculty").Id, $"cc_t_{suffix}@tabsan.local");
        offering.AssignFaculty(teacher.Id);
        db.AddRange(department, program, semester, course, offering, teacher);
        var studentRole = db.Roles.First(r => r.Name == "Student");
        var users = new List<Guid>();
        var profiles = new List<Guid>();
        for (var i = 0; i < 3; i++)
        {
            var user = new User($"cc_{i}_{suffix}", "integration-hash", studentRole.Id, $"cc_{i}_{suffix}@tabsan.local");
            var profile = new StudentProfile(user.Id, $"CC-{suffix}-{i}", program.Id, department.Id, now.Date.AddYears(-1));
            db.AddRange(user, profile);
            users.Add(user.Id);
            profiles.Add(profile.Id);
        }
        await db.SaveChangesAsync();
        return new Seed(offering.Id, course.Code, teacher.Id, users.ToArray(), profiles.ToArray());
    }

    private HttpClient Client(string role, Guid userId, Guid? studentProfileId = null)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            JwtTestHelper.GenerateToken(role, userId.ToString(), studentProfileId: studentProfileId?.ToString()));
        return client;
    }

    private static async Task<List<JsonElement>> CatalogAsync(HttpClient student, string search)
        => (await student.GetFromJsonAsync<JsonElement>($"api/v1/enrollment/catalog?search={Uri.EscapeDataString(search)}")).EnumerateArray().ToList();

    [Fact]
    public async Task JoinCodes_LetStudentsIn_WhileTheCatalogueShowsOpenCourses()
    {
        var seed = await SeedAsync();
        var teacher = Client("Faculty", seed.TeacherId);
        var ann = Client("Student", seed.StudentUsers[0], seed.StudentProfiles[0]);
        var ben = Client("Student", seed.StudentUsers[1], seed.StudentProfiles[1]);

        // Closed: not in the catalogue, and no code yet.
        Assert.Empty(await CatalogAsync(ann, seed.Code));
        Assert.False((await teacher.GetFromJsonAsync<JsonElement>($"api/v1/courses/{seed.OfferingId}/join-code")).TryGetProperty("joinCode", out _)); // off (nulls are left out)
        Assert.Equal(HttpStatusCode.Forbidden, (await Client("Faculty", Guid.NewGuid()).PostAsync($"api/v1/courses/{seed.OfferingId}/join-code", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await ann.PostAsync($"api/v1/courses/{seed.OfferingId}/join-code", null)).StatusCode);

        var turnedOn = await teacher.PostAsync($"api/v1/courses/{seed.OfferingId}/join-code", null);
        var code = JsonDocument.Parse(await turnedOn.Content.ReadAsStringAsync()).RootElement.GetProperty("joinCode").GetString()!;
        Assert.Matches("^[A-HJ-NP-Z2-9]{7}$", code);

        // The code works while the course is closed, typed in lower case with a dash.
        Assert.Equal(HttpStatusCode.BadRequest, (await ann.PostAsJsonAsync("api/v1/enrollment/join", new { code = "x" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await ann.PostAsJsonAsync("api/v1/enrollment/join", new { code = "ZZZZZZ9" })).StatusCode);
        var joined = await ann.PostAsJsonAsync("api/v1/enrollment/join", new { code = code[..3].ToLowerInvariant() + "-" + code[3..] });
        var body = await joined.Content.ReadAsStringAsync();
        Assert.True(joined.IsSuccessStatusCode, body);
        Assert.Contains(seed.Code.ToUpperInvariant(), JsonDocument.Parse(body).RootElement.GetProperty("course").GetString()!.ToUpperInvariant());
        Assert.Equal("Active", JsonDocument.Parse(body).RootElement.GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await ann.PostAsJsonAsync("api/v1/enrollment/join", new { code })).StatusCode); // already in
        // One place: the next student waits.
        var waiting = await ben.PostAsJsonAsync("api/v1/enrollment/join", new { code });
        Assert.Equal("Waitlisted", JsonDocument.Parse(await waiting.Content.ReadAsStringAsync()).RootElement.GetProperty("status").GetString());

        // A new code replaces the old one; turning it off stops joining.
        var renewed = JsonDocument.Parse(await (await teacher.PostAsync($"api/v1/courses/{seed.OfferingId}/join-code", null)).Content.ReadAsStringAsync())
            .RootElement.GetProperty("joinCode").GetString();
        Assert.NotEqual(code, renewed);
        var cara = Client("Student", seed.StudentUsers[2], seed.StudentProfiles[2]);
        Assert.Equal(HttpStatusCode.NotFound, (await cara.PostAsJsonAsync("api/v1/enrollment/join", new { code })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await teacher.DeleteAsync($"api/v1/courses/{seed.OfferingId}/join-code")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await cara.PostAsJsonAsync("api/v1/enrollment/join", new { code = renewed })).StatusCode);

        // Opened: the catalogue lists it with the teacher, places and each student's status.
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var offering = await db.CourseOfferings.FindAsync(seed.OfferingId);
            offering!.Reopen();
            await db.SaveChangesAsync();
        }
        var forAnn = (await CatalogAsync(ann, seed.Code)).Single();
        Assert.Equal(("Active", 0, 1), (forAnn.GetProperty("myStatus").GetString(), forAnn.GetProperty("seatsLeft").GetInt32(), forAnn.GetProperty("places").GetInt32()));
        Assert.Equal("Waitlisted", (await CatalogAsync(ben, seed.Code)).Single().GetProperty("myStatus").GetString());
        var forCara = (await CatalogAsync(cara, "robotics club " + seed.Code[3..])).Single();
        Assert.Equal(JsonValueKind.Null, forCara.TryGetProperty("myStatus", out var none) ? none.ValueKind : JsonValueKind.Null);
        Assert.Equal(HttpStatusCode.Forbidden, (await teacher.GetAsync("api/v1/enrollment/catalog")).StatusCode);
    }

    [Fact]
    public async Task StudentsOfASchool_SeeOnlyTheirCampussCourses_AndCanJoinThem()
    {
        // Found 2026-11-30: a Class 9 student saw other installations' courses (without a school) in the catalogue and "Join"
        // answered "API request failed with status 403": enrolment only takes the student's own school and campus.
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var s = Guid.NewGuid().ToString("N")[..6];
        var tenant = new Tenant($"CCT{s}", $"Catalogue School {s}");
        var campus = new Campus(tenant.Id, $"CCK{s}", $"Catalogue Campus {s}");
        var department = new Department($"CC2 Dept {s}", $"CCE{s}", InstitutionType.School);
        department.SetTenantCampus(tenant.Id, campus.Id);
        var program = new AcademicProgram($"CC2 Program {s}", $"CCQ{s}", department.Id, 4);
        var semester = new Semester($"CC2 Term {s}", DateTime.UtcNow.Date.AddDays(-5), DateTime.UtcNow.Date.AddDays(80));
        var ours = new Course($"Chess club {s}", $"CHA{s}", 1, department.Id);
        var noSchool = new Course($"Chess club elsewhere {s}", $"CHB{s}", 1, department.Id);
        var oursOffering = new CourseOffering(ours.Id, semester.Id, 20);
        oursOffering.SetInstitutionScope(InstitutionType.School, tenant.Id, campus.Id);
        var noSchoolOffering = new CourseOffering(noSchool.Id, semester.Id, 20);
        noSchoolOffering.SetInstitutionScope(InstitutionType.School, null, null);
        var user = new User($"cc2_{s}", "integration-hash", db.Roles.First(r => r.Name == "Student").Id, $"cc2_{s}@tabsan.local");
        user.SetTenantCampus(tenant.Id, campus.Id);
        var profile = new StudentProfile(user.Id, $"CC2-{s}", program.Id, department.Id, DateTime.UtcNow.Date.AddYears(-1));
        db.AddRange(tenant, campus, department, program, semester, ours, noSchool, oursOffering, noSchoolOffering, user, profile);
        await db.SaveChangesAsync();

        var student = _factory.CreateClient();
        student.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", JwtTestHelper.GenerateToken("Student", user.Id.ToString(),
            studentProfileId: profile.Id.ToString(), tenantId: tenant.Id.ToString(), campusId: campus.Id.ToString()));
        var listed = await CatalogAsync(student, "Chess club");
        Assert.Equal([oursOffering.Id], listed.Select(c => c.GetProperty("offeringId").GetGuid()).Where(id => id == oursOffering.Id || id == noSchoolOffering.Id).ToList());
        var joined = await student.PostAsJsonAsync("api/v1/enrollment", new { courseOfferingId = oursOffering.Id });
        Assert.True(joined.IsSuccessStatusCode, await joined.Content.ReadAsStringAsync());
    }
}
