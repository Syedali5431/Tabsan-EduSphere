using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tabsan.EduSphere.Domain.Academic;
using Tabsan.EduSphere.Domain.Assignments;
using Tabsan.EduSphere.Domain.Attendance;
using Tabsan.EduSphere.Domain.Enums;
using Tabsan.EduSphere.Domain.Identity;
using Tabsan.EduSphere.Domain.Lms;
using Tabsan.EduSphere.Domain.Tenancy;
using Tabsan.EduSphere.Infrastructure.Persistence;
using Tabsan.EduSphere.IntegrationTests.Infrastructure;

namespace Tabsan.EduSphere.IntegrationTests;

/// <summary>Lists show people's names instead of sign-in names, averages are percentages, and a school's timetable speaks of a class.</summary>
[Collection(EduSphereCollection.Name)]
public class NamesAndFiguresIntegrationTests(EduSphereWebFactory factory)
{
    private sealed record Seed(Guid Tenant, Guid Campus, Guid Department, Guid Profile, Guid Offering, Guid Admin, string Student, string Teacher, string Code);

    [Fact]
    public async Task PeopleAreShownAndFoundByName()
    {
        var seed = await SeedAsync();
        var admin = Client(seed);

        Assert.Contains(seed.Student, await admin.GetStringAsync($"api/v1/student?departmentId={seed.Department}"));
        Assert.Contains(seed.Teacher, await admin.GetStringAsync($"api/v1/course/offerings?departmentId={seed.Department}"));
        Assert.Contains(seed.Student, await admin.GetStringAsync($"api/v1/gradebook/{seed.Offering}"));
        Assert.Contains(seed.Student, await admin.GetStringAsync($"api/v1/search?q={Uri.EscapeDataString(seed.Student)}"));
    }

    [Fact]
    public async Task AverageMarks_AreAPercentage_OfTheStudentsWithResults()
    {
        var seed = await SeedAsync();
        var report = await Client(seed).GetFromJsonAsync<JsonElement>($"api/analytics/performance?departmentId={seed.Department}");

        // 8 of 10 and 30 of 50: 80 % and 60 %. The classmate without a result does not count as zero.
        Assert.Equal(70, report.GetProperty("averageMarks").GetDouble());
        Assert.Equal(2, report.GetProperty("students").GetArrayLength());
        Assert.Contains(report.GetProperty("students").EnumerateArray(), s => s.GetRawText().Contains(seed.Student) && s.GetProperty("averageMarks").GetDouble() == 70);
    }

    [Fact]
    public async Task Threads_CountTheirReplies_AndASchoolsTimetableNamesTheClass()
    {
        var seed = await SeedAsync();
        var admin = Client(seed);

        var thread = Assert.Single((await admin.GetFromJsonAsync<JsonElement>($"api/v1/discussion/{seed.Offering}/threads")).EnumerateArray());
        Assert.Equal(2, thread.GetProperty("replyCount").GetInt32());
        Assert.Contains($"Timetable for Class 9 of {seed.Code}P.", await admin.GetStringAsync($"api/v1/timetable/department/{seed.Department}"));
    }

    /// <summary>The portal sends the name of the status, the app its number; both are saved, and both can be corrected.</summary>
    [Theory]
    [InlineData("\"Absent\"", "\"Present\"")]
    [InlineData("2", "1")]
    public async Task Attendance_IsSavedAndCorrected_ByNameAndByNumber(string status, string corrected)
    {
        var seed = await SeedAsync();
        var admin = Client(seed);
        Task<HttpResponseMessage> Send(HttpMethod method, string path, string json)
            => admin.SendAsync(new HttpRequestMessage(method, "api/v1/attendance/" + path) { Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json") });
        var day = DateTime.UtcNow.Date.ToString("yyyy-MM-dd");

        var saved = await Send(HttpMethod.Post, "bulk", $$"""{"courseOfferingId":"{{seed.Offering}}","date":"{{day}}","entries":[{"studentProfileId":"{{seed.Profile}}","status":{{status}}}]}""");
        Assert.True(saved.IsSuccessStatusCode, await saved.Content.ReadAsStringAsync());
        Assert.Equal(AttendanceStatus.Absent, await StatusAsync(seed));
        var enrolment = await EnrolmentIdAsync(seed);   // the id of the enrolment is not a student's, and nothing is saved under it
        var refused = await Send(HttpMethod.Post, "bulk", $$"""{"courseOfferingId":"{{seed.Offering}}","date":"{{day}}","entries":[{"studentProfileId":"{{enrolment}}","status":{{status}}}]}""");
        Assert.Equal(System.Net.HttpStatusCode.BadRequest, refused.StatusCode);
        var changed = await Send(HttpMethod.Put, "correct", $$"""{"courseOfferingId":"{{seed.Offering}}","date":"{{day}}","studentProfileId":"{{seed.Profile}}","newStatus":{{corrected}}}""");
        Assert.True(changed.IsSuccessStatusCode, await changed.Content.ReadAsStringAsync());
        Assert.Equal(AttendanceStatus.Present, await StatusAsync(seed));
    }

    /// <summary>The page offers the exam types that can be saved for the course, and no others.</summary>
    [Fact]
    public async Task ResultTypes_AreTheActiveComponentsOfTheCoursesInstitution()
    {
        var seed = await SeedAsync();
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.AddRange(new ResultComponentRule($"Test {seed.Code}", 10m, 90, true, InstitutionType.School),
                new ResultComponentRule($"Old {seed.Code}", 10m, 91, false, InstitutionType.School),
                new ResultComponentRule($"College {seed.Code}", 10m, 92, true, InstitutionType.College));
            await db.SaveChangesAsync();
        }
        var types = await Client(seed).GetStringAsync($"api/v1/result/types/{seed.Offering}");
        Assert.Contains($"Test {seed.Code}", types);
        Assert.DoesNotContain($"Old {seed.Code}", types);
        Assert.DoesNotContain($"College {seed.Code}", types);
        Assert.Equal(System.Net.HttpStatusCode.Forbidden, (await Client(await SeedAsync()).GetAsync($"api/v1/result/types/{seed.Offering}")).StatusCode);
        using var cleanup = factory.Services.CreateScope();   // the rules count for every course of the shared database
        await cleanup.ServiceProvider.GetRequiredService<ApplicationDbContext>().ResultComponentRules.Where(r => r.Name.EndsWith(seed.Code)).ExecuteDeleteAsync();
    }

    private async Task<Guid> EnrolmentIdAsync(Seed seed)
    {
        using var scope = factory.Services.CreateScope();
        return (await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Enrollments.AsNoTracking().SingleAsync(e => e.StudentProfileId == seed.Profile)).Id;
    }

    private async Task<AttendanceStatus> StatusAsync(Seed seed)
    {
        using var scope = factory.Services.CreateScope();
        return (await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().AttendanceRecords.AsNoTracking().SingleAsync(a => a.StudentProfileId == seed.Profile)).Status;
    }

    private HttpClient Client(Seed seed)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", JwtTestHelper.GenerateToken("Admin", seed.Admin.ToString(),
            institutionType: (int)InstitutionType.School, tenantId: seed.Tenant.ToString(), campusId: seed.Campus.ToString()));
        return client;
    }

    private async Task<Seed> SeedAsync()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var roles = await db.Roles.ToDictionaryAsync(r => r.Name, r => r.Id);
        var s = "NF" + Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        var tenant = new Tenant(s, $"School {s}");
        var campus = new Campus(tenant.Id, $"{s}C", $"Campus {s}");
        var department = new Department($"Dept {s}", $"{s}D", InstitutionType.School);
        department.SetTenantCampus(tenant.Id, campus.Id);
        var program = new AcademicProgram($"Programme {s}", $"{s}P", department.Id, 10);
        var semester = new Semester($"NF Term {s}", DateTime.UtcNow.Date.AddDays(-10), DateTime.UtcNow.Date.AddDays(120));
        var course = new Course($"Course {s}", $"{s}K", 3, department.Id);
        User Person(string role, string? name)
        {
            var user = new User($"{s}_{role}_{Guid.NewGuid():N}"[..30], "integration-hash", roles[role], tenantId: tenant.Id, campusId: campus.Id);
            user.UpdateFullName(name);
            return user;
        }
        var (admin, teacher, student, classmate) = (Person("Admin", null), Person("Faculty", $"Nadia Teacher {s}"), Person("Student", $"Amna Learner {s}"), Person("Student", null));
        var offering = new CourseOffering(course.Id, semester.Id, 30, teacher.Id);
        offering.SetInstitutionScope(InstitutionType.School, tenant.Id, campus.Id);
        var profile = new StudentProfile(student.Id, $"{s}-1", program.Id, department.Id, DateTime.UtcNow.Date);
        var other = new StudentProfile(classmate.Id, $"{s}-2", program.Id, department.Id, DateTime.UtcNow.Date);
        var (quiz, midterm) = (new Result(profile.Id, offering.Id, "Quiz", 8m, 10m), new Result(profile.Id, offering.Id, "Midterm", 30m, 50m));
        quiz.Publish(teacher.Id);
        midterm.Publish(teacher.Id);
        var thread = new DiscussionThread(offering.Id, teacher.Id, $"Homework {s}");
        var timetable = new Timetable(department.Id, program.Id, semester.Id, 9, DateTime.UtcNow);
        timetable.Publish();
        db.AddRange(tenant, campus, department, program, semester, course, admin, teacher, student, classmate, offering, profile, other, quiz, midterm, thread, timetable,
            new Enrollment(profile.Id, offering.Id), new Enrollment(other.Id, offering.Id), new AdminDepartmentAssignment(admin.Id, department.Id),
            new DiscussionReply(thread.Id, student.Id, "One"), new DiscussionReply(thread.Id, teacher.Id, "Two"));
        await db.SaveChangesAsync();
        return new Seed(tenant.Id, campus.Id, department.Id, profile.Id, offering.Id, admin.Id, $"Amna Learner {s}", $"Nadia Teacher {s}", s);
    }
}
