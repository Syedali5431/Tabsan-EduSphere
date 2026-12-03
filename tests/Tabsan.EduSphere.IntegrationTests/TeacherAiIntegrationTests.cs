using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Tabsan.EduSphere.Application.AiTools;
using Tabsan.EduSphere.Application.Interfaces;
using Tabsan.EduSphere.IntegrationTests.Infrastructure;

namespace Tabsan.EduSphere.IntegrationTests;

/// <summary>
/// AI help for teachers through the real API: for teaching staff only, unavailable until a provider is set up, and with a
/// provider (a stand-in model here) the drafts and rewritten text come back checked and cleaned.
/// </summary>
[Collection(EduSphereCollection.Name)]
public class TeacherAiIntegrationTests
{
    private readonly EduSphereWebFactory _factory;

    public TeacherAiIntegrationTests(EduSphereWebFactory factory) => _factory = factory;

    private sealed class StandInModel : ILlmClient
    {
        public List<string> Asked { get; } = new();

        public Task<(string Reply, int TokensUsed)> SendAsync(string systemPrompt, IEnumerable<(string Role, string Content)> messages, CancellationToken ct = default)
        {
            var user = messages.Last().Content;
            Asked.Add(user);
            var reply = systemPrompt.Contains("quiz questions", StringComparison.Ordinal)
                ? """{"questions":[{"type":"TrueFalse","text":"The Indus is in Pakistan.","marks":1,"options":[{"text":"True","correct":true},{"text":"False","correct":false}]}]}"""
                : systemPrompt.Contains("rubrics", StringComparison.Ordinal)
                    ? """{"title":"Rubric","criteria":[{"name":"Ideas","maxPoints":5,"levels":[{"label":"Good","points":5},{"label":"Weak","points":1}]},{"name":"Spelling","maxPoints":5,"levels":[{"label":"Good","points":5},{"label":"Weak","points":0}]}]}"""
                    : "<p>Short <img src=x onerror=alert(1)>text.</p>";
            return Task.FromResult((reply, 1));
        }
    }

    private static HttpClient Signed(HttpClient client, string role)
    {
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", JwtTestHelper.GenerateToken(role, Guid.NewGuid().ToString()));
        return client;
    }

    [Fact]
    public async Task WithoutAProvider_TheToolsSayAiIsNotSetUp_AndStudentsAreRefused()
    {
        var teacher = Signed(_factory.CreateClient(), "Faculty");
        using (var status = JsonDocument.Parse(await teacher.GetStringAsync("api/v1/ai/teacher/status")))
            Assert.False(status.RootElement.GetProperty("available").GetBoolean());
        var questions = await teacher.PostAsJsonAsync("api/v1/ai/teacher/questions", new DraftQuestionsRequest("Rivers", null, 3, null, null, null));
        Assert.Equal(HttpStatusCode.ServiceUnavailable, questions.StatusCode);
        Assert.Contains("AI is not set up", await questions.Content.ReadAsStringAsync());

        var student = Signed(_factory.CreateClient(), "Student");
        Assert.Equal(HttpStatusCode.Forbidden, (await student.GetAsync("api/v1/ai/teacher/status")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await student.PostAsJsonAsync("api/v1/ai/teacher/rewrite", new RewriteRequest("<p>x</p>", "simplify"))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _factory.CreateClient().GetAsync("api/v1/ai/teacher/status")).StatusCode);
    }

    [Fact]
    public async Task WithAProvider_DraftsAndRewritesComeBackChecked()
    {
        TeacherAiService.ResetAllowances();
        var model = new StandInModel();
        await using var withAi = _factory.WithWebHostBuilder(b =>
        {
            b.ConfigureAppConfiguration((_, c) => c.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AiChat:Provider"] = "Anthropic", ["AiChat:ApiKey"] = "integration-test-key"
            }));
            b.ConfigureTestServices(s => s.Replace(ServiceDescriptor.Singleton<ILlmClient>(model)));
        });
        var teacher = Signed(withAi.CreateClient(), "Admin");

        using (var status = JsonDocument.Parse(await teacher.GetStringAsync("api/v1/ai/teacher/status")))
            Assert.Equal((true, "Anthropic"), (status.RootElement.GetProperty("available").GetBoolean(), status.RootElement.GetProperty("provider").GetString()));

        var questions = await teacher.PostAsJsonAsync("api/v1/ai/teacher/questions", new DraftQuestionsRequest("Rivers", null, 3, ["TrueFalse"], null, "en"));
        Assert.Equal(HttpStatusCode.OK, questions.StatusCode);
        var drafts = await questions.Content.ReadFromJsonAsync<List<DraftQuestionDto>>();
        Assert.Equal(("TrueFalse", "The Indus is in Pakistan."), (drafts!.Single().Type, drafts.Single().Text));

        var rubric = await teacher.PostAsJsonAsync("api/v1/ai/teacher/rubric", new DraftRubricRequest("River essay", null, 30, 2, null, "en"));
        var draft = await rubric.Content.ReadFromJsonAsync<DraftRubricDto>();
        Assert.Equal([15m, 15m], draft!.Criteria.Select(c => c.MaxPoints)); // scaled from 5 + 5 to the assignment's 30

        var rewrite = await teacher.PostAsJsonAsync("api/v1/ai/teacher/rewrite", new RewriteRequest("<p>Rivers are long.</p>", "summarise"));
        var html = (await rewrite.Content.ReadFromJsonAsync<RewriteDto>())!.Html;
        Assert.DoesNotContain("onerror", html);
        Assert.StartsWith("<p>Short", html);

        var refused = await teacher.PostAsJsonAsync("api/v1/ai/teacher/rewrite", new RewriteRequest("<p>Rivers.</p>", "write-my-report"));
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.Equal(3, model.Asked.Count); // the refused request never reached the model
    }
}
