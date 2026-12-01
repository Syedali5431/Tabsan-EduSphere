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
/// Course activities through the real API and database: a wiki written by teacher and student (two saves at once: the second
/// is told), a glossary whose student terms wait for approval, a database that checks its fields, and a lesson whose answers
/// branch and whose score completes its module item. Hidden activities and other classes' students are kept out.
/// </summary>
[Collection(EduSphereCollection.Name)]
public class CourseActivityIntegrationTests
{
    private readonly EduSphereWebFactory _factory;

    public CourseActivityIntegrationTests(EduSphereWebFactory factory) => _factory = factory;

    private sealed record Seed(Guid Offering, Guid Teacher, Guid Student, Guid StudentProfile, Guid Outsider, Guid OutsiderProfile);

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
        var department = new Department($"Act Dept {s}", $"ACD{s}", InstitutionType.University);
        var program = new AcademicProgram($"Act Program {s}", $"ACP{s}", department.Id, 8);
        var semester = new Semester($"Act Term {s}", DateTime.UtcNow.Date.AddDays(-10), DateTime.UtcNow.Date.AddDays(80));
        var course = new Course($"Act Course {s}", $"AC{s}".ToUpperInvariant(), 3, department.Id);
        var teacher = new User($"ac_t_{s}", "integration-hash", Role("Faculty"), $"ac_t_{s}@tabsan.local");
        teacher.UpdateFullName($"Ms Khan {s}");
        var offering = new CourseOffering(course.Id, semester.Id, 40, teacher.Id);
        offering.SetInstitutionScope(InstitutionType.University, null, null);
        var student = new User($"ac_s_{s}", "integration-hash", Role("Student"), $"ac_s_{s}@tabsan.local");
        student.UpdateFullName($"Ali Raza {s}");
        var profile = new StudentProfile(student.Id, $"AC-1-{s}", program.Id, department.Id, DateTime.UtcNow.Date);
        var outsider = new User($"ac_o_{s}", "integration-hash", Role("Student"), $"ac_o_{s}@tabsan.local");
        var outsiderProfile = new StudentProfile(outsider.Id, $"AC-2-{s}", program.Id, department.Id, DateTime.UtcNow.Date);
        db.AddRange(department, program, semester, course, teacher, offering, student, profile, outsider, outsiderProfile, new Enrollment(profile.Id, offering.Id));
        await db.SaveChangesAsync();
        return new Seed(offering.Id, teacher.Id, student.Id, profile.Id, outsider.Id, outsiderProfile.Id);
    }

    private static async Task<JsonElement> OkJson(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{(int)response.StatusCode}: {text}");
        return string.IsNullOrWhiteSpace(text) ? default : JsonDocument.Parse(text).RootElement.Clone();
    }

    private static async Task<Guid> CreateAsync(HttpClient teacher, Guid offering, string kind, string title, bool needsApproval = false)
        => (await OkJson(await teacher.PostAsJsonAsync($"api/v1/activities/offerings/{offering}",
            new { kind, title, studentsContribute = true, needsApproval, isPublished = true }))).GetProperty("id").GetGuid();

    [Fact]
    public async Task WikiGlossaryAndDatabase_TheClassWritesTogether()
    {
        var seed = await SeedAsync();
        var teacher = Client("Faculty", seed.Teacher);
        var student = Client("Student", seed.Student, seed.StudentProfile);
        var outsider = Client("Student", seed.Outsider, seed.OutsiderProfile);

        // Wiki: the student adds to the teacher's page; a save from an old version is refused.
        var wiki = await CreateAsync(teacher, seed.Offering, "Wiki", "Rivers wiki");
        Assert.Equal(HttpStatusCode.NotFound, (await outsider.GetAsync($"api/v1/activities/{wiki}")).StatusCode);
        var page = await OkJson(await teacher.PostAsJsonAsync($"api/v1/activities/{wiki}/wiki", new { title = "The Indus", body = "<p>Long.</p>" }));
        var pageId = page.GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.Conflict, (await student.PostAsJsonAsync($"api/v1/activities/{wiki}/wiki", new { title = "the indus", body = "x" })).StatusCode);
        await OkJson(await student.PutAsJsonAsync($"api/v1/activities/wiki/{pageId}", new { body = "<p>Long. It starts in Tibet.</p>", version = 1 }));
        var late = await teacher.PutAsJsonAsync($"api/v1/activities/wiki/{pageId}", new { body = "<p>Very long.</p>", version = 1 });
        Assert.Equal(HttpStatusCode.Conflict, late.StatusCode);
        var now = await OkJson(await teacher.GetAsync($"api/v1/activities/wiki/{pageId}"));
        Assert.Equal((2, "<p>Long. It starts in Tibet.</p>", 2), (now.GetProperty("version").GetInt32(), now.GetProperty("body").GetString(), now.GetProperty("revisions").GetArrayLength()));
        Assert.Equal("<p>Long.</p>", (await OkJson(await student.GetAsync($"api/v1/activities/wiki/{pageId}/versions/1"))).GetProperty("body").GetString());

        // Glossary: students' terms wait for the teacher.
        var glossary = await CreateAsync(teacher, seed.Offering, "Glossary", "River words", needsApproval: true);
        var term = (await OkJson(await student.PostAsJsonAsync($"api/v1/activities/{glossary}/glossary", new { term = "Delta", definition = "<p>Where a river meets the sea.</p>" }))).GetGuid();
        Assert.Equal(HttpStatusCode.BadRequest, (await student.PostAsJsonAsync($"api/v1/activities/{glossary}/glossary", new { term = "Mouth", definition = " " })).StatusCode);
        var listed = (await OkJson(await student.GetAsync($"api/v1/activities/{glossary}"))).GetProperty("glossary").EnumerateArray().Single();
        Assert.False(listed.GetProperty("approved").GetBoolean());
        Assert.Equal(HttpStatusCode.Forbidden, (await student.PostAsync($"api/v1/activities/glossary/{term}/approve", null)).StatusCode);
        await OkJson(await teacher.PostAsync($"api/v1/activities/glossary/{term}/approve", null));
        Assert.True((await OkJson(await student.GetAsync($"api/v1/activities/{glossary}"))).GetProperty("glossary")[0].GetProperty("approved").GetBoolean());

        // Database: the teacher's fields check each entry.
        var database = await CreateAsync(teacher, seed.Offering, "Database", "Rivers of the world");
        var name = (await OkJson(await teacher.PostAsJsonAsync($"api/v1/activities/{database}/fields", new { name = "River", type = "Text", required = true }))).GetProperty("id").GetGuid();
        var length = (await OkJson(await teacher.PostAsJsonAsync($"api/v1/activities/{database}/fields", new { name = "Length", type = "Number" }))).GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.Forbidden, (await student.PostAsJsonAsync($"api/v1/activities/{database}/fields", new { name = "Hack", type = "Text" })).StatusCode);
        var refused = await student.PostAsJsonAsync($"api/v1/activities/{database}/records", new { values = new Dictionary<Guid, string> { [length] = "very" } });
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.Contains("Fill in River.", await refused.Content.ReadAsStringAsync());
        await OkJson(await student.PostAsJsonAsync($"api/v1/activities/{database}/records", new { values = new Dictionary<Guid, string> { [name] = "Nile", [length] = "6650" } }));
        var records = (await OkJson(await teacher.GetAsync($"api/v1/activities/{database}"))).GetProperty("records").EnumerateArray().Single();
        Assert.Equal("Nile", records.GetProperty("values").GetProperty(name.ToString()).GetString());

        // Hidden activities are not for students.
        await OkJson(await teacher.PutAsJsonAsync($"api/v1/activities/{database}", new { title = "Rivers of the world", studentsContribute = true, isPublished = false }));
        Assert.Equal(HttpStatusCode.NotFound, (await student.GetAsync($"api/v1/activities/{database}")).StatusCode);
        Assert.DoesNotContain((await OkJson(await student.GetAsync($"api/v1/activities/offerings/{seed.Offering}"))).EnumerateArray(), a => a.GetProperty("id").GetGuid() == database);
    }

    [Fact]
    public async Task Lesson_BranchesOnAnswers_AndItsScoreCompletesTheModuleItem()
    {
        var seed = await SeedAsync();
        var teacher = Client("Faculty", seed.Teacher);
        var student = Client("Student", seed.Student, seed.StudentProfile);
        var lesson = await CreateAsync(teacher, seed.Offering, "Lesson", "The water cycle");

        var intro = (await OkJson(await teacher.PostAsJsonAsync($"api/v1/activities/{lesson}/lesson-pages", new { title = "Water moves", body = "<p>Rain falls.</p>" }))).GetProperty("id").GetGuid();
        var question = (await OkJson(await teacher.PostAsJsonAsync($"api/v1/activities/{lesson}/lesson-pages", new { title = "Check", question = "What makes clouds?",
            choices = new[] { new { text = "Evaporation", correct = true, next = "end" }, new { text = "Wind", correct = false, next = "next" } } }))).GetProperty("id").GetGuid();
        var help = (await OkJson(await teacher.PostAsJsonAsync($"api/v1/activities/{lesson}/lesson-pages", new { title = "Try again", body = "<p>Heat turns water into vapour.</p>",
            question = "So, what makes clouds?", choices = new[] { new { text = "Evaporation", correct = true, next = "end" }, new { text = "Wind", correct = false, next = question.ToString() } } }))).GetProperty("id").GetGuid();

        // In a module, with the lesson needing 50%.
        var module = (await OkJson(await teacher.PostAsJsonAsync("api/v1/lms/module", new { offeringId = seed.Offering, title = "Week 1", weekNumber = 1, body = "Intro" }))).GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.NoContent, (await teacher.PostAsync($"api/v1/lms/module/{module}/publish", null)).StatusCode);
        var item = (await OkJson(await teacher.PostAsJsonAsync($"api/v1/lms/modules/{module}/items", new { itemType = "Activity", targetId = lesson, requirementType = "MustScoreAtLeast", minScorePercent = 50 }))).GetProperty("id").GetGuid();

        var play = await OkJson(await student.GetAsync($"api/v1/activities/{lesson}/play"));
        Assert.Equal(intro, play.GetProperty("page").GetProperty("id").GetGuid());
        play = await OkJson(await student.PostAsJsonAsync($"api/v1/activities/{lesson}/play", new { choice = (int?)null }));
        Assert.Equal(question, play.GetProperty("page").GetProperty("id").GetGuid());
        var first = play.GetProperty("page").GetProperty("choices")[0];
        Assert.False(first.TryGetProperty("correct", out var shown) && shown.ValueKind != JsonValueKind.Null); // answers are not shown to students
        Assert.Equal(HttpStatusCode.BadRequest, (await student.PostAsJsonAsync($"api/v1/activities/{lesson}/play", new { choice = (int?)null })).StatusCode);
        play = await OkJson(await student.PostAsJsonAsync($"api/v1/activities/{lesson}/play", new { choice = 1 })); // wrong: on to the help page
        Assert.Equal((help, false), (play.GetProperty("page").GetProperty("id").GetGuid(), play.GetProperty("lastAnswerCorrect").GetBoolean()));
        play = await OkJson(await student.PostAsJsonAsync($"api/v1/activities/{lesson}/play", new { choice = 0 })); // right: the end
        Assert.True(play.GetProperty("finished").GetBoolean());
        Assert.Equal(50m, play.GetProperty("scorePercent").GetDecimal());

        var modules = await OkJson(await student.GetAsync($"api/v1/lms/offerings/{seed.Offering}/my-modules"));
        var state = modules.GetProperty("modules")[0].GetProperty("items").EnumerateArray().Single(i => i.GetProperty("id").GetGuid() == item);
        Assert.Equal("done", state.GetProperty("status").GetString());

        var results = (await OkJson(await teacher.GetAsync($"api/v1/activities/{lesson}"))).GetProperty("lessonAttempts").EnumerateArray().Single();
        Assert.Equal((true, 50m), (results.GetProperty("finished").GetBoolean(), results.GetProperty("scorePercent").GetDecimal()));
        var again = await OkJson(await student.PostAsync($"api/v1/activities/{lesson}/play/restart", null));
        Assert.Equal((false, intro), (again.GetProperty("finished").GetBoolean(), again.GetProperty("page").GetProperty("id").GetGuid()));
    }
}
