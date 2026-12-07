using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Tabsan.EduSphere.Web;

namespace Tabsan.EduSphere.WebIntegrationTests;

/// <summary>
/// AI help for teachers against a fake API: drafting quiz questions and adding the ticked ones (short answers become a
/// marked blank), a rubric draft filling the create form, the editor's rewrite call, and nothing shown when AI is not set up.
/// </summary>
public class TeacherAiWebIntegrationTests : IClassFixture<WebApplicationFactory<WebEntryPointMarker>>
{
    private const string QuizId = "a1000000-0000-0000-0000-000000000001";
    private const string OfferingId = "a1000000-0000-0000-0000-000000000002";
    private const string AssignmentId = "a1000000-0000-0000-0000-000000000003";
    private readonly WebApplicationFactory<WebEntryPointMarker> _baseFactory;

    public TeacherAiWebIntegrationTests(WebApplicationFactory<WebEntryPointMarker> factory) => _baseFactory = factory;

    [Fact]
    public async Task Teacher_DraftsQuestions_AndAddsTheTickedOnes()
    {
        var api = new FakeApi("Faculty");
        using var client = await SignedInClientAsync(api);

        var page = WebUtility.HtmlDecode(await client.GetStringAsync($"/Portal/QuizBuilder?quizId={QuizId}"));
        Assert.Contains("id=\"ai-questions\"", page);
        Assert.Contains("Draft questions with AI", page);
        Assert.DoesNotContain("Add the ticked questions", page); // no drafts yet

        var drafted = await client.PostAsync("/Portal/DraftQuizQuestions", Form(TokenOf(page), ("quizId", QuizId), ("topic", "Rivers"), ("count", "3"),
            ("types", "MultipleChoice"), ("types", "ShortAnswer"), ("types", "Essay"), ("level", "Grade 7"), ("language", "en"), ("source", "")));
        Assert.Equal(HttpStatusCode.Redirect, drafted.StatusCode);
        Assert.EndsWith("#ai-questions", drafted.Headers.Location!.ToString());
        using (var sent = JsonDocument.Parse(api.Body("POST", "/api/v1/ai/teacher/questions")))
        {
            var r = sent.RootElement;
            Assert.Equal(("Rivers", 3, "Grade 7", "en"), (r.GetProperty("topic").GetString(), r.GetProperty("count").GetInt32(), r.GetProperty("level").GetString(), r.GetProperty("language").GetString()));
            Assert.Equal(["MultipleChoice", "ShortAnswer", "Essay"], r.GetProperty("types").EnumerateArray().Select(t => t.GetString()));
        }

        var drafts = WebUtility.HtmlDecode(await client.GetStringAsync(drafted.Headers.Location!.ToString()));
        Assert.Contains("Draft questions are ready. Check them, then add the ones you want.", drafts);
        Assert.Contains("Which river is the longest in Pakistan?", drafts);
        Assert.Contains("Accepted answers: Indus / River Indus", drafts);
        Assert.Contains("Why: The Indus flows the length of the country.", drafts);
        Assert.Equal(3, Regex.Matches(drafts, "name=\"chosen\"").Count);

        var added = await client.PostAsync("/Portal/AddDraftQuestions", Form(TokenOf(drafts), ("quizId", QuizId), ("chosen", "0"), ("chosen", "1"), ("chosen", "9")));
        Assert.EndsWith("#questions", added.Headers.Location!.ToString());
        var questions = api.All("POST", "/api/v1/quiz/question")
            .Select(b => JsonSerializer.Deserialize<Tabsan.EduSphere.Application.DTOs.Quizzes.AddQuestionRequest>(b, new JsonSerializerOptions(JsonSerializerDefaults.Web))!).ToList();
        Assert.Equal(2, questions.Count);
        Assert.Equal(("MultipleChoice", 3, 1m), (questions[0].Type, questions[0].OrderIndex, questions[0].Marks)); // after the quiz's last question (2)
        Assert.Equal([("Indus", true), ("Ravi", false)], questions[0].Options!.Select(o => (o.Text, o.IsCorrect)));
        Assert.Equal(("FillInBlank", "Name the river that flows through Lahore's province. [[b1]]", 4, 2m), (questions[1].Type, questions[1].Text, questions[1].OrderIndex, questions[1].Marks));
        Assert.Contains("\"answers\":[\"Indus\",\"River Indus\"]", questions[1].ConfigJson);

        var after = WebUtility.HtmlDecode(await client.GetStringAsync(added.Headers.Location!.ToString()));
        Assert.Contains("2 question(s) added.", after);
        Assert.DoesNotContain("Add the ticked questions", after); // the drafts are gone
    }

    [Fact]
    public async Task Teacher_GetsARubricDraft_InTheCreateForm()
    {
        var api = new FakeApi("Faculty");
        using var client = await SignedInClientAsync(api);
        var url = $"/Portal/RubricManage?offeringId={OfferingId}&assignmentId={AssignmentId}";
        var page = WebUtility.HtmlDecode(await client.GetStringAsync(url));
        Assert.Contains("Draft a rubric with AI", page);
        Assert.DoesNotContain("AI draft: check before saving", page);

        var drafted = await client.PostAsync("/Portal/DraftRubric", Form(TokenOf(page), ("offeringId", OfferingId), ("assignmentId", AssignmentId),
            ("criteria", "2"), ("level", ""), ("language", "en")));
        Assert.Equal(url, drafted.Headers.Location!.ToString());
        using (var sent = JsonDocument.Parse(api.Body("POST", "/api/v1/ai/teacher/rubric")))
        {
            var r = sent.RootElement;
            Assert.Equal(("River essay", "<p>Write about a river you know.</p>", 20m, 2),
                (r.GetProperty("title").GetString(), r.GetProperty("description").GetString(), r.GetProperty("totalPoints").GetDecimal(), r.GetProperty("criteria").GetInt32()));
        }

        var form = WebUtility.HtmlDecode(await client.GetStringAsync(url));
        Assert.Contains("A draft rubric is in the form below.", form);
        Assert.Contains("AI draft: check before saving", form);
        Assert.Contains("name=\"Title\" class=\"form-control\" required placeholder=\"e.g. Project Evaluation Rubric\" value=\"River essay rubric\"", form);
        Assert.Contains("name=\"Criteria[1].Name\"", form);
        Assert.Contains("value=\"Facts\"", form);
        Assert.Contains("name=\"Criteria[0].MaxPoints\" class=\"form-control\" placeholder=\"Max pts\" aria-label=\"Max pts\" min=\"0.5\" step=\"0.5\" required value=\"12.5\"", form);
        Assert.Contains("name=\"Criteria[0].Levels[2].Label\"", form);
        Assert.Contains("value=\"Beginning: few ideas\"", form);

        var saved = await client.PostAsync("/Portal/RubricCreate", Form(TokenOf(form), ("AssignmentId", AssignmentId), ("OfferingId", OfferingId), ("offeringId", OfferingId),
            ("Title", "River essay rubric"), ("Criteria[0].Name", "Ideas"), ("Criteria[0].MaxPoints", "20"), ("Criteria[0].DisplayOrder", "0"),
            ("Criteria[0].Levels[0].Label", "Good"), ("Criteria[0].Levels[0].PointsAwarded", "20"), ("Criteria[0].Levels[0].DisplayOrder", "0")));
        Assert.Equal(HttpStatusCode.Redirect, saved.StatusCode);
        Assert.DoesNotContain("AI draft: check before saving", WebUtility.HtmlDecode(await client.GetStringAsync(url))); // used up once saved
    }

    [Fact]
    public async Task Editor_RewriteGoesThroughThePortal_AndAiStaysHiddenWhenNotSetUp()
    {
        var api = new FakeApi("Faculty");
        using var client = await SignedInClientAsync(api);
        var page = await client.GetStringAsync($"/Portal/QuizBuilder?quizId={QuizId}");

        Assert.Equal("""{"available":true}""", await client.GetStringAsync("/Portal/AiStatus"));
        var rewrite = await client.PostAsync("/Portal/AiRewrite", Form(TokenOf(page), ("html", "<p>Rivers carry water to the sea.</p>"), ("action", "simplify")));
        Assert.Equal(HttpStatusCode.OK, rewrite.StatusCode);
        Assert.Equal("<p>Rivers take water to the sea.</p>", JsonDocument.Parse(await rewrite.Content.ReadAsStringAsync()).RootElement.GetProperty("html").GetString());
        using (var sent = JsonDocument.Parse(api.Body("POST", "/api/v1/ai/teacher/rewrite")))
            Assert.Equal(("<p>Rivers carry water to the sea.</p>", "simplify"), (sent.RootElement.GetProperty("html").GetString(), sent.RootElement.GetProperty("action").GetString()));

        api.Refuse = true;
        var refused = await client.PostAsync("/Portal/AiRewrite", Form(TokenOf(page), ("html", "<p>x</p>"), ("action", "simplify")));
        Assert.Equal((HttpStatusCode)429, refused.StatusCode);
        Assert.Contains("You have used today", await refused.Content.ReadAsStringAsync());

        var off = new FakeApi("Faculty") { Available = false };
        using var other = await SignedInClientAsync(off);
        var plain = WebUtility.HtmlDecode(await other.GetStringAsync($"/Portal/QuizBuilder?quizId={QuizId}"));
        Assert.DoesNotContain("id=\"ai-questions\"", plain);
        Assert.Equal("""{"available":false}""", await other.GetStringAsync("/Portal/AiStatus"));
        Assert.DoesNotContain("Draft a rubric with AI", WebUtility.HtmlDecode(await other.GetStringAsync($"/Portal/RubricManage?offeringId={OfferingId}&assignmentId={AssignmentId}")));
    }

    [Fact]
    public async Task Students_DoNotGetAiHelp()
    {
        var api = new FakeApi("Student");
        using var client = await SignedInClientAsync(api);
        Assert.Equal("""{"available":false}""", await client.GetStringAsync("/Portal/AiStatus"));
        var next = "/Portal/Dashboard";
        HttpResponseMessage start;
        while ((start = await client.GetAsync(next)).StatusCode == HttpStatusCode.Redirect) next = start.Headers.Location!.ToString();
        var page = await start.Content.ReadAsStringAsync();
        var refused = await client.PostAsync("/Portal/AiRewrite", Form(TokenOf(page), ("html", "<p>x</p>"), ("action", "simplify")));
        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
        Assert.DoesNotContain(api.Writes, w => w.Contains("/ai/teacher/", StringComparison.Ordinal));
    }

    // ── helpers ──

    private static string TokenOf(string html)
        => Regex.Match(html, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"").Groups[1].Value;

    private static FormUrlEncodedContent Form(string token, params (string Key, string Value)[] fields)
        => new(new[] { new KeyValuePair<string, string>("__RequestVerificationToken", token) }.Concat(fields.Select(f => new KeyValuePair<string, string>(f.Key, f.Value))));

    // Plan M19.8: a course's AI settings and its log.
    [Fact]
    public async Task Teacher_SetsWhereStudentsMayUseAi_AndSeesTheLog()
    {
        var api = new FakeApi("Faculty");
        using var client = await SignedInClientAsync(api);
        var choose = WebUtility.HtmlDecode(await client.GetStringAsync("/Portal/AiUse"));
        Assert.Contains("Choose one of your courses to set where students may use the AI assistant", choose);
        Assert.DoesNotContain("data-ai-log", choose);

        var page = WebUtility.HtmlDecode(await client.GetStringAsync($"/Portal/AiUse?offeringId={OfferingId}"));
        Assert.Contains("data-ai-item=\"Term exam\"", page);
        Assert.Contains("3 uses by 2 people: 2 answered, 1 refused, 0 without an answer. 1,200 tokens.", page);
        Assert.Contains("Quiz: Term exam", page);

        var saved = await client.PostAsync("/Portal/SaveAiRules", Form(TokenOf(page), ("offeringId", OfferingId), ("courseAllowed", "false"), ($"rules[Quiz:{QuizId}]", "Off"), ($"rules[Assignment:{AssignmentId}]", "On")));
        Assert.Equal($"/Portal/AiUse?offeringId={OfferingId}", saved.Headers.Location!.ToString());
        using var sent = JsonDocument.Parse(api.Body("PUT", $"/api/v1/ai/courses/{OfferingId}/rules"));
        Assert.False(sent.RootElement.GetProperty("courseAllowed").GetBoolean());
        Assert.Equal([("Quiz", QuizId, "Off"), ("Assignment", AssignmentId, "On")], sent.RootElement.GetProperty("items").EnumerateArray()
            .Select(i => (i.GetProperty("kind").GetString()!, i.GetProperty("targetId").GetString()!, i.GetProperty("rule").GetString()!)));
    }

    // Plan M19.8: the assistant tells a student it is off on this page, and sends the page with the question.
    [Fact]
    public async Task Student_IsToldTheAssistantIsOffHere()
    {
        var api = new FakeApi("Student");
        using var client = await SignedInClientAsync(api);
        var state = await client.GetStringAsync($"/Portal/AiChatWidgetState?placeKind=Quiz&placeId={QuizId}");
        using (var json = JsonDocument.Parse(state))
            Assert.Equal("Your teacher has turned the AI assistant off for \"Term exam\".", json.RootElement.GetProperty("blocked").GetString());
        using (var elsewhere = JsonDocument.Parse(await client.GetStringAsync("/Portal/AiChatWidgetState")))
            Assert.False(elsewhere.RootElement.TryGetProperty("blocked", out var blocked) && blocked.ValueKind != JsonValueKind.Null);

        var course = await client.GetStringAsync($"/Portal/TakeQuiz?quizId={QuizId}");
        Assert.Contains("data-place-kind=\"Quiz\"", course);
        Assert.Contains($"data-place-id=\"{QuizId}\"", course);
        await client.PostAsync("/Portal/AiChatWidgetSend", Form(TokenOf(course), ("message", "Help"), ("placeKind", "Quiz"), ("placeId", QuizId)));
        Assert.Contains($"\"placeId\":\"{QuizId}\"", api.Body("POST", "/api/v1/ai/message"));
    }

    private async Task<HttpClient> SignedInClientAsync(FakeApi api)
    {
        var factory = _baseFactory.WithWebHostBuilder(b =>
        {
            b.UseEnvironment("Testing");
            b.UseSetting("EduApi:BaseUrl", FakeApi.Base);
            b.ConfigureTestServices(s => s.Replace(ServiceDescriptor.Singleton<IHttpClientFactory>(new FakeHttpClientFactory(api))));
        });
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true, BaseAddress = new Uri("https://localhost") });
        var page = await client.GetStringAsync("/Login");
        var login = await client.PostAsync("/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = TokenOf(page), ["username"] = "tester", ["password"] = "Password#123"
        }));
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        return client;
    }

    private sealed class FakeHttpClientFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false) { BaseAddress = new Uri(FakeApi.Base + "/") };
    }

    private sealed class FakeApi(string role) : HttpMessageHandler
    {
        public const string Base = "https://api.test";
        private readonly List<(string Method, string Path, string Body)> _writes = new();
        public bool Available { get; set; } = true;
        public bool Refuse { get; set; }
        public bool RubricSaved { get; set; }
        public IEnumerable<string> Writes => _writes.Select(w => $"{w.Method} {w.Path}");
        public string Body(string method, string path) => _writes.Last(w => w.Method == method && w.Path == path).Body;
        public IEnumerable<string> All(string method, string path) => _writes.Where(w => w.Method == method && w.Path == path).Select(w => w.Body);

        private string Jwt()
        {
            static string B64(string s) => Convert.ToBase64String(Encoding.UTF8.GetBytes(s)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
            var payload = JsonSerializer.Serialize(new Dictionary<string, object>
            {
                ["sub"] = Guid.NewGuid().ToString(), ["unique_name"] = "tester", ["role"] = role, ["exp"] = DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeSeconds()
            });
            return $"{B64("{\"alg\":\"none\"}")}.{B64(payload)}.sig";
        }

        private const string Questions = """
            [{"type":"MultipleChoice","text":"Which river is the longest in Pakistan?","marks":1,"options":[{"text":"Indus","isCorrect":true},{"text":"Ravi","isCorrect":false}],"accepted":[],"explanation":"The Indus flows the length of the country."},
             {"type":"ShortAnswer","text":"Name the river that flows through Lahore's province.","marks":2,"options":[],"accepted":["Indus","River Indus"],"explanation":null},
             {"type":"Essay","text":"Why do cities grow beside rivers?","marks":5,"options":[],"accepted":[],"explanation":null}]
            """;

        private const string Rubric = """
            {"title":"River essay rubric","criteria":[
              {"name":"Ideas","maxPoints":12.5,"levels":[{"label":"Excellent: clear ideas","points":12.5},{"label":"Good: some ideas","points":8},{"label":"Beginning: few ideas","points":0}]},
              {"name":"Facts","maxPoints":7.5,"levels":[{"label":"Excellent: accurate","points":7.5},{"label":"Beginning: errors","points":0}]}]}
            """;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var path = request.RequestUri!.AbsolutePath;
            var body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(ct);
            if (request.Method != HttpMethod.Get && path != "/api/v1/auth/login") _writes.Add((request.Method.Method, path, body));

            if (path == "/api/v1/auth/login")
                return Json(JsonSerializer.Serialize(new
                {
                    accessToken = Jwt(), refreshToken = "r", accessTokenExpiry = DateTime.UtcNow.AddMinutes(15), role, userId = Guid.NewGuid(),
                    username = "tester", mustChangePassword = false, mfaEnabled = false, ssoEnabled = false, sessionRiskLevel = "low"
                }));
            if (path == "/api/v1/sidebar-menu/my-visible")
                return Json("""
                    [{"id":"00000000-0000-0000-0000-0000000000b1","key":"quizzes","name":"Quizzes","purpose":"","parentId":null,"displayOrder":3,"isActive":true,"isSystemMenu":true,"roleAccesses":[],"subMenus":[]},
                     {"id":"00000000-0000-0000-0000-0000000000b3","key":"ai_use","name":"AI Use","purpose":"","parentId":null,"displayOrder":67,"isActive":true,"isSystemMenu":false,"roleAccesses":[],"subMenus":[]},
                     {"id":"00000000-0000-0000-0000-0000000000b4","key":"ai_chat","name":"AI Assistant","purpose":"","parentId":null,"displayOrder":68,"isActive":true,"isSystemMenu":false,"roleAccesses":[],"subMenus":[]},
                     {"id":"00000000-0000-0000-0000-0000000000b2","key":"rubric_manage","name":"Rubrics","purpose":"","parentId":null,"displayOrder":4,"isActive":true,"isSystemMenu":false,"roleAccesses":[],"subMenus":[]},
                     {"id":"00000000-0000-0000-0000-0000000000e3","key":"dashboard","name":"Dashboard","purpose":"","parentId":null,"displayOrder":1,"isActive":true,"isSystemMenu":true,"roleAccesses":[],"subMenus":[]}]
                    """);

            if (path == "/api/v1/ai/allowed")
                return Json(request.RequestUri.Query.Contains(QuizId) ? """{"allowed":false,"message":"off","reason":"Item","title":"Term exam"}""" : """{"allowed":true}""");
            if (path == "/api/v1/ai/conversations") return Json("[]");
            if (path == $"/api/v1/ai/courses/{OfferingId}/rules")
                return Json($$"""{"offeringId":"{{OfferingId}}","course":"GEO07 — Geography","courseAllowed":true,"items":[{"kind":"Quiz","targetId":"{{QuizId}}","title":"Term exam","rule":"Off","allowed":false},{"kind":"Assignment","targetId":"{{AssignmentId}}","title":"River essay","rule":"Course","allowed":true}]}""");
            if (path == "/api/v1/ai/log")
                return Json("""{"days":30,"total":3,"answered":2,"refused":1,"failed":0,"people":2,"tokens":1200,"page":1,"pages":1,"rows":[{"at":"2026-12-02T09:00:00","person":"Ali Raza","role":"Student","feature":"Assistant","outcome":"Refused","course":"GEO07 — Geography","place":"Term exam","placeKind":"Quiz","tokens":0}]}""");

            if (path == "/api/v1/ai/teacher/status") return Json(Available ? """{"available":true,"provider":"Anthropic"}""" : """{"available":false,"provider":null}""");
            if (path.StartsWith("/api/v1/ai/teacher/", StringComparison.Ordinal) && Refuse)
                return Json("""{"message":"You have used today's AI allowance. Try again tomorrow."}""", (HttpStatusCode)429);
            if (path == "/api/v1/ai/teacher/questions") return Json(Questions);
            if (path == "/api/v1/ai/teacher/rubric") return Json(Rubric);
            if (path == "/api/v1/ai/teacher/rewrite") return Json("""{"html":"<p>Rivers take water to the sea.</p>"}""");

            if (path == $"/api/v1/quiz/{QuizId}" && request.Method == HttpMethod.Get)
                return Json($$"""
                    {"quizId":"{{QuizId}}","courseOfferingId":"{{OfferingId}}","title":"Rivers check","timeLimitMinutes":null,"maxAttempts":1,"isPublished":false,
                     "questions":[{"questionId":"a1000000-0000-0000-0000-0000000000a1","text":"Old question","type":"Essay","marks":2,"orderIndex":2,"options":[]}],"groups":[]}
                    """);
            if (path == "/api/v1/quiz/question" && request.Method == HttpMethod.Post) return Json("""{"questionId":"a1000000-0000-0000-0000-0000000000a9"}""");
            if (path.StartsWith("/api/v1/quiz/banks") || path.EndsWith("/overrides") || path.Contains("/accommodations/") || path.StartsWith("/api/v1/enrollment/roster"))
                return Json("[]");

            if (path == "/api/v1/course/offerings/my")
                return Json($$"""[{"id":"{{OfferingId}}","offeringId":"{{OfferingId}}","courseCode":"GEO7","courseTitle":"Geography 7","semesterName":"Term 2"}]""");
            if (path == $"/api/v1/assignment/by-offering/{OfferingId}")
                return Json($$"""[{"id":"{{AssignmentId}}","title":"River essay","description":"<p>Write about a river you know.</p>","maxMarks":20,"isActive":true,"isPublished":true}]""");
            if (path == $"/api/v1/rubric/assignment/{AssignmentId}") return Json("""{"message":"No rubric."}""", HttpStatusCode.NotFound);
            if (path == "/api/v1/rubric" && request.Method == HttpMethod.Post) return Json("""{"rubricId":"a1000000-0000-0000-0000-0000000000b9"}""", HttpStatusCode.Created);

            return path.Contains("menu", StringComparison.OrdinalIgnoreCase) || path.Contains("notification", StringComparison.OrdinalIgnoreCase)
                || path.Contains("offering", StringComparison.OrdinalIgnoreCase) || path.Contains("course", StringComparison.OrdinalIgnoreCase)
                ? Json("[]")
                : Json("{}");
        }

        private static HttpResponseMessage Json(string json, HttpStatusCode status = HttpStatusCode.OK)
            => new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
    }
}
