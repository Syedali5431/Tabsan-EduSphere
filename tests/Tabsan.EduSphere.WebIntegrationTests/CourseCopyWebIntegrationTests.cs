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
/// The Copy course content page against a fake API: the courses and templates to copy from, a source's content part by
/// part with what is not copied, copying the ticked items with the date shift, the result and history, template sharing
/// for admins only, the menu guard and Urdu.
/// </summary>
public class CourseCopyWebIntegrationTests : IClassFixture<WebApplicationFactory<WebEntryPointMarker>>
{
    private const string TargetId = "c1000000-0000-0000-0000-000000000001";
    private const string SourceId = "c1000000-0000-0000-0000-000000000002";
    private const string TemplateId = "c1000000-0000-0000-0000-000000000003";
    private const string ModuleId = "d1000000-0000-0000-0000-000000000001";
    private const string EssayId = "d1000000-0000-0000-0000-000000000002";
    private const string PoemId = "d1000000-0000-0000-0000-000000000003";
    private readonly WebApplicationFactory<WebEntryPointMarker> _baseFactory;

    public CourseCopyWebIntegrationTests(WebApplicationFactory<WebEntryPointMarker> factory) => _baseFactory = factory;

    [Fact]
    public async Task Teacher_ChoosesASource_SeesItsContent_AndCopiesTheTickedItems()
    {
        var api = new FakeApi("Faculty");
        using var client = await SignedInClientAsync(api);

        var start = WebUtility.HtmlDecode(await client.GetStringAsync($"/Portal/CourseCopy?offeringId={TargetId}"));
        Assert.Contains("ENG7 — English 7</strong> · Term 2", start);
        Assert.Contains("<optgroup label=\"Templates\">", start);
        Assert.Contains($"<option value=\"{TemplateId}\">English starter (ENG7 · Term 0)</option>", start);
        Assert.Matches($"<optgroup label=\"Your courses\">\\s*<option value=\"{SourceId}\">ENG7 — English 7 · Term 1 · Ms Khan</option>", start);
        Assert.DoesNotContain("data-copy-form", start);       // no source chosen yet
        Assert.DoesNotContain("data-course-template", start); // teachers do not share templates
        Assert.Contains("No content has been copied into this course yet.", start);
        Assert.Contains("/js/course-copy.js", start);

        var page = WebUtility.HtmlDecode(await client.GetStringAsync($"/Portal/CourseCopy?offeringId={TargetId}&sourceId={SourceId}"));
        Assert.Contains("data-copy-part=\"modules\"", page);
        Assert.Contains("Week 1 · 5 items", page);
        Assert.Contains("Due 16 Feb 2026", page);
        Assert.Contains("Hidden from students", page);   // the poem is not published
        Assert.Contains("1 of 1 chosen", page);
        Assert.Contains("2 of 2 chosen", page);
        Assert.Contains("value=\"182\"", page);           // the suggested shift
        Assert.Contains("data-not-copied=\"scorm\"", page);
        Assert.Contains("River tour", page);
        Assert.Contains("SCORM packages aren't copied", page);
        Assert.Contains("Late and missing work policy", page);

        var copied = await client.PostAsync("/Portal/CopyCourseContent", Form(TokenOf(page), ("offeringId", TargetId), ("sourceId", SourceId),
            ("items", $"modules:{ModuleId}"), ("items", $"assignments:{EssayId}"), ("items", "junk"), ("shiftDays", "180"), ("keepPublished", "true")));
        Assert.Equal(HttpStatusCode.Redirect, copied.StatusCode);
        Assert.Equal($"/Portal/CourseCopy?offeringId={TargetId}", copied.Headers.Location!.ToString());
        using (var body = JsonDocument.Parse(api.Body("POST", $"/api/v1/course-copy/offerings/{TargetId}/copy")))
        {
            var r = body.RootElement;
            Assert.Equal(SourceId, r.GetProperty("sourceOfferingId").GetString());
            Assert.Equal(["modules", "assignments"], r.GetProperty("parts").EnumerateArray().Select(p => p.GetString()));
            Assert.Equal([ModuleId, EssayId], r.GetProperty("itemIds").EnumerateArray().Select(p => p.GetString()));
            Assert.Equal((180, true), (r.GetProperty("shiftDays").GetInt32(), r.GetProperty("keepPublished").GetBoolean()));
        }

        api.Copied = true;
        var done = WebUtility.HtmlDecode(await client.GetStringAsync(copied.Headers.Location!.ToString()));
        Assert.Contains("data-copy-result", done);
        Assert.Contains("The content was copied. What was published in the original is published here too.", done);
        Assert.Contains("Modules: 1", done);
        Assert.Contains("Dates moved by 180 days.", done);
        Assert.Contains("data-copy-run", done);
        Assert.Contains("180 days", done);

        var nothing = await client.PostAsync("/Portal/CopyCourseContent", Form(TokenOf(page), ("offeringId", TargetId), ("sourceId", SourceId), ("shiftDays", "0")));
        Assert.Equal($"/Portal/CourseCopy?offeringId={TargetId}&sourceId={SourceId}", nothing.Headers.Location!.ToString());
        Assert.Contains("Choose something to copy.", WebUtility.HtmlDecode(await client.GetStringAsync(nothing.Headers.Location!.ToString())));
        Assert.Single(api.Writes, w => w.StartsWith("POST", StringComparison.Ordinal)); // nothing sent the second time

        api.Refuse = true;
        var refused = await client.PostAsync("/Portal/CopyCourseContent", Form(TokenOf(page), ("offeringId", TargetId), ("sourceId", SourceId),
            ("items", $"assignments:{EssayId}"), ("shiftDays", "0")));
        Assert.Contains("You cannot copy from that course.", WebUtility.HtmlDecode(await client.GetStringAsync(refused.Headers.Location!.ToString())));
    }

    [Fact]
    public async Task Admin_SharesTheCourseAsATemplate_AndStopsSharing()
    {
        var api = new FakeApi("Admin");
        using var client = await SignedInClientAsync(api);
        var page = WebUtility.HtmlDecode(await client.GetStringAsync($"/Portal/CourseCopy?offeringId={TargetId}"));
        Assert.Contains("data-course-template=\"none\"", page);
        Assert.Contains("value=\"English 7\"", page); // the course title suggested as the name
        Assert.DoesNotContain("data-remove-template", page);

        var saved = await client.PostAsync("/Portal/SaveCourseTemplate", Form(TokenOf(page), ("offeringId", TargetId), ("name", "English starter"),
            ("description", "Weeks 1-10"), ("scope", "Institution")));
        Assert.Equal($"/Portal/CourseCopy?offeringId={TargetId}", saved.Headers.Location!.ToString());
        Assert.Equal("""{"name":"English starter","description":"Weeks 1-10","scope":"Institution"}""", api.Body("PUT", $"/api/v1/course-copy/offerings/{TargetId}/template"));

        api.IsTemplate = true;
        var shared = WebUtility.HtmlDecode(await client.GetStringAsync(saved.Headers.Location!.ToString()));
        Assert.Contains("The course is shared as a template.", shared);
        Assert.Contains("data-course-template=\"Institution\"", shared);
        Assert.Contains("Every teacher in the school", shared);
        Assert.Matches("id=\"template-scope-institution\" value=\"Institution\" checked=\"checked\"", shared);

        var removed = await client.PostAsync("/Portal/RemoveCourseTemplate", Form(TokenOf(shared), ("offeringId", TargetId)));
        Assert.Contains($"DELETE /api/v1/course-copy/offerings/{TargetId}/template", api.Writes);
        Assert.Contains("The course is no longer shared as a template.", WebUtility.HtmlDecode(await client.GetStringAsync(removed.Headers.Location!.ToString())));
    }

    [Fact]
    public async Task MenuWithoutCourseContent_ClosesThePage_AndUrduIsTranslated()
    {
        var closed = new FakeApi("Faculty") { MenuHasCourseContent = false };
        using (var client = await SignedInClientAsync(closed))
            Assert.Equal(HttpStatusCode.Redirect, (await client.GetAsync($"/Portal/CourseCopy?offeringId={TargetId}")).StatusCode);

        var api = new FakeApi("Faculty");
        using var urduClient = await SignedInClientAsync(api);
        var html = await urduClient.GetStringAsync($"/Portal/CourseCopy?offeringId={TargetId}");
        await urduClient.PostAsync("/Language/Set", Form(TokenOf(html), ("lang", "ur"), ("returnUrl", "/")));
        var urdu = WebUtility.HtmlDecode(await urduClient.GetStringAsync($"/Portal/CourseCopy?offeringId={TargetId}&sourceId={SourceId}"));
        Assert.Contains("<html lang=\"ur\" dir=\"rtl\"", urdu);
        Assert.Contains("کورس کا مواد کاپی کریں", urdu); // Copy course content
        Assert.Contains("1 میں سے 1 منتخب", urdu);       // 1 of 1 chosen
    }

    [Fact]
    public async Task ImportAndExport_DownloadThePackage_AndImportShowsWhatCameIn()
    {
        var api = new FakeApi("Faculty");
        using var client = await SignedInClientAsync(api);
        var html = WebUtility.HtmlDecode(await client.GetStringAsync($"/Portal/CourseCopy?offeringId={TargetId}"));
        Assert.Contains("data-course-exchange", html);
        Assert.Contains($"href=\"/Portal/ExportCourse?offeringId={TargetId}\"", html);

        var exported = await client.GetAsync($"/Portal/ExportCourse?offeringId={TargetId}");
        Assert.Equal(HttpStatusCode.OK, exported.StatusCode);
        Assert.Equal("ENG7-Term-2.imscc", exported.Content.Headers.ContentDisposition!.FileNameStar ?? exported.Content.Headers.ContentDisposition.FileName!.Trim('"'));
        Assert.Equal("PK"u8.ToArray(), (await exported.Content.ReadAsByteArrayAsync())[..2]);

        using var form = new MultipartFormDataContent
        {
            { new StringContent(TokenOf(html)), "__RequestVerificationToken" },
            { new StringContent(TargetId), "offeringId" },
            { new ByteArrayContent("PK-moodle"u8.ToArray()), "file", "science.mbz" }
        };
        var imported = await client.PostAsync("/Portal/ImportCourse", form);
        Assert.Equal(HttpStatusCode.Redirect, imported.StatusCode);
        Assert.Contains($"POST /api/v1/course-copy/offerings/{TargetId}/import", api.Writes);
        Assert.Contains("filename=science.mbz", api.Body("POST", $"/api/v1/course-copy/offerings/{TargetId}/import"));
        var after = WebUtility.HtmlDecode(await client.GetStringAsync(imported.Headers.Location!.ToString()));
        Assert.Contains("data-import-result", after);
        Assert.Contains("The Moodle backup was imported. Everything is hidden from students until you publish it.", after);
        Assert.Contains("Quizzes: 1 (3 questions)", after);
        Assert.Contains("Not supported (wiki): Class wiki", after);

        api.Refuse = true;
        using var bad = new MultipartFormDataContent
        {
            { new StringContent(TokenOf(html)), "__RequestVerificationToken" },
            { new StringContent(TargetId), "offeringId" },
            { new ByteArrayContent("hello"u8.ToArray()), "file", "notes.txt" }
        };
        var refused = await client.PostAsync("/Portal/ImportCourse", bad);
        Assert.Contains("The file is not a Common Cartridge, a Moodle backup or a QTI quiz.", WebUtility.HtmlDecode(await client.GetStringAsync(refused.Headers.Location!.ToString())));
    }

    [Fact]
    public async Task FollowingCourse_BringsInTheTemplatesChanges_OrStopsFollowing()
    {
        var api = new FakeApi("Faculty")
        {
            FollowingJson = $$"""[{"templateOfferingId":"{{TemplateId}}","templateName":"English starter","courseCode":"ENG7","courseTitle":"English 7","semesterName":"Term 0","following":true,"stillTemplate":true,"followingSince":"2026-11-01T09:00:00","lastSyncedAt":null}]"""
        };
        using var client = await SignedInClientAsync(api);
        var page = WebUtility.HtmlDecode(await client.GetStringAsync($"/Portal/CourseCopy?offeringId={TargetId}"));
        Assert.Contains("data-template-following", page);
        Assert.Contains($"data-followed=\"{TemplateId}\"", page);
        Assert.Contains("Last brought up to date: Not yet", page);
        Assert.Contains("Bring in the latest changes", page);
        Assert.DoesNotContain("data-template-followers", page); // this course is not a template

        var pulled = await client.PostAsync("/Portal/SyncFromTemplate", Form(TokenOf(page), ("offeringId", TargetId), ("templateId", TemplateId)));
        Assert.EndsWith("#template-following", pulled.Headers.Location!.ToString());
        Assert.Contains($"POST /api/v1/course-copy/offerings/{TargetId}/following/{TemplateId}/sync", api.Writes);
        var after = WebUtility.HtmlDecode(await client.GetStringAsync(pulled.Headers.Location!.ToString()));
        Assert.Contains("data-sync-result", after);
        Assert.Contains("No longer in the template: 1", after);
        Assert.Contains("data-sync-note=\"removed\"", after);
        Assert.Contains("No longer in the template. It is still in this course.", after);

        var stopped = await client.PostAsync("/Portal/SetTemplateFollowing", Form(TokenOf(page), ("offeringId", TargetId), ("templateId", TemplateId), ("following", "false")));
        Assert.Equal("""{"following":false}""", api.Body("PUT", $"/api/v1/course-copy/offerings/{TargetId}/following/{TemplateId}"));
        Assert.Contains("The course no longer follows the template. Nothing in it has changed.", WebUtility.HtmlDecode(await client.GetStringAsync(stopped.Headers.Location!.ToString())));
    }

    [Fact]
    public async Task Template_ListsItsFollowers_AndSendsItsChanges()
    {
        var api = new FakeApi("Admin")
        {
            IsTemplate = true,
            FollowersJson = $$"""[{"offeringId":"{{SourceId}}","courseCode":"ENG7","courseTitle":"English 7","semesterName":"Term 1","teacherName":"Ms Khan","following":true,"followingSince":"2026-11-01T09:00:00","lastSyncedAt":"2026-11-20T10:30:00","dateShiftDays":182}]"""
        };
        using var client = await SignedInClientAsync(api);
        var page = WebUtility.HtmlDecode(await client.GetStringAsync($"/Portal/CourseCopy?offeringId={TargetId}"));
        Assert.Contains("data-template-followers", page);
        Assert.Contains($"data-follower=\"{SourceId}\"", page);
        Assert.Contains("20 Nov 2026 10:30 UTC", page);
        Assert.Contains("data-sync-followers", page);

        var sent = await client.PostAsync("/Portal/SyncTemplateFollowers", Form(TokenOf(page), ("offeringId", TargetId)));
        Assert.EndsWith("#template-followers", sent.Headers.Location!.ToString());
        var after = WebUtility.HtmlDecode(await client.GetStringAsync(sent.Headers.Location!.ToString()));
        Assert.Contains("The template's changes were sent.", after);
        Assert.Contains("Updated: 2", after);
        Assert.Contains("Kept as changed in the course: 1", after);
        Assert.Contains("Changed in this course, so the course's own version was kept.", after);
        Assert.Contains("The course was not found.", after);
    }

    [Fact]
    public async Task CopyingFromATemplate_OffersToFollowIt()
    {
        var api = new FakeApi("Faculty") { PreviewOfTemplate = true };
        using var client = await SignedInClientAsync(api);
        var page = WebUtility.HtmlDecode(await client.GetStringAsync($"/Portal/CourseCopy?offeringId={TargetId}&sourceId={TemplateId}"));
        Assert.Contains("data-copy-follow", page);
        Assert.Contains("Keep this course up to date with the template", page);
        await client.PostAsync("/Portal/CopyCourseContent", Form(TokenOf(page), ("offeringId", TargetId), ("sourceId", TemplateId),
            ("items", $"modules:{ModuleId}"), ("shiftDays", "0"), ("followTemplate", "true")));
        using var body = JsonDocument.Parse(api.Body("POST", $"/api/v1/course-copy/offerings/{TargetId}/copy"));
        Assert.True(body.RootElement.GetProperty("followTemplate").GetBoolean());

        var plain = WebUtility.HtmlDecode(await (await SignedInClientAsync(new FakeApi("Faculty"))).GetStringAsync($"/Portal/CourseCopy?offeringId={TargetId}&sourceId={SourceId}"));
        Assert.DoesNotContain("data-copy-follow", plain); // not a template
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
        public bool MenuHasCourseContent { get; set; } = true;
        public bool Copied { get; set; }
        public bool Refuse { get; set; }
        public bool IsTemplate { get; set; }
        public bool PreviewOfTemplate { get; set; }
        public string FollowersJson { get; set; } = "[]";
        public string FollowingJson { get; set; } = "[]";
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

        private static string Offering(string id, string semester, string? teacher, string? template = null, bool mine = false)
            => $$"""{"offeringId":"{{id}}","courseCode":"ENG7","courseTitle":"English 7","semesterName":"{{semester}}","semesterStart":"2026-02-02T00:00:00","teacherName":{{(teacher is null ? "null" : $"\"{teacher}\"")}},"isTemplate":{{(template is null ? "false" : "true")}},"templateName":{{(template is null ? "null" : $"\"{template}\"")}},"templateScope":{{(template is null ? "null" : "\"Institution\"")}},"taughtByYou":{{(mine ? "true" : "false")}}}""";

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
                return Json("[" + (MenuHasCourseContent ? """{"id":"00000000-0000-0000-0000-0000000000f1","key":"lms_manage","name":"Course Content","purpose":"","parentId":null,"displayOrder":20,"isActive":true,"isSystemMenu":false,"roleAccesses":[],"subMenus":[]},""" : "")
                    + """{"id":"00000000-0000-0000-0000-0000000000e3","key":"dashboard","name":"Dashboard","purpose":"","parentId":null,"displayOrder":1,"isActive":true,"isSystemMenu":true,"roleAccesses":[],"subMenus":[]}]""");

            const string copy = "/api/v1/course-copy/offerings/" + TargetId;
            if (path == copy + "/sources")
                return Json($$"""{"target":{{Offering(TargetId, "Term 2", "Ms Khan", IsTemplate ? "English 7 course" : null)}},"sources":[{{Offering(TemplateId, "Term 0", "Mr Shah", "English starter")}},{{Offering(SourceId, "Term 1", "Ms Khan", mine: true)}}]}""");
            if (path == copy + "/followers") return Json(FollowersJson);
            if (path == copy + "/following") return Json(FollowingJson);
            if (path == copy + "/followers/sync")
                return Json($$"""
                    [{"offeringId":"{{SourceId}}","course":"ENG7 — English 7 · Term 1","updated":2,"added":1,"kept":1,"removedInTemplate":0,
                      "notes":[{"reason":"kept","title":"Atlas","count":1}]},
                     {"offeringId":"{{PoemId}}","course":"ENG7 — English 7 · Term 3","updated":0,"added":0,"kept":0,"removedInTemplate":0,"notes":[],"error":"The course was not found."}]
                    """);
            if (path == copy + $"/following/{TemplateId}/sync")
                return Json($$"""{"offeringId":"{{TargetId}}","course":"ENG7 — English 7 · Term 2","updated":0,"added":0,"kept":0,"removedInTemplate":1,"notes":[{"reason":"removed","title":"Old page","count":1}]}""");
            if (path == copy + $"/following/{TemplateId}" && request.Method == HttpMethod.Put) return new HttpResponseMessage(HttpStatusCode.NoContent);
            if (path == copy + "/preview")
                return Json($$"""
                    {"source":{{(PreviewOfTemplate ? Offering(TemplateId, "Term 0", "Mr Shah", "English starter") : Offering(SourceId, "Term 1", "Ms Khan"))}},"target":{{Offering(TargetId, "Term 2", "Ms Khan")}},"suggestedShiftDays":182,
                     "parts":[
                       {"part":"modules","count":1,"items":[{"id":"{{ModuleId}}","title":"Week 1 — Rivers","week":1,"count":5,"published":true}]},
                       {"part":"assignments","count":2,"items":[{"id":"{{EssayId}}","title":"Essay on rivers","dueDate":"2026-02-16T00:00:00","published":true},{"id":"{{PoemId}}","title":"Poem","dueDate":"2026-03-04T00:00:00","published":false}]},
                       {"part":"settings","count":1,"items":[{"id":"d1000000-0000-0000-0000-000000000009","title":"Late and missing work policy","published":true}]}],
                     "notCopied":[{"reason":"scorm","title":"River tour","count":1}]}
                    """);
            if (path == copy + "/history")
                return Json(Copied
                    ? $$"""[{"id":"e1000000-0000-0000-0000-000000000001","sourceOfferingId":"{{SourceId}}","sourceTitle":"ENG7 — English 7","sourceSemester":"Term 1","copiedBy":"Ms Khan","copiedAt":"2026-11-27T09:00:00","shiftDays":180,"keptPublished":true,"copied":{"modules":1,"assignments":1},"notCopiedCount":0}]"""
                    : "[]");
            if (path == copy + "/template" && request.Method == HttpMethod.Get)
                return IsTemplate
                    ? Json($$"""{"offeringId":"{{TargetId}}","name":"English starter","description":"Weeks 1-10","scope":"Institution","courseCode":"ENG7","courseTitle":"English 7","semesterName":"Term 2"}""")
                    : new HttpResponseMessage(HttpStatusCode.NoContent);
            if (path == copy + "/template" && request.Method == HttpMethod.Put)
                return Json($$"""{"offeringId":"{{TargetId}}","name":"English starter","scope":"Institution","courseCode":"ENG7","courseTitle":"English 7","semesterName":"Term 2"}""", HttpStatusCode.Created);
            if (path == copy + "/template" && request.Method == HttpMethod.Delete)
                return new HttpResponseMessage(HttpStatusCode.NoContent);
            if (path == copy + "/export")
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new ByteArrayContent("PK\u0003\u0004package"u8.ToArray())
                    {
                        Headers = { ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/zip"), ContentDisposition = new System.Net.Http.Headers.ContentDispositionHeaderValue("attachment") { FileName = "ENG7-Term-2.imscc" } }
                    }
                };
            if (path == copy + "/import")
                return Refuse
                    ? Json("""{"message":"The file is not a Common Cartridge, a Moodle backup or a QTI quiz."}""", HttpStatusCode.BadRequest)
                    : Json("""{"format":"Moodle backup","modules":1,"pages":1,"links":1,"assignments":1,"quizzes":1,"questions":3,"files":0,"skipped":["Not supported (wiki): Class wiki"]}""", HttpStatusCode.Created);
            if (path == copy + "/copy")
                return Refuse
                    ? Json("""{"message":"You cannot copy from that course."}""", HttpStatusCode.Forbidden)
                    : Json("""{"runId":"e1000000-0000-0000-0000-000000000001","copied":{"modules":1,"items":5,"assignments":1},"notCopied":[],"shiftDays":180,"keptPublished":true}""", HttpStatusCode.Created);
            if (path == "/api/v1/live/upcoming") return Json("[]");

            return path.Contains("menu", StringComparison.OrdinalIgnoreCase) || path.Contains("notification", StringComparison.OrdinalIgnoreCase)
                || path.Contains("offering", StringComparison.OrdinalIgnoreCase) || path.Contains("course", StringComparison.OrdinalIgnoreCase)
                ? Json("[]")
                : Json("{}");
        }

        private static HttpResponseMessage Json(string json, HttpStatusCode status = HttpStatusCode.OK)
            => new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
    }
}
