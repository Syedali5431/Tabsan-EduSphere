using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tabsan.EduSphere.Domain.Academic;
using Tabsan.EduSphere.Domain.Enums;
using Tabsan.EduSphere.Domain.Identity;
using Tabsan.EduSphere.Domain.Messaging;
using Tabsan.EduSphere.Domain.Tenancy;
using Tabsan.EduSphere.Infrastructure.Persistence;
using Tabsan.EduSphere.IntegrationTests.Infrastructure;

namespace Tabsan.EduSphere.IntegrationTests;

/// <summary>
/// Message safeguarding through the real API and database: a watch word flags a pupil's message for the school's admins; a
/// teacher reports a reply; the admin opens the report (with the messages around it) and closes it, hiding the message and
/// pausing the pupil, who then cannot send; the conversation shows the message was removed; the school's settings; and
/// teachers, students and other schools' admins kept out.
/// </summary>
[Collection(EduSphereCollection.Name)]
public class MessageSafeguardingIntegrationTests
{
    private readonly EduSphereWebFactory _factory;

    public MessageSafeguardingIntegrationTests(EduSphereWebFactory factory) => _factory = factory;

    private sealed record Seed(Guid Tenant, Guid Teacher, Guid Ali, Guid Admin, Guid OtherAdmin, Guid OtherTenant);

    private HttpClient Client(string role, Guid userId, Guid tenant)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", JwtTestHelper.GenerateToken(role, userId.ToString(), tenantId: tenant.ToString()));
        return client;
    }

    private async Task<Seed> SeedAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var s = Guid.NewGuid().ToString("N")[..6];
        int Role(string name) => db.Roles.First(r => r.Name == name).Id;
        var tenant = new Tenant($"SGT{s}", $"Safeguarding Tenant {s}");
        var campus = new Campus(tenant.Id, $"SGK{s}", $"Safeguarding Campus {s}");
        var otherTenant = new Tenant($"SGO{s}", $"Other Tenant {s}");
        var otherCampus = new Campus(otherTenant.Id, $"SGC{s}", $"Other Campus {s}");
        User Person(string key, string role, string name, Guid tenantId, Guid? campusId)
        {
            var u = new User($"sg_{key}_{s}", "integration-hash", Role(role), $"sg_{key}_{s}@tabsan.local");
            u.UpdateFullName($"{name} {s}");
            u.SetTenantCampus(tenantId, campusId);
            return u;
        }
        var department = new Department($"Safeguarding Dept {s}", $"SGD{s}", InstitutionType.School);
        department.SetTenantCampus(tenant.Id, campus.Id);
        var program = new AcademicProgram($"Safeguarding Program {s}", $"SGP{s}", department.Id, 10);
        var semester = new Semester($"Safeguarding Term {s}", DateTime.UtcNow.Date.AddDays(-10), DateTime.UtcNow.Date.AddDays(90));
        var course = new Course($"English {s}", $"SG{s}".ToUpperInvariant(), 3, department.Id);
        var teacher = Person("t", "Faculty", "Ms Khan", tenant.Id, campus.Id);
        var admin = Person("a", "Admin", "Mr Shah", tenant.Id, campus.Id);
        var otherAdmin = Person("o", "Admin", "Ms Other", otherTenant.Id, otherCampus.Id);
        var ali = Person("ali", "Student", "Ali", tenant.Id, campus.Id);
        var profile = new StudentProfile(ali.Id, $"SG-1-{s}", program.Id, department.Id, DateTime.UtcNow.Date);
        var offering = new CourseOffering(course.Id, semester.Id, 40, teacher.Id);
        offering.SetInstitutionScope(InstitutionType.School, tenant.Id, campus.Id);
        db.AddRange(tenant, campus, otherTenant, otherCampus, department, program, semester, course, teacher, admin, otherAdmin, ali, profile, offering,
            new Enrollment(profile.Id, offering.Id), new AdminDepartmentAssignment(admin.Id, department.Id), new FacultyDepartmentAssignment(teacher.Id, department.Id));
        await db.SaveChangesAsync();
        return new Seed(tenant.Id, teacher.Id, ali.Id, admin.Id, otherAdmin.Id, otherTenant.Id);
    }

    private static async Task<JsonElement> OkJson(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{(int)response.StatusCode}: {text}");
        return JsonDocument.Parse(text).RootElement.Clone();
    }

    [Fact]
    public async Task FlaggedAndReportedMessages_AreReviewed_HiddenAndTheWriterPaused()
    {
        var seed = await SeedAsync();
        var ali = Client("Student", seed.Ali, seed.Tenant);
        var teacher = Client("Faculty", seed.Teacher, seed.Tenant);
        var admin = Client("Admin", seed.Admin, seed.Tenant);

        // A watch word flags Ali's first message.
        var started = await OkJson(await ali.PostAsJsonAsync("api/v1/messages/conversations",
            new { recipientIds = new[] { seed.Teacher }, subject = "Help", body = "I feel so alone, I want to die" }));
        var conversation = started.GetProperty("conversationIds")[0].GetGuid();
        var thread = await OkJson(await teacher.GetAsync($"api/v1/messages/conversations/{conversation}"));
        var reply = await OkJson(await ali.PostAsJsonAsync($"api/v1/messages/conversations/{conversation}/messages", new { body = "You are useless, Miss" }));
        var replyId = reply.GetProperty("id").GetGuid();

        // The teacher reports the reply; Ali cannot report his own.
        Assert.Equal(HttpStatusCode.BadRequest, (await ali.PostAsJsonAsync($"api/v1/messages/conversations/{conversation}/messages/{replyId}/report", new { reason = "Bullying" })).StatusCode);
        await OkJson(await teacher.PostAsJsonAsync($"api/v1/messages/conversations/{conversation}/messages/{replyId}/report", new { reason = "Bullying", note = "Rude" }));

        // Only the school's admins see the reports.
        Assert.Equal(HttpStatusCode.Forbidden, (await teacher.GetAsync("api/v1/messages/safeguarding/reports")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await ali.GetAsync("api/v1/messages/safeguarding/settings")).StatusCode);
        var queue = await OkJson(await admin.GetAsync("api/v1/messages/safeguarding/reports"));
        var reports = queue.GetProperty("reports").EnumerateArray().ToList();
        Assert.Equal(2, reports.Count);
        var flagged = reports.Single(r => r.GetProperty("reason").GetString() == "WatchWords");
        Assert.Equal("want to die", flagged.GetProperty("matchedWords").GetString());
        var reported = reports.Single(r => r.GetProperty("reason").GetString() == "Bullying");
        var reportId = reported.GetProperty("id").GetGuid();
        var other = Client("Admin", seed.OtherAdmin, seed.OtherTenant);
        Assert.Empty((await OkJson(await other.GetAsync("api/v1/messages/safeguarding/reports"))).GetProperty("reports").EnumerateArray());
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync($"api/v1/messages/safeguarding/reports/{reportId}")).StatusCode);

        var detail = await OkJson(await admin.GetAsync($"api/v1/messages/safeguarding/reports/{reportId}"));
        var context = detail.GetProperty("messages").EnumerateArray().ToList();
        Assert.Equal(2, context.Count);
        Assert.True(context[1].GetProperty("isReported").GetBoolean());
        Assert.True(context[0].GetProperty("hasReports").GetBoolean()); // the flagged one

        await OkJson(await admin.PostAsJsonAsync($"api/v1/messages/safeguarding/reports/{reportId}/review",
            new { outcome = "concern", note = "Spoke with Ali and his parents.", hideMessage = true, pauseDays = 2 }));
        var after = await OkJson(await teacher.GetAsync($"api/v1/messages/conversations/{conversation}"));
        var removed = after.GetProperty("messages").EnumerateArray().Single(m => m.GetProperty("id").GetGuid() == replyId);
        Assert.Equal(("", true), (removed.GetProperty("body").GetString(), removed.GetProperty("removed").GetBoolean()));
        var inbox = await OkJson(await teacher.GetAsync("api/v1/messages/conversations"));
        Assert.True(inbox.EnumerateArray().Single(c => c.GetProperty("id").GetGuid() == conversation).GetProperty("lastRemoved").GetBoolean());

        var paused = await ali.PostAsJsonAsync($"api/v1/messages/conversations/{conversation}/messages", new { body = "Sorry" });
        Assert.Equal(HttpStatusCode.Forbidden, paused.StatusCode);
        Assert.Contains("Your messaging is paused until", await paused.Content.ReadAsStringAsync());
        var pauses = (await OkJson(await admin.GetAsync("api/v1/messages/safeguarding/reports"))).GetProperty("pauses").EnumerateArray().ToList();
        var pause = pauses.Single(p => p.GetProperty("userId").GetGuid() == seed.Ali);
        await OkJson(await admin.PostAsync($"api/v1/messages/safeguarding/pauses/{pause.GetProperty("id").GetGuid()}/lift", null));
        await OkJson(await ali.PostAsJsonAsync($"api/v1/messages/conversations/{conversation}/messages", new { body = "Sorry, Miss" }));

        var closed = (await OkJson(await admin.GetAsync("api/v1/messages/safeguarding/reports?closed=true"))).GetProperty("reports").EnumerateArray().ToList();
        Assert.Equal("Concern", closed.Single(r => r.GetProperty("id").GetGuid() == reportId).GetProperty("outcome").GetString());
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.Equal("You are useless, Miss", (await db.ConversationMessages.SingleAsync(m => m.Id == replyId)).Body); // kept for the record
        Assert.True(await db.AuditLogs.AnyAsync(a => a.Action == "MessageReportReviewed" && a.EntityId == reportId.ToString()));
    }

    [Fact]
    public async Task SchoolSettings_ChooseTheWatchWords_AndWhetherStudentsStartConversations()
    {
        var seed = await SeedAsync();
        var admin = Client("Admin", seed.Admin, seed.Tenant);
        var settings = await OkJson(await admin.GetAsync("api/v1/messages/safeguarding/settings"));
        Assert.True(settings.GetProperty("studentsMayStart").GetBoolean());
        Assert.Contains("kill myself", settings.GetProperty("watchWords").GetString());

        await OkJson(await admin.PutAsJsonAsync("api/v1/messages/safeguarding/settings", new { watchWords = "Fight after school", studentsMayStart = false }));
        var ali = Client("Student", seed.Ali, seed.Tenant);
        var refused = await ali.PostAsJsonAsync("api/v1/messages/conversations", new { recipientIds = new[] { seed.Teacher }, subject = "Hi", body = "Hello" });
        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);

        var teacher = Client("Faculty", seed.Teacher, seed.Tenant);
        var started = await OkJson(await teacher.PostAsJsonAsync("api/v1/messages/conversations", new { recipientIds = new[] { seed.Ali }, subject = "Hi", body = "Hello Ali" }));
        var conversation = started.GetProperty("conversationIds")[0].GetGuid();
        await OkJson(await ali.PostAsJsonAsync($"api/v1/messages/conversations/{conversation}/messages", new { body = "There is a fight after school today" }));
        var flagged = (await OkJson(await admin.GetAsync("api/v1/messages/safeguarding/reports"))).GetProperty("reports").EnumerateArray()
            .Single(r => r.GetProperty("senderUserId").GetGuid() == seed.Ali);
        Assert.Equal("fight after school", flagged.GetProperty("matchedWords").GetString());
    }
}
