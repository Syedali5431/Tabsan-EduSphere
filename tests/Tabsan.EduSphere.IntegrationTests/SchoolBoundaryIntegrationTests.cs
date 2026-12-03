using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tabsan.EduSphere.Domain.Academic;
using Tabsan.EduSphere.Domain.Enums;
using Tabsan.EduSphere.Domain.Identity;
using Tabsan.EduSphere.Domain.Interfaces;
using Tabsan.EduSphere.Domain.Lms;
using Tabsan.EduSphere.Domain.StudyPlanner;
using Tabsan.EduSphere.Domain.Tenancy;
using Tabsan.EduSphere.Infrastructure.Persistence;
using Tabsan.EduSphere.IntegrationTests.Infrastructure;

namespace Tabsan.EduSphere.IntegrationTests;

/// <summary>Several schools on one server (found by the full check of December 2026): nobody opens or changes another school's records, and within a school students and parents only reach their own.</summary>
[Collection(EduSphereCollection.Name)]
public class SchoolBoundaryIntegrationTests(EduSphereWebFactory factory)
{
    private sealed record School(Guid Tenant, Guid Campus, Guid Department, Guid Program, Guid Course, Guid Offering, Guid Module, Guid Plan,
        Guid Admin, Guid Teacher, Guid StudentUser, Guid Student, Guid ClassmateUser, Guid Classmate, Guid Parent, string Code);

    public static IEnumerable<object[]> Reads() =>
    [
        ["attendance/summary/{student}/{offering}"], ["attendance/by-student/{student}"], ["attendance/by-offering/{offering}"],
        ["result/transcript/{student}"], ["result/transcript/{student}/history"], ["result/by-student/{student}"],
        ["gradebook/{offering}"], ["gradebook/{offering}/template?component=Final"],
        ["lms/modules/{offering}"], ["lms/module/{module}"],
        ["outcomes/attainment/programs/{program}"], ["outcomes/attainment/programs/{program}/export"],
        ["parent-portal/links/{parent}"], ["prerequisite/{course}"], ["prerequisite?departmentId={department}"],
        ["study-plan/plans/{student}"], ["study-plan/plan/{plan}"], ["study-plan/plans/department/{department}"], ["study-plan/recommendations/{student}"],
        ["attendance/below-threshold?tenantId={tenant}"], ["filters/departments?tenantId={tenant}"], ["filters/courses?departmentId={department}"],
        ["filters/students?departmentId={department}"], ["filters/subjects?courseId={course}"], ["account-security/{user}/status"]
    ];

    [Theory]
    [MemberData(nameof(Reads))]
    public async Task AnotherSchoolsRecords_AreRefused(string address)
    {
        var (own, other) = await SeedAsync();
        var url = "api/v1/" + Fill(address, own);
        Assert.Contains((await Client(own, "Admin", own.Admin).GetAsync(url)).StatusCode, new[] { HttpStatusCode.OK, HttpStatusCode.NotFound }); // nothing recorded yet is "not found"
        foreach (var (role, id) in new[] { ("Admin", other.Admin), ("Faculty", other.Teacher), ("Student", other.StudentUser), ("Finance", Guid.NewGuid()), ("Parent", other.Parent) })
            Assert.Equal(HttpStatusCode.Forbidden, (await Client(other, role, id).GetAsync(url)).StatusCode);
    }

    [Fact]
    public async Task AnotherSchoolsRecords_CannotBeChanged()
    {
        var (own, other) = await SeedAsync();
        var admin = Client(other, "Admin", other.Admin);
        var teacher = Client(other, "Faculty", other.Teacher);
        async Task Refused(Task<HttpResponseMessage> call) => Assert.Equal(HttpStatusCode.Forbidden, (await call).StatusCode);
        await Refused(admin.PostAsJsonAsync($"api/v1/account-security/{own.StudentUser}/reset-password", "Newpass-12345"));
        await Refused(teacher.PutAsJsonAsync($"api/v1/gradebook/{own.Offering}/entry", new { courseOfferingId = own.Offering, studentProfileId = own.Student, componentName = "Final", marksObtained = 1, maxMarks = 10 }));
        await Refused(teacher.PostAsync($"api/v1/gradebook/{own.Offering}/publish-all", null));
        await Refused(teacher.PostAsJsonAsync("api/v1/lms/module", new { offeringId = own.Offering, title = "Not mine", weekNumber = 1 })); // the id is only in the body
        await Refused(teacher.DeleteAsync($"api/v1/lms/module/{own.Module}"));
        await Refused(admin.PostAsJsonAsync("api/v1/prerequisite", new { courseId = own.Course, prerequisiteCourseId = other.Course }));
        await Refused(admin.DeleteAsync($"api/v1/study-plan/plan/{own.Plan}"));
        await Refused(teacher.PostAsJsonAsync("api/v1/attendance", new { studentProfileId = own.Student, courseOfferingId = own.Offering, date = DateTime.UtcNow.Date, status = 1 }));
    }

    [Fact]
    public async Task StudentsAndParents_ReachOnlyTheirOwn()
    {
        var (own, _) = await SeedAsync();
        var student = Client(own, "Student", own.StudentUser);
        var classmate = Client(own, "Student", own.ClassmateUser);
        var parent = Client(own, "Parent", own.Parent);
        foreach (var url in new[] { $"api/v1/result/transcript/{own.Student}", $"api/v1/attendance/summary/{own.Student}/{own.Offering}", $"api/v1/study-plan/plans/{own.Student}", $"api/v1/study-plan/plan/{own.Plan}" })
        {
            Assert.Equal(HttpStatusCode.OK, (await student.GetAsync(url)).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await classmate.GetAsync(url)).StatusCode);
        }
        Assert.Equal(HttpStatusCode.OK, (await parent.GetAsync($"api/v1/attendance/summary/{own.Student}/{own.Offering}")).StatusCode); // a linked child
        Assert.Equal(HttpStatusCode.Forbidden, (await parent.GetAsync($"api/v1/attendance/summary/{own.Classmate}/{own.Offering}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await classmate.DeleteAsync($"api/v1/study-plan/plan/{own.Plan}")).StatusCode);
        // The classmate is not enrolled in the course; unpublished material is not there for the student either.
        Assert.Equal(HttpStatusCode.OK, (await student.GetAsync($"api/v1/lms/modules/{own.Offering}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await classmate.GetAsync($"api/v1/lms/modules/{own.Offering}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await student.GetAsync($"api/v1/lms/module/{own.Module}")).StatusCode);
    }

    [Theory]
    [InlineData("filters/campuses")]
    [InlineData("filters/departments")]
    [InlineData("filters/courses")]
    [InlineData("outcomes/programs")]
    public async Task Lists_ShowOnlyTheCallersSchool(string address)
    {
        var (own, other) = await SeedAsync();
        var text = await Client(own, "Admin", own.Admin).GetStringAsync("api/v1/" + address);
        Assert.Contains(own.Code, text);
        Assert.DoesNotContain(other.Code, text);
    }

    [Fact]
    public async Task HelpdeskTickets_StayInTheSchool()
    {
        var (own, other) = await SeedAsync();
        var created = await Client(own, "Student", own.StudentUser).PostAsJsonAsync("api/v1/helpdesk/tickets", new { subject = $"Locker {own.Code}", body = "It is stuck", category = 0 });
        Assert.True(created.IsSuccessStatusCode, await created.Content.ReadAsStringAsync());
        Assert.Contains(own.Code, await Client(own, "Admin", own.Admin).GetStringAsync("api/v1/helpdesk/tickets"));
        Assert.DoesNotContain(own.Code, await Client(other, "Admin", other.Admin).GetStringAsync("api/v1/helpdesk/tickets"));
    }

    [Fact]
    public async Task ChangeRequests_AreSeenAndDecidedInTheSchoolOnly()
    {
        var (own, other) = await SeedAsync();
        var created = await Client(own, "Student", own.StudentUser).PostAsJsonAsync("api/v1/change-requests", new { changeDescription = $"Address {own.Code}", newData = "Street 1", reason = "Moved" });
        Assert.True(created.IsSuccessStatusCode, await created.Content.ReadAsStringAsync());
        var id = (await created.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>()).GetProperty("id").GetGuid();
        Assert.Contains(own.Code, await Client(own, "Admin", own.Admin).GetStringAsync("api/v1/change-requests/pending"));
        Assert.DoesNotContain(own.Code, await Client(other, "Admin", other.Admin).GetStringAsync("api/v1/change-requests/pending"));
        Assert.Equal(HttpStatusCode.OK, (await Client(own, "Student", own.StudentUser).GetAsync($"api/v1/change-requests/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Client(own, "Student", own.ClassmateUser).GetAsync($"api/v1/change-requests/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Client(other, "Admin", other.Admin).GetAsync($"api/v1/change-requests/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Client(other, "Admin", other.Admin).PostAsJsonAsync($"api/v1/change-requests/{id}/approve", "ok")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await Client(own, "Admin", own.Admin).PostAsJsonAsync($"api/v1/change-requests/{id}/approve", "ok")).StatusCode);
    }

    [Fact]
    public async Task ThePagesStartWithACourseOfOnesOwn()
    {
        var (own, other) = await SeedAsync();
        foreach (var (role, id) in new[] { ("SuperAdmin", Guid.NewGuid()), ("Admin", own.Admin), ("Student", own.StudentUser) })
        {
            var answer = await Client(own, role, id).GetAsync("api/v1/course/offerings/my/suggested");
            Assert.True(answer.StatusCode == HttpStatusCode.OK, $"{role}: {answer.StatusCode}");
            Assert.Equal(own.Offering, (await answer.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>()).GetProperty("id").GetGuid());
        }
        Assert.Equal(HttpStatusCode.NoContent, (await Client(other, "Faculty", Guid.NewGuid()).GetAsync("api/v1/course/offerings/my/suggested")).StatusCode); // no course yet
    }

    /// <summary>A course added to a plan or rule, and an approval added to an application, that were saved before: the new row is added, not looked for.</summary>
    [Fact]
    public async Task StudyPlanCourse_IsAddedAndRemoved()
    {
        var (own, _) = await SeedAsync();
        var student = Client(own, "Student", own.StudentUser);
        var added = await student.PostAsJsonAsync($"api/v1/study-plan/plan/{own.Plan}/course", own.Course);
        Assert.True(added.StatusCode == HttpStatusCode.OK, await added.Content.ReadAsStringAsync());
        Assert.Contains($"{own.Course}", await student.GetStringAsync($"api/v1/study-plan/plan/{own.Plan}"));
        Assert.Equal(HttpStatusCode.NoContent, (await student.DeleteAsync($"api/v1/study-plan/plan/{own.Plan}/course/{own.Course}")).StatusCode);
        Assert.DoesNotContain($"{own.Course}", await student.GetStringAsync($"api/v1/study-plan/plan/{own.Plan}"));
    }

    [Fact]
    public async Task DegreeRuleCourse_AndGraduationApproval_AreAddedToSavedOnes()
    {
        var (own, _) = await SeedAsync();
        var rule = DegreeRule.Create(own.Program, 10, 5, 5, 2m);
        var application = GraduationApplication.Create(own.Student, null);
        application.Submit();
        async Task In(Func<IServiceProvider, Task> work) { using var scope = factory.Services.CreateScope(); await work(scope.ServiceProvider); }
        await In(async s => { var db = s.GetRequiredService<ApplicationDbContext>(); db.AddRange(rule, application); await db.SaveChangesAsync(); });
        await In(async s =>
        {
            var rules = s.GetRequiredService<IDegreeAuditRepository>();
            var saved = (await rules.GetRuleByIdAsync(rule.Id))!;
            saved.AddRequiredCourse(own.Course);
            rules.UpdateRule(saved);
            await rules.SaveChangesAsync();
        });
        await In(async s =>
        {
            var applications = s.GetRequiredService<IGraduationRepository>();
            var saved = (await applications.GetByIdAsync(application.Id))!;
            saved.FacultyApprove(own.Teacher, "Fine");
            applications.Update(saved);
            await applications.SaveChangesAsync();
        });
        await In(async s =>
        {
            Assert.Equal(own.Course, Assert.Single((await s.GetRequiredService<IDegreeAuditRepository>().GetRuleByIdAsync(rule.Id))!.RequiredCourses).CourseId);
            Assert.Single((await s.GetRequiredService<IGraduationRepository>().GetByIdAsync(application.Id))!.Approvals);
        });
    }

    private static string Fill(string address, School s) => address.Replace("{tenant}", $"{s.Tenant}").Replace("{department}", $"{s.Department}").Replace("{program}", $"{s.Program}")
        .Replace("{course}", $"{s.Course}").Replace("{offering}", $"{s.Offering}").Replace("{module}", $"{s.Module}").Replace("{plan}", $"{s.Plan}").Replace("{student}", $"{s.Student}")
        .Replace("{parent}", $"{s.Parent}").Replace("{user}", $"{s.StudentUser}");

    private HttpClient Client(School school, string role, Guid userId)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", JwtTestHelper.GenerateToken(role, userId.ToString(),
            studentProfileId: userId == school.StudentUser ? school.Student.ToString() : userId == school.ClassmateUser ? school.Classmate.ToString() : null,
            tenantId: school.Tenant.ToString(), campusId: school.Campus.ToString()));
        return client;
    }

    private async Task<(School Own, School Other)> SeedAsync()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var roles = await db.Roles.ToDictionaryAsync(r => r.Name, r => r.Id);
        var semester = new Semester($"SB Term {Guid.NewGuid():N}"[..16], DateTime.UtcNow.Date.AddDays(-10), DateTime.UtcNow.Date.AddDays(120));
        db.Add(semester);
        School Make()
        {
            var s = "SB" + Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
            var tenant = new Tenant(s, $"School {s}");
            var campus = new Campus(tenant.Id, $"{s}C", $"Campus {s}");
            var department = new Department($"Dept {s}", $"{s}D", InstitutionType.School);
            department.SetTenantCampus(tenant.Id, campus.Id);
            var program = new AcademicProgram($"Programme {s}", $"{s}P", department.Id, 2);
            var course = new Course($"Course {s}", $"{s}K", 3, department.Id);
            User Person(string role) => new($"{s}_{role}_{Guid.NewGuid():N}"[..30], "integration-hash", roles[role], tenantId: tenant.Id, campusId: campus.Id);
            var (admin, teacher, parent, student, classmate) = (Person("Admin"), Person("Faculty"), Person("Parent"), Person("Student"), Person("Student"));
            var offering = new CourseOffering(course.Id, semester.Id, 30, teacher.Id);
            offering.SetInstitutionScope(InstitutionType.School, tenant.Id, campus.Id);
            var profile = new StudentProfile(student.Id, $"{s}-1", program.Id, department.Id, DateTime.UtcNow.Date);
            var other = new StudentProfile(classmate.Id, $"{s}-2", program.Id, department.Id, DateTime.UtcNow.Date);
            var module = new CourseContentModule(offering.Id, $"Week 1 {s}", 1);
            var plan = new StudyPlan(profile.Id, $"Next term {s}");
            db.AddRange(tenant, campus, department, program, course, admin, teacher, parent, student, classmate, offering, profile, other, module, plan,
                new Enrollment(profile.Id, offering.Id), new ParentStudentLink(parent.Id, profile.Id, "Mother"), new AdminDepartmentAssignment(admin.Id, department.Id));
            return new School(tenant.Id, campus.Id, department.Id, program.Id, course.Id, offering.Id, module.Id, plan.Id, admin.Id, teacher.Id, student.Id, profile.Id, classmate.Id, other.Id, parent.Id, s);
        }
        var pair = (Make(), Make());
        await db.SaveChangesAsync();
        return pair;
    }
}
