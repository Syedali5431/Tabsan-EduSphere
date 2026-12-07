using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Tabsan.EduSphere.Domain.Academic;
using Tabsan.EduSphere.Domain.Enums;
using Tabsan.EduSphere.Domain.Identity;
using Tabsan.EduSphere.Infrastructure.Persistence;
using Tabsan.EduSphere.IntegrationTests.Infrastructure;

namespace Tabsan.EduSphere.IntegrationTests;

/// <summary>
/// Badges, certificates and portfolios through the real API and database: the course gives its completion badge when the
/// student finishes it; the award's link (no sign-in) checks it, gives the certificate and the Open Badges data; teachers
/// give badges to their students only and take them back; a student's portfolio with a reflection and the badge, shared
/// by link.
/// </summary>
[Collection(EduSphereCollection.Name)]
public class AchievementIntegrationTests
{
    private readonly EduSphereWebFactory _factory;

    public AchievementIntegrationTests(EduSphereWebFactory factory) => _factory = factory;

    private sealed record Seed(Guid Offering, Guid Teacher, Guid Student, Guid StudentProfile, Guid Outsider);

    private HttpClient Client(string role, Guid userId, Guid? studentProfileId = null)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            JwtTestHelper.GenerateToken(role, userId.ToString(), studentProfileId: studentProfileId?.ToString()));
        return client;
    }

    private async Task<Seed> SeedAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var s = Guid.NewGuid().ToString("N")[..6];
        int Role(string name) => db.Roles.First(r => r.Name == name).Id;
        var department = new Department($"Badge Dept {s}", $"BGD{s}", InstitutionType.University);
        var program = new AcademicProgram($"Badge Program {s}", $"BGP{s}", department.Id, 8);
        var semester = new Semester($"Badge Term {s}", DateTime.UtcNow.Date.AddDays(-10), DateTime.UtcNow.Date.AddDays(80));
        var course = new Course($"Badge Course {s}", $"BG{s}".ToUpperInvariant(), 3, department.Id);
        var teacher = new User($"bg_t_{s}", "integration-hash", Role("Faculty"), $"bg_t_{s}@tabsan.local");
        teacher.UpdateFullName($"Ms Khan {s}");
        var offering = new CourseOffering(course.Id, semester.Id, 40, teacher.Id);
        offering.SetInstitutionScope(InstitutionType.University, null, null);
        var student = new User($"bg_s_{s}", "integration-hash", Role("Student"), $"bg_s_{s}@tabsan.local");
        student.UpdateFullName($"Ali Raza {s}");
        var profile = new StudentProfile(student.Id, $"BG-1-{s}", program.Id, department.Id, DateTime.UtcNow.Date);
        var outsider = new User($"bg_o_{s}", "integration-hash", Role("Student"), $"bg_o_{s}@tabsan.local");
        var outsiderProfile = new StudentProfile(outsider.Id, $"BG-2-{s}", program.Id, department.Id, DateTime.UtcNow.Date);
        db.AddRange(department, program, semester, course, teacher, offering, student, profile, outsider, outsiderProfile, new Enrollment(profile.Id, offering.Id));
        await db.SaveChangesAsync();
        return new Seed(offering.Id, teacher.Id, student.Id, profile.Id, outsider.Id);
    }

    private static async Task<JsonElement> OkJson(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{(int)response.StatusCode}: {text}");
        return JsonDocument.Parse(text).RootElement.Clone();
    }

    [Fact]
    public async Task CompletionBadge_ItsLink_Certificate_AndAPortfolio()
    {
        var seed = await SeedAsync();
        var teacher = Client("Faculty", seed.Teacher);
        var student = Client("Student", seed.Student, seed.StudentProfile);
        var anonymous = _factory.CreateClient();

        // A one-page course, and a badge the course gives when it is finished.
        var module = (await OkJson(await teacher.PostAsJsonAsync("api/v1/lms/module", new { offeringId = seed.Offering, title = "Week 1", weekNumber = 1, body = "Intro" }))).GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.NoContent, (await teacher.PostAsync($"api/v1/lms/module/{module}/publish", null)).StatusCode);
        var page = (await OkJson(await teacher.PostAsJsonAsync($"api/v1/lms/modules/{module}/items", new { itemType = "Page", title = "Read me", body = "Hello", requirementType = "MustView" }))).GetProperty("id").GetGuid();
        var badge = await OkJson(await teacher.PostAsJsonAsync("api/v1/achievements/badges",
            new { offeringId = seed.Offering, name = "Finished week 1", criteria = "Read every page", emblem = "trophy", rule = "CourseCompletion", issuesCertificate = true }));
        Assert.Equal(HttpStatusCode.Forbidden, (await student.PostAsJsonAsync("api/v1/achievements/badges", new { offeringId = seed.Offering, name = "x" })).StatusCode);

        Assert.Empty((await OkJson(await student.GetAsync("api/v1/achievements/my/badges"))).EnumerateArray());
        await OkJson(await student.PostAsync($"api/v1/lms/module-items/{page}/open", null));
        await OkJson(await student.GetAsync($"api/v1/lms/offerings/{seed.Offering}/my-modules"));
        var mine = (await OkJson(await student.GetAsync("api/v1/achievements/my/badges"))).EnumerateArray().Single();
        Assert.Equal(("Finished week 1", true), (mine.GetProperty("name").GetString(), mine.GetProperty("hasCertificate").GetBoolean()));
        var code = mine.GetProperty("verificationCode").GetString()!;
        var awardId = mine.GetProperty("awardId").GetGuid();
        await OkJson(await student.GetAsync($"api/v1/lms/offerings/{seed.Offering}/my-modules"));
        Assert.Single((await OkJson(await student.GetAsync("api/v1/achievements/my/badges"))).EnumerateArray()); // given once

        // Anyone with the link can check it, download the certificate and read the Open Badges data.
        var check = await OkJson(await anonymous.GetAsync($"api/v1/achievements/verify/{code}"));
        Assert.True(check.GetProperty("valid").GetBoolean());
        Assert.StartsWith("Ali Raza", check.GetProperty("studentName").GetString());
        var pdf = await anonymous.GetAsync($"api/v1/achievements/verify/{code}/certificate");
        Assert.Equal("application/pdf", pdf.Content.Headers.ContentType!.MediaType);
        Assert.StartsWith("%PDF", System.Text.Encoding.ASCII.GetString((await pdf.Content.ReadAsByteArrayAsync())[..4]));
        var open = await OkJson(await anonymous.GetAsync($"api/v1/achievements/verify/{code}/openbadge"));
        Assert.Equal(("Assertion", "Finished week 1"), (open.GetProperty("type").GetString(), open.GetProperty("badge").GetProperty("name").GetString()));
        Assert.Equal(HttpStatusCode.NotFound, (await anonymous.GetAsync("api/v1/achievements/verify/aaaaaaaaaaaaaaaa")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await student.GetAsync($"api/v1/achievements/awards/{awardId}/certificate")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Client("Student", seed.Outsider).GetAsync($"api/v1/achievements/awards/{awardId}/certificate")).StatusCode);

        // A badge given by hand: to the class only.
        var helpful = await OkJson(await teacher.PostAsJsonAsync("api/v1/achievements/badges", new { offeringId = seed.Offering, name = "Helpful", rule = "Manual" }));
        var helpfulId = helpful.GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.BadRequest, (await teacher.PostAsJsonAsync($"api/v1/achievements/badges/{helpfulId}/awards", new { userIds = new[] { seed.Outsider } })).StatusCode);
        Assert.Equal(1, (await OkJson(await teacher.PostAsJsonAsync($"api/v1/achievements/badges/{helpfulId}/awards", new { userIds = new[] { seed.Student }, note = "Thank you" }))).GetInt32());
        var awards = await OkJson(await teacher.GetAsync($"api/v1/achievements/badges/{helpfulId}/awards"));
        var helpfulAward = awards.GetProperty("awards").EnumerateArray().Single();

        // A portfolio with a reflection and the badge, shared by link.
        var portfolio = (await OkJson(await student.PostAsJsonAsync("api/v1/achievements/portfolios", new { title = "My year" }))).GetProperty("id").GetGuid();
        await OkJson(await student.PostAsJsonAsync($"api/v1/achievements/portfolios/{portfolio}/entries", new { kind = "Reflection", title = "What I learned", body = "<p>Rivers flow downhill.</p>" }));
        await OkJson(await student.PostAsJsonAsync($"api/v1/achievements/portfolios/{portfolio}/entries", new { kind = "Badge", title = "Badge", badgeAwardId = awardId }));
        Assert.Equal(HttpStatusCode.NotFound, (await teacher.GetAsync($"api/v1/achievements/portfolios/{portfolio}")).StatusCode); // private
        var shared = await OkJson(await student.PutAsJsonAsync($"api/v1/achievements/portfolios/{portfolio}", new { title = "My year", visibility = "Link" }));
        var shareCode = shared.GetProperty("shareCode").GetString()!;
        var outside = await OkJson(await anonymous.GetAsync($"api/v1/achievements/shared/{shareCode}"));
        Assert.Equal(("My year", 2), (outside.GetProperty("title").GetString(), outside.GetProperty("entries").GetArrayLength()));
        Assert.Equal("Finished week 1", outside.GetProperty("entries")[1].GetProperty("badge").GetProperty("name").GetString());
        await OkJson(await teacher.GetAsync($"api/v1/achievements/portfolios/{portfolio}"));

        // Taken back: the link says so, and the certificate is gone.
        await OkJson(await teacher.PostAsync($"api/v1/achievements/awards/{awardId}/revoke", null));
        Assert.False((await OkJson(await anonymous.GetAsync($"api/v1/achievements/verify/{code}"))).GetProperty("valid").GetBoolean());
        Assert.Equal(HttpStatusCode.NotFound, (await anonymous.GetAsync($"api/v1/achievements/verify/{code}/certificate")).StatusCode);
        Assert.Equal(["Helpful"], (await OkJson(await student.GetAsync("api/v1/achievements/my/badges"))).EnumerateArray().Select(b => b.GetProperty("name").GetString()));
        Assert.Equal("Thank you", helpfulAward.GetProperty("note").GetString());
    }
}
