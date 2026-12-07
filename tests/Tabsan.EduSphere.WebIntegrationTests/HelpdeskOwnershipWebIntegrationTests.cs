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
/// The portal knows who is signed in (found 2026-11-30: its request user had no id, so "your ticket" and "your reply" were
/// never yours): a teacher sees Resolve only on a ticket assigned to them (as the API allows), and the person who opened a
/// resolved ticket sees Reopen.
/// </summary>
public class HelpdeskOwnershipWebIntegrationTests : IClassFixture<WebApplicationFactory<WebEntryPointMarker>>
{
    private const string TicketId = "c1000000-0000-0000-0000-0000000000c1";
    private readonly WebApplicationFactory<WebEntryPointMarker> _baseFactory;

    public HelpdeskOwnershipWebIntegrationTests(WebApplicationFactory<WebEntryPointMarker> factory) => _baseFactory = factory;

    [Fact]
    public async Task Resolve_ForTheAssignedTeacherOnly_Reopen_ForTheSubmitter()
    {
        var me = Guid.NewGuid();
        var someoneElse = Guid.NewGuid();

        var assigned = await PageAsync(new FakeApi("Faculty", me) { AssignedTo = me });
        Assert.Contains("action=\"/Portal/HelpdeskResolve\"", assigned);

        var notAssigned = await PageAsync(new FakeApi("Faculty", me) { AssignedTo = someoneElse });
        Assert.DoesNotContain("action=\"/Portal/HelpdeskResolve\"", notAssigned);

        var mine = await PageAsync(new FakeApi("Student", me) { Submitter = me, Resolved = true });
        Assert.Contains("action=\"/Portal/HelpdeskReopen\"", mine);
        var theirs = await PageAsync(new FakeApi("Student", me) { Submitter = someoneElse, Resolved = true });
        Assert.DoesNotContain("action=\"/Portal/HelpdeskReopen\"", theirs);
    }

    private async Task<string> PageAsync(FakeApi api)
    {
        var factory = _baseFactory.WithWebHostBuilder(b =>
        {
            b.UseEnvironment("Testing");
            b.UseSetting("EduApi:BaseUrl", FakeApi.Base);
            b.ConfigureTestServices(s => s.Replace(ServiceDescriptor.Singleton<IHttpClientFactory>(new FakeHttpClientFactory(api))));
        });
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true, BaseAddress = new Uri("https://localhost") });
        var login = await client.GetStringAsync("/Login");
        var token = Regex.Match(login, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"").Groups[1].Value;
        var signIn = await client.PostAsync("/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token, ["username"] = "tester", ["password"] = "Password#123"
        }));
        Assert.Equal(HttpStatusCode.Redirect, signIn.StatusCode);
        var page = await client.GetAsync($"/Portal/HelpdeskDetail/{TicketId}");
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        return await page.Content.ReadAsStringAsync();
    }

    private sealed class FakeHttpClientFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false) { BaseAddress = new Uri(FakeApi.Base + "/") };
    }

    private sealed class FakeApi(string role, Guid userId) : HttpMessageHandler
    {
        public const string Base = "https://api.test";
        public Guid AssignedTo { get; init; }
        public Guid Submitter { get; init; } = Guid.NewGuid();
        public bool Resolved { get; init; }

        private string Jwt()
        {
            static string B64(string s) => Convert.ToBase64String(Encoding.UTF8.GetBytes(s)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
            var payload = JsonSerializer.Serialize(new Dictionary<string, object>
            {
                ["sub"] = userId.ToString(), ["unique_name"] = "tester", ["role"] = role, ["exp"] = DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeSeconds()
            });
            return $"{B64("{\"alg\":\"none\"}")}.{B64(payload)}.sig";
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var path = request.RequestUri!.AbsolutePath;
            if (path == "/api/v1/auth/login")
                return Json(JsonSerializer.Serialize(new
                {
                    accessToken = Jwt(), refreshToken = "r", accessTokenExpiry = DateTime.UtcNow.AddMinutes(15), role, userId,
                    username = "tester", mustChangePassword = false, mfaEnabled = false, ssoEnabled = false, sessionRiskLevel = "low"
                }));
            if (path == "/api/v1/sidebar-menu/my-visible")
                return Json("""[{"id":"00000000-0000-0000-0000-0000000000a1","key":"helpdesk","name":"Helpdesk","purpose":"","parentId":null,"displayOrder":5,"isActive":true,"isSystemMenu":false,"roleAccesses":[],"subMenus":[]},{"id":"00000000-0000-0000-0000-0000000000e3","key":"dashboard","name":"Dashboard","purpose":"","parentId":null,"displayOrder":1,"isActive":true,"isSystemMenu":true,"roleAccesses":[],"subMenus":[]}]""");
            if (path == $"/api/v1/helpdesk/tickets/{TicketId}")
                return Json(JsonSerializer.Serialize(new
                {
                    id = Guid.Parse(TicketId), subject = "Projector broken", body = "Room 9's projector does not start.", category = 0, status = Resolved ? 2 : 1,
                    submitterId = Submitter, submitterName = "Someone", assignedToId = AssignedTo == Guid.Empty ? (Guid?)null : AssignedTo, assigneeName = "A teacher",
                    departmentId = (Guid?)null, createdAt = DateTime.UtcNow.AddDays(-1), resolvedAt = Resolved ? DateTime.UtcNow : (DateTime?)null,
                    reopenWindowDays = 7, canReopen = Resolved, messages = Array.Empty<object>()
                }));
            return Json("[]");
        }

        private static Task<HttpResponseMessage> Json(string json, HttpStatusCode status = HttpStatusCode.OK)
            => Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") });
    }
}
