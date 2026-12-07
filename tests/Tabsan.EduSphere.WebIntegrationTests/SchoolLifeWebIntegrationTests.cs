using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Tabsan.EduSphere.Application.Auth;
using Tabsan.EduSphere.Application.Facilities;
using Tabsan.EduSphere.Application.Lms;
using Tabsan.EduSphere.Application.Messaging;
using Tabsan.EduSphere.Application.SchoolReports;
using Tabsan.EduSphere.Application.Sports;
using Tabsan.EduSphere.Web;

namespace Tabsan.EduSphere.WebIntegrationTests;

/// <summary>
/// Plan M19.10–M19.14 against a fake API: booking a room on the day's chart, sending to a group from a template, a team's page and
/// choosing a sport, the notebook and its panel, and making sign-in cards and signing in with one.
/// </summary>
public class SchoolLifeWebIntegrationTests : IClassFixture<WebApplicationFactory<WebEntryPointMarker>>
{
    private static readonly Guid Room = Guid.NewGuid(), Booking = Guid.NewGuid(), Group = Guid.NewGuid(), Template = Guid.NewGuid(), Person = Guid.NewGuid(), Team = Guid.NewGuid(), Match = Guid.NewGuid(), Student = Guid.NewGuid(),
        Round = Guid.NewGuid(), Cricket = Guid.NewGuid(), Chess = Guid.NewGuid(), Note = Guid.NewGuid(), Course = Guid.NewGuid(), Campus = Guid.NewGuid();
    private const string Code = "ABCD-EFGH-JKMN";
    private readonly WebApplicationFactory<WebEntryPointMarker> _baseFactory;

    public SchoolLifeWebIntegrationTests(WebApplicationFactory<WebEntryPointMarker> factory) => _baseFactory = factory;

    private static async Task<string> PageAsync(HttpClient client, string url) => WebUtility.HtmlDecode(await client.GetStringAsync(url));

    [Fact]
    public async Task ATeacher_SeesLessonsAndBookings_AndBooksEveryWeek()
    {
        var api = new FakeApi("Faculty");
        using var client = await SignedInClientAsync(api);
        var page = await PageAsync(client, "/Portal/RoomBookings?date=2026-12-07");
        Assert.Contains("08:00–08:40 English · Ms Khan (Lesson)", page);
        Assert.Contains("15:00–16:00 <Chess> club · Mr Iqbal (Waiting for approval)", page);
        Assert.DoesNotContain("What can be booked", page); // admins
        Assert.Contains("Nothing is free for the whole of that time.", await PageAsync(client, "/Portal/RoomBookings?date=2026-12-07&from=08:00&to=09:00&free=true"));
        var done = await client.PostAsync("/Portal/BookRoom", Form(page, ("resourceId", Room.ToString()), ("date", "2026-12-07"), ("start", "12:00"), ("end", "13:30"), ("purpose", "Parents"), ("repeatUntil", "2026-12-21"), ("skipTaken", "true"), ("kind", "Room")));
        Assert.StartsWith("/Portal/RoomBookings?date=2026-12-07", done.Headers.Location!.ToString());
        Assert.Equal(new BookResourceRequest(Room, new(2026, 12, 7), new(12, 0), new(13, 30), 1, "Parents", new(2026, 12, 21), true), api.Sent<BookResourceRequest>("POST", "/api/v1/facilities/bookings"));
        Assert.Contains("2 weeks booked, 1 left out because it was taken.", await PageAsync(client, "/Portal/RoomBookings?tab=mine"));
        await client.PostAsync("/Portal/CancelRoomBooking", Form(page, ("id", Booking.ToString()), ("following", "true")));
        Assert.True(api.Sent<CancelResourceBookingRequest>("POST", $"/api/v1/facilities/bookings/{Booking}/cancel").Following);
    }

    [Fact]
    public async Task AMessage_GoesToAGroup_FromATemplate_AlsoByEmail()
    {
        var api = new FakeApi("Faculty");
        using var client = await SignedInClientAsync(api);
        var page = await PageAsync(client, "/Portal/NewMessage");
        Assert.Contains("Parents of Class 9", page);
        Assert.Contains("data-subject=\"Homework of {student}\"", page);
        Assert.Matches("id=\"message-sms\"[^>]*disabled", page); // not set up
        await client.PostAsync("/Portal/SendMessage", Form(page, ("groupIds", Group.ToString()), ("subject", "Hello {name}"), ("body", "Text"), ("email", "true")));
        var sent = api.Sent<StartConversationRequest>("POST", "/api/v1/messages/conversations");
        Assert.Equal((Group, true, false, 0), (sent.GroupIds!.Single(), sent.Email, sent.Sms, sent.RecipientIds.Count));
        var tools = await PageAsync(client, "/Portal/MessageTools?template=" + Template);
        Assert.Contains("Change template", tools);
        await client.PostAsync("/Portal/SaveMessageGroup", Form(tools, ("name", "Class 9"), ("kind", "Level"), ("who", "Parents"), ("level", $"{Course}|9")));
        var group = api.Sent<SaveMessageGroupRequest>("POST", "/api/v1/messages/groups");
        Assert.Equal((Course, 9, "Level"), (group.ProgramId, group.Level, group.Kind));
    }

    // ── The server's licence ──

    [Fact]
    public async Task WithoutAValidLicence_TheSignInPageAndEveryPageSaySo_UntilThereIsOne()
    {
        var api = new FakeApi("SuperAdmin") { License = new("Missing", true, "This school's server has no EduSphere licence. The school needs to get one.") };
        using var client = await SignedInClientAsync(api);
        var page = await PageAsync(client, "/Portal/SchoolReports");
        Assert.Contains("data-license-notice=\"Missing\"", page);
        Assert.Contains("nothing can be saved", page);
        Assert.Contains("Upload a licence", page); // a SuperAdmin
        api.License = new("Expired", false, "The EduSphere licence of this school has expired. The school needs to renew it.");
        using var visitor = Client(api, out _);
        var signIn = await PageAsync(visitor, "/Login");
        Assert.Contains("Licence expired", signIn);
        Assert.DoesNotContain("nothing can be saved", signIn); // not enforced here
        api.License = new("Active", false, null);
        Assert.DoesNotContain("data-license-notice", await PageAsync(visitor, "/Login"));
        api.License = null; // the API does not answer that
        Assert.DoesNotContain("data-license-notice", await PageAsync(visitor, "/Login"));
    }

    // ── Plan M20.1: school reports ──

    [Fact]
    public async Task ATeacher_WritesReports_AndHandsTheCourseIn()
    {
        var api = new FakeApi("Faculty");
        using var client = await SignedInClientAsync(api);
        Assert.Contains("1 still to finish", await PageAsync(client, "/Portal/SchoolReports"));
        var board = await PageAsync(client, $"/Portal/ReportRound/{Round}");
        Assert.DoesNotContain("Publish to families", board);
        Assert.DoesNotContain("data-report-students", board);
        var page = await PageAsync(client, $"/Portal/ReportCourse/{Round}?offeringId={Course}");
        Assert.Contains("Midterm 40/50", page);
        Assert.Contains("What <b>was</b> written", page);
        Assert.DoesNotContain("data-decide", page);
        var done = await client.PostAsync("/Portal/WriteReportCourse", new FormUrlEncodedContent([.. Pairs(page), new("id", Round.ToString()), new("offeringId", Course.ToString()),
            new("studentIds", Student.ToString()), new("comments", ""), new("efforts", ""), new("behaviours", ""), new("studentIds", Person.ToString()), new("comments", "Good"), new("efforts", "Excellent"), new("behaviours", "Good"), new("handIn", "true")]));
        Assert.Contains("ReportCourse", done.Headers.Location!.ToString());
        var sent = api.Sent<WriteSubjectReportsRequest>("PUT", $"/api/v1/school-reports/{Round}/courses/{Course}");
        Assert.True(sent.HandIn);
        // An empty row in front does not move the second student's words.
        Assert.Equal([new(Student, null, null, null), new(Person, "Good", "Excellent", "Good")], sent.Students!);
        var phrase = await client.PostAsync("/Portal/SaveReportPhrase", Form(page, ("text", "{name} reads a lot.")));
        Assert.Contains("{name} asks", await phrase.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task AnAdmin_SetsUpChecksPublishesAndCorrects_AndAStudentReads()
    {
        var api = new FakeApi("Admin");
        using var client = await SignedInClientAsync(api);
        var page = await PageAsync(client, "/Portal/SchoolReports");
        await client.PostAsync("/Portal/SaveReportRound", Form(page, ("campusId", Campus.ToString()), ("institutionType", "1"), ("levelFrom", "8"), ("levelTo", "9"), ("name", "Mid-year"), ("periodFrom", "2026-08-01"), ("periodTo", "2026-12-01"),
            ("dueAt", "2026-12-10T06:00:00Z"), ("resultTypes", "Midterm"), ("asksRatings", "true")));
        var made = api.Sent<SaveReportRoundRequest>("POST", "/api/v1/school-reports");
        Assert.Equal((Campus, 8, 9, new DateOnly(2026, 8, 1), new DateTime(2026, 12, 10, 6, 0, 0, DateTimeKind.Utc), true, false), (made.CampusId!.Value, made.LevelFrom, made.LevelTo, made.PeriodFrom, made.DueAt, made.AsksRatings, made.ShowsAttendance));
        var board = await PageAsync(client, $"/Portal/ReportRound/{Round}?class={Campus}|9");
        Assert.Contains("Publish to families", board);
        Assert.Contains("Talk <first>", board);
        Assert.DoesNotContain("Talk <first>", await client.GetStringAsync($"/Portal/ReportRound/{Round}?class={Campus}|9")); // encoded
        await client.PostAsync("/Portal/SetReportClassTeacher", Form(board, ("id", Round.ToString()), ("class", $"{Campus}|9"), ("teacherUserId", Person.ToString())));
        Assert.Equal(new SetClassTeacherRequest(Campus, 9, Person), api.Sent<SetClassTeacherRequest>("PUT", $"/api/v1/school-reports/{Round}/class-teacher"));
        await client.PostAsync("/Portal/DecideReportCourse", Form(board, ("id", Round.ToString()), ("offeringId", Course.ToString()), ("approve", "false"), ("note", "More")));
        Assert.Equal(new DecideReportCourseRequest(false, "More"), api.Sent<DecideReportCourseRequest>("POST", $"/api/v1/school-reports/{Round}/courses/{Course}/decide"));
        await client.PostAsync("/Portal/PublishReports", Form(board, ("id", Round.ToString()), ("tell", "true")));
        Assert.Equal(new PublishReportsRequest(true, false), api.Sent<PublishReportsRequest>("POST", $"/api/v1/school-reports/{Round}/publish"));
        var one = await PageAsync(client, $"/Portal/StudentReport/{Round}?studentProfileId={Student}");
        Assert.Contains("Correct this report", one);
        await client.PostAsync("/Portal/CorrectReport", Form(one, ("id", Round.ToString()), ("studentProfileId", Student.ToString()), ("offeringIds", Course.ToString()), ("comments", "Better"), ("efforts", "Good"), ("behaviours", "Good"), ("generalComment", "Well done"), ("tell", "true")));
        Assert.Equal(("Well done", "Better", true), (api.Sent<CorrectReportRequest>("PUT", $"/api/v1/school-reports/{Round}/students/{Student}") is var c ? (c.GeneralComment, c.Subjects![0].Comment, c.Tell) : default));

        var family = new FakeApi("Student");
        using var student = await SignedInClientAsync(family);
        Assert.Contains("Read the report", await PageAsync(student, "/Portal/SchoolReports"));
        var read = await PageAsync(student, $"/Portal/StudentReport/{Round}?studentProfileId={Student}");
        Assert.Contains("A good <i>half-year</i>.", read);
        Assert.Contains("Needs improvement", read);
        Assert.DoesNotContain("data-correct-report", read);
        var file = await student.GetAsync($"/Portal/DownloadReport/{Round}?studentProfileId={Student}");
        Assert.Equal(("application/pdf", "report.pdf"), (file.Content.Headers.ContentType!.MediaType, file.Content.Headers.ContentDisposition!.FileName));
    }

    private static IEnumerable<KeyValuePair<string, string>> Pairs(string page)
        => [new("__RequestVerificationToken", Regex.Match(page, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value)];

    [Fact]
    public async Task AStudent_ChoosesASport_AndSaysTheyAreComing()
    {
        var api = new FakeApi("Student");
        using var client = await SignedInClientAsync(api);
        var page = await PageAsync(client, "/Portal/Sports");
        Assert.Contains("Choose up to 2, best first, until", page);
        Assert.Contains("Are you coming?", page);
        await client.PostAsync("/Portal/ChooseSports", Form(page, ("id", Round.ToString()), ("optionIds", Chess.ToString()), ("optionIds", "")));
        Assert.Equal([Chess], api.Sent<ChooseSportsRequest>("POST", $"/api/v1/sports/choices/{Round}/choose").OptionIds!);
        var team = await PageAsync(client, $"/Portal/SportsTeam/{Team}");
        Assert.Contains("White kit", team);
        Assert.DoesNotContain("data-fixture-form", team); // the coach's
        await client.PostAsync("/Portal/ReplyFixture", Form(team, ("id", Team.ToString()), ("fixtureId", Match.ToString()), ("coming", "false"), ("note", "Ill")));
        Assert.Equal(new FixtureReplyRequest(null, false, "Ill"), api.Sent<FixtureReplyRequest>("POST", $"/api/v1/sports/fixtures/{Match}/reply"));
        Assert.Equal("/Portal/Sports", (await client.GetAsync("/Portal/SportChoice")).Headers.Location!.ToString()); // admins
    }

    [Fact]
    public async Task AnAdmin_MakesAChoiceOfSports_WithUtcTimes()
    {
        var api = new FakeApi("Admin");
        using var client = await SignedInClientAsync(api);
        var page = await PageAsync(client, "/Portal/SportChoice");
        await client.PostAsync("/Portal/SaveSportChoice", Form(page, ("campusId", Campus.ToString()), ("name", "Winter"), ("levelFrom", "8"), ("levelTo", "10"), ("choicesEach", "2"), ("closesAt", "2026-12-20T18:00:00Z"),
            ("optionIds", ""), ("optionNames", "Cricket"), ("optionPlaces", "15"), ("optionDetails", "Ground"), ("optionIds", ""), ("optionNames", "Running"), ("optionPlaces", ""), ("optionDetails", "")));
        var sent = api.Sent<SaveSportRoundRequest>("POST", "/api/v1/sports/choices");
        Assert.Equal(new DateTime(2026, 12, 20, 18, 0, 0, DateTimeKind.Utc), sent.ClosesAt);
        Assert.Equal([("Cricket", 15), ("Running", null)], sent.Options!.Select(o => (o.Name!, o.Places)));
        var board = await PageAsync(client, $"/Portal/SportChoice/{Round}");
        Assert.Contains("1. Chess, 2. Cricket", board);
        await client.PostAsync("/Portal/GiveSport", Form(board, ("id", Round.ToString()), ("studentProfileId", Student.ToString()), ("optionId", Cricket.ToString())));
        Assert.Equal(Cricket, api.Sent<GiveSportRequest>("PUT", $"/api/v1/sports/choices/{Round}/students/{Student}").OptionId);
    }

    [Fact]
    public async Task TheNotebook_IsAPanelOnCoursePages_AndKeepsWhatWasTyped()
    {
        var api = new FakeApi("Student");
        using var client = await SignedInClientAsync(api);
        var course = await PageAsync(client, $"/Portal/CourseLms?offeringId={Course}");
        Assert.Contains("data-notebook-open", course);
        Assert.Contains($"data-offering=\"{Course}\"", course);
        Assert.DoesNotContain("data-notebook-open", await PageAsync(client, "/Portal/Sports"));
        var path = $"/Portal/CourseLms?offeringId={Course}";
        var pane = await PageAsync(client, $"/Portal/NotebookPane?offeringId={Course}&pagePath={Uri.EscapeDataString(path)}&pageTitle=Geometry");
        Assert.DoesNotContain("<html", pane);
        Assert.Contains("On this page", pane);
        var page = await PageAsync(client, "/Portal/Notebook");
        Assert.Contains("<b>a²</b> + b²", page); // decoded here; encoded on the page
        Assert.DoesNotContain("<b>a²", await client.GetStringAsync("/Portal/Notebook"));
        var saved = await client.PostAsync("/Portal/SaveNote", Form(page, ("body", "New"), ("courseOfferingId", Course.ToString()), ("pagePath", path), ("pageTitle", "Geometry"), ("pane", "true")));
        Assert.Contains("data-note-form", await saved.Content.ReadAsStringAsync());
        Assert.Equal(path, api.Sent<SaveNoteRequest>("POST", "/api/v1/notebook").PagePath);
        api.Refuse = "Write something first.";
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsync("/Portal/SaveNote", Form(page, ("body", " "), ("pane", "true")))).StatusCode);
    }

    [Fact]
    public async Task Cards_ArePrintedOnce_NeverKept_AndOneSignsInAStudent()
    {
        var api = new FakeApi("Faculty");
        using var client = await SignedInClientAsync(api);
        var page = await PageAsync(client, $"/Portal/SignInCards/{Course}");
        Assert.Contains("It is closed: the cards do not work.", page);
        Assert.DoesNotContain("name=\"anyTime\"", page); // admins
        var printed = await client.PostAsync("/Portal/MakeSignInCards", Form(page, ("id", Course.ToString()), ("days", "120")));
        Assert.True(printed.Headers.CacheControl!.NoStore);
        var cards = await printed.Content.ReadAsStringAsync();
        Assert.Contains(Code, cards);
        Assert.Contains("viewBox=\"0 0 ", cards);
        Assert.Contains("M4 4h1v1h-1z", cards); // the first corner, inside the white border
        await client.PostAsync("/Portal/OpenCardSignIn", Form(page, ("id", Course.ToString()), ("minutes", "10")));
        Assert.Equal(10, api.Sent<OpenCardSignInRequest>("POST", $"/api/v1/sign-in-cards/{Course}/open").Minutes);

        // A student's device: opening the address signs nobody in; the button does.
        using var tablet = Client(new FakeApi("Student"), out var other);
        var card = await tablet.GetStringAsync("/Login/Card");
        Assert.Contains("href=\"/Login/Card\"", await tablet.GetStringAsync("/Login"));
        Assert.Empty(other.Writes);
        other.Refuse = "Cards work during lessons only. Ask your teacher to open signing in with cards.";
        var refused = await tablet.PostAsync("/Login/Card", Form(card, ("code", Code)));
        Assert.Contains(other.Refuse, await refused.Content.ReadAsStringAsync());
        other.Refuse = null;
        var signedIn = await tablet.PostAsync("/Login/Card", Form(card, ("code", Code)));
        Assert.Equal(HttpStatusCode.Redirect, signedIn.StatusCode);
        Assert.StartsWith("/Portal", signedIn.Headers.Location!.ToString());
        Assert.Contains(Code, other.Body("POST", "/api/v1/auth/card"));
        Assert.Contains("My Notebook", await PageAsync(tablet, "/Portal/Notebook"));
    }

    private static string TokenOf(string html) => Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;

    private static FormUrlEncodedContent Form(string page, params (string Key, string Value)[] fields)
        => new(new[] { new KeyValuePair<string, string>("__RequestVerificationToken", TokenOf(page)) }.Concat(fields.Select(f => new KeyValuePair<string, string>(f.Key, f.Value))));

    private HttpClient Client(FakeApi api, out FakeApi same)
    {
        same = api;
        return _baseFactory.WithWebHostBuilder(b =>
        {
            b.UseEnvironment("Testing");
            b.UseSetting("EduApi:BaseUrl", FakeApi.Base);
            b.ConfigureTestServices(s => s.Replace(ServiceDescriptor.Singleton<IHttpClientFactory>(new FakeHttpClientFactory(api))));
        }).CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true, BaseAddress = new Uri("https://localhost") });
    }

    private async Task<HttpClient> SignedInClientAsync(FakeApi api)
    {
        var client = Client(api, out _);
        var login = await client.PostAsync("/Login", Form(await client.GetStringAsync("/Login"), ("username", "tester"), ("password", "Password#123")));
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
        private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);
        public List<(string Method, string Path, string Body)> Writes { get; } = [];
        public string? Refuse { get; set; }
        public Tabsan.EduSphere.Application.Interfaces.LicenseNotice? License { get; set; }
        public string Body(string method, string path) => Writes.Last(w => w.Method == method && w.Path == path).Body;
        public T Sent<T>(string method, string path) => JsonSerializer.Deserialize<T>(Body(method, path), Web)!;

        private string Jwt()
        {
            static string B64(string s) => Convert.ToBase64String(Encoding.UTF8.GetBytes(s)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
            return $"{B64("{\"alg\":\"none\"}")}.{B64(JsonSerializer.Serialize(new Dictionary<string, object>
            {
                ["sub"] = Guid.NewGuid().ToString(), ["unique_name"] = "tester", ["role"] = role, ["exp"] = DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeSeconds()
            }))}.sig";
        }

        private static object Menu(string key, int order) => new { id = Guid.NewGuid(), key, name = key, purpose = "", displayOrder = order, isActive = true, isSystemMenu = false, roleAccesses = Array.Empty<object>(), subMenus = Array.Empty<object>() };
        private object Session() => new { accessToken = Jwt(), refreshToken = "r", accessTokenExpiry = DateTime.UtcNow.AddMinutes(15), role, userId = Guid.NewGuid(), username = "tester", mustChangePassword = false, mfaEnabled = false, ssoEnabled = false, sessionRiskLevel = "low" };

        private static readonly FixtureDto Fixture = new(Match, Team, "U15", "Cricket", "Match", "City School", true, DateTime.UtcNow.AddDays(2), DateTime.UtcNow.AddDays(2).AddHours(3), "Ground", "White kit", true, "Planned", null, null, null, null, null,
            null, null, null, [new(Student, "tester", null, null)]);
        private static readonly TeamSummaryDto Summary = new(Team, "U15", "Cricket", "Winter", Campus, "Gulberg", "Mr Siddiqui", 1, true, true, false, 1, 0, 0, Fixture);
        private static readonly SportRoundDto Board = new(new(Round, "Winter", "Gulberg", 8, 10, 2, DateTime.UtcNow.AddDays(3), "Open", true, 1, 1, 1), Campus, null, [new(Cricket, "Cricket", null, 15, 0, 0, null), new(Chess, "Chess", null, 8, 1, 0, null)],
            [new(Student, "Ali Raza", "Class 9", ["Chess", "Cricket"], null, null)]);
        private static ResourceBookingDto Booked(int day) => new(Booking, Room, "Room 1", "Room", new(2026, 12, day), new(12, 0), new(13, 30), 1, "Parents", "Booked", "tester", true, null, true, true);
        private static readonly ReportRoundDto Reports = new(Round, "Mid-year", Campus, "Gulberg", "Class 8–9", new(2026, 8, 1), new(2026, 12, 1), DateTime.UtcNow.AddDays(5), "Writing", null, 1, 1, 0, 1, 0, 1);
        private static readonly ReportCourseDto Taught = new(Course, "Maths", "M9", "Class 9", "Gulberg", Person, "Mr Siddiqui", 2, 1, "HandedIn", null, null, true);
        private static readonly ReportContent Report = new("tester", "R-1", "Class 9", "Matric", "Gulberg", "Model School", "Mid-year", new(2026, 8, 1), new(2026, 12, 1), null,
            [new(Course, "Maths", "M9", "Mr Siddiqui", [new("Midterm", 40, 50)], 80, "A", "NeedsImprovement", "Good", "Works <well>.", [])], 80, "A", null, "A good <i>half-year</i>.", "The head");
        private ReportBoardDto ReportBoard => new(Reports, 1, 8, 9, [], true, true, true, null, role == "Admin", [Taught], [new(Campus, 9, "Class 9", null, null, 1, 0, false)],
            role == "Admin" ? [new(Student, "Ali Raza", "R-1", Campus, 9, "Class 9", 1, 0, false, true, "Talk <first>", null, null, null)] : [], [new(Person, "Mr Siddiqui")], ["Midterm"]);
        private static readonly NotebookDto Notebook = new([new(Note, Course, "Maths", "Pythagoras", "<b>a²</b> + b²", "Geometry", $"/Portal/CourseLms?offeringId={Course}", false, DateTime.UtcNow)], [new(Course, "Maths", 1)], 1);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var path = request.RequestUri!.AbsolutePath;
            var get = request.Method == HttpMethod.Get;
            if (!get && path != "/api/v1/auth/login") Writes.Add((request.Method.Method, path, request.Content is null ? "" : await request.Content.ReadAsStringAsync(ct)));
            if (!get && Refuse is not null) return Json(new { message = Refuse }, path.Contains("auth") ? HttpStatusCode.Unauthorized : HttpStatusCode.BadRequest);
            return path switch
            {
                "/api/v1/auth/login" or "/api/v1/auth/card" => Json(Session()),
                "/api/v1/license/notice" => License is null ? new HttpResponseMessage(HttpStatusCode.NotFound) : Json(License),
                "/api/v1/sidebar-menu/my-visible" => Json(new[] { "dashboard", "room_bookings", "messages", "sports", "notebook", "sign_in_cards", "school_reports", "course_content", "lms" }.Select(Menu)),
                "/api/v1/facilities/day" => Json(new FacilityDayDto(new(2026, 12, 7), [new(new(Room, "Room", "Room 1", null, 1, 35, false, true, Campus, "Gulberg", Guid.NewGuid(), false),
                    [new("Lesson", new(8, 0), new(8, 40), "English", "Ms Khan", 1, false, null, false), new("Booking", new(15, 0), new(16, 0), "<Chess> club", "Mr Iqbal", 1, true, Guid.NewGuid(), false)])], false)),
                "/api/v1/facilities/bookings/mine" => Json(new[] { Booked(7) }),
                "/api/v1/facilities/bookings" => Json(new BookedDto([Booked(7), Booked(21)], [new(2026, 12, 14)]), HttpStatusCode.Created),
                "/api/v1/messages/tools" => Json(new MessageToolsDto([new(Template, "Missing", "Homework of {student}", "Dear {name}", false, true)], [new(Group, "Parents of Class 9", "Course", "Parents", Course, null, null, "Maths", false, true, 12, [])], true, false, false)),
                "/api/v1/messages/groups/options" => Json(new MessageGroupOptionsDto([new(Course, "Maths")], [])),
                "/api/v1/messages/contacts" => Json(new[] { new MessageContactDto(Person, "Nadia Raza", "Parent", "Ali Raza", "Maths") }),
                "/api/v1/school-reports" when get => Json(new ReportRoundsDto([Reports], role == "Admin", true, [new(Campus, "Gulberg", null)], ["Midterm"])),
                "/api/v1/school-reports/mine" => Json(new[] { new MyReportDto(Round, Student, "tester", "Mid-year", "Class 9", DateTime.UtcNow, null, 80, "A", true) }),
                "/api/v1/school-reports/phrases" => Json(new[] { new ReportPhraseDto(Note, "{name} asks good questions.") }),
                _ when path.EndsWith("/pdf") => new(HttpStatusCode.OK) { Content = new ByteArrayContent("%PDF"u8.ToArray()) },
                _ when path == $"/api/v1/school-reports/{Round}/courses/{Course}" => Json(new SubjectReportsDto(Round, "Mid-year", "Writing", DateTime.UtcNow.AddDays(5), true, Taught, role == "Faculty", role == "Admin",
                    [new(Student, "Ali Raza", "R-1", [new("Midterm", 40, 50)], 80, "A", 95, null, null, null, "What <b>was</b> written")], [])),
                _ when path == $"/api/v1/school-reports/{Round}/students/{Student}" => Json(new StudentReportDto(Round, Student, true, role == "Admin", false, null, DateTime.UtcNow, null, null, Report)),
                _ when path.StartsWith("/api/v1/school-reports") => Json(ReportBoard),
                "/api/v1/messages/conversations" when !get => Json(new StartConversationResult([Guid.NewGuid()], 12, 0)),
                "/api/v1/sports" => Json(new SportsOverviewDto([Summary], [Fixture], [], role == "Admin", [new(Campus, "Gulberg")], [], true)),
                "/api/v1/sports/choices/mine" => Json(new[] { new MySportRoundDto(Round, Student, "tester", "Winter", null, 2, DateTime.UtcNow.AddDays(3), true, false, [new(Cricket, "Cricket", null, 15), new(Chess, "Chess", null, 8)], [], null, null) }),
                "/api/v1/sports/choices" when get => Json(new[] { Board.Round }),
                _ when path.StartsWith("/api/v1/sports/choices") => Json(Board),
                _ when path.StartsWith("/api/v1/sports") => Json(new TeamDto(Summary, null, null, null, null, role == "Faculty", true, [], [Fixture], [])),
                "/api/v1/notebook" when get => Json(Notebook),
                _ when path.StartsWith("/api/v1/notebook") => Json(Notebook.Notes[0]),
                "/api/v1/sign-in-cards" => Json(Array.Empty<object>()),
                _ when path.StartsWith("/api/v1/sign-in-cards") && !get && !path.EndsWith("/open") => Json(new MadeCardsDto("Maths", [new(Student, "Ali Raza", "R-1", Code, DateTime.UtcNow.AddDays(120), true)], 0), HttpStatusCode.Created),
                _ when path.StartsWith("/api/v1/sign-in-cards") => Json(new CardCourseDetailDto(new(Course, "Maths", 1, 0, null), [new(Student, "Ali Raza", "R-1", false, false, null, null, false)], role == "Admin")),
                _ => Json(path.Contains("menu") || path.Contains("notification") || path.Contains("offering") || path.Contains("course") ? Array.Empty<object>() : new object())
            };
        }

        private static HttpResponseMessage Json(object body, HttpStatusCode status = HttpStatusCode.OK)
            => new(status) { Content = new StringContent(JsonSerializer.Serialize(body, Web), Encoding.UTF8, "application/json") };
    }
}
