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

/// <summary>Bookings pages (teachers offer times and see who booked; students book office hours), against a fake API.</summary>
public class BookingsWebIntegrationTests : IClassFixture<WebApplicationFactory<WebEntryPointMarker>>
{
    private const string Offering = "b9000000-0000-0000-0000-000000000001";
    private const string Schedule = "b9000000-0000-0000-0000-0000000000a1";
    private const string FreeSlot = "b9000000-0000-0000-0000-0000000000b1";
    private const string TakenSlot = "b9000000-0000-0000-0000-0000000000b2";
    private const string Booking = "b9000000-0000-0000-0000-0000000000c1";
    private const string Ali = "b9000000-0000-0000-0000-0000000000d1";
    private readonly WebApplicationFactory<WebEntryPointMarker> _baseFactory;

    public BookingsWebIntegrationTests(WebApplicationFactory<WebEntryPointMarker> factory) => _baseFactory = factory;

    [Fact]
    public async Task Teachers_OfferTimes_AndSeeWhoBooked()
    {
        var api = new FakeApi("Faculty");
        using var client = await SignedInClientAsync(api);
        var page = await client.GetStringAsync($"/Portal/Bookings?offeringId={Offering}");
        Assert.Contains($"data-schedule=\"{Schedule}\"", page);
        Assert.Contains("1 of 2 booked", page);
        Assert.Contains("data-new-schedule", page);
        Assert.Contains("community.js", page);

        var made = await client.PostAsync("/Portal/SaveBookingSchedule", Form(Token(page), ("offeringId", Offering), ("title", "Interviews"), ("audience", "Families"),
            ("location", "Room 12"), ("closesAt", "2026-12-02T10:00:00Z"), ("isOpen", "true")));
        Assert.Equal($"/Portal/BookingSchedule/{Schedule}", made.Headers.Location!.ToString());
        using (var doc = JsonDocument.Parse(api.Body("POST", "/api/v1/bookings/schedules")))
        {
            Assert.Equal(("Families", "Room 12"), (doc.RootElement.GetProperty("audience").GetString(), doc.RootElement.GetProperty("location").GetString()));
            Assert.Equal(new DateTime(2026, 12, 2, 10, 0, 0, DateTimeKind.Utc), doc.RootElement.GetProperty("closesAt").GetDateTime().ToUniversalTime());
        }

        var detail = await client.GetStringAsync($"/Portal/BookingSchedule/{Schedule}");
        Assert.Contains($"data-slot=\"{TakenSlot}\" data-free=\"false\"", detail);
        Assert.Contains("Ali &lt;Khan&gt;", detail); // encoded
        Assert.Contains("About reading", detail);
        Assert.Contains("data-add-slots", detail);
        await client.PostAsync("/Portal/AddBookingSlots", Form(Token(detail), ("id", Schedule), ("from", "2026-12-03T15:00:00Z"), ("until", "2026-12-03T16:00:00Z"),
            ("minutes", "10"), ("gapMinutes", "5")));
        using (var doc = JsonDocument.Parse(api.Body("POST", $"/api/v1/bookings/schedules/{Schedule}/slots")))
            Assert.Equal((10, 5), (doc.RootElement.GetProperty("minutes").GetInt32(), doc.RootElement.GetProperty("gapMinutes").GetInt32()));
        Assert.Contains("4 time(s) added.", WebUtility.HtmlDecode(await client.GetStringAsync($"/Portal/BookingSchedule/{Schedule}")));
        await client.PostAsync("/Portal/RemoveBookingSlot", Form(Token(detail), ("id", Schedule), ("slotId", FreeSlot)));
        Assert.Contains($"DELETE /api/v1/bookings/slots/{FreeSlot}", api.Writes);
        await client.PostAsync("/Portal/CancelBooking", Form(Token(detail), ("bookingId", Booking), ("id", Schedule)));
        Assert.Contains($"POST /api/v1/bookings/{Booking}/cancel", api.Writes);
    }

    [Fact]
    public async Task Students_BookAFreeTime()
    {
        var api = new FakeApi("Student");
        using var client = await SignedInClientAsync(api);
        var page = await client.GetStringAsync("/Portal/Bookings");
        Assert.Contains($"data-my-booking=\"{Booking}\"", page);
        Assert.Contains($"data-open-schedule=\"{Schedule}\"", page);
        Assert.Contains("https://meet.example/office", page);

        var detail = await client.GetStringAsync($"/Portal/BookingSchedule/{Schedule}");
        Assert.Contains($"data-book-slot=\"{FreeSlot}\"", detail);
        Assert.DoesNotContain("data-add-slots", detail);
        var booked = await client.PostAsync("/Portal/BookSlot", Form(Token(detail), ("id", Schedule), ("slotId", FreeSlot), ("studentProfileId", Ali)));
        Assert.Equal($"/Portal/BookingSchedule/{Schedule}", booked.Headers.Location!.ToString());
        Assert.Contains(Ali, api.Body("POST", $"/api/v1/bookings/slots/{FreeSlot}/book"));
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
                return Json("""[{"id":"00000000-0000-0000-0000-0000000000a1","key":"bookings","name":"bookings","purpose":"","parentId":null,"displayOrder":50,"isActive":true,"isSystemMenu":false,"roleAccesses":[],"subMenus":[]},{"id":"00000000-0000-0000-0000-0000000000e3","key":"dashboard","name":"Dashboard","purpose":"","parentId":null,"displayOrder":1,"isActive":true,"isSystemMenu":true,"roleAccesses":[],"subMenus":[]}]""");
            if (path == "/api/v1/course/offerings/my") return Json($$"""[{"id":"{{Offering}}","courseTitle":"English","courseCode":"ENG-7","semesterName":"Term 4"}]""");
            const string booking = $$"""{"id":"{{Booking}}","slotId":"{{TakenSlot}}","scheduleId":"{{Schedule}}","studentProfileId":"{{Ali}}","student":"Ali <Khan>","bookedBy":"Mum","note":"About reading","bookedAt":"2026-11-20T09:00:00Z","startsAt":"2026-12-03T15:15:00Z","endsAt":"2026-12-03T15:25:00Z","title":"Interviews","course":"ENG-7 — English","meetingLink":"https://meet.example/office","organiser":"Ms Khan","canCancel":true}""";
            if (path == $"/api/v1/bookings/courses/{Offering}")
                return Json($$"""[{"id":"{{Schedule}}","offeringId":"{{Offering}}","course":"ENG-7 — English","title":"Interviews","audience":"Families","isOpen":true,"slots":2,"booked":1,"firstStart":"2026-12-03T15:00:00Z","lastEnd":"2026-12-03T15:25:00Z"}]""");
            if (path == "/api/v1/bookings/schedules" && request.Method == HttpMethod.Post)
                return Json($$"""{"id":"{{Schedule}}","offeringId":"{{Offering}}","course":"ENG-7 — English","title":"Interviews","audience":"Families","isOpen":true,"organiser":"Ms Khan","canManage":true,"slots":[],"for":[]}""", HttpStatusCode.Created);
            if (path == $"/api/v1/bookings/schedules/{Schedule}" && request.Method == HttpMethod.Get)
            {
                var staff = $$"""
                    {"id":"{{Schedule}}","offeringId":"{{Offering}}","course":"ENG-7 — English","title":"Interviews","audience":"Families","isOpen":true,"organiser":"Ms Khan","canManage":true,
                     "slots":[{"id":"{{FreeSlot}}","startsAt":"2026-12-03T15:00:00Z","endsAt":"2026-12-03T15:10:00Z","free":true,"bookable":true},
                              {"id":"{{TakenSlot}}","startsAt":"2026-12-03T15:15:00Z","endsAt":"2026-12-03T15:25:00Z","free":false,"bookable":false,"booking":BOOKING}],"for":[]}
                    """.Replace("BOOKING", booking);
                var student = $$"""
                    {"id":"{{Schedule}}","offeringId":"{{Offering}}","course":"ENG-7 — English","title":"Office hours","audience":"Students","isOpen":true,"organiser":"Ms Khan","canManage":false,
                     "slots":[{"id":"{{FreeSlot}}","startsAt":"2026-12-03T15:00:00Z","endsAt":"2026-12-03T15:10:00Z","free":true,"bookable":true}],
                     "for":[{"studentProfileId":"{{Ali}}","name":"Ali"}]}
                    """;
                return Json(role == "Faculty" ? staff : student);
            }
            if (path == $"/api/v1/bookings/schedules/{Schedule}/slots") return Json("4");
            if (path == "/api/v1/bookings/open")
                return Json($$"""{"schedules":[{"id":"{{Schedule}}","offeringId":"{{Offering}}","course":"ENG-7 — English","title":"Office hours","audience":"Students","organiser":"Ms Khan","freeSlots":1,"nextFree":"2026-12-03T15:00:00Z","for":[{"studentProfileId":"{{Ali}}","name":"Ali"}]}],"myBookings":[BOOKING]}""".Replace("BOOKING", booking));
            if (path.StartsWith("/api/v1/bookings/", StringComparison.Ordinal) && request.Method != HttpMethod.Get) return Json("true");

            return path.Contains("menu", StringComparison.OrdinalIgnoreCase) || path.Contains("notification", StringComparison.OrdinalIgnoreCase)
                || path.Contains("offering", StringComparison.OrdinalIgnoreCase) || path.Contains("course", StringComparison.OrdinalIgnoreCase)
                ? Json("[]")
                : Json("{}");
        }

        private static HttpResponseMessage Json(string json, HttpStatusCode status = HttpStatusCode.OK)
            => new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
    }
}
