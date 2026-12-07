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

/// <summary>Absence explanations page: the families' explanations, filtering, and accepting or not.</summary>
public class AbsencesWebIntegrationTests : IClassFixture<WebApplicationFactory<WebEntryPointMarker>>
{
    private const string Explained = "a8000000-0000-0000-0000-000000000001";
    private const string Unexplained = "a8000000-0000-0000-0000-000000000002";
    private readonly WebApplicationFactory<WebEntryPointMarker> _baseFactory;

    public AbsencesWebIntegrationTests(WebApplicationFactory<WebEntryPointMarker> factory) => _baseFactory = factory;

    [Fact]
    public async Task Staff_SeeExplanations_AndAcceptOrRefuseThem()
    {
        var api = new FakeApi();
        using var client = await SignedInClientAsync(api);
        var page = WebUtility.HtmlDecode(await client.GetStringAsync("/Portal/Absences"));
        Assert.Contains($"data-absence=\"{Explained}\"", page);
        Assert.Contains("Medical appointment", page);
        Assert.Contains("Dentist <9am>", page);
        Assert.Contains("Absent from 2 class(es)", page);
        Assert.Contains("Explained — waiting for you", page);
        Assert.Contains("No parent is linked, so nobody was told.", page);
        // "Accept" is offered only once the family has explained.
        Assert.Equal(1, Regex.Matches(page, "name=\"accept\" value=\"true\"").Count);

        await client.PostAsync("/Portal/ReviewAbsence", Form(Token(page), ("id", Explained), ("accept", "true"), ("note", "Get well soon"), ("status", "Explained")));
        using (var doc = JsonDocument.Parse(api.Body("POST", $"/api/v1/absences/{Explained}/review")))
        {
            Assert.True(doc.RootElement.GetProperty("accept").GetBoolean());
            Assert.Equal("Get well soon", doc.RootElement.GetProperty("note").GetString());
        }
        Assert.Contains("the day's absences now count as excused", WebUtility.HtmlDecode(await client.GetStringAsync("/Portal/Absences?status=Explained")));
        Assert.Equal("?status=Explained", api.LastQuery);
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

    private sealed class FakeApi : HttpMessageHandler
    {
        public const string Base = "https://api.test";
        private readonly List<(string Method, string Path, string Body)> _writes = new();
        public string? LastQuery { get; private set; }
        public string Body(string method, string path) => _writes.Last(w => w.Method == method && w.Path == path).Body;

        private static string Jwt()
        {
            static string B64(string s) => Convert.ToBase64String(Encoding.UTF8.GetBytes(s)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
            var payload = JsonSerializer.Serialize(new Dictionary<string, object>
            {
                ["sub"] = Guid.NewGuid().ToString(), ["unique_name"] = "tester", ["role"] = "Admin", ["exp"] = DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeSeconds()
            });
            return $"{B64("{\"alg\":\"none\"}")}.{B64(payload)}.sig";
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var path = request.RequestUri!.AbsolutePath;
            var body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(ct);
            if (request.Method != HttpMethod.Get && path != "/api/v1/auth/login") _writes.Add((request.Method.Method, path, body));

            if (path == "/api/v1/auth/login")
                return Json(JsonSerializer.Serialize(new
                {
                    accessToken = Jwt(), refreshToken = "r", accessTokenExpiry = DateTime.UtcNow.AddMinutes(15), role = "Admin", userId = Guid.NewGuid(),
                    username = "tester", mustChangePassword = false, mfaEnabled = false, ssoEnabled = false, sessionRiskLevel = "low"
                }));
            if (path == "/api/v1/sidebar-menu/my-visible")
                return Json("""[{"id":"00000000-0000-0000-0000-0000000000a1","key":"absences","name":"Absence Explanations","purpose":"","parentId":null,"displayOrder":50,"isActive":true,"isSystemMenu":false,"roleAccesses":[],"subMenus":[]},{"id":"00000000-0000-0000-0000-0000000000e3","key":"dashboard","name":"Dashboard","purpose":"","parentId":null,"displayOrder":1,"isActive":true,"isSystemMenu":true,"roleAccesses":[],"subMenus":[]}]""");
            if (path == "/api/v1/absences" && request.Method == HttpMethod.Get)
            {
                LastQuery = request.RequestUri.Query;
                return Json($$"""
                    [{"id":"{{Explained}}","studentProfileId":"{{Guid.NewGuid()}}","student":"Ibrahim Iqbal","registrationNumber":"TMS-JT-04-02","date":"2026-12-01T00:00:00","wasAbsent":true,
                      "absentCount":2,"lateCount":0,"courses":"Islamiyat, English","status":"Explained","reason":"MedicalAppointment","note":"Dentist <9am>",
                      "explainedBy":"Demo Parent","explainedAt":"2026-12-01T19:01:00Z","parentsTold":1,"canExplain":false,"canReview":true},
                     {"id":"{{Unexplained}}","studentProfileId":"{{Guid.NewGuid()}}","student":"Ali Khan","registrationNumber":"R-1","date":"2026-12-01T00:00:00","wasAbsent":false,
                      "absentCount":0,"lateCount":1,"courses":"Maths","status":"Unexplained","parentsTold":0,"canExplain":false,"canReview":true}]
                    """);
            }
            if (path.StartsWith("/api/v1/absences/", StringComparison.Ordinal) && path.EndsWith("/review", StringComparison.Ordinal))
                return Json($$"""{"id":"{{Explained}}","status":"Accepted"}""");

            return path.Contains("menu", StringComparison.OrdinalIgnoreCase) || path.Contains("notification", StringComparison.OrdinalIgnoreCase)
                ? Json("[]")
                : Json("{}");
        }

        private static HttpResponseMessage Json(string json, HttpStatusCode status = HttpStatusCode.OK)
            => new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
    }
}
