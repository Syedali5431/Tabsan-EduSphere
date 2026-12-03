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
/// Course activities against a fake API: the teacher's list and lesson builder, a glossary and database with their forms,
/// a wiki page with its links, history and a refused save that keeps the text, the student's lesson, and a module item
/// that opens an activity.
/// </summary>
public class ActivitiesWebIntegrationTests : IClassFixture<WebApplicationFactory<WebEntryPointMarker>>
{
    private const string OfferingId = "c2000000-0000-0000-0000-000000000001";
    private const string WikiId = "c2000000-0000-0000-0000-000000000002";
    private const string GlossaryId = "c2000000-0000-0000-0000-000000000003";
    private const string DatabaseId = "c2000000-0000-0000-0000-000000000004";
    private const string LessonId = "c2000000-0000-0000-0000-000000000005";
    private const string PageId = "c2000000-0000-0000-0000-000000000006";
    private const string FieldId = "c2000000-0000-0000-0000-000000000007";
    private const string ItemId = "c2000000-0000-0000-0000-000000000008";
    private const string VideoItemId = "c2000000-0000-0000-0000-000000000020";
    private const string VideoId = "c2000000-0000-0000-0000-000000000021";
    private const string CaptionId = "c2000000-0000-0000-0000-000000000022";
    private const string QuestionId = "c2000000-0000-0000-0000-000000000023";
    private readonly WebApplicationFactory<WebEntryPointMarker> _baseFactory;

    public ActivitiesWebIntegrationTests(WebApplicationFactory<WebEntryPointMarker> factory) => _baseFactory = factory;

    [Fact]
    public async Task Teacher_ListsActivities_AndBuildsALesson()
    {
        var api = new FakeApi("Faculty");
        using var client = await SignedInClientAsync(api);
        var list = WebUtility.HtmlDecode(await client.GetStringAsync($"/Portal/Activities?offeringId={OfferingId}"));
        Assert.Contains($"data-activity=\"{WikiId}\"", list);
        Assert.Contains("Hidden from students", list);
        Assert.Contains("New activity", list);

        var lesson = WebUtility.HtmlDecode(await client.GetStringAsync($"/Portal/Activity?id={LessonId}"));
        Assert.Contains("data-lesson-pages", lesson);
        Assert.Contains("What makes clouds?", lesson);
        Assert.Contains("ends the lesson", lesson);
        Assert.Contains("goes to Water moves", lesson);
        Assert.Contains("data-lesson-attempts", lesson);

        await client.PostAsync("/Portal/SaveLessonPage", Form(TokenOf(lesson), ("activityId", LessonId), ("title", "Check"), ("question", "Which?"),
            ("choices[0].Text", "Rain"), ("choices[0].Correct", "true"), ("choices[0].Next", "end"), ("choices[1].Text", "Snow"), ("choices[1].Next", "next"), ("choices[2].Text", "")));
        Assert.Equal("""{"title":"Check","body":null,"question":"Which?","choices":[{"text":"Rain","correct":true,"next":"end"},{"text":"Snow","correct":false,"next":"next"}]}""",
            api.Body("POST", $"/api/v1/activities/{LessonId}/lesson-pages"));
    }

    [Fact]
    public async Task Student_AddsAGlossaryTermAndADatabaseEntry()
    {
        var api = new FakeApi("Student");
        using var client = await SignedInClientAsync(api);
        var glossary = WebUtility.HtmlDecode(await client.GetStringAsync($"/Portal/Activity?id={GlossaryId}"));
        Assert.Contains("Delta", glossary);
        Assert.Contains("Waiting for approval", glossary);
        Assert.Contains("A teacher approves new terms before the class sees them.", glossary);
        Assert.DoesNotContain("data-activity-settings", glossary);
        await client.PostAsync("/Portal/AddGlossaryEntry", Form(TokenOf(glossary), ("activityId", GlossaryId), ("term", "Mouth"), ("definition", "<p>The end.</p>")));
        Assert.Contains("\"term\":\"Mouth\"", api.Body("POST", $"/api/v1/activities/{GlossaryId}/glossary"));

        var database = WebUtility.HtmlDecode(await client.GetStringAsync($"/Portal/Activity?id={DatabaseId}"));
        Assert.Contains("data-db-records", database);
        Assert.Contains("Nile", database);
        Assert.Contains($"name=\"values[{FieldId}]\"", database);
        await client.PostAsync("/Portal/AddDatabaseRecord", Form(TokenOf(database), ("activityId", DatabaseId), ($"values[{FieldId}]", "Indus")));
        Assert.Equal("{\"values\":{\"" + FieldId + "\":\"Indus\"}}", api.Body("POST", $"/api/v1/activities/{DatabaseId}/records"));
    }

    [Fact]
    public async Task WikiPage_LinksPages_ShowsHistory_AndKeepsARefusedText()
    {
        var api = new FakeApi("Student") { RefuseSave = true };
        using var client = await SignedInClientAsync(api);
        var page = WebUtility.HtmlDecode(await client.GetStringAsync($"/Portal/WikiPage?id={PageId}&activityId={WikiId}"));
        Assert.Contains("data-wiki-link", page);         // [[Deltas]] is a page of the wiki
        Assert.Contains("data-wiki-missing", page);      // [[Glaciers]] is not yet
        Assert.Contains("data-wiki-history", page);
        Assert.Contains("name=\"version\" value=\"2\"", page);

        var saved = await client.PostAsync("/Portal/SaveWikiPage", Form(TokenOf(page), ("id", PageId), ("activityId", WikiId), ("body", "<p>My long text</p>"), ("version", "2")));
        var again = WebUtility.HtmlDecode(await client.GetStringAsync(saved.Headers.Location!.ToString()));
        Assert.Contains("Someone else saved this page while you were writing.", again);
        Assert.Contains("Your text is below: it was not saved.", again);
        Assert.Contains("<p>My long text</p>", again); // the text written is offered again
    }

    [Fact]
    public async Task Student_PlaysTheLesson_AndModuleItemsOpenActivities()
    {
        var api = new FakeApi("Student");
        using var client = await SignedInClientAsync(api);
        var redirect = await client.GetAsync($"/Portal/Activity?id={LessonId}");
        Assert.Contains(redirect.Headers.Location!.ToString(), new[] { $"/Portal/Lesson?id={LessonId}", $"/Portal/Lesson/{LessonId}" }); // students play a lesson

        var play = WebUtility.HtmlDecode(await client.GetStringAsync($"/Portal/Lesson?id={LessonId}"));
        Assert.Contains("What makes clouds?", play);
        Assert.Contains("name=\"choice\"", play);
        var step = await client.PostAsync("/Portal/LessonStep", Form(TokenOf(play), ("id", LessonId), ("choice", "1")));
        Assert.Equal("""{"choice":1}""", api.Body("POST", $"/api/v1/activities/{LessonId}/play"));
        Assert.Contains("data-lesson-feedback=\"wrong\"", await client.GetStringAsync(step.Headers.Location!.ToString()));

        var item = await client.GetAsync($"/Portal/ModuleItem/{ItemId}");
        Assert.Equal($"/Portal/Activity?id={WikiId}&moduleItem={ItemId}", item.Headers.Location!.ToString());
    }

    [Fact]
    public async Task VideoPage_PlaysWithCaptionsAndQuestions()
    {
        var api = new FakeApi("Student");
        using var client = await SignedInClientAsync(api);
        var page = WebUtility.HtmlDecode(await client.GetStringAsync($"/Portal/ModuleItem/{VideoItemId}"));
        Assert.Contains("data-video-player", page);
        Assert.Contains($"<track kind=\"captions\" src=\"/Portal/VideoCaption/{CaptionId}\" srclang=\"en\" label=\"English\" default=\"default\"", page);
        Assert.Contains("id=\"video-questions\"", page);
        Assert.Contains("\"at\":90", page);
        Assert.Contains("video-questions.js", page);
        Assert.DoesNotContain("data-video-manage", page); // students do not manage

        var vtt = await client.GetAsync($"/Portal/VideoCaption/{CaptionId}");
        Assert.Equal("text/vtt", vtt.Content.Headers.ContentType!.MediaType);
        var answer = await client.PostAsync("/Portal/AnswerVideoQuestion", Form(TokenOf(page), ("questionId", QuestionId), ("choice", "0")));
        Assert.Equal("""{"correct":true,"correctChoice":0,"explanation":"Gravity."}""", await answer.Content.ReadAsStringAsync());
        Assert.Equal("""{"choice":0}""", api.Body("POST", $"/api/v1/videos/questions/{QuestionId}/answer"));

        var teacher = await SignedInClientAsync(new FakeApi("Faculty"));
        var manage = WebUtility.HtmlDecode(await teacher.GetStringAsync($"/Portal/ModuleItem/{VideoItemId}"));
        Assert.Contains("data-add-caption", manage);
        Assert.Contains("2 of 3 answered right", manage);
    }

    // ── helpers ──

    private static string TokenOf(string html)
        => Regex.Match(html, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"").Groups[1].Value;

    private static FormUrlEncodedContent Form(string token, params (string Key, string Value)[] fields)
        => new(new[] { new KeyValuePair<string, string>("__RequestVerificationToken", token) }.Concat(fields.Select(f => new KeyValuePair<string, string>(f.Key, f.Value))));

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
        public bool RefuseSave { get; set; }
        public string Body(string method, string path) => _writes.Last(w => w.Method == method && w.Path == path).Body;

        private string Jwt()
        {
            static string B64(string s) => Convert.ToBase64String(Encoding.UTF8.GetBytes(s)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
            var payload = JsonSerializer.Serialize(new Dictionary<string, object>
            {
                ["sub"] = Guid.NewGuid().ToString(), ["unique_name"] = "tester", ["role"] = role, ["exp"] = DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeSeconds()
            });
            return $"{B64("{\"alg\":\"none\"}")}.{B64(payload)}.sig";
        }

        private string Activity(string id, string kind, string title)
            => $$"""{"id":"{{id}}","offeringId":"{{OfferingId}}","course":"ENG7 — English","kind":"{{kind}}","title":"{{title}}","description":null,"isPublished":true,"studentsContribute":true,"needsApproval":true,"canManage":{{(role == "Faculty" ? "true" : "false")}},"canContribute":true}""";

        private string Detail(string activity, string extra = "") => $$"""{"activity":{{activity}},"wikiPages":[],"glossary":[],"fields":[],"records":[],"lessonPages":[],"lessonAttempts":[]{{extra}}}""";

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
                return Json("""[{"id":"00000000-0000-0000-0000-0000000000e3","key":"dashboard","name":"Dashboard","purpose":"","parentId":null,"displayOrder":1,"isActive":true,"isSystemMenu":true,"roleAccesses":[],"subMenus":[]}]""");

            const string a = "/api/v1/activities/";
            if (path == a + $"offerings/{OfferingId}")
                return Json($$"""[{"id":"{{WikiId}}","offeringId":"{{OfferingId}}","kind":"Wiki","title":"Rivers wiki","isPublished":false,"count":2}]""");
            if (path == a + LessonId && request.Method == HttpMethod.Get)
                return Json(Detail(Activity(LessonId, "Lesson", "Water cycle")).Replace("\"lessonPages\":[]", $$"""
                    "lessonPages":[{"id":"{{PageId}}","title":"Water moves","body":"<p>Rain</p>","question":null,"choices":[],"position":1},
                                   {"id":"c2000000-0000-0000-0000-000000000009","title":"Check","body":"","question":"What makes clouds?","choices":[
                                     {"index":0,"text":"Evaporation","correct":true,"nextPageId":null,"endsLesson":true},{"index":1,"text":"Wind","correct":false,"nextPageId":"{{PageId}}","endsLesson":false}],"position":2}]
                    """).Replace("\"lessonAttempts\":[]", """ "lessonAttempts":[{"studentProfileId":"c2000000-0000-0000-0000-000000000010","student":"Ali Raza","finished":true,"scorePercent":50,"answered":2,"startedAt":"2026-11-28T09:00:00"}]"""));
            if (path == a + GlossaryId)
                return Json(Detail(Activity(GlossaryId, "Glossary", "River words")).Replace("\"glossary\":[]", """ "glossary":[{"id":"c2000000-0000-0000-0000-000000000011","term":"Delta","definition":"<p>Where a river meets the sea.</p>","aliases":null,"author":"Ali Raza","approved":false,"mine":true}]"""));
            if (path == a + DatabaseId)
                return Json(Detail(Activity(DatabaseId, "Database", "Rivers of the world"))
                    .Replace("\"fields\":[]", $$""" "fields":[{"id":"{{FieldId}}","name":"River","type":"Text","choices":[],"required":true,"position":1}]""")
                    .Replace("\"records\":[]", "\"records\":[{\"id\":\"c2000000-0000-0000-0000-000000000012\",\"author\":\"Sara\",\"createdAt\":\"2026-11-28T09:00:00\",\"approved\":true,\"mine\":false,\"values\":{\"" + FieldId + "\":\"Nile\"}}]"));
            if (path == a + WikiId)
                return Json(Detail(Activity(WikiId, "Wiki", "Rivers wiki")).Replace("\"wikiPages\":[]", $$"""
                    "wikiPages":[{"id":"{{PageId}}","title":"The Indus","version":2,"updatedAt":"2026-11-28T09:00:00","lastEditedBy":"Ali"},
                                 {"id":"c2000000-0000-0000-0000-000000000013","title":"Deltas","version":1,"updatedAt":"2026-11-28T09:00:00","lastEditedBy":"Ms Khan"}]
                    """));
            if (path == a + $"wiki/{PageId}" && request.Method == HttpMethod.Get)
                return Json($$"""{"id":"{{PageId}}","title":"The Indus","body":"<p>It ends in [[Deltas]] and starts near [[Glaciers]].</p>","version":2,"updatedAt":"2026-11-28T09:00:00","lastEditedBy":"Ali","revisions":[{"version":2,"editedBy":"Ali","at":"2026-11-28T09:00:00"},{"version":1,"editedBy":"Ms Khan","at":"2026-11-27T09:00:00"}]}""");
            if (path == a + $"wiki/{PageId}" && request.Method == HttpMethod.Put)
                return RefuseSave ? Json("""{"message":"Someone else saved this page while you were writing. Copy your text, open the page again and add your changes."}""", HttpStatusCode.Conflict) : Json("{}");
            if (path == a + $"{LessonId}/play")
            {
                var post = request.Method == HttpMethod.Post;
                return Json($$"""
                    {"activityId":"{{LessonId}}","title":"Water cycle","finished":false,"scorePercent":0,"answered":{{(post ? 1 : 0)}},"correct":0,
                     "page":{"id":"c2000000-0000-0000-0000-000000000009","title":"Check","body":"","question":"What makes clouds?","choices":[{"index":0,"text":"Evaporation"},{"index":1,"text":"Wind"}],"position":2},
                     "lastAnswerCorrect":{{(post ? "false" : "null")}},"pageCount":2}
                    """);
            }
            if (path.StartsWith(a, StringComparison.Ordinal) && request.Method == HttpMethod.Post) return Json("{}", HttpStatusCode.Created);
            if (path == $"/api/v1/lms/module-items/{VideoItemId}/open")
                return Json($$"""{"itemId":"{{VideoItemId}}","itemType":"Video","targetId":"{{VideoId}}","title":"Rivers","courseOfferingId":"{{OfferingId}}","locked":false,"lockReason":null,"url":null,"body":null,"embedUrl":null,"storageUrl":"https://media.example/rivers.mp4","materialHasFile":false,"requirementType":"MustView","status":"todo","canMarkDone":false}""");
            if (path == $"/api/v1/videos/{VideoId}/extras")
                return Json($$"""
                    {"videoId":"{{VideoId}}","title":"Rivers","canManage":{{(role == "Faculty" ? "true" : "false")}},"captions":[{"id":"{{CaptionId}}","language":"en","label":"English","isDefault":true}],
                     "questions":[{"id":"{{QuestionId}}","atSeconds":90,"question":"Which way?","choices":[{"index":0,"text":"Downhill"},{"index":1,"text":"Uphill"}],"explanation":null,"myChoice":null,"myAnswerCorrect":null,"answered":3,"answeredCorrectly":2}]}
                    """);
            if (path == $"/api/v1/videos/captions/{CaptionId}.vtt")
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("WEBVTT\n\n00:00:01.000 --> 00:00:02.000\nHi\n", Encoding.UTF8, "text/vtt") };
            if (path == $"/api/v1/videos/questions/{QuestionId}/answer") return Json("""{"correct":true,"correctChoice":0,"explanation":"Gravity."}""");
            if (path == $"/api/v1/lms/module-items/{ItemId}/open")
                return Json($$"""{"itemId":"{{ItemId}}","itemType":"Activity","targetId":"{{WikiId}}","title":"Rivers wiki","courseOfferingId":"{{OfferingId}}","locked":false,"lockReason":null,"url":null,"body":null,"embedUrl":null,"storageUrl":null,"materialHasFile":false,"requirementType":"MustSubmit","status":"todo","canMarkDone":false}""");

            return path.Contains("menu", StringComparison.OrdinalIgnoreCase) || path.Contains("notification", StringComparison.OrdinalIgnoreCase)
                || path.Contains("offering", StringComparison.OrdinalIgnoreCase) || path.Contains("course", StringComparison.OrdinalIgnoreCase)
                ? Json("[]")
                : Json("{}");
        }

        private static HttpResponseMessage Json(string json, HttpStatusCode status = HttpStatusCode.OK)
            => new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
    }
}
