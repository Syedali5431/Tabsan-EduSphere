using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tabsan.EduSphere.Application.Insights;
using Tabsan.EduSphere.Domain.Academic;
using Tabsan.EduSphere.Domain.Assignments;
using Tabsan.EduSphere.Domain.Attendance;
using Tabsan.EduSphere.Domain.Enums;
using Tabsan.EduSphere.Domain.Identity;
using Tabsan.EduSphere.Domain.Tenancy;
using Tabsan.EduSphere.Infrastructure.Persistence;
using Tabsan.EduSphere.IntegrationTests.Infrastructure;

namespace Tabsan.EduSphere.IntegrationTests;

/// <summary>
/// Students at risk and the report builder through the real API and database: the risk check of a course from its attendance,
/// work and activity, follow-ups and who may see them; every report source with every column (so each query runs in SQL),
/// filters, grouping, each person's scope, saved and shared reports, downloads and scheduled sending.
/// </summary>
[Collection(EduSphereCollection.Name)]
public class InsightsIntegrationTests
{
    private readonly EduSphereWebFactory _factory;

    public InsightsIntegrationTests(EduSphereWebFactory factory) => _factory = factory;

    private sealed record Seed(Guid OfferingId, string CourseCode, Guid TeacherId, Guid SamProfile, Guid SamUser, Guid GitaProfile, string Suffix);

    /// <summary>A course running now taught by a new teacher: Sam rarely attends and hands nothing in; Gita attends and does well.</summary>
    private async Task<Seed> SeedAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var suffix = Guid.NewGuid().ToString("N")[..6];
        var now = DateTime.UtcNow;
        var studentRole = db.Roles.First(r => r.Name == "Student");
        var facultyRole = db.Roles.First(r => r.Name == "Faculty");

        var department = new Department($"IN Dept {suffix}", $"IND{suffix}", InstitutionType.College);
        var program = new AcademicProgram($"IN Program {suffix}", $"INP{suffix}", department.Id, 4);
        var semester = new Semester($"IN Sem {suffix}", now.Date.AddDays(-30), now.Date.AddDays(60));
        var code = $"INC{suffix}";
        var course = new Course($"IN Course {suffix}", code, 3, department.Id);
        var offering = new CourseOffering(course.Id, semester.Id, 40);
        offering.SetInstitutionScope(InstitutionType.College, null, null);
        var teacher = new User($"in_t_{suffix}", "integration-hash", facultyRole.Id, $"in_t_{suffix}@tabsan.local");
        teacher.UpdateFullName($"IN Teacher {suffix}");
        offering.AssignFaculty(teacher.Id);
        db.AddRange(department, program, semester, course, offering, teacher);

        (User User, StudentProfile Profile) Student(string name, int i)
        {
            var user = new User($"in_{i}_{suffix}", "integration-hash", studentRole.Id, $"in_{i}_{suffix}@tabsan.local");
            user.UpdateFullName($"{name} {suffix}");
            var profile = new StudentProfile(user.Id, $"IN-{suffix}-{i}", program.Id, department.Id, now.Date.AddYears(-1));
            db.AddRange(user, profile, new Enrollment(profile.Id, offering.Id));
            return (user, profile);
        }
        var sam = Student("Sam", 1);
        var gita = Student("Gita", 2);
        gita.User.RecordLogin();

        for (var d = 0; d < 10; d++)
        {
            var date = now.Date.AddDays(-20 + d);
            db.Add(new AttendanceRecord(sam.Profile.Id, offering.Id, date, d < 4 ? AttendanceStatus.Present : AttendanceStatus.Absent, teacher.Id));
            db.Add(new AttendanceRecord(gita.Profile.Id, offering.Id, date, AttendanceStatus.Present, teacher.Id));
        }
        foreach (var title in new[] { "Essay", "Lab report" })
        {
            var a = new Assignment(offering.Id, $"IN {title} {suffix}", null, now.AddDays(-5), 10);
            a.Publish();
            db.Add(a);
            var sub = new AssignmentSubmission(a.Id, gita.Profile.Id, null, "My work");
            sub.Grade(9, "Good", teacher.Id);
            db.Add(sub);
        }
        await db.SaveChangesAsync();
        return new Seed(offering.Id, code, teacher.Id, sam.Profile.Id, sam.User.Id, gita.Profile.Id, suffix);
    }

    private HttpClient Client(string role, Guid? userId = null, Guid? tenantId = null)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            JwtTestHelper.GenerateToken(role, (userId ?? Guid.NewGuid()).ToString(), tenantId: tenantId?.ToString()));
        return client;
    }

    [Fact]
    public async Task SuperAdmins_SeeEverySchool_WithItsName()
    {
        var seed = await SeedAsync();
        string school;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            school = $"IN School {seed.Suffix}";
            var tenant = new Tenant($"INT{seed.Suffix}", school);
            var campus = new Campus(tenant.Id, $"INC{seed.Suffix}", $"IN Campus {seed.Suffix}");
            db.AddRange(tenant, campus);
            var offering = await db.CourseOfferings.SingleAsync(o => o.Id == seed.OfferingId);
            offering.SetInstitutionScope(InstitutionType.College, tenant.Id, campus.Id);
            await db.SaveChangesAsync();
        }
        // A super admin whose own school is another one.
        var superAdmin = Client("SuperAdmin", tenantId: Guid.NewGuid());
        Assert.True((await superAdmin.GetAsync($"api/v1/at-risk/offerings/{seed.OfferingId}")).IsSuccessStatusCode);
        var overview = await superAdmin.GetFromJsonAsync<JsonElement>("api/v1/at-risk/overview");
        var row = overview.GetProperty("courses").EnumerateArray().Single(c => c.GetProperty("offeringId").GetGuid() == seed.OfferingId);
        Assert.Equal(school, row.GetProperty("school").GetString());

        var courses = await RunAsync(superAdmin, Run("courses", ["CourseCode", "School"], [new { column = "CourseCode", op = "eq", value = seed.CourseCode }]));
        Assert.Equal(school, courses.GetProperty("rows")[0][1].GetString());
        var bySchool = await RunAsync(superAdmin, Run("enrolments", ["Student"], [new { column = "School", op = "eq", value = school }], groupBy: "School"));
        Assert.Equal((school, 2), (bySchool.GetProperty("rows")[0][0].GetString(), bySchool.GetProperty("rows")[0][1].GetInt32()));

        // Admins and teachers of another school still see none of it.
        Assert.Equal(HttpStatusCode.Forbidden, (await Client("Admin", tenantId: Guid.NewGuid()).GetAsync($"api/v1/at-risk/offerings/{seed.OfferingId}")).StatusCode);
        Assert.Equal(0, (await RunAsync(Client("Faculty", tenantId: Guid.NewGuid()), Run("courses", ["CourseCode"], [new { column = "CourseCode", op = "eq", value = seed.CourseCode }]))).GetProperty("totalRows").GetInt32());
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Students at risk
    // ═════════════════════════════════════════════════════════════════════════

    [Fact]
    public async Task AtRisk_ChecksTheCourse_FollowUps_AndWhoMaySee()
    {
        var seed = await SeedAsync();
        var teacher = Client("Faculty", seed.TeacherId);

        var course = await teacher.GetFromJsonAsync<JsonElement>($"api/v1/at-risk/offerings/{seed.OfferingId}");
        var students = course.GetProperty("students").EnumerateArray().ToList();
        Assert.Equal(2, students.Count);
        var sam = students[0];
        Assert.Equal(seed.SamProfile, sam.GetProperty("studentProfileId").GetGuid());
        Assert.Equal("High", sam.GetProperty("level").GetString());
        var reasons = sam.GetProperty("reasons").EnumerateArray().Select(r => r.GetProperty("key").GetString()).ToList();
        Assert.Contains("attendance", reasons);
        Assert.Contains("missing", reasons);
        Assert.DoesNotContain("inactive", reasons); // they joined today: inactivity counts from when a student joined
        Assert.Equal(40m, sam.GetProperty("attendancePercent").GetDecimal());
        Assert.Equal(2, sam.GetProperty("missingWork").GetInt32());
        var gita = students[1];
        Assert.Equal(("Low", 0, 90m), (gita.GetProperty("level").GetString(), gita.GetProperty("score").GetInt32(), gita.GetProperty("averageGrade").GetDecimal()));
        Assert.Equal(1, course.GetProperty("high").GetInt32());

        // Follow-up: a low-risk student cannot be marked; Sam can, and it shows.
        Assert.Equal(HttpStatusCode.BadRequest, (await teacher.PostAsJsonAsync($"api/v1/at-risk/offerings/{seed.OfferingId}/students/{seed.GitaProfile}/acknowledge", new { note = "x" })).StatusCode);
        var ack = await teacher.PostAsJsonAsync($"api/v1/at-risk/offerings/{seed.OfferingId}/students/{seed.SamProfile}/acknowledge", new { note = "Called home" });
        Assert.True(ack.IsSuccessStatusCode, await ack.Content.ReadAsStringAsync());
        var again = await teacher.GetFromJsonAsync<JsonElement>($"api/v1/at-risk/offerings/{seed.OfferingId}");
        Assert.Equal("Called home", again.GetProperty("students")[0].GetProperty("acknowledgedNote").GetString());
        Assert.StartsWith("IN Teacher", again.GetProperty("students")[0].GetProperty("acknowledgedBy").GetString());

        // Another teacher and students cannot see it.
        Assert.Equal(HttpStatusCode.Forbidden, (await Client("Faculty").GetAsync($"api/v1/at-risk/offerings/{seed.OfferingId}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Client("Student").GetAsync($"api/v1/at-risk/overview")).StatusCode);

        // The teacher's overview lists the course from the kept checks; the scheduled check tells nobody (the teacher saw it).
        var overview = await teacher.GetFromJsonAsync<JsonElement>("api/v1/at-risk/overview");
        var row = overview.GetProperty("courses").EnumerateArray().Single(c => c.GetProperty("offeringId").GetGuid() == seed.OfferingId);
        Assert.Equal((1, 2), (row.GetProperty("high").GetInt32(), row.GetProperty("enrolled").GetInt32()));
        Assert.Equal(HttpStatusCode.OK, (await Client("SuperAdmin").PostAsync("api/v1/at-risk/refresh", null)).StatusCode);
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var flag = await db.StudentRiskFlags.AsNoTracking().SingleAsync(f => f.OfferingId == seed.OfferingId && f.StudentProfileId == seed.SamProfile);
        Assert.Equal(Tabsan.EduSphere.Domain.Insights.RiskLevel.High, flag.NotifiedLevel);
        Assert.False(await db.NotificationRecipients.AnyAsync(r => r.RecipientUserId == seed.TeacherId && r.Notification.Title == "Students at risk"));
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Report builder
    // ═════════════════════════════════════════════════════════════════════════

    private static object Run(string source, string[] columns, object[]? filters = null, string? groupBy = null, string? sortColumn = null, bool sortDescending = false)
        => new { source, columns, filters = filters ?? [], groupBy, sortColumn, sortDescending, aggregate = "avg" };

    private static async Task<JsonElement> RunAsync(HttpClient client, object request)
    {
        var response = await client.PostAsJsonAsync("api/v1/report-builder/run?take=1000", request);
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, body);
        return JsonDocument.Parse(body).RootElement;
    }

    [Fact]
    public async Task ReportBuilder_EverySourceRunsInSql_WithFiltersGroupingAndScope()
    {
        var seed = await SeedAsync();
        var admin = Client("SuperAdmin");
        var teacher = Client("Faculty", seed.TeacherId);
        // Students at risk rows come from the kept checks.
        Assert.True((await teacher.GetAsync($"api/v1/at-risk/offerings/{seed.OfferingId}")).IsSuccessStatusCode);

        foreach (var source in ReportSources.All)
        {
            object[] filters = source.Column("CourseCode") is not null
                ? [new { column = "CourseCode", op = "eq", value = seed.CourseCode }]
                : [new { column = "RegistrationNumber", op = "starts", value = $"IN-{seed.Suffix}" }];
            var run = await RunAsync(admin, Run(source.Key, source.Columns.Select(c => c.Key).ToArray(), filters, sortColumn: source.Columns[^1].Key, sortDescending: true));
            Assert.Equal(source.Columns.Count, run.GetProperty("columns").GetArrayLength());
            var expected = source.Key switch { "students" or "enrolments" or "at_risk" => 2, "attendance" => 20, "submissions" => 2, "courses" => 1, _ => 0 };
            Assert.True(expected == run.GetProperty("totalRows").GetInt32(), $"{source.Key}: {run.GetProperty("totalRows").GetInt32()} rows");
        }

        // Values: attendance %, work handed in and the average mark per enrolment.
        var enrolments = await RunAsync(admin, Run("enrolments", ["RegistrationNumber", "AttendancePercent", "HandedIn", "AverageMark", "Teacher"],
            [new { column = "CourseCode", op = "eq", value = seed.CourseCode }], sortColumn: "RegistrationNumber"));
        var rows = enrolments.GetProperty("rows").EnumerateArray().ToList();
        Assert.Equal(40m, rows[0][1].GetDecimal());
        Assert.Equal(JsonValueKind.Null, rows[0][3].ValueKind);
        Assert.Equal((100m, 2, 90m), (rows[1][1].GetDecimal(), rows[1][2].GetInt32(), rows[1][3].GetDecimal()));
        Assert.StartsWith("IN Teacher", rows[1][4].GetString());

        // Filters on computed columns and grouping with counts.
        var low = await RunAsync(admin, Run("enrolments", ["Student"], [new { column = "CourseCode", op = "eq", value = seed.CourseCode }, new { column = "AttendancePercent", op = "lt", value = "75" }]));
        Assert.Equal(1, low.GetProperty("totalRows").GetInt32());
        var grouped = await RunAsync(admin, Run("attendance", ["Student"], [new { column = "CourseCode", op = "eq", value = seed.CourseCode }], groupBy: "Status"));
        Assert.True(grouped.GetProperty("grouped").GetBoolean());
        var groups = grouped.GetProperty("rows").EnumerateArray().ToDictionary(r => r[0].GetString()!, r => r[1].GetInt32());
        Assert.Equal((14, 6), (groups["Present"], groups["Absent"]));
        var recent = await RunAsync(admin, Run("attendance", ["Date"], [new { column = "CourseCode", op = "eq", value = seed.CourseCode }, new { column = "Date", op = "lastdays", value = "15" }]));
        Assert.InRange(recent.GetProperty("totalRows").GetInt32(), 8, 12);

        // A bad filter is refused; teachers see their own course, other teachers none of it.
        var bad = await admin.PostAsJsonAsync("api/v1/report-builder/run", Run("students", ["Name"], [new { column = "Cgpa", op = "gt", value = "lots" }]));
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);
        var mine = await RunAsync(teacher, Run("courses", ["CourseCode", "Enrolled"]));
        Assert.Equal([seed.CourseCode.ToUpperInvariant()], mine.GetProperty("rows").EnumerateArray().Select(r => r[0].GetString()));
        Assert.Equal(2, mine.GetProperty("rows")[0][1].GetInt32());
        var teacherStudents = await RunAsync(teacher, Run("students", ["RegistrationNumber"]));
        Assert.Equal(2, teacherStudents.GetProperty("totalRows").GetInt32());
        var stranger = Client("Faculty");
        Assert.Equal(0, (await RunAsync(stranger, Run("attendance", ["Student"], [new { column = "CourseCode", op = "eq", value = seed.CourseCode }]))).GetProperty("totalRows").GetInt32());
        Assert.Equal(HttpStatusCode.Forbidden, (await Client("Student").PostAsJsonAsync("api/v1/report-builder/run", Run("students", ["Name"]))).StatusCode);
    }

    [Fact]
    public async Task ReportBuilder_SavedSharedDownloadedAndScheduled()
    {
        var seed = await SeedAsync();
        var teacher = Client("Faculty", seed.TeacherId);
        var created = await teacher.PostAsJsonAsync("api/v1/report-builder/reports", new
        {
            name = $"Low attendance {seed.Suffix}", description = "Who to call", source = "enrolments",
            columns = new[] { "Student", "CourseCode", "AttendancePercent" },
            filters = new[] { new { column = "AttendancePercent", op = "lt", value = "75" } },
            sortColumn = "AttendancePercent", sortDescending = false, aggregate = "avg", sharedWithRoles = new[] { "Faculty" }, schedule = "Daily"
        });
        var body = await created.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = JsonDocument.Parse(body).RootElement.GetProperty("id").GetGuid();

        var run = await teacher.GetFromJsonAsync<JsonElement>($"api/v1/report-builder/reports/{id}/run");
        Assert.Equal(1, run.GetProperty("totalRows").GetInt32());
        Assert.StartsWith("Sam", run.GetProperty("rows")[0][0].GetString());

        // Downloads.
        var csv = await teacher.GetAsync($"api/v1/report-builder/reports/{id}/export?format=csv");
        Assert.Equal("text/csv", csv.Content.Headers.ContentType!.MediaType);
        Assert.Contains("Attendance %", await csv.Content.ReadAsStringAsync());
        var xlsx = await teacher.GetAsync($"api/v1/report-builder/reports/{id}/export?format=xlsx");
        Assert.Equal((byte)'P', (await xlsx.Content.ReadAsByteArrayAsync())[0]); // a zip
        var pdf = await teacher.GetAsync($"api/v1/report-builder/reports/{id}/export?format=pdf");
        Assert.True(pdf.IsSuccessStatusCode, await pdf.Content.ReadAsStringAsync());
        Assert.StartsWith("%PDF", System.Text.Encoding.ASCII.GetString((await pdf.Content.ReadAsByteArrayAsync())[..4]));

        // Another teacher sees it in the list and runs it with their own scope; cannot change or delete it; copies it.
        var colleague = Client("Faculty");
        var list = await colleague.GetFromJsonAsync<JsonElement>("api/v1/report-builder/reports");
        Assert.Contains(list.EnumerateArray(), r => r.GetProperty("id").GetGuid() == id && !r.GetProperty("isOwner").GetBoolean());
        Assert.Equal(0, (await colleague.GetFromJsonAsync<JsonElement>($"api/v1/report-builder/reports/{id}/run")).GetProperty("totalRows").GetInt32());
        Assert.Equal(HttpStatusCode.Forbidden, (await colleague.DeleteAsync($"api/v1/report-builder/reports/{id}")).StatusCode);
        var copy = await colleague.PostAsync($"api/v1/report-builder/reports/{id}/copy", null);
        Assert.Equal(HttpStatusCode.Created, copy.StatusCode);
        // Admins it was not shared with do not see it.
        Assert.Equal(HttpStatusCode.NotFound, (await Client("Admin").GetAsync($"api/v1/report-builder/reports/{id}")).StatusCode);

        // The daily schedule runs as the teacher and tells them.
        using (var scope = _factory.Services.CreateScope())
        {
            var service = scope.ServiceProvider.GetRequiredService<ReportBuilderService>();
            Assert.True(await service.SendDueAsync(DateTime.UtcNow.AddDays(1).AddMinutes(5)) >= 1);
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var saved = await db.CustomReports.AsNoTracking().SingleAsync(r => r.Id == id);
            Assert.NotNull(saved.LastSentAt);
            Assert.True(saved.NextSendAt > DateTime.UtcNow.AddDays(1).AddMinutes(5));
            Assert.True(await db.NotificationRecipients.AnyAsync(r => r.RecipientUserId == seed.TeacherId && r.Notification.Title == $"Report: Low attendance {seed.Suffix}"));
        }

        Assert.Equal(HttpStatusCode.NoContent, (await teacher.DeleteAsync($"api/v1/report-builder/reports/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await teacher.GetAsync($"api/v1/report-builder/reports/{id}")).StatusCode);
    }
}
