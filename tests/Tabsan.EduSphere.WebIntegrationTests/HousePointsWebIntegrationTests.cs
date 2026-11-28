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

/// <summary>House points page: the board, giving points to a class's students, setting up houses, and a student's own house.</summary>
public class HousePointsWebIntegrationTests : IClassFixture<WebApplicationFactory<WebEntryPointMarker>>
{
    private const string Red = "a7000000-0000-0000-0000-000000000001";
    private const string Blue = "a7000000-0000-0000-0000-000000000002";
    private const string Offering = "a7000000-0000-0000-0000-000000000003";
    private const string Ali = "a7000000-0000-0000-0000-000000000004";
    private const string Award = "a7000000-0000-0000-0000-000000000005";
    private readonly WebApplicationFactory<WebEntryPointMarker> _baseFactory;

    public HousePointsWebIntegrationTests(WebApplicationFactory<WebEntryPointMarker> factory) => _baseFactory = factory;

    [Fact]
    public async Task Admins_GivePoints_AndSetUpHouses()
    {
        var api = new FakeApi("Admin");
        using var client = await SignedInClientAsync(api);
        var page = await client.GetStringAsync($"/Portal/HousePoints?offeringId={Offering}");
        Assert.Contains("data-house=\"Red\"", page);
        Assert.Contains("background-color: #DC2626", page);
        Assert.Contains($"value=\"{Ali}\"", page); // the class roster to tick
        Assert.Contains("data-manage-houses", page);
        Assert.Contains("Sort the 3 students without a house evenly", page);
        Assert.Contains("Ali &lt;Khan&gt;", page);

        await client.PostAsync("/Portal/AwardHousePoints", Form(Token(page), ("offeringId", Offering), ("studentProfileIds", Ali), ("houseId", ""), ("points", "5"), ("reason", "Kindness")));
        using (var doc = JsonDocument.Parse(api.Body("POST", "/api/v1/house-points/awards")))
        {
            Assert.Equal(Ali, doc.RootElement.GetProperty("studentProfileIds")[0].GetString());
            Assert.Equal((5, "Kindness"), (doc.RootElement.GetProperty("points").GetInt32(), doc.RootElement.GetProperty("reason").GetString()));
        }
        Assert.Contains("Points given (1).", WebUtility.HtmlDecode(await client.GetStringAsync("/Portal/HousePoints")));
        await client.PostAsync("/Portal/AssignHouse", Form(Token(page), ("houseId", Red), ("registrationNumbers", "R-1, R-2\nR-3")));
        Assert.Equal(3, JsonDocument.Parse(api.Body("POST", "/api/v1/house-points/members")).RootElement.GetProperty("registrationNumbers").GetArrayLength());
        await client.PostAsync("/Portal/SortHouses", Form(Token(page)));
        Assert.Contains("POST /api/v1/house-points/sort", api.Writes);
        await client.PostAsync("/Portal/RemoveHousePoints", Form(Token(page), ("awardId", Award)));
        Assert.Contains($"DELETE /api/v1/house-points/awards/{Award}", api.Writes);
        await client.PostAsync("/Portal/SaveHouse", Form(Token(page), ("name", "Green"), ("colour", "#16A34A"), ("isActive", "true")));
        Assert.Contains("Green", api.Body("POST", "/api/v1/house-points/houses"));
    }

    [Fact]
    public async Task ASchoolWithoutHouses_ShowsTheSetUp()
    {
        using var client = await SignedInClientAsync(new FakeApi("Admin") { NoHouses = true });
        var page = await client.GetStringAsync("/Portal/HousePoints");
        Assert.Contains("data-no-houses", page);
        Assert.Contains("data-new-house", page);
    }

    [Fact]
    public async Task Students_SeeTheirHouse()
    {
        using var client = await SignedInClientAsync(new FakeApi("Student"));
        var page = await client.GetStringAsync("/Portal/HousePoints");
        Assert.Contains("data-my-house", page);
        Assert.Contains("You are in Red", page);
        Assert.DoesNotContain("data-award-form", page);
        Assert.DoesNotContain("data-manage-houses", page);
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
        public bool NoHouses { get; init; }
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
                return Json("""[{"id":"00000000-0000-0000-0000-0000000000a1","key":"house_points","name":"house_points","purpose":"","parentId":null,"displayOrder":50,"isActive":true,"isSystemMenu":false,"roleAccesses":[],"subMenus":[]},{"id":"00000000-0000-0000-0000-0000000000e3","key":"dashboard","name":"Dashboard","purpose":"","parentId":null,"displayOrder":1,"isActive":true,"isSystemMenu":true,"roleAccesses":[],"subMenus":[]}]""");
            var staff = role != "Student";
            if (path == "/api/v1/house-points" && NoHouses) return Json("""{"houses":[],"recent":[],"canAward":true,"canManage":true,"unassigned":0}""");
            if (path == "/api/v1/house-points")
                return Json($$"""
                    {"houses":[{"id":"{{Red}}","name":"Red","colour":"#DC2626","motto":"Courage","isActive":true,"members":10,"points":120},
                               {"id":"{{Blue}}","name":"Blue","colour":"#2563EB","isActive":true,"members":9,"points":90}],
                     "recent":[{"id":"{{Award}}","houseId":"{{Red}}","house":"Red","colour":"#DC2626","studentProfileId":"{{Ali}}","student":"Ali <Khan>","points":5,"reason":"Kindness","awardedBy":"Ms Khan","awardedAt":"2026-11-27T09:00:00Z","canRemove":{{(staff ? "true" : "false")}}}],
                     "canAward":{{(staff ? "true" : "false")}},"canManage":{{(staff ? "true" : "false")}},"unassigned":3}
                    """);
            if (path == "/api/v1/house-points/mine")
                return Json($$"""[{"studentProfileId":"{{Ali}}","student":"Ali","houseId":"{{Red}}","house":"Red","colour":"#DC2626","housePoints":120,"myPoints":15,"rank":1,"recent":[]}]""");
            if (path == "/api/v1/course/offerings/my") return Json($$"""[{"id":"{{Offering}}","courseTitle":"English","courseCode":"ENG-7","semesterName":"Term 4"}]""");
            if (path == $"/api/v1/enrollment/roster/{Offering}") return Json($$"""[{"id":"{{Guid.NewGuid()}}","studentProfileId":"{{Ali}}","studentName":"Ali Khan","registrationNumber":"R-1"}]""");
            if (path == "/api/v1/house-points/awards") return Json("""{"awarded":1,"skipped":[]}""", HttpStatusCode.Created);
            if (path == "/api/v1/house-points/members") return Json("""{"awarded":3,"skipped":[]}""");
            if (path == "/api/v1/house-points/sort") return Json("3");
            if (path.StartsWith("/api/v1/house-points/", StringComparison.Ordinal) && request.Method != HttpMethod.Get) return Json("true");

            return path.Contains("menu", StringComparison.OrdinalIgnoreCase) || path.Contains("notification", StringComparison.OrdinalIgnoreCase)
                || path.Contains("offering", StringComparison.OrdinalIgnoreCase) || path.Contains("course", StringComparison.OrdinalIgnoreCase)
                ? Json("[]")
                : Json("{}");
        }

        private static HttpResponseMessage Json(string json, HttpStatusCode status = HttpStatusCode.OK)
            => new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
    }
}
