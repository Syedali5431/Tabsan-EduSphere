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

/// <summary>Students at risk and the report builder pages, against a fake API.</summary>
public class InsightsWebIntegrationTests : IClassFixture<WebApplicationFactory<WebEntryPointMarker>>
{
    private const string OfferingId = "a9000000-0000-0000-0000-000000000001";
    private const string Sam = "a9000000-0000-0000-0000-0000000000a1";
    private const string SamUser = "a9000000-0000-0000-0000-0000000000b1";
    private const string Gita = "a9000000-0000-0000-0000-0000000000a2";
    private const string ReportId = "a9000000-0000-0000-0000-0000000000c1";
    private const string SharedId = "a9000000-0000-0000-0000-0000000000c2";
    private readonly WebApplicationFactory<WebEntryPointMarker> _baseFactory;

    public InsightsWebIntegrationTests(WebApplicationFactory<WebEntryPointMarker> factory) => _baseFactory = factory;

    [Fact]
    public async Task AtRisk_OverviewCourseAndFollowUp()
    {
        var api = new FakeApi("Faculty");
        using var client = await SignedInClientAsync(api);

        var overview = await client.GetStringAsync("/Portal/AtRisk");
        Assert.Contains($"data-risk-course=\"{OfferingId}\"", overview);
        Assert.Contains($"href=\"/Portal/AtRiskCourse?offeringId={OfferingId}\"", overview);
        Assert.Contains("data-high>1</span>", overview);
        Assert.Contains("data-risk-explained", overview);
        Assert.Contains("Ann &lt;Lee&gt;", overview); // encoded

        var course = await client.GetStringAsync($"/Portal/AtRiskCourse?offeringId={OfferingId}");
        var text = WebUtility.HtmlDecode(course);
        Assert.Contains($"data-risk-row=\"{Sam}\"", course);
        Assert.DoesNotContain($"data-risk-row=\"{Gita}\"", course); // low risk hidden by default
        Assert.Contains("Attended 40% of classes (4 of 10)", text);
        Assert.Contains("(30 points)", text);
        Assert.Contains($"href=\"/Portal/NewMessage?to={SamUser}\"", course);
        Assert.Contains($"href=\"/Portal/PastoralNote?studentId={Sam}\"", course);
        Assert.Contains("data-acknowledge-form", course);
        var all = await client.GetStringAsync($"/Portal/AtRiskCourse?offeringId={OfferingId}&show=all");
        Assert.Contains($"data-risk-row=\"{Gita}\"", all);

        var ack = await client.PostAsync("/Portal/AcknowledgeRisk", Form(Token(course), ("offeringId", OfferingId), ("studentProfileId", Sam), ("note", "Called home"), ("show", "risk")));
        Assert.Equal(HttpStatusCode.Redirect, ack.StatusCode);
        Assert.Equal($"/Portal/AtRiskCourse?offeringId={OfferingId}&show=risk", ack.Headers.Location!.ToString());
        Assert.Contains("Called home", api.Body("POST", $"/api/v1/at-risk/offerings/{OfferingId}/students/{Sam}/acknowledge"));

        await client.PostAsync("/Portal/RefreshAtRisk", Form(Token(overview)));
        Assert.Contains("POST /api/v1/at-risk/refresh", api.Writes);
    }

    [Fact]
    public async Task SuperAdmins_SeeWhichSchoolEachCourseIsIn()
    {
        using var superAdmin = await SignedInClientAsync(new FakeApi("SuperAdmin"));
        var page = await superAdmin.GetStringAsync("/Portal/AtRisk");
        Assert.Contains("data-risk-school>Model School</td>", page);
        using var teacher = await SignedInClientAsync(new FakeApi("Faculty"));
        Assert.DoesNotContain("data-risk-school", await teacher.GetStringAsync("/Portal/AtRisk"));
    }

    [Fact]
    public async Task Students_CannotOpenThePages()
    {
        using var client = await SignedInClientAsync(new FakeApi("Student"));
        var response = await client.GetAsync("/Portal/AtRisk");
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await client.GetAsync("/Portal/ReportBuilder")).StatusCode);
    }

    [Fact]
    public async Task ReportBuilder_ListBuildPreviewSaveRunAndDownload()
    {
        var api = new FakeApi("Admin");
        using var client = await SignedInClientAsync(api);

        var list = await client.GetStringAsync("/Portal/ReportBuilder");
        Assert.Contains($"data-report=\"{ReportId}\"", list);
        Assert.Contains($"href=\"/Portal/ReportBuilderEdit/{ReportId}\"", list);
        Assert.DoesNotContain($"href=\"/Portal/ReportBuilderEdit/{SharedId}\"", list); // not theirs: run or copy only
        Assert.Contains("data-source=\"at_risk\"", list);

        var builder = await client.GetStringAsync("/Portal/ReportBuilderEdit?source=enrolments");
        Assert.Matches("name=\"columns\" value=\"AttendancePercent\" id=\"col-AttendancePercent\" checked=\"checked\"", builder);
        Assert.Contains("name=\"filters[0].Column\"", builder);
        Assert.Contains("value=\"SuperAdmin\"", builder); // admins may share with super admins
        Assert.Contains("report-builder.js", builder);

        (string, string)[] fields =
        [
            ("source", "enrolments"), ("name", "Low attendance"), ("columns", "Student"), ("columns", "AttendancePercent"),
            ("filters[0].Column", "AttendancePercent"), ("filters[0].Op", "lt"), ("filters[0].Value", "75"),
            ("filters[1].Column", ""), ("filters[1].Op", "eq"), ("filters[1].Value", ""),
            ("sortColumn", "AttendancePercent"), ("groupBy", ""), ("aggregate", "avg"), ("sharedWithRoles", "Faculty"), ("schedule", "Weekly")
        ];
        var preview = await client.PostAsync("/Portal/SaveCustomReport", Form(Token(builder), [.. fields, ("intent", "preview")]));
        var previewHtml = await preview.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, preview.StatusCode);
        Assert.Contains("data-report-table", previewHtml);
        Assert.Contains("Ann &lt;Lee&gt;", previewHtml);
        Assert.Contains("40", previewHtml);
        using (var doc = JsonDocument.Parse(api.Body("POST", "/api/v1/report-builder/run")))
        {
            Assert.Equal(1, doc.RootElement.GetProperty("filters").GetArrayLength()); // the empty filter row is dropped
            Assert.Equal("lt", doc.RootElement.GetProperty("filters")[0].GetProperty("op").GetString());
            Assert.Equal(["Student", "AttendancePercent"], doc.RootElement.GetProperty("columns").EnumerateArray().Select(c => c.GetString()));
        }

        var saved = await client.PostAsync("/Portal/SaveCustomReport", Form(Token(builder), [.. fields, ("intent", "save")]));
        Assert.Equal(HttpStatusCode.Redirect, saved.StatusCode);
        Assert.Equal($"/Portal/ReportBuilderRun/{ReportId}", saved.Headers.Location!.ToString());
        using (var doc = JsonDocument.Parse(api.Body("POST", "/api/v1/report-builder/reports")))
        {
            Assert.Equal(("Weekly", "Faculty"), (doc.RootElement.GetProperty("schedule").GetString(), doc.RootElement.GetProperty("sharedWithRoles")[0].GetString()));
        }

        var download = await client.PostAsync("/Portal/SaveCustomReport", Form(Token(builder), [.. fields, ("intent", "csv")]));
        Assert.Equal("text/csv", download.Content.Headers.ContentType!.MediaType);
        Assert.Contains("POST /api/v1/report-builder/export", api.Writes);

        var run = await client.GetStringAsync($"/Portal/ReportBuilderRun/{ReportId}");
        Assert.Contains("data-report-table", run);
        Assert.Contains("Average Attendance %", WebUtility.HtmlDecode(run)); // grouped heading
        Assert.Contains($"href=\"/Portal/ExportCustomReport/{ReportId}?format=xlsx\"", run);
        var file = await client.GetAsync($"/Portal/ExportCustomReport?id={ReportId}&format=xlsx");
        Assert.Equal("low-attendance.csv", file.Content.Headers.ContentDisposition!.FileName!.Trim('"'));

        var edit = await client.GetStringAsync($"/Portal/ReportBuilderEdit?id={ReportId}");
        Assert.Contains("value=\"Low attendance\"", edit);
        Assert.Matches("<option value=\"lt\" data-type=\"Number\" data-needs-value=\"true\" selected=\"selected\">", edit);
        // A shared report opens as its results.
        var shared = await client.GetAsync($"/Portal/ReportBuilderEdit?id={SharedId}");
        Assert.Equal($"/Portal/ReportBuilderRun/{SharedId}", shared.Headers.Location!.ToString());

        await client.PostAsync("/Portal/DeleteCustomReport", Form(Token(list), ("id", ReportId)));
        Assert.Contains($"DELETE /api/v1/report-builder/reports/{ReportId}", api.Writes);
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

        private const string Report = $$"""
            {"id":"{{ReportId}}","name":"Low attendance","description":null,"source":"enrolments","columns":["Student","AttendancePercent"],
             "filters":[{"column":"AttendancePercent","op":"lt","value":"75"}],"sortColumn":"AttendancePercent","sortDescending":false,"groupBy":null,
             "aggregate":"avg","sharedWithRoles":["Faculty"],"schedule":"Weekly","isOwner":true,"ownerName":"tester"}
            """;
        private const string Shared = $$"""
            {"id":"{{SharedId}}","name":"Everyone's CGPA","source":"students","columns":["Name","Cgpa"],"filters":[],"sortDescending":false,
             "aggregate":"avg","sharedWithRoles":["Admin"],"schedule":"None","isOwner":false,"ownerName":"Head"}
            """;
        private const string Run = """
            {"name":"Low attendance","source":"enrolments","columns":[{"key":"Student","label":"Student","type":"Text"},{"key":"AttendancePercent","label":"Attendance %","type":"Number"}],
             "rows":[["Ann <Lee>",40.0]],"totalRows":1,"shown":1,"truncated":false,"grouped":false,"ranAt":"2026-11-20T09:00:00Z"}
            """;
        private const string Grouped = """
            {"name":"Low attendance","source":"enrolments","columns":[{"key":"Term","label":"Term","type":"Text"},{"key":"Count","label":"Count","type":"Number","aggregate":"count"},
              {"key":"AttendancePercent","label":"Attendance %","type":"Number","aggregate":"avg","of":"Attendance %"}],
             "rows":[["Fall 2026",3,52.5],["Spring 2026",1,70]],"totalRows":4,"shown":2,"truncated":false,"grouped":true,"ranAt":"2026-11-20T09:00:00Z"}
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
                var keys = role == "Student" ? new[] { "assignments" } : new[] { "at_risk", "report_builder" };
                return Json("[" + string.Join(",", keys.Select((k, i) => $$"""{"id":"00000000-0000-0000-0000-0000000000a{{i}}","key":"{{k}}","name":"{{k}}","purpose":"","parentId":null,"displayOrder":{{50 + i}},"isActive":true,"isSystemMenu":false,"roleAccesses":[],"subMenus":[]}"""))
                    + """,{"id":"00000000-0000-0000-0000-0000000000e3","key":"dashboard","name":"Dashboard","purpose":"","parentId":null,"displayOrder":1,"isActive":true,"isSystemMenu":true,"roleAccesses":[],"subMenus":[]}]""");
            }

            if (path == "/api/v1/at-risk/overview")
                return Json($$"""
                    {"courses":[{"offeringId":"{{OfferingId}}","course":"SCI-101 — Science","teacher":"Ms Teacher","enrolled":2,"high":1,"medium":0,"evaluatedAt":"2026-11-20T09:00:00Z","school":"Model School"}],
                     "students":[{"studentProfileId":"{{Sam}}","name":"Ann <Lee>","registrationNumber":"R-1","highCourses":2,"mediumCourses":0,"courses":["SCI-101 — Science","MAT-1 — Maths"]}]}
                    """);
            if (path == $"/api/v1/at-risk/offerings/{OfferingId}" && request.Method == HttpMethod.Get)
                return Json($$"""
                    {"offeringId":"{{OfferingId}}","course":"SCI-101 — Science","evaluatedAt":"2026-11-20T09:00:00Z","high":1,"medium":0,"low":1,
                     "students":[
                       {"studentProfileId":"{{Sam}}","userId":"{{SamUser}}","name":"Sam","registrationNumber":"R-1","score":60,"level":"High",
                        "reasons":[{"key":"attendance","points":30,"text":"Attended {0}% of classes ({1} of {2})","args":["40","4","10"]},
                                   {"key":"missing","points":30,"text":"{0} of {1} assignments due have not been handed in","args":["2","2"]}],
                        "attendancePercent":40,"averageGrade":null,"missingWork":2,"daysInactive":3,"flaggedAt":"2026-11-18T09:00:00Z"},
                       {"studentProfileId":"{{Gita}}","userId":"{{Guid.Empty}}","name":"Gita","registrationNumber":"R-2","score":0,"level":"Low","reasons":[],
                        "attendancePercent":100,"averageGrade":90,"missingWork":0,"daysInactive":0}]}
                    """);
            if (path.StartsWith("/api/v1/at-risk/", StringComparison.Ordinal) && request.Method == HttpMethod.Post) return Json("1");

            const string rb = "/api/v1/report-builder/";
            if (path == rb + "reports" && request.Method == HttpMethod.Get) return Json("[" + Report + "," + Shared + "]");
            if (path == rb + "reports" && request.Method == HttpMethod.Post) return Json(Report, HttpStatusCode.Created);
            if (path == rb + $"reports/{ReportId}" && request.Method == HttpMethod.Get) return Json(Report);
            if (path == rb + $"reports/{SharedId}" && request.Method == HttpMethod.Get) return Json(Shared);
            if (path == rb + $"reports/{ReportId}" && request.Method == HttpMethod.Delete) return new HttpResponseMessage(HttpStatusCode.NoContent);
            if (path == rb + $"reports/{ReportId}/run") return Json(Grouped);
            if (path == rb + "run") return Json(Run);
            if (path == rb + "export" || path == rb + $"reports/{ReportId}/export")
            {
                var file = new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(Encoding.UTF8.GetBytes("Student,Attendance %\nAnn,40\n")) };
                file.Content.Headers.ContentType = new MediaTypeHeaderValue("text/csv");
                file.Content.Headers.ContentDisposition = new ContentDispositionHeaderValue("attachment") { FileName = "low-attendance.csv" };
                return file;
            }

            return path.Contains("menu", StringComparison.OrdinalIgnoreCase) || path.Contains("notification", StringComparison.OrdinalIgnoreCase)
                || path.Contains("offering", StringComparison.OrdinalIgnoreCase) || path.Contains("course", StringComparison.OrdinalIgnoreCase)
                ? Json("[]")
                : Json("{}");
        }

        private static HttpResponseMessage Json(string json, HttpStatusCode status = HttpStatusCode.OK)
            => new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
    }
}
