using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Tabsan.EduSphere.Application.Classes;
using Tabsan.EduSphere.Web;

namespace Tabsan.EduSphere.WebIntegrationTests;

/// <summary>
/// Plan M19.9 against a fake API: an admin's plan and board, moving a student (the board comes back, or the API's reason),
/// saving classes and teachers, enrolling a published class, the class lists, and the students' and teachers' request page.
/// </summary>
public class ClassBuilderWebIntegrationTests : IClassFixture<WebApplicationFactory<WebEntryPointMarker>>
{
    private static readonly Guid Plan = Guid.NewGuid(), A = Guid.NewGuid(), B = Guid.NewGuid(), Ali = Guid.NewGuid(), Zoya = Guid.NewGuid(), Program = Guid.NewGuid(),
        Department = Guid.NewGuid(), Request = Guid.NewGuid(), Offering = Guid.NewGuid(), Teacher = Guid.NewGuid();
    private readonly WebApplicationFactory<WebEntryPointMarker> _baseFactory;

    public ClassBuilderWebIntegrationTests(WebApplicationFactory<WebEntryPointMarker> factory) => _baseFactory = factory;

    private static ClassPlanBoardDto Board(bool published)
    {
        ClassPlanStudentDto ali = new(Ali, "Ali Raza", "R-1", 90, false, "Boys", true, 1, 0), zoya = new(Zoya, "Zoya Khan", "R-2", 80, true, null, false, 0, 0);
        return new ClassPlanBoardDto(new ClassPlanSummaryDto(Plan, "Class 10 for 2027", "Class 1 to 10", "Gulberg", "Class 9", "Class 10", published ? "Published" : "Draft", 2, 2, published ? 0 : 1, 1,
                false, null, null), Department, 30, 3, 100,
            [new(A, "10A", Teacher, "Mr Siddiqui", 90, 0, [new("Boys", 1)], [ali]), new(B, "10B", null, null, null, 0, [], published ? [zoya] : [])], published ? [] : [zoya],
            [new(Request, Ali, "Ali Raza", null, "Sara", "Together", "Parent", "Mrs Raza", "=cmd()", false, false, null)],
            [new("Apart", true, "Ali Raza", "Zoya Khan", null)], [new(Teacher, "Mr Siddiqui")], 1, 0, 1, 0);
    }

    [Fact]
    public async Task Admin_CreatesAPlan_AndMovesAStudentOnTheBoard()
    {
        var api = new FakeApi("Admin");
        using var client = await SignedInClientAsync(api);
        var list = WebUtility.HtmlDecode(await client.GetStringAsync("/Portal/ClassBuilder"));
        Assert.Contains($"value=\"{Program}|9\"", list);
        var created = await client.PostAsync("/Portal/CreateClassPlan", Form(list, ("level", $"{Program}|9"), ("moveUp", "true"), ("name", "Class 10 for 2027"), ("classes", "10A, 10B,"), ("maxSize", "30"), ("friendsEach", "3")));
        Assert.Equal($"/Portal/ClassBuilder/{Plan}", created.Headers.Location!.ToString());
        var sent = api.Sent<CreateClassPlanRequest>("POST", "/api/v1/class-plans");
        Assert.Equal((Program, 9, true), (sent.ProgramId, sent.Level, sent.MoveUp));
        Assert.Equal(["10A", "10B"], sent.Classes!);

        var page = WebUtility.HtmlDecode(await client.GetStringAsync($"/Portal/ClassBuilder/{Plan}"));
        Assert.Contains("Ali Raza and Zoya Khan must not be in the same class.", page);
        Assert.Contains("Since the plan was made, 1 students joined Class 9 and 0 left it.", page);
        Assert.Contains("Which student is “Sara”?", page);
        Assert.Contains($"data-student=\"{Zoya}\" data-class=\"\" data-locked=\"false\" draggable=\"true\"", page);

        var moved = await client.PostAsync("/Portal/PlaceClassStudent", Form(page, ("id", Plan.ToString()), ("studentProfileId", Zoya.ToString()), ("classId", B.ToString())));
        var board = await moved.Content.ReadAsStringAsync();
        Assert.Contains("class-board", board);
        Assert.DoesNotContain("<html", board);
        Assert.Equal(B, api.Sent<PlaceStudentRequest>("PUT", $"/api/v1/class-plans/{Plan}/students/{Zoya}/class").ClassId);
        api.Refuse = "The classes are published. Reopen the plan to change it.";
        var refused = await client.PostAsync("/Portal/PlaceClassStudent", Form(page, ("id", Plan.ToString()), ("studentProfileId", Zoya.ToString())));
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.Contains(api.Refuse, await refused.Content.ReadAsStringAsync());
        api.Refuse = null;

        await client.PostAsync("/Portal/SaveClassPlan", Form(page, ("id", Plan.ToString()), ("name", "Class 10"), ("maxSize", "25"), ("friendsEach", "2"),
            ("classIds", A.ToString()), ("classNames", "10 Blue"), ("teacherIds", ""), ("classIds", B.ToString()), ("classNames", "10 Green"), ("teacherIds", Teacher.ToString()),
            ("classIds", ""), ("classNames", ""), ("teacherIds", "")));
        var saved = api.Sent<SaveClassPlanRequest>("PUT", $"/api/v1/class-plans/{Plan}");
        Assert.Equal([(A, "10 Blue", null), (B, "10 Green", Teacher)], saved.Classes!.Where(c => !string.IsNullOrEmpty(c.Name)).Select(c => (c.Id!.Value, c.Name!, c.TeacherUserId)));
    }

    [Fact]
    public async Task Admin_EnrolsAPublishedClass_AndDownloadsTheLists()
    {
        var api = new FakeApi("Admin") { Published = true };
        using var client = await SignedInClientAsync(api);
        var page = WebUtility.HtmlDecode(await client.GetStringAsync($"/Portal/ClassBuilder/{Plan}"));
        Assert.Contains("MTH10", page);
        Assert.DoesNotContain("draggable=\"true\"", page);
        Assert.DoesNotContain("data-publish-classes", page);
        var enrolled = await client.PostAsync("/Portal/EnrolPlannedClass", Form(page, ("id", Plan.ToString()), ("classId", A.ToString()), ("offeringIds", Offering.ToString()), ("ignoreClashes", "true")));
        var body = api.Body("POST", "/api/v1/enrollment/bulk");
        Assert.True(body.Contains(Ali.ToString()) && body.Contains(Offering.ToString()) && !body.Contains(Zoya.ToString()), body);
        Assert.Matches("(?i)\"overrideClash\":true", body);
        Assert.Contains("1 enrolled, 0 waitlisted, 0 already enrolled, 0 skipped.", WebUtility.HtmlDecode(await client.GetStringAsync(enrolled.Headers.Location!.ToString())));

        var csv = await client.GetStringAsync($"/Portal/ExportClassPlan/{Plan}");
        Assert.Contains("10A,Mr Siddiqui,Ali Raza,R-1,90,No,Boys", csv);
        Assert.Contains("10B,,Zoya Khan,R-2,80,Yes,", csv);
    }

    [Fact]
    public async Task Students_NameFriends_AndTeachersAskAboutTheirStudents()
    {
        var api = new FakeApi("Student");
        using (var client = await SignedInClientAsync(api))
        {
            var page = WebUtility.HtmlDecode(await client.GetStringAsync("/Portal/ClassRequests"));
            Assert.Contains("You can name up to 3 friends until", page);
            Assert.Contains("Omar Malik", page);
            await client.PostAsync("/Portal/AddClassRequest", Form(page, ("id", Plan.ToString()), ("studentProfileId", Ali.ToString()), ("otherName", "Zoya Khan")));
            var sent = api.Sent<AddClassRequestRequest>("POST", $"/api/v1/class-plans/{Plan}/requests");
            Assert.Equal(("Zoya Khan", "Together", Ali), (sent.OtherName, sent.Kind, sent.StudentProfileId));
            Assert.Equal(HttpStatusCode.Redirect, (await client.GetAsync("/Portal/ClassBuilder")).StatusCode);
        }
        var teacher = new FakeApi("Faculty");
        using (var client = await SignedInClientAsync(teacher))
        {
            var page = WebUtility.HtmlDecode(await client.GetStringAsync("/Portal/ClassRequests"));
            Assert.Contains("data-teacher-request", page);
            await client.PostAsync("/Portal/AddClassRequest", Form(page, ("id", Plan.ToString()), ("studentProfileId", Ali.ToString()), ("otherStudentProfileId", Zoya.ToString()), ("kind", "Apart"), ("must", "true")));
            var sent = teacher.Sent<AddClassRequestRequest>("POST", $"/api/v1/class-plans/{Plan}/requests");
            Assert.Equal((Zoya, "Apart", true), (sent.OtherStudentProfileId, sent.Kind, sent.Must));
        }
    }

    private static string TokenOf(string html) => Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;

    private static FormUrlEncodedContent Form(string page, params (string Key, string Value)[] fields)
        => new(new[] { new KeyValuePair<string, string>("__RequestVerificationToken", TokenOf(page)) }.Concat(fields.Select(f => new KeyValuePair<string, string>(f.Key, f.Value))));

    private async Task<HttpClient> SignedInClientAsync(FakeApi api)
    {
        var factory = _baseFactory.WithWebHostBuilder(b =>
        {
            b.UseEnvironment("Testing");
            b.UseSetting("EduApi:BaseUrl", FakeApi.Base);
            b.ConfigureTestServices(s => s.Replace(ServiceDescriptor.Singleton<IHttpClientFactory>(new FakeHttpClientFactory(api))));
        });
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true, BaseAddress = new Uri("https://localhost") });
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
        private readonly List<(string Method, string Path, string Body)> _writes = [];
        public bool Published { get; init; }
        public string? Refuse { get; set; }
        public string Body(string method, string path) => _writes.Last(w => w.Method == method && w.Path == path).Body;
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

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var path = request.RequestUri!.AbsolutePath;
            var get = request.Method == HttpMethod.Get;
            if (!get && path != "/api/v1/auth/login") _writes.Add((request.Method.Method, path, request.Content is null ? "" : await request.Content.ReadAsStringAsync(ct)));
            if (path.StartsWith("/api/v1/class-plans") && !get && Refuse is not null) return Json(new { message = Refuse }, HttpStatusCode.Conflict);
            return path switch
            {
                "/api/v1/auth/login" => Json(new { accessToken = Jwt(), refreshToken = "r", accessTokenExpiry = DateTime.UtcNow.AddMinutes(15), role, userId = Guid.NewGuid(), username = "tester", mustChangePassword = false, mfaEnabled = false, ssoEnabled = false, sessionRiskLevel = "low" }),
                "/api/v1/sidebar-menu/my-visible" => Json(new[] { Menu("dashboard", 1), Menu(role == "Admin" ? "class_builder" : "class_requests", 2) }),
                "/api/v1/class-plans" when get => Json(new[] { Board(Published).Plan }),
                "/api/v1/class-plans/levels" => Json(new[] { new ClassPlanLevelDto(Program, "Class 1 to 10", "Gulberg", 9, "Class 9", "Class 10", 2) }),
                "/api/v1/class-plans/family" => Json(new[] { new FamilyClassPlanDto(Plan, Ali, "Ali Raza", "Class 10 for 2027", "Class 10", true, new DateTime(2026, 12, 16), 3, 0, [new(Guid.NewGuid(), "Omar Malik", "Together", null)], null, null) }),
                "/api/v1/class-plans/teaching" => Json(new[] { new TeacherClassPlanDto(Plan, "Class 10 for 2027", "Class 9", "Class 10", "Draft", [new(Ali, "Ali Raza", null), new(Zoya, "Zoya Khan", null)], []) }),
                _ when path.EndsWith("/requests") => Json(true, HttpStatusCode.Created),
                _ when path.StartsWith("/api/v1/class-plans") => Json(Board(Published), request.Method == HttpMethod.Post ? HttpStatusCode.Created : HttpStatusCode.OK),
                "/api/v1/enrollment/workspace" => Json(new { departmentId = Department, departmentName = "Gulberg", institutionType = 1, students = Array.Empty<object>(), enrollments = Array.Empty<object>(),
                    offerings = new[] { new { id = Offering, courseCode = "MTH10", courseTitle = "Mathematics", semesterId = Guid.NewGuid(), semesterName = "Class 10", semesterClosed = false, isOpen = true, maxEnrollment = 40, facultyName = "Mr Siddiqui", enrolledCount = 0, waitlistCount = 0 } } }),
                "/api/v1/enrollment/bulk" => Json(new { enrolled = 1, waitlisted = 0, alreadyEnrolled = 0, skipped = 0, results = Array.Empty<object>() }),
                _ => Json(path.Contains("menu") || path.Contains("notification") || path.Contains("offering") || path.Contains("course") ? Array.Empty<object>() : new object())
            };
        }

        private static HttpResponseMessage Json(object body, HttpStatusCode status = HttpStatusCode.OK)
            => new(status) { Content = new StringContent(JsonSerializer.Serialize(body, Web), Encoding.UTF8, "application/json") };
    }
}
