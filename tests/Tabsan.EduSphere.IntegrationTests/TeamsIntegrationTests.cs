using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tabsan.EduSphere.Application.Teams;
using Tabsan.EduSphere.Domain.Academic;
using Tabsan.EduSphere.Domain.Attendance;
using Tabsan.EduSphere.Domain.Enums;
using Tabsan.EduSphere.Domain.Identity;
using Tabsan.EduSphere.Domain.Tenancy;
using Tabsan.EduSphere.Infrastructure.Persistence;
using Tabsan.EduSphere.IntegrationTests.Infrastructure;

namespace Tabsan.EduSphere.IntegrationTests;

/// <summary>
/// Microsoft Teams link through the real API and database, with a stand-in Microsoft Graph: settings, reading a Teams
/// class's attendance (matched to students by account, email and student ID; leftovers matched once and remembered),
/// marking and correcting attendance, the saved meeting chat and channels, hiding messages, the uploaded attendance file
/// without a connection, the worker, and who may see what.
/// </summary>
[Collection(EduSphereCollection.Name)]
public class TeamsIntegrationTests
{
    private readonly EduSphereWebFactory _factory;
    private Seed _seed = default!;

    public TeamsIntegrationTests(EduSphereWebFactory factory) => _factory = factory;

    private StandInTeamsGraph Graph => _factory.Services.GetRequiredService<StandInTeamsGraph>();

    [Fact]
    public async Task TeamsClass_AttendanceMatchedToStudents_Marked_Corrected_AndChatSaved()
    {
        await ActivateModuleAsync();
        _seed = await SeedAsync();
        var admin = Client("Admin");
        var faculty = Client("Faculty", userId: _seed.FacultyUserId);

        // Settings: all three Entra values are needed; the secret is never returned.
        var incomplete = await admin.PutAsJsonAsync("api/v1/teams/settings", TeamsSettings(secret: null));
        Assert.Equal(HttpStatusCode.BadRequest, incomplete.StatusCode);
        Assert.Contains("client secret", await incomplete.Content.ReadAsStringAsync());
        var saved = await admin.PutAsJsonAsync("api/v1/teams/settings", TeamsSettings());
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        var settings = await saved.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(settings.GetProperty("hasSecret").GetBoolean());
        Assert.DoesNotContain("graph-secret", settings.GetRawText());
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsync("api/v1/teams/settings/test", null)).StatusCode);
        Assert.Equal("graph-secret", Graph.Credentials.Last().Secret); // decrypted only to call Microsoft
        Assert.Equal(HttpStatusCode.Forbidden, (await faculty.GetAsync("api/v1/teams/settings")).StatusCode);

        // A class held in Teams. Teams reports: Ann (school email), Ben (Teams address is his student ID, stayed 5 minutes),
        // a visitor account nobody knows, and the teacher.
        var organizer = Guid.NewGuid().ToString();
        var link = MeetingLink(organizer);
        var (annOid, visitorOid) = (Guid.NewGuid().ToString(), Guid.NewGuid().ToString());
        var start = DateTime.UtcNow.AddMinutes(-90);
        Graph.Meetings[link] = new StandInTeamsGraph.Meeting(organizer, link, $"MSm-{_seed.Suffix}", $"19:meeting_{_seed.Suffix}@thread.v2",
        [
            new TeamsAttendee(annOid, _seed.Emails[0].ToUpperInvariant(), null, "Ann", 45 * 60, start.AddMinutes(1), "Attendee"),
            new TeamsAttendee(null, $"lc-1-{_seed.Suffix}@students.example.test", null, "Ben", 5 * 60, start.AddMinutes(2), "Attendee"),
            new TeamsAttendee(visitorOid, null, null, "Phone user", 30 * 60, start.AddMinutes(3), "Attendee"),
            new TeamsAttendee(organizer, null, null, "Teacher", 60 * 60, start, "Organizer")
        ]);
        Graph.Chats[$"19:meeting_{_seed.Suffix}@thread.v2"] =
        [
            new TeamsMessage("1001", null, annOid, "Ann", start.AddMinutes(5), null, "Is the homework due Friday?", [], false, false),
            new TeamsMessage("1002", null, organizer, "Teacher", start.AddMinutes(6), null, "Yes, Friday.\nSlides: see the file.",
                [new TeamsAttachment("Week 1.pptx", "https://contoso.sharepoint.com/w1.pptx"), new TeamsAttachment("bad", "javascript:alert(1)")], false, false),
            new TeamsMessage("1003", null, null, null, start.AddMinutes(7), null, "Recording started", [], false, true)
        ];

        var added = await faculty.PostAsJsonAsync($"api/v1/teams/offerings/{_seed.OfferingId}/meetings",
            new { url = link, title = "Week 1 (Teams)", startsAt = start, durationMinutes = 60, markAttendance = true, minimumMinutes = 10 });
        var addedText = await added.Content.ReadAsStringAsync();
        Assert.True(added.StatusCode == HttpStatusCode.Created, addedText);
        var body = JsonDocument.Parse(addedText).RootElement;
        var session = body.GetProperty("sessionId").GetGuid();
        Assert.Equal(4, body.GetProperty("import").GetProperty("attendees").GetInt32());
        Assert.Equal(2, body.GetProperty("import").GetProperty("matched").GetInt32());
        Assert.Equal(2, body.GetProperty("import").GetProperty("messages").GetInt32()); // the system message is not saved
        Assert.Equal(organizer, Graph.OrganizersTried.Last()); // the organiser comes from the link

        var teams = await faculty.GetFromJsonAsync<JsonElement>($"api/v1/teams/sessions/{session}");
        Assert.True(teams.GetProperty("isTeamsMeeting").GetBoolean());
        Assert.Equal("email", Attendee(teams, "Ann").GetProperty("how").GetString());
        Assert.Equal($"LC-0-{_seed.Suffix}", Attendee(teams, "Ann").GetProperty("registrationNumber").GetString());
        Assert.Equal("studentId", Attendee(teams, "Ben").GetProperty("how").GetString());
        Assert.True(IsEmpty(Attendee(teams, "Phone user"), "studentProfileId"));

        // The teacher says who the visitor is (Cara); it is remembered.
        var matched = await faculty.PostAsJsonAsync($"api/v1/teams/sessions/{session}/match", new { key = visitorOid, studentProfileId = _seed.Students[2] });
        Assert.Equal(HttpStatusCode.OK, matched.StatusCode);
        Assert.Equal(_seed.Students[2], Attendee(await faculty.GetFromJsonAsync<JsonElement>($"api/v1/teams/sessions/{session}"), "Phone user").GetProperty("studentProfileId").GetGuid());
        Assert.Equal(HttpStatusCode.BadRequest, (await faculty.PostAsJsonAsync($"api/v1/teams/sessions/{session}/match", new { key = visitorOid, studentProfileId = _seed.Outsider })).StatusCode);

        // Marking: Ann and Cara present; Ben stayed less than the minimum.
        Assert.Equal(HttpStatusCode.OK, (await faculty.PostAsync($"api/v1/live/sessions/{session}/attendance", null)).StatusCode);
        var marks = await AttendanceAsync(start);
        Assert.Equal(AttendanceStatus.Present, marks[_seed.Students[0]].Status);
        Assert.Equal(AttendanceStatus.Absent, marks[_seed.Students[1]].Status);
        Assert.Equal(AttendanceStatus.Present, marks[_seed.Students[2]].Status);
        var report = await faculty.GetFromJsonAsync<JsonElement>($"api/v1/live/sessions/{session}/attendance");
        Assert.Equal(45, Row(report, _seed.Students[0]).GetProperty("minutes").GetInt32());

        // Teams later shows Ben stayed 20 minutes: reading again corrects the class's mark.
        var meeting = Graph.Meetings[link];
        Graph.Meetings[link] = meeting with { Attendees = meeting.Attendees.Select(a => a.Name == "Ben" ? a with { Seconds = 20 * 60 } : a).ToList() };
        var reread = await faculty.PostAsync($"api/v1/teams/sessions/{session}/import", null);
        Assert.Equal(1, (await reread.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("marksUpdated").GetInt32());
        Assert.Equal(AttendanceStatus.Present, (await AttendanceAsync(start))[_seed.Students[1]].Status);
        Assert.Equal(0, (await (await faculty.PostAsync($"api/v1/teams/sessions/{session}/import", null)).Content.ReadFromJsonAsync<JsonElement>()).GetProperty("messages").GetInt32()); // no duplicates

        // The saved chat: enrolled students and staff, not outsiders; search; hiding.
        var ann = Client("Student", _seed.Students[0], userId: _seed.StudentUserIds[0]);
        var chat = await ann.GetFromJsonAsync<JsonElement>($"api/v1/teams/offerings/{_seed.OfferingId}/messages");
        var messages = chat.GetProperty("messages").EnumerateArray().ToList();
        Assert.Equal(2, messages.Count);
        var question = messages.Single(m => m.GetProperty("senderName").GetString() == "Ann");
        Assert.True(question.GetProperty("fromStudent").GetBoolean());
        Assert.Equal("Week 1 (Teams)", question.GetProperty("where").GetString());
        var answer = messages.Single(m => m.GetProperty("senderName").GetString() == "Teacher");
        Assert.Equal("https://contoso.sharepoint.com/w1.pptx", answer.GetProperty("attachments")[0].GetProperty("url").GetString());
        Assert.True(IsEmpty(answer.GetProperty("attachments")[1], "url")); // unsafe links dropped
        var found = await ann.GetFromJsonAsync<JsonElement>($"api/v1/teams/offerings/{_seed.OfferingId}/messages?search=homework");
        Assert.Equal(1, found.GetProperty("total").GetInt32());
        Assert.Equal(HttpStatusCode.Forbidden, (await Client("Student", _seed.Outsider).GetAsync($"api/v1/teams/offerings/{_seed.OfferingId}/messages")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await ann.PostAsync($"api/v1/teams/sessions/{session}/import", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Client("Faculty", tenantId: Guid.NewGuid()).GetAsync($"api/v1/teams/sessions/{session}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await faculty.PostAsync($"api/v1/teams/messages/{question.GetProperty("id").GetGuid()}/hide?hidden=true", null)).StatusCode);
        Assert.Single((await ann.GetFromJsonAsync<JsonElement>($"api/v1/teams/offerings/{_seed.OfferingId}/messages")).GetProperty("messages").EnumerateArray());
        Assert.Equal(2, (await faculty.GetFromJsonAsync<JsonElement>($"api/v1/teams/offerings/{_seed.OfferingId}/messages")).GetProperty("messages").GetArrayLength());

        // The next class with a short Teams link: the organiser is found from the teacher's email, and the visitor's account is
        // recognised as Cara without asking again.
        var shortLink = $"https://teams.microsoft.com/meet/{Random.Shared.NextInt64(100000000, 999999999)}?p={_seed.Suffix}";
        Graph.Meetings[shortLink] = new StandInTeamsGraph.Meeting(_seed.FacultyEmail, shortLink, $"MSn-{_seed.Suffix}", $"19:meeting_n{_seed.Suffix}@thread.v2",
            [new TeamsAttendee(visitorOid, null, null, "Phone user", 50 * 60, null, "Attendee")]);
        var next = await faculty.PostAsJsonAsync($"api/v1/teams/offerings/{_seed.OfferingId}/meetings",
            new { url = shortLink, title = "Week 2 (Teams)", startsAt = DateTime.UtcNow.AddMinutes(-70), durationMinutes = 60, markAttendance = true, minimumMinutes = 0 });
        var nextSession = (await next.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("sessionId").GetGuid();
        var nextTeams = await faculty.GetFromJsonAsync<JsonElement>($"api/v1/teams/sessions/{nextSession}");
        Assert.Equal(("account", _seed.Students[2]), (Attendee(nextTeams, "Phone user").GetProperty("how").GetString(), Attendee(nextTeams, "Phone user").GetProperty("studentProfileId").GetGuid()));

        // Not Teams links and links pasted wrongly are refused.
        Assert.Equal(HttpStatusCode.BadRequest, (await faculty.PostAsJsonAsync($"api/v1/teams/offerings/{_seed.OfferingId}/meetings",
            new { url = "https://meet.example.test/x", title = "x", startsAt = start, durationMinutes = 60, markAttendance = false, minimumMinutes = 0 })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await faculty.PostAsJsonAsync($"api/v1/teams/offerings/{_seed.OfferingId}/meetings",
            new { url = link, title = "Future", startsAt = DateTime.UtcNow.AddDays(1), durationMinutes = 60, markAttendance = false, minimumMinutes = 0 })).StatusCode);
    }

    [Fact]
    public async Task AttendanceFile_WithoutConnection_Channels_AndWorker()
    {
        await ActivateModuleAsync();
        _seed = await SeedAsync();
        var faculty = Client("Faculty", userId: _seed.FacultyUserId);
        var start = DateTime.UtcNow.AddMinutes(-100);
        var link = MeetingLink(Guid.NewGuid().ToString());

        // Not connected: the class can still be added, and reading Teams explains what to do.
        var added = await faculty.PostAsJsonAsync($"api/v1/teams/offerings/{_seed.OfferingId}/meetings",
            new { url = link, title = "Offline Teams class", startsAt = start, durationMinutes = 60, markAttendance = false, minimumMinutes = 0 });
        Assert.Equal(HttpStatusCode.Created, added.StatusCode);
        var addedBody = await added.Content.ReadFromJsonAsync<JsonElement>();
        var session = addedBody.GetProperty("sessionId").GetGuid();
        Assert.Contains("upload the attendance file", addedBody.GetProperty("message").GetString());
        Assert.False((await faculty.GetFromJsonAsync<JsonElement>($"api/v1/teams/sessions/{session}")).GetProperty("connected").GetBoolean());
        Assert.Equal(HttpStatusCode.Conflict, (await faculty.PostAsync($"api/v1/teams/sessions/{session}/import", null)).StatusCode);

        // The attendance file from Teams (UTF-16, tab-separated): Ann by email, Ben by his name.
        var file = string.Join("\r\n",
            "1. Summary", "Meeting title\tOffline Teams class", "", "2. Participants",
            "Name\tFirst Join\tLast Leave\tIn-Meeting Duration\tEmail\tParticipant ID (UPN)\tRole",
            $"Ann\t12/1/26, 9:00:05 AM\t12/1/26, 9:50:00 AM\t49m 55s\t{_seed.Emails[0]}\t{_seed.Emails[0]}\tAttendee",
            $"Live Student 1 {_seed.Suffix}\t12/1/26, 9:01:00 AM\t12/1/26, 9:31:00 AM\t30m\t\t\tAttendee",
            "", "3. In-Meeting Activities", "Name\tJoin Time\tLeave Time\tDuration\tEmail\tRole");
        var upload = await UploadAsync(faculty, session, Encoding.Unicode.GetPreamble().Concat(Encoding.Unicode.GetBytes(file)).ToArray());
        Assert.True(upload.StatusCode == HttpStatusCode.OK, await upload.Content.ReadAsStringAsync());
        Assert.Equal(2, (await upload.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("matched").GetInt32());
        var report = await faculty.GetFromJsonAsync<JsonElement>($"api/v1/live/sessions/{session}/attendance");
        Assert.Equal(50, Row(report, _seed.Students[0]).GetProperty("minutes").GetInt32());
        Assert.Equal(30, Row(report, _seed.Students[1]).GetProperty("minutes").GetInt32());
        Assert.False(Row(report, _seed.Students[2]).GetProperty("joined").GetBoolean());
        var notTeams = await UploadAsync(faculty, session, Encoding.UTF8.GetBytes("a,b,c\n1,2,3"));
        Assert.Equal(HttpStatusCode.BadRequest, notTeams.StatusCode);
        Assert.Contains("not a Teams attendance file", await notTeams.Content.ReadAsStringAsync());

        // Connected: a course channel's posts and replies are copied and shown as threads.
        Assert.Equal(HttpStatusCode.OK, (await Client("Admin").PutAsJsonAsync("api/v1/teams/settings", TeamsSettings())).StatusCode);
        var channelId = $"19:{_seed.Suffix}abc@thread.tacv2";
        Graph.Channels[channelId] =
        [
            new TeamsMessage("2001", null, null, "Teacher", start, null, "Revision\nQuiz on Monday", [], false, false),
            new TeamsMessage("2002", "2001", null, "Ann", start.AddMinutes(3), null, "Which chapters?", [], false, false),
            new TeamsMessage("2003", "2001", null, "Teacher", start.AddMinutes(4), start.AddMinutes(5), "Chapters 1-3", [], false, false)
        ];
        var channelUrl = $"https://teams.microsoft.com/l/channel/{Uri.EscapeDataString(channelId)}/Maths?groupId={Guid.NewGuid()}&tenantId={Guid.NewGuid()}";
        var linked = await faculty.PostAsJsonAsync($"api/v1/teams/offerings/{_seed.OfferingId}/channels", new { url = channelUrl });
        Assert.Equal(HttpStatusCode.Created, linked.StatusCode);
        var channel = await linked.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(("Maths", 3), (channel.GetProperty("name").GetString(), channel.GetProperty("messages").GetInt32()));
        Assert.Equal(HttpStatusCode.Conflict, (await faculty.PostAsJsonAsync($"api/v1/teams/offerings/{_seed.OfferingId}/channels", new { url = channelUrl })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await faculty.PostAsJsonAsync($"api/v1/teams/offerings/{_seed.OfferingId}/channels", new { url = "https://example.test/x" })).StatusCode);
        var ben = Client("Student", _seed.Students[1], userId: _seed.StudentUserIds[1]);
        var thread = Assert.Single((await ben.GetFromJsonAsync<JsonElement>($"api/v1/teams/offerings/{_seed.OfferingId}/messages")).GetProperty("messages").EnumerateArray());
        Assert.Equal("Maths", thread.GetProperty("where").GetString());
        Assert.Equal(["Which chapters?", "Chapters 1-3"], thread.GetProperty("replies").EnumerateArray().Select(r => r.GetProperty("body").GetString()).ToArray());
        Assert.Equal(HttpStatusCode.Forbidden, (await ben.PostAsJsonAsync($"api/v1/teams/offerings/{_seed.OfferingId}/channels", new { url = channelUrl })).StatusCode);

        // The worker reads a Teams class's chat after it ends (once), and channels are not re-read within the hour.
        Graph.Meetings[link] = new StandInTeamsGraph.Meeting(OidOf(link), link, $"MSo-{_seed.Suffix}", $"19:meeting_o{_seed.Suffix}@thread.v2", []);
        Graph.Chats[$"19:meeting_o{_seed.Suffix}@thread.v2"] = [new TeamsMessage("3001", null, null, "Ann", start.AddMinutes(10), null, "Thanks!", [], false, false)];
        var (classes, _) = await RunWorkerAsync();
        Assert.True(classes >= 1);
        Assert.Equal(1, (await faculty.GetFromJsonAsync<JsonElement>($"api/v1/teams/offerings/{_seed.OfferingId}/messages?sessionId={session}")).GetProperty("total").GetInt32());
        await RunWorkerAsync(); // read within the hour: not again
        var teams = await faculty.GetFromJsonAsync<JsonElement>($"api/v1/teams/sessions/{session}");
        Assert.Equal(1, teams.GetProperty("messages").GetInt32());

        // Unlinking keeps what was saved.
        Assert.Equal(HttpStatusCode.NoContent, (await faculty.DeleteAsync($"api/v1/teams/channels/{channel.GetProperty("id").GetGuid()}")).StatusCode);
        Assert.Equal(2, (await faculty.GetFromJsonAsync<JsonElement>($"api/v1/teams/offerings/{_seed.OfferingId}/messages")).GetProperty("total").GetInt32());
    }

    // ── helpers ──

    private sealed record Seed(Guid OfferingId, Guid FacultyUserId, string FacultyEmail, IReadOnlyList<Guid> Students, IReadOnlyList<Guid> StudentUserIds,
        IReadOnlyList<string> Emails, Guid Outsider, Guid TenantId, Guid CampusId, string Suffix);

    private static string MeetingLink(string organizerOid)
        => "https://teams.microsoft.com/l/meetup-join/19%3ameeting_" + Guid.NewGuid().ToString("N") + "%40thread.v2/0?context="
            + Uri.EscapeDataString($$"""{"Tid":"{{Guid.NewGuid()}}","Oid":"{{organizerOid}}"}""");

    private static string OidOf(string link) => TeamsLinks.ParseMeetingLink(link)!.OrganizerId!;

    private static object TeamsSettings(string? secret = "graph-secret")
        => new { isEnabled = true, directoryTenantId = Guid.NewGuid().ToString(), clientId = Guid.NewGuid().ToString(), secret, saveMeetingChats = true, syncChannels = true };

    private static JsonElement Attendee(JsonElement teams, string name)
        => teams.GetProperty("attendees").EnumerateArray().Single(a => a.GetProperty("name").GetString() == name);

    private static bool IsEmpty(JsonElement e, string name) => !e.TryGetProperty(name, out var v) || v.ValueKind == JsonValueKind.Null;

    private static JsonElement Row(JsonElement report, Guid student)
        => report.GetProperty("students").EnumerateArray().Single(s => s.GetProperty("studentProfileId").GetGuid() == student);

    private static async Task<HttpResponseMessage> UploadAsync(HttpClient client, Guid session, byte[] bytes)
    {
        var part = new ByteArrayContent(bytes);
        part.Headers.ContentType = new MediaTypeHeaderValue("text/csv");
        using var form = new MultipartFormDataContent { { part, "file", "attendance.csv" } };
        return await client.PostAsync($"api/v1/teams/sessions/{session}/attendance-file", form);
    }

    private async Task<Seed> SeedAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var suffix = Guid.NewGuid().ToString("N")[..6];
        var studentRole = db.Roles.First(r => r.Name == "Student");
        var facultyRole = db.Roles.First(r => r.Name == "Faculty");
        var tenant = new Tenant($"TMT{suffix}", $"Teams Tenant {suffix}");
        var campus = new Campus(tenant.Id, $"TMK{suffix}", $"Teams Campus {suffix}");
        var department = new Department($"Teams Dept {suffix}", $"TMD{suffix}", InstitutionType.School);
        department.SetTenantCampus(tenant.Id, campus.Id);
        var program = new AcademicProgram($"Teams Program {suffix}", $"TMP{suffix}", department.Id, 8);
        var semester = new Semester($"Teams Term {suffix}", DateTime.UtcNow.Date.AddDays(-10), DateTime.UtcNow.Date.AddDays(120));
        var course = new Course($"Teams Course {suffix}", $"TM{suffix}", 3, department.Id);
        var facultyEmail = $"tm_t_{suffix}@tabsan.local";
        var teacher = new User($"tm_t_{suffix}", "integration-hash", facultyRole.Id, facultyEmail);
        var offering = new CourseOffering(course.Id, semester.Id, 40, teacher.Id);
        offering.SetInstitutionScope(InstitutionType.School, tenant.Id, campus.Id);
        db.AddRange(tenant, campus, department, program, semester, course, teacher, offering);
        var students = new List<Guid>();
        var users = new List<Guid>();
        var emails = new List<string>();
        for (var i = 0; i <= 3; i++)
        {
            var email = $"tm_{i}_{suffix}@tabsan.local";
            var user = new User($"tm_{i}_{suffix}", "integration-hash", studentRole.Id, email);
            user.UpdateFullName($"Live Student {i} {suffix}");
            var profile = new StudentProfile(user.Id, $"LC-{i}-{suffix}", program.Id, department.Id, DateTime.UtcNow.Date);
            db.AddRange(user, profile);
            if (i < 3) db.Add(new Enrollment(profile.Id, offering.Id));
            students.Add(profile.Id);
            users.Add(user.Id);
            emails.Add(email);
        }
        await db.SaveChangesAsync();
        return new Seed(offering.Id, teacher.Id, facultyEmail, students.Take(3).ToList(), users, emails, students[3], tenant.Id, campus.Id, suffix);
    }

    private HttpClient Client(string role, Guid? studentProfileId = null, Guid? tenantId = null, Guid? userId = null)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            JwtTestHelper.GenerateToken(role, (userId ?? Guid.NewGuid()).ToString(), studentProfileId: studentProfileId?.ToString(),
                tenantId: (tenantId ?? _seed.TenantId).ToString(), campusId: (tenantId is null ? _seed.CampusId : Guid.NewGuid()).ToString()));
        return client;
    }

    private async Task<Dictionary<Guid, AttendanceRecord>> AttendanceAsync(DateTime date)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var day = date.Date;
        return await db.AttendanceRecords.AsNoTracking().Where(r => r.CourseOfferingId == _seed.OfferingId && r.Date == day).ToDictionaryAsync(r => r.StudentProfileId);
    }

    private async Task<(int Classes, int Channels)> RunWorkerAsync()
    {
        using var scope = _factory.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<TeamsService>().RunAsync(DateTime.UtcNow);
    }

    private async Task ActivateModuleAsync()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", JwtTestHelper.GenerateToken("SuperAdmin", Guid.NewGuid().ToString()));
        var response = await client.PostAsync("api/v1/module/live_classes/activate", null);
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
    }
}
