using System.Net;
using System.Net.Http.Headers;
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

/// <summary>The course catalogue (students browse, enrol and join with a code) and teachers' join codes, against a fake API.</summary>
public class CourseCatalogWebIntegrationTests : IClassFixture<WebApplicationFactory<WebEntryPointMarker>>
{
    private const string Open = "c9000000-0000-0000-0000-000000000001";
    private const string Full = "c9000000-0000-0000-0000-000000000002";
    private readonly WebApplicationFactory<WebEntryPointMarker> _baseFactory;

    public CourseCatalogWebIntegrationTests(WebApplicationFactory<WebEntryPointMarker> factory) => _baseFactory = factory;

    [Fact]
    public async Task Students_BrowseEnrolAndJoinWithACode()
    {
        var api = new FakeApi("Student");
        using var client = await SignedInClientAsync(api);
        var page = await client.GetStringAsync("/Portal/CourseCatalog?search=robo");
        Assert.Contains($"data-catalog-course=\"{Open}\"", page);
        Assert.Contains("3 of 20 places left", page);
        Assert.Contains("Needs: SCI-1", WebUtility.HtmlDecode(page));
        Assert.Contains("data-enrolled", page);
        Assert.Contains("Join the waiting list", page);
        Assert.Contains("search=robo", api.Gets.Single(g => g.StartsWith("/api/v1/enrollment/catalog")) + api.Queries.Single());

        var enrol = await client.PostAsync("/Portal/CatalogEnroll", Form(Token(page), ("courseOfferingId", Full), ("search", "robo")));
        Assert.Equal("/Portal/CourseCatalog?search=robo", enrol.Headers.Location!.ToString());
        Assert.Contains(Full, api.Body("POST", "/api/v1/enrollment"));

        var join = await client.PostAsync("/Portal/JoinCourse", Form(Token(page), ("code", "abc-2345")));
        Assert.Equal(HttpStatusCode.Redirect, join.StatusCode);
        Assert.Contains("abc-2345", api.Body("POST", "/api/v1/enrollment/join"));
        var after = await client.GetStringAsync("/Portal/CourseCatalog");
        Assert.Contains("You joined ROB-1 — Robotics.", WebUtility.HtmlDecode(after));
    }

    [Fact]
    public async Task Teachers_TurnJoinCodesOnAndOff_StudentsOnlyForTheCatalogue()
    {
        var api = new FakeApi("Faculty");
        using var client = await SignedInClientAsync(api);
        Assert.Equal(HttpStatusCode.Redirect, (await client.GetAsync("/Portal/CourseCatalog")).StatusCode);
        var login = await client.GetStringAsync("/Portal/AtRisk");
        var on = await client.PostAsync("/Portal/SetJoinCode", Form(Token(login), ("offeringId", Open), ("on", "true"), ("returnUrl", $"/Portal/Enrollments?offeringId={Open}")));
        Assert.Equal($"/Portal/Enrollments?offeringId={Open}#join-code", on.Headers.Location!.ToString());
        Assert.Contains($"POST /api/v1/courses/{Open}/join-code", api.Writes);
        await client.PostAsync("/Portal/SetJoinCode", Form(Token(login), ("offeringId", Open), ("on", "false"), ("returnUrl", "https://evil.example/")));
        Assert.Contains($"DELETE /api/v1/courses/{Open}/join-code", api.Writes);
    }

    private static string Token(string html)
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
            ["__RequestVerificationToken"] = Token(page), ["username"] = "tester", ["password"] = "Password#123"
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

        public IEnumerable<string> Writes => _writes.Select(w => $"{w.Method} {w.Path}");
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


        public List<string> Gets { get; } = [];
        public List<string> Queries { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var path = request.RequestUri!.AbsolutePath;
            var body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(ct);
            if (request.Method != HttpMethod.Get && path != "/api/v1/auth/login") _writes.Add((request.Method.Method, path, body));
            if (request.Method == HttpMethod.Get) { Gets.Add(path); if (path == "/api/v1/enrollment/catalog") Queries.Add(request.RequestUri.Query); }

            if (path == "/api/v1/auth/login")
                return Json(JsonSerializer.Serialize(new
                {
                    accessToken = Jwt(), refreshToken = "r", accessTokenExpiry = DateTime.UtcNow.AddMinutes(15), role, userId = Guid.NewGuid(),
                    username = "tester", mustChangePassword = false, mfaEnabled = false, ssoEnabled = false, sessionRiskLevel = "low"
                }));
            if (path == "/api/v1/sidebar-menu/my-visible")
            {
                var keys = role == "Student" ? new[] { "course_catalog" } : new[] { "at_risk", "enrollments" };
                return Json("[" + string.Join(",", keys.Select((k, i) => $$"""{"id":"00000000-0000-0000-0000-0000000000a{{i}}","key":"{{k}}","name":"{{k}}","purpose":"","parentId":null,"displayOrder":{{50 + i}},"isActive":true,"isSystemMenu":false,"roleAccesses":[],"subMenus":[]}"""))
                    + """,{"id":"00000000-0000-0000-0000-0000000000e3","key":"dashboard","name":"Dashboard","purpose":"","parentId":null,"displayOrder":1,"isActive":true,"isSystemMenu":true,"roleAccesses":[],"subMenus":[]}]""");
            }
            if (path == "/api/v1/enrollment/catalog")
                return Json($$"""
                    [{"offeringId":"{{Open}}","courseCode":"ROB-1","courseTitle":"Robotics","creditHours":1,"department":"Science","term":"Term 4","termStart":"2026-10-01T00:00:00Z","termEnd":"2026-12-20T00:00:00Z",
                      "teacher":"Ms Teacher","places":20,"seatsLeft":3,"prerequisites":["SCI-1"],"myStatus":"Active"},
                     {"offeringId":"{{Full}}","courseCode":"ART-2","courseTitle":"Drawing","creditHours":1,"department":"Arts","term":"Term 4","termStart":"2026-10-01T00:00:00Z","termEnd":"2026-12-20T00:00:00Z",
                      "teacher":null,"places":10,"seatsLeft":0,"prerequisites":[]}]
                    """);
            if (path == "/api/v1/enrollment/join") return Json($$"""{"offeringId":"{{Open}}","course":"ROB-1 — Robotics","status":"Active"}""");
            if (path == "/api/v1/enrollment" && request.Method == HttpMethod.Post) return Json("{}");
            if (path == $"/api/v1/courses/{Open}/join-code") return Json(request.Method == HttpMethod.Post ? """{"joinCode":"ABC2345"}""" : "{}");
            if (path == "/api/v1/at-risk/overview") return Json("""{"courses":[],"students":[]}""");

            return path.Contains("menu", StringComparison.OrdinalIgnoreCase) || path.Contains("notification", StringComparison.OrdinalIgnoreCase)
                || path.Contains("offering", StringComparison.OrdinalIgnoreCase) || path.Contains("course", StringComparison.OrdinalIgnoreCase)
                ? Json("[]")
                : Json("{}");
        }

        private static HttpResponseMessage Json(string json, HttpStatusCode status = HttpStatusCode.OK)
            => new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
    }
}
