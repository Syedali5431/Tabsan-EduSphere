using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Tabsan.EduSphere.Domain.Academic;
using Tabsan.EduSphere.Domain.Enums;
using Tabsan.EduSphere.Domain.Identity;
using Tabsan.EduSphere.Domain.Lms;
using Tabsan.EduSphere.Infrastructure.Persistence;
using Tabsan.EduSphere.IntegrationTests.Infrastructure;

namespace Tabsan.EduSphere.IntegrationTests;

/// <summary>
/// Video captions and questions through the real API and database: the teacher uploads .srt captions (served as WebVTT) and
/// adds a question; the student sees it without the answer, answers, and then sees the result; the teacher sees how the
/// class did; students of other classes see nothing.
/// </summary>
[Collection(EduSphereCollection.Name)]
public class VideoExtrasIntegrationTests
{
    private readonly EduSphereWebFactory _factory;

    public VideoExtrasIntegrationTests(EduSphereWebFactory factory) => _factory = factory;

    private HttpClient Client(string role, Guid userId, Guid? studentProfileId = null)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            JwtTestHelper.GenerateToken(role, userId.ToString(), studentProfileId: studentProfileId?.ToString()));
        return client;
    }

    private static async Task<JsonElement> OkJson(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{(int)response.StatusCode}: {text}");
        return string.IsNullOrWhiteSpace(text) ? default : JsonDocument.Parse(text).RootElement.Clone();
    }

    [Fact]
    public async Task Captions_AndQuestionsThatStopTheVideo()
    {
        Guid video, teacherId, studentId, profileId, outsiderId, outsiderProfile;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var s = Guid.NewGuid().ToString("N")[..6];
            int Role(string name) => db.Roles.First(r => r.Name == name).Id;
            var department = new Department($"Vid Dept {s}", $"VDD{s}", InstitutionType.University);
            var program = new AcademicProgram($"Vid Program {s}", $"VDP{s}", department.Id, 8);
            var semester = new Semester($"Vid Term {s}", DateTime.UtcNow.Date.AddDays(-10), DateTime.UtcNow.Date.AddDays(80));
            var course = new Course($"Vid Course {s}", $"VD{s}".ToUpperInvariant(), 3, department.Id);
            var teacher = new User($"vd_t_{s}", "integration-hash", Role("Faculty"), $"vd_t_{s}@tabsan.local");
            var offering = new CourseOffering(course.Id, semester.Id, 40, teacher.Id);
            offering.SetInstitutionScope(InstitutionType.University, null, null);
            var student = new User($"vd_s_{s}", "integration-hash", Role("Student"), $"vd_s_{s}@tabsan.local");
            var profile = new StudentProfile(student.Id, $"VD-1-{s}", program.Id, department.Id, DateTime.UtcNow.Date);
            var outsider = new User($"vd_o_{s}", "integration-hash", Role("Student"), $"vd_o_{s}@tabsan.local");
            var other = new StudentProfile(outsider.Id, $"VD-2-{s}", program.Id, department.Id, DateTime.UtcNow.Date);
            var module = new CourseContentModule(offering.Id, "Week 1", 1);
            var clip = new ContentVideo(module.Id, "Rivers", "https://media.example/rivers.mp4", null, 120);
            db.AddRange(department, program, semester, course, teacher, offering, student, profile, outsider, other, module, clip, new Enrollment(profile.Id, offering.Id));
            await db.SaveChangesAsync();
            (video, teacherId, studentId, profileId, outsiderId, outsiderProfile) = (clip.Id, teacher.Id, student.Id, profile.Id, outsider.Id, other.Id);
        }
        var teacherClient = Client("Faculty", teacherId);
        var studentClient = Client("Student", studentId, profileId);

        using var form = new MultipartFormDataContent
        {
            { new ByteArrayContent(Encoding.UTF8.GetBytes("1\n00:00:01,000 --> 00:00:03,000\nRivers flow downhill.\n")), "file", "rivers.srt" },
            { new StringContent("en"), "language" }, { new StringContent("English"), "label" }
        };
        var caption = (await OkJson(await teacherClient.PostAsync($"api/v1/videos/{video}/captions", form))).GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.Forbidden, (await studentClient.PostAsJsonAsync($"api/v1/videos/{video}/questions",
            new { atSeconds = 5, question = "x", choices = new[] { new { text = "a", correct = true }, new { text = "b", correct = false } } })).StatusCode);
        var question = (await OkJson(await teacherClient.PostAsJsonAsync($"api/v1/videos/{video}/questions",
            new { atSeconds = 30, question = "Which way do rivers flow?", choices = new[] { new { text = "Downhill", correct = true }, new { text = "Uphill", correct = false } }, explanation = "Gravity." }))).GetGuid();

        var vtt = await studentClient.GetAsync($"api/v1/videos/captions/{caption}.vtt");
        Assert.Equal("text/vtt", vtt.Content.Headers.ContentType!.MediaType);
        Assert.StartsWith("WEBVTT\n\n00:00:01.000 --> 00:00:03.000", await vtt.Content.ReadAsStringAsync());

        var before = (await OkJson(await studentClient.GetAsync($"api/v1/videos/{video}/extras"))).GetProperty("questions")[0];
        Assert.False(before.GetProperty("choices")[0].TryGetProperty("correct", out var hidden) && hidden.ValueKind != JsonValueKind.Null);
        var answered = await OkJson(await studentClient.PostAsJsonAsync($"api/v1/videos/questions/{question}/answer", new { choice = 1 }));
        Assert.Equal((false, 0, "Gravity."), (answered.GetProperty("correct").GetBoolean(), answered.GetProperty("correctChoice").GetInt32(), answered.GetProperty("explanation").GetString()));
        await OkJson(await studentClient.PostAsJsonAsync($"api/v1/videos/questions/{question}/answer", new { choice = 0 })); // the latest answer counts
        var after = (await OkJson(await studentClient.GetAsync($"api/v1/videos/{video}/extras"))).GetProperty("questions")[0];
        Assert.Equal((0, true), (after.GetProperty("myChoice").GetInt32(), after.GetProperty("myAnswerCorrect").GetBoolean()));

        var results = (await OkJson(await teacherClient.GetAsync($"api/v1/videos/{video}/extras"))).GetProperty("questions")[0];
        Assert.Equal((1, 1), (results.GetProperty("answered").GetInt32(), results.GetProperty("answeredCorrectly").GetInt32()));

        var stranger = Client("Student", outsiderId, outsiderProfile);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync($"api/v1/videos/{video}/extras")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync($"api/v1/videos/captions/{caption}.vtt")).StatusCode);
    }
}
