using System.Net;
using System.Text;
using Tabsan.EduSphere.Application.Teams;
using Tabsan.EduSphere.Domain.Interfaces;
using Tabsan.EduSphere.Infrastructure.Teams;

namespace Tabsan.EduSphere.UnitTests;

/// <summary>Microsoft Teams link — meeting and channel links, message text, the attendance file, matching people to students, Graph calls.</summary>
public class TeamsTests
{
    private const string Organizer = "8f3b1c2a-1111-4222-8333-944455556666";
    private const string Tenant = "72f988bf-86f1-41af-91ab-2d7cd011db47";

    private static readonly string ClassicLink = "https://teams.microsoft.com/l/meetup-join/19%3ameeting_NmQ5YTk%40thread.v2/0?context="
        + Uri.EscapeDataString($$"""{"Tid":"{{Tenant}}","Oid":"{{Organizer}}"}""");

    [Fact]
    public void MeetingLinks_GiveTheChatOrganiserAndTenant_OrTheMeetingId()
    {
        var link = TeamsLinks.ParseMeetingLink(ClassicLink)!;
        Assert.Equal("19:meeting_NmQ5YTk@thread.v2", link.ChatThreadId);
        Assert.Equal(Organizer, link.OrganizerId);
        Assert.Equal(Tenant, link.DirectoryTenantId);
        Assert.Null(link.JoinMeetingId);

        var shortLink = TeamsLinks.ParseMeetingLink("https://teams.microsoft.com/meet/2394857261?p=AbCdEf")!;
        Assert.Equal("2394857261", shortLink.JoinMeetingId);
        Assert.Null(shortLink.OrganizerId);

        Assert.Null(TeamsLinks.ParseMeetingLink("https://zoom.us/j/123"));
        Assert.Null(TeamsLinks.ParseMeetingLink("http://teams.microsoft.com/l/meetup-join/19%3ameeting_x%40thread.v2/0"));
        Assert.Null(TeamsLinks.ParseMeetingLink("https://teams.microsoft.com.evil.test/l/meetup-join/19%3ameeting_x%40thread.v2/0"));
        Assert.Null(TeamsLinks.ParseMeetingLink("https://teams.microsoft.com/l/channel/19%3ax%40thread.tacv2/General"));
        Assert.True(TeamsLinks.IsMeetingLink(ClassicLink));
    }

    [Fact]
    public void ChannelLinks_GiveTheTeamChannelAndName()
    {
        var team = Guid.NewGuid().ToString();
        var channel = TeamsLinks.ParseChannelLink($"https://teams.microsoft.com/l/channel/19%3a4a95f7d8db4c4e7fae857bcebe0623e6%40thread.tacv2/Year%209%20Maths?groupId={team}&tenantId={Tenant}")!;
        Assert.Equal((team, "19:4a95f7d8db4c4e7fae857bcebe0623e6@thread.tacv2", "Year 9 Maths"), (channel.TeamId, channel.ChannelId, channel.Name));
        Assert.Null(TeamsLinks.ParseChannelLink("https://teams.microsoft.com/l/channel/19%3ax%40thread.tacv2/General")); // no team
        Assert.Null(TeamsLinks.ParseChannelLink(ClassicLink));
    }

    [Fact]
    public void MessageText_DropsFormatting_KeepsLinesAndMarksPictures()
    {
        var text = TeamsText.ToPlain("<div><p>Homework: <b>page&nbsp;12</b></p><p>Due <i>Friday</i><br>Thanks &amp; good luck</p><img src=\"x\"><attachment id=\"a1\"></attachment><script>alert(1)</script></div>", true);
        Assert.Equal("Homework: page 12\nDue Friday\nThanks & good luck\n[picture]", text);
        Assert.Equal("<b>as typed</b>", TeamsText.ToPlain(" <b>as typed</b> ", false));
        Assert.Equal("", TeamsText.ToPlain(null, true));
    }

    [Fact]
    public void AttendanceFile_ReadsTheParticipantsSection_InUtf16()
    {
        var file = string.Join("\r\n",
            "1. Summary", "Meeting title\tYear 9 Maths", "Attended participants\t3", "",
            "2. Participants",
            "Name\tFirst Join\tLast Leave\tIn-Meeting Duration\tEmail\tParticipant ID (UPN)\tRole",
            "Ali Khan\t11/30/26, 9:00:10 AM\t11/30/26, 9:45:00 AM\t44m 50s\tali@school.test\tali@school.test\tAttendee",
            "Sara Ahmed\t11/30/26, 9:05:00 AM\t11/30/26, 10:10:00 AM\t1h 5m\t\tTMS-2026-014@school.test\tAttendee",
            "Guest Parent\t11/30/26, 9:10:00 AM\t11/30/26, 9:20:00 AM\t10m\t\t\tAttendee",
            "", "3. In-Meeting Activities", "Name\tJoin Time\tLeave Time\tDuration\tEmail\tRole",
            "Ali Khan\t11/30/26, 9:00:10 AM\t11/30/26, 9:20:00 AM\t19m 50s\tali@school.test\tAttendee");
        var bytes = Encoding.Unicode.GetPreamble().Concat(Encoding.Unicode.GetBytes(file)).ToArray();
        var people = TeamsAttendanceFile.Parse(bytes);
        Assert.Equal(3, people.Count); // only the participants section
        var ali = people.Single(p => p.Name == "Ali Khan");
        Assert.Equal(("ali@school.test", 44 * 60 + 50), (ali.Email, ali.Seconds));
        Assert.Equal(new DateTime(2026, 11, 30, 9, 0, 10), ali.FirstJoin);
        var sara = people.Single(p => p.Name == "Sara Ahmed");
        Assert.Equal(("TMS-2026-014@school.test", 3900), (sara.Email, sara.Seconds)); // the sign-in address stands in for a missing email
        Assert.Null(people.Single(p => p.Name == "Guest Parent").Email);

        // UTF-16 without a byte-order mark decodes too.
        Assert.Equal(3, TeamsAttendanceFile.Parse(Encoding.Unicode.GetBytes(file)).Count);
    }

    [Fact]
    public void AttendanceFile_OldJoinLeaveFormat_AddsUpTime_AndRejectsOtherFiles()
    {
        var file = string.Join("\n",
            "Full Name,User Action,Timestamp",
            "Ali Khan,Joined,\"11/30/2026, 9:00:00 AM\"",
            "Ali Khan,Left,\"11/30/2026, 9:30:00 AM\"",
            "Ali Khan,Joined,\"11/30/2026, 9:40:00 AM\"",
            "Sara Ahmed,Joined before,\"11/30/2026, 9:00:00 AM\"",
            "Ben Lee,Joined,\"11/30/2026, 9:50:00 AM\"",
            "Ben Lee,Left,\"11/30/2026, 10:00:00 AM\"");
        var people = TeamsAttendanceFile.Parse(Encoding.UTF8.GetBytes(file));
        Assert.Equal(50 * 60, people.Single(p => p.Name == "Ali Khan").Seconds); // 30 min, then still in until the last time
        Assert.Equal(60 * 60, people.Single(p => p.Name == "Sara Ahmed").Seconds);
        Assert.Equal(10 * 60, people.Single(p => p.Name == "Ben Lee").Seconds);

        Assert.Throws<FormatException>(() => TeamsAttendanceFile.Parse(Encoding.UTF8.GetBytes("id,score\n1,90")));
        Assert.Equal(3725, TeamsAttendanceFile.ParseDuration("1h 2m 5s"));
        Assert.Equal(3725, TeamsAttendanceFile.ParseDuration("01:02:05"));
        Assert.Equal(90, TeamsAttendanceFile.ParseDuration("1m 30s"));
    }

    [Fact]
    public void Matching_UsesAccountEmailStudentIdThenAUniqueName()
    {
        var ali = Student("Ali Khan", "ali.khan@school.test", "tms.ali", "TMS-2026-001");
        var sara = Student("Sara Ahmed", "sara@school.test", "tms.sara", "TMS-2026-014");
        var ben = Student("Ben Lee", null, "tms.ben", "TMS-2026-020");
        var ben2 = Student("Ben Lee", null, "tms.ben2", "TMS-2026-021");
        var hina = Student("Hina Malik", null, "hina.m", null);
        IReadOnlyList<TeamsStudent> students = [ali, sara, ben, ben2, hina];
        var oid = Guid.NewGuid().ToString();
        IReadOnlyList<TeamsKnownAccount> known = [new(hina.UserId, oid, null), new(sara.UserId, null, "sara.personal@outlook.test")];

        Assert.Equal((hina, "account"), TeamsMatcher.Match(Person(oid: oid.ToUpperInvariant(), name: "Phone"), students, known));
        Assert.Equal((sara, "account"), TeamsMatcher.Match(Person(email: "Sara.Personal@outlook.test"), students, known));
        Assert.Equal((ali, "email"), TeamsMatcher.Match(Person(email: "ALI.KHAN@school.test"), students, known));
        Assert.Equal((sara, "studentId"), TeamsMatcher.Match(Person(email: "tms2026014@students.school.test"), students, known));
        Assert.Equal((hina, "studentId"), TeamsMatcher.Match(Person(email: "hina.m@other.test"), students, known)); // username
        Assert.Equal((ben, "studentId"), TeamsMatcher.Match(Person(name: "TMS-2026-020"), students, known)); // renamed to their ID
        Assert.Equal((ali, "name"), TeamsMatcher.Match(Person(name: "ali  khan (Guest)"), students, known));
        Assert.Equal((null, null), TeamsMatcher.Match(Person(name: "Ben Lee"), students, known)); // two Bens: ask the teacher
        Assert.Equal((null, null), TeamsMatcher.Match(Person(email: "a@b.test", name: "Visitor"), students, known));
        Assert.Equal((null, null), TeamsMatcher.Match(Person(email: "ab@b.test"), [Student("X", null, "ab", null)], [])); // too short to be an ID

        Assert.Equal(oid, TeamsMatcher.KeyOf(Person(oid: oid, email: "x@y.test")));
        Assert.Equal("x@y.test", TeamsMatcher.KeyOf(Person(email: "X@Y.test")));
        Assert.Equal("name:ann", TeamsMatcher.KeyOf(Person(name: "Ann")));
    }

    [Fact]
    public async Task Graph_FindsTheMeetingByLink_AndTotalsOnlyThisClassesReports()
    {
        var creds = new TeamsCredentials($"tenant-{Guid.NewGuid():N}", "client", "secret");
        var annOid = Guid.NewGuid().ToString();
        var handler = new FakeHttp(r => r.RequestUri!.AbsoluteUri switch
        {
            var u when u.Contains("login.microsoftonline.com") => Json("""{"access_token":"gtok","expires_in":3600}"""),
            var u when u.Contains("/onlineMeetings?$filter=") => Json("""{"value":[{"id":"MSm1","subject":"Maths","chatInfo":{"threadId":"19:meeting_x@thread.v2"}}]}"""),
            var u when u.EndsWith("/attendanceReports") => Json("""{"value":[{"id":"old","meetingStartDateTime":"2026-11-23T09:00:00Z","meetingEndDateTime":"2026-11-23T10:00:00Z"},{"id":"r1","meetingStartDateTime":"2026-11-30T09:00:00Z","meetingEndDateTime":"2026-11-30T09:40:00Z"},{"id":"r2","meetingStartDateTime":"2026-11-30T09:45:00Z","meetingEndDateTime":"2026-11-30T10:00:00Z"}]}"""),
            var u when u.Contains("/attendanceReports/r1/attendanceRecords") => Json($$$"""{"value":[{"emailAddress":"ann@school.test","totalAttendanceInSeconds":1800,"role":"Attendee","identity":{"id":"{{{annOid}}}","displayName":"Ann"},"attendanceIntervals":[{"joinDateTime":"2026-11-30T09:02:00Z"}]}],"@odata.nextLink":"https://graph.microsoft.com/v1.0/next-r1"}"""),
            var u when u.EndsWith("/next-r1") => Json("""{"value":[{"emailAddress":null,"totalAttendanceInSeconds":600,"identity":{"id":null,"displayName":"Dial-in"}}]}"""),
            var u when u.Contains("/attendanceReports/r2/attendanceRecords") => Json($$$"""{"value":[{"emailAddress":"ann@school.test","totalAttendanceInSeconds":600,"identity":{"id":"{{{annOid}}}","displayName":"Ann"}}]}"""),
            var u when u.Contains("/attendanceReports/old/") => Json("""{"value":[{"emailAddress":"old@school.test","totalAttendanceInSeconds":3600,"identity":{"displayName":"Old"}}]}"""),
            _ => new HttpResponseMessage(HttpStatusCode.NotFound)
        });
        var graph = new TeamsGraphClient(new HttpClient(handler));
        var link = TeamsLinks.ParseMeetingLink(ClassicLink)!;
        var meeting = await graph.FindMeetingAsync(creds, Organizer, link, null);
        Assert.Equal(("MSm1", "19:meeting_x@thread.v2"), (meeting!.MeetingId, meeting.ChatThreadId));
        var find = handler.Messages.Single(m => m.Url.Contains("$filter="));
        Assert.StartsWith($"{TeamsGraphClient.GraphUrl}/users/{Organizer}/onlineMeetings?$filter=", find.Url);
        Assert.Contains(Uri.EscapeDataString("JoinWebUrl eq '" + ClassicLink + "'"), find.Url);
        Assert.Equal("Bearer gtok", find.Authorization);

        var people = await graph.AttendanceAsync(creds, Organizer, "MSm1", new DateTime(2026, 11, 30, 8, 30, 0, DateTimeKind.Utc), new DateTime(2026, 11, 30, 11, 0, 0, DateTimeKind.Utc));
        Assert.Equal(2, people.Count); // last week's occurrence is left out
        var ann = people.Single(p => p.Name == "Ann");
        Assert.Equal((annOid, 2400), (ann.MicrosoftUserId, ann.Seconds)); // both parts of the class
        Assert.Equal(new DateTime(2026, 11, 30, 9, 2, 0, DateTimeKind.Utc), ann.FirstJoin);
        Assert.Equal(600, people.Single(p => p.Name == "Dial-in").Seconds); // second page read
        Assert.Single(handler.Messages, m => m.Url.Contains("login.microsoftonline.com")); // token cached
    }

    [Fact]
    public async Task Graph_ReadsChatAndChannelMessages_AsPlainText()
    {
        var creds = new TeamsCredentials($"tenant-{Guid.NewGuid():N}", "client", "secret");
        var handler = new FakeHttp(r => r.RequestUri!.AbsoluteUri switch
        {
            var u when u.Contains("login.microsoftonline.com") => Json("""{"access_token":"gtok","expires_in":3600}"""),
            var u when u.Contains("/chats/") => Json("""{"value":[{"id":"1","messageType":"message","createdDateTime":"2026-11-30T09:10:00Z","from":{"user":{"id":"u1","displayName":"Ann"}},"body":{"contentType":"html","content":"<p>Hello <b>all</b></p>"},"attachments":[{"contentType":"reference","name":"notes.docx","contentUrl":"https://contoso.sharepoint.com/notes.docx"}]},{"id":"2","messageType":"systemEventMessage","createdDateTime":"2026-11-30T09:11:00Z","body":{"contentType":"html","content":"<systemEventMessage/>"}},{"id":"3","messageType":"message","createdDateTime":"2026-11-29T09:00:00Z","from":{"user":{"id":"u1","displayName":"Ann"}},"body":{"contentType":"text","content":"yesterday"}},{"id":"4","messageType":"message","createdDateTime":"2026-11-30T09:12:00Z","deletedDateTime":"2026-11-30T09:13:00Z","from":{"user":{"id":"u2","displayName":"Ben"}},"body":{"contentType":"html","content":""}}]}"""),
            var u when u.Contains("/channels/") && u.Contains("/messages") => Json("""{"value":[{"id":"10","messageType":"message","createdDateTime":"2026-11-30T08:00:00Z","subject":"Revision","from":{"user":{"id":"t1","displayName":"Teacher"}},"body":{"contentType":"html","content":"Quiz on <b>Monday</b>"},"replies":[{"id":"11","replyToId":"10","messageType":"message","createdDateTime":"2026-11-30T08:05:00Z","from":{"user":{"id":"u1","displayName":"Ann"}},"body":{"contentType":"text","content":"Which chapters?"}}]}]}"""),
            _ => new HttpResponseMessage(HttpStatusCode.NotFound)
        });
        var graph = new TeamsGraphClient(new HttpClient(handler));
        var chat = await graph.ChatMessagesAsync(creds, "19:meeting_x@thread.v2", new DateTime(2026, 11, 30, 8, 0, 0, DateTimeKind.Utc), new DateTime(2026, 11, 30, 22, 0, 0, DateTimeKind.Utc));
        Assert.Equal(["1", "2", "4"], chat.Select(m => m.Id).ToArray()); // yesterday's message is outside the class
        Assert.Equal(("Ann", "Hello all"), (chat[0].SenderName, chat[0].Body));
        Assert.Equal("notes.docx", Assert.Single(chat[0].Attachments).Name);
        Assert.True(chat[1].IsSystem);
        Assert.True(chat[2].Deleted);
        Assert.Contains("lastModifiedDateTime%20gt%202026-11-30T08%3A00%3A00Z", handler.Messages.Single(m => m.Url.Contains("/chats/")).Url);

        var channel = await graph.ChannelMessagesAsync(creds, Guid.NewGuid().ToString(), "19:c@thread.tacv2", null);
        Assert.Equal(("Revision\nQuiz on Monday", null), (channel[0].Body, channel[0].ReplyToId));
        Assert.Equal(("Which chapters?", "10"), (channel[1].Body, channel[1].ReplyToId));
    }

    [Fact]
    public async Task Graph_ExplainsRefusals()
    {
        var creds = new TeamsCredentials($"tenant-{Guid.NewGuid():N}", "client", "secret");
        var badSignIn = new TeamsGraphClient(new HttpClient(new FakeHttp(_ => new HttpResponseMessage(HttpStatusCode.Unauthorized)
            { Content = new StringContent("""{"error":"invalid_client","error_description":"AADSTS7000215: Invalid client secret provided.\r\nTrace ID: x"}""") })));
        var ex = await Assert.ThrowsAsync<TeamsGraphException>(() => badSignIn.TestAsync(creds));
        Assert.Contains("AADSTS7000215: Invalid client secret provided.", ex.Message);
        Assert.DoesNotContain("Trace ID", ex.Message);

        var forbidden = new TeamsGraphClient(new HttpClient(new FakeHttp(r => r.RequestUri!.Host.StartsWith("login")
            ? Json("""{"access_token":"gtok","expires_in":3600}""")
            : new HttpResponseMessage(HttpStatusCode.Forbidden) { Content = new StringContent("""{"error":{"code":"Forbidden","message":"No application access policy found for this app."}}""") })));
        var refused = await Assert.ThrowsAsync<TeamsGraphException>(() => forbidden.AttendanceAsync(creds with { DirectoryTenantId = $"t-{Guid.NewGuid():N}" }, Organizer, "m", DateTime.UtcNow, DateTime.UtcNow));
        Assert.Equal(403, refused.Status);
        Assert.Contains("No application access policy found", refused.Message);
        Assert.Contains("application access policy", refused.Message);
    }

    private static TeamsStudent Student(string name, string? email, string username, string? registration)
        => new(Guid.NewGuid(), Guid.NewGuid(), name, email, username, registration);

    private static TeamsAttendee Person(string? oid = null, string? email = null, string? name = null) => new(oid, email, null, name, 600, null, "Attendee");

    private static HttpResponseMessage Json(string json) => new(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    private sealed class FakeHttp(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public List<(string Url, string? Authorization)> Messages { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Messages.Add((request.RequestUri!.AbsoluteUri, request.Headers.Authorization?.ToString()));
            return Task.FromResult(respond(request));
        }
    }
}
