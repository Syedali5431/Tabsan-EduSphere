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
/// Badges, certificates and portfolios against a fake API: the teacher's badge page (list, form, giving a badge to the
/// class), the student's badges with certificate and link, a portfolio with its entries and add forms, the public
/// verification and shared-portfolio pages (no sign-in), and the menu guard.
/// </summary>
public class AchievementsWebIntegrationTests : IClassFixture<WebApplicationFactory<WebEntryPointMarker>>
{
    private const string OfferingId = "b1000000-0000-0000-0000-000000000001";
    private const string BadgeId = "b1000000-0000-0000-0000-000000000002";
    private const string AwardId = "b1000000-0000-0000-0000-000000000003";
    private const string StudentId = "b1000000-0000-0000-0000-000000000004";
    private const string PortfolioId = "b1000000-0000-0000-0000-000000000005";
    private const string Code = "abcdefghjkmnpqrs";
    private readonly WebApplicationFactory<WebEntryPointMarker> _baseFactory;

    public AchievementsWebIntegrationTests(WebApplicationFactory<WebEntryPointMarker> factory) => _baseFactory = factory;

    [Fact]
    public async Task Teacher_SeesTheCoursesBadges_MakesOne_AndGivesIt()
    {
        var api = new FakeApi("Faculty");
        using var client = await SignedInClientAsync(api);
        var page = WebUtility.HtmlDecode(await client.GetStringAsync($"/Portal/Badges?offeringId={OfferingId}&badgeId={BadgeId}"));
        Assert.Contains($"data-badge=\"{BadgeId}\"", page);
        Assert.Contains("Helpful", page);
        Assert.Contains("When the student finishes Week 1", page);
        Assert.Contains("1 awarded", page);
        Assert.Contains("data-badge-form", page);
        Assert.Contains($"data-badge-awards=\"{BadgeId}\"", page);
        Assert.Contains($"value=\"{StudentId}\" id=\"award-{StudentId}\"", page);
        Assert.Contains("Has it", page);
        Assert.Contains($"/verify/{Code}", page);

        var saved = await client.PostAsync("/Portal/SaveBadge", Form(TokenOf(page), ("offeringId", OfferingId), ("name", "Reader"), ("emblem", "book"),
            ("color", "#112233"), ("rule", "CourseCompletion"), ("issuesCertificate", "true")));
        Assert.Equal(HttpStatusCode.Redirect, saved.StatusCode);
        using (var body = JsonDocument.Parse(api.Body("POST", "/api/v1/achievements/badges")))
            Assert.Equal(("Reader", "CourseCompletion", true), (body.RootElement.GetProperty("name").GetString(), body.RootElement.GetProperty("rule").GetString(),
                body.RootElement.GetProperty("issuesCertificate").GetBoolean()));

        var given = await client.PostAsync("/Portal/AwardBadge", Form(TokenOf(page), ("badgeId", BadgeId), ("offeringId", OfferingId), ("userIds", StudentId), ("note", "Great work")));
        Assert.Equal($$"""{"userIds":["{{StudentId}}"],"note":"Great work"}""", api.Body("POST", $"/api/v1/achievements/badges/{BadgeId}/awards"));
        Assert.Contains("1 student(s) got the badge.", WebUtility.HtmlDecode(await client.GetStringAsync(given.Headers.Location!.ToString())));
    }

    [Fact]
    public async Task Student_SeesTheirBadges_AndDownloadsTheCertificate()
    {
        var api = new FakeApi("Student");
        using var client = await SignedInClientAsync(api);
        var page = WebUtility.HtmlDecode(await client.GetStringAsync("/Portal/MyBadges"));
        Assert.Contains($"data-my-badge=\"{AwardId}\"", page);
        Assert.Contains("Finished English", page);
        Assert.Contains("Certificate (PDF)", page);
        Assert.Contains($"/verify/{Code}", page);

        var pdf = await client.GetAsync($"/Portal/BadgeCertificate?awardId={AwardId}");
        Assert.Equal("application/pdf", pdf.Content.Headers.ContentType!.MediaType);
        Assert.Equal("%PDF-fake", await pdf.Content.ReadAsStringAsync());

        var guarded = await client.GetAsync($"/Portal/Badges?offeringId={OfferingId}");
        Assert.Equal(HttpStatusCode.Redirect, guarded.StatusCode); // the teachers' page is not on a student's menu
    }

    [Fact]
    public async Task Portfolio_ShowsItsEntries_AndAddsAReflection()
    {
        var api = new FakeApi("Student");
        using var client = await SignedInClientAsync(api);
        var page = WebUtility.HtmlDecode(await client.GetStringAsync($"/Portal/Portfolio?id={PortfolioId}"));
        Assert.Contains($"data-portfolio-view=\"{PortfolioId}\"", page);
        Assert.Contains("What I learned", page);
        Assert.Contains("data-entry-kind=\"Work\"", page);
        Assert.Contains("Essay on rivers", page);
        Assert.Contains("18 out of 20", page);
        Assert.Contains("data-add-reflection", page);
        Assert.Contains("data-add-work", page);
        Assert.Contains($"/shared-portfolio/{Code}", page);

        await client.PostAsync("/Portal/AddPortfolioEntry", Form(TokenOf(page), ("id", PortfolioId), ("kind", "Reflection"), ("title", "Week 2"), ("body", "<p>More</p>")));
        using var body = JsonDocument.Parse(api.Body("POST", $"/api/v1/achievements/portfolios/{PortfolioId}/entries"));
        Assert.Equal(("Reflection", "Week 2", "<p>More</p>"), (body.RootElement.GetProperty("kind").GetString(), body.RootElement.GetProperty("title").GetString(), body.RootElement.GetProperty("body").GetString()));
    }

    [Fact]
    public async Task PublicPages_NeedNoSignIn()
    {
        var api = new FakeApi("Student");
        var client = Factory(api).CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, BaseAddress = new Uri("https://localhost") });
        var verify = WebUtility.HtmlDecode(await client.GetStringAsync($"/verify/{Code}"));
        Assert.Contains("This badge is genuine.", verify);
        Assert.Contains("Awarded to Ali Raza by Hillside School on 27 November 2026.", verify);
        Assert.Contains($"/verify/{Code}/certificate", verify);
        var unknown = await client.GetAsync("/verify/zzzzzzzzzzzzzzzz");
        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        Assert.Contains("This link does not match any badge.", WebUtility.HtmlDecode(await unknown.Content.ReadAsStringAsync()));
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/verify/../../etc")).StatusCode);

        var shared = WebUtility.HtmlDecode(await client.GetStringAsync($"/shared-portfolio/{Code}"));
        Assert.Contains("My year", shared);
        Assert.Contains("What I learned", shared);
        Assert.DoesNotContain("Remove this from the portfolio?", shared); // read only
    }

    // ── helpers ──

    private static string TokenOf(string html)
        => Regex.Match(html, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"").Groups[1].Value;

    private static FormUrlEncodedContent Form(string token, params (string Key, string Value)[] fields)
        => new(new[] { new KeyValuePair<string, string>("__RequestVerificationToken", token) }.Concat(fields.Select(f => new KeyValuePair<string, string>(f.Key, f.Value))));

    private WebApplicationFactory<WebEntryPointMarker> Factory(FakeApi api) => _baseFactory.WithWebHostBuilder(b =>
    {
        b.UseEnvironment("Testing");
        b.UseSetting("EduApi:BaseUrl", FakeApi.Base);
        b.ConfigureTestServices(s => s.Replace(ServiceDescriptor.Singleton<IHttpClientFactory>(new FakeHttpClientFactory(api))));
    });

    private async Task<HttpClient> SignedInClientAsync(FakeApi api)
    {
        var client = Factory(api).CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true, BaseAddress = new Uri("https://localhost") });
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

        private const string Work = $$"""{"submissionId":"b1000000-0000-0000-0000-000000000009","userId":"{{StudentId}}","assignmentTitle":"Essay on rivers","course":"ENG7 — English","submittedAt":"2026-11-20T09:00:00","text":"<p>Rivers…</p>","fileUrl":null,"marks":18,"maxMarks":20}""";
        private const string MyBadge = $$"""{"awardId":"{{AwardId}}","name":"Finished English","description":null,"criteria":"Finish every module","emblem":"trophy","color":"#ffaa00","course":"ENG7 — English","awardedAt":"2026-11-27T09:00:00","note":null,"hasCertificate":true,"verificationCode":"{{Code}}"}""";
        private const string Portfolio = $$"""
            {"id":"{{PortfolioId}}","ownerUserId":"{{StudentId}}","owner":"Ali Raza","title":"My year","summary":"<p>My best work</p>","visibility":"Link","shareCode":"{{Code}}","mine":true,
             "entries":[{"id":"b1000000-0000-0000-0000-000000000011","kind":"Reflection","title":"What I learned","body":"<p>Lots</p>","position":1,"work":null,"badge":null,"fileUrl":null,"fileName":null,"fileIsPicture":false,"url":null},
                        {"id":"b1000000-0000-0000-0000-000000000012","kind":"Work","title":"My essay","body":null,"position":2,"work":{{Work}},"badge":null,"fileUrl":null,"fileName":null,"fileIsPicture":false,"url":null}],
             "updatedAt":"2026-11-27T09:00:00"}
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
            {
                var keys = role == "Student" ? new[] { "my_badges", "portfolio" } : new[] { "badges", "portfolio" };
                return Json("[" + string.Join(",", keys.Select((k, i) => $$"""{"id":"00000000-0000-0000-0000-0000000000a{{i}}","key":"{{k}}","name":"{{k}}","purpose":"","parentId":null,"displayOrder":{{50 + i}},"isActive":true,"isSystemMenu":false,"roleAccesses":[],"subMenus":[]}"""))
                    + """,{"id":"00000000-0000-0000-0000-0000000000e3","key":"dashboard","name":"Dashboard","purpose":"","parentId":null,"displayOrder":1,"isActive":true,"isSystemMenu":true,"roleAccesses":[],"subMenus":[]}]""");
            }

            const string a = "/api/v1/achievements/";
            const string badge = $$"""{"id":"{{BadgeId}}","offeringId":"{{OfferingId}}","name":"Helpful","description":null,"criteria":"Help others","emblem":"heart","color":"#ff0000","rule":"ModuleCompletion","moduleId":"b1000000-0000-0000-0000-000000000020","moduleTitle":"Week 1","issuesCertificate":false,"isActive":true,"awarded":1}""";
            if (path == a + "badges" && request.Method == HttpMethod.Get)
                return Json($$"""{"offeringId":"{{OfferingId}}","course":"ENG7 — English · Term 1","badges":[{{badge}}],"modules":[{"id":"b1000000-0000-0000-0000-000000000020","title":"Week 1"}],"canManage":true}""");
            if (path == a + "badges" && request.Method == HttpMethod.Post) return Json(badge, HttpStatusCode.Created);
            if (path == a + $"badges/{BadgeId}/awards" && request.Method == HttpMethod.Get)
                return Json($$"""
                    {"badge":{{badge}},"awards":[{"id":"{{AwardId}}","badgeId":"{{BadgeId}}","userId":"{{StudentId}}","studentName":"Ali Raza","awardedAt":"2026-11-27T09:00:00","awardedBy":"Ms Khan","note":null,"revoked":false,"verificationCode":"{{Code}}"}],
                     "candidates":[{"userId":"{{StudentId}}","studentProfileId":"b1000000-0000-0000-0000-000000000030","name":"Ali Raza","registrationNumber":"R-1"},
                                   {"userId":"b1000000-0000-0000-0000-000000000031","studentProfileId":"b1000000-0000-0000-0000-000000000032","name":"Sara Malik","registrationNumber":"R-2"}]}
                    """);
            if (path == a + $"badges/{BadgeId}/awards" && request.Method == HttpMethod.Post) return Json("1");
            if (path == a + "my/badges") return Json($"[{MyBadge}]");
            if (path == a + $"awards/{AwardId}/certificate")
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new ByteArrayContent("%PDF-fake"u8.ToArray())
                    {
                        Headers = { ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/pdf"), ContentDisposition = new System.Net.Http.Headers.ContentDispositionHeaderValue("attachment") { FileName = "certificate.pdf" } }
                    }
                };
            if (path == a + $"portfolios/{PortfolioId}" && request.Method == HttpMethod.Get) return Json(Portfolio);
            if (path == a + "my/addable") return Json($$"""{"work":[{{Work}}],"badges":[{{MyBadge}}]}""");
            if (path == a + $"portfolios/{PortfolioId}/entries") return Json("\"b1000000-0000-0000-0000-000000000013\"", HttpStatusCode.Created);
            if (path == a + $"verify/{Code}")
                return Json("""{"valid":true,"revoked":null,"studentName":"Ali Raza","badgeName":"Finished English","description":null,"criteria":"Finish every module","emblem":"trophy","color":"#ffaa00","course":"ENG7 — English","school":"Hillside School","awardedAt":"2026-11-27T09:00:00","hasCertificate":true}""");
            if (path.StartsWith(a + "verify/", StringComparison.Ordinal)) return Json("""{"message":"Not found."}""", HttpStatusCode.NotFound);
            if (path == a + $"shared/{Code}") return Json(Portfolio.Replace("\"mine\":true", "\"mine\":false"));

            return path.Contains("menu", StringComparison.OrdinalIgnoreCase) || path.Contains("notification", StringComparison.OrdinalIgnoreCase)
                || path.Contains("offering", StringComparison.OrdinalIgnoreCase) || path.Contains("course", StringComparison.OrdinalIgnoreCase)
                ? Json("[]")
                : Json("{}");
        }

        private static HttpResponseMessage Json(string json, HttpStatusCode status = HttpStatusCode.OK)
            => new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
    }
}
