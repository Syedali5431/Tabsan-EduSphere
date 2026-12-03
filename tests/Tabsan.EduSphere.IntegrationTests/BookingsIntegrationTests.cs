using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tabsan.EduSphere.Application.Community;
using Tabsan.EduSphere.Domain.Academic;
using Tabsan.EduSphere.Domain.Enums;
using Tabsan.EduSphere.Domain.Identity;
using Tabsan.EduSphere.Infrastructure.Persistence;
using Tabsan.EduSphere.IntegrationTests.Infrastructure;

namespace Tabsan.EduSphere.IntegrationTests;

/// <summary>
/// Bookings through the real API and database: a teacher's parent–teacher interview times, a parent booking for each child,
/// moving and cancelling, two parents racing for one time, students' office hours, who may see what, and reminders.
/// </summary>
[Collection(EduSphereCollection.Name)]
public class BookingsIntegrationTests
{
    private readonly EduSphereWebFactory _factory;

    public BookingsIntegrationTests(EduSphereWebFactory factory) => _factory = factory;

    private sealed record Seed(Guid OfferingId, Guid TeacherId, Guid MumId, Guid DadId, Guid AliProfile, Guid AliUser, Guid ZoyaProfile, Guid OutsiderProfile);

    /// <summary>A class taught by a teacher: Ali and Zoya (Mum's children) and Sara (Dad's child) are in it; Omar is not.</summary>
    private async Task<Seed> SeedAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var s = Guid.NewGuid().ToString("N")[..6];
        var now = DateTime.UtcNow;
        var department = new Department($"BK Dept {s}", $"BKD{s}", InstitutionType.School);
        var program = new AcademicProgram($"BK Year 7 {s}", $"BKP{s}", department.Id, 1);
        var semester = new Semester($"BK Term {s}", now.Date.AddDays(-10), now.Date.AddDays(60));
        var course = new Course($"BK English {s}", $"BKC{s}", 1, department.Id);
        var offering = new CourseOffering(course.Id, semester.Id, 30);
        offering.SetInstitutionScope(InstitutionType.School, null, null);
        var role = (string name) => db.Roles.First(r => r.Name == name).Id;
        var teacher = new User($"bk_t_{s}", "integration-hash", role("Faculty"), $"bk_t_{s}@tabsan.local");
        teacher.UpdateFullName($"Ms Khan {s}");
        offering.AssignFaculty(teacher.Id);
        var mum = new User($"bk_mum_{s}", "integration-hash", role("Parent"), $"bk_mum_{s}@tabsan.local");
        mum.UpdateFullName($"Mum {s}");
        var dad = new User($"bk_dad_{s}", "integration-hash", role("Parent"), $"bk_dad_{s}@tabsan.local");
        db.AddRange(department, program, semester, course, offering, teacher, mum, dad);
        StudentProfile Student(string name, bool enrolled)
        {
            var user = new User($"bk_{name}_{s}", "integration-hash", role("Student"), $"bk_{name}_{s}@tabsan.local");
            user.UpdateFullName($"{name} {s}");
            var p = new StudentProfile(user.Id, $"BK-{name}-{s}", program.Id, department.Id, now.Date.AddYears(-1));
            db.AddRange(user, p);
            if (enrolled) db.Add(new Enrollment(p.Id, offering.Id));
            return p;
        }
        var ali = Student("Ali", true);
        var zoya = Student("Zoya", true);
        var sara = Student("Sara", true);
        var omar = Student("Omar", false);
        db.AddRange(new ParentStudentLink(mum.Id, ali.Id, "Mother"), new ParentStudentLink(mum.Id, zoya.Id, "Mother"),
            new ParentStudentLink(dad.Id, sara.Id, "Father"), new ParentStudentLink(dad.Id, omar.Id, "Father"));
        await db.SaveChangesAsync();
        return new Seed(offering.Id, teacher.Id, mum.Id, dad.Id, ali.Id, ali.UserId, zoya.Id, omar.Id);
    }

    private HttpClient Client(string role, Guid userId, Guid? studentProfileId = null)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            JwtTestHelper.GenerateToken(role, userId.ToString(), studentProfileId: studentProfileId?.ToString()));
        return client;
    }

    private static async Task<JsonElement> Json(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, body);
        return JsonDocument.Parse(body).RootElement;
    }

    [Fact]
    public async Task Interviews_ParentsBookMoveAndCancel_TeachersSeeWhoIsComing()
    {
        var seed = await SeedAsync();
        var teacher = Client("Faculty", seed.TeacherId);
        var mum = Client("Parent", seed.MumId);
        var dad = Client("Parent", seed.DadId);
        var start = DateTime.UtcNow.Date.AddDays(3).AddHours(15);

        // The teacher sets up interview times: 4 × 10 minutes with 5 minutes between.
        Assert.Equal(HttpStatusCode.Forbidden, (await Client("Faculty", Guid.NewGuid()).PostAsJsonAsync("api/v1/bookings/schedules",
            new { offeringId = seed.OfferingId, title = "Interviews", audience = "Families" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await teacher.PostAsJsonAsync("api/v1/bookings/schedules",
            new { offeringId = seed.OfferingId, title = "Interviews", audience = "Families", meetingLink = "http://insecure.example" })).StatusCode);
        var schedule = await Json(await teacher.PostAsJsonAsync("api/v1/bookings/schedules",
            new { offeringId = seed.OfferingId, title = "Parent–teacher interviews", details = "Bring the report card.", audience = "Families", location = "Room 12", isOpen = true }));
        var scheduleId = schedule.GetProperty("id").GetGuid();
        Assert.Equal(4, (await Json(await teacher.PostAsJsonAsync($"api/v1/bookings/schedules/{scheduleId}/slots",
            new { from = start, until = start.AddMinutes(55), minutes = 10, gapMinutes = 5 }))).GetInt32());
        Assert.Equal(0, (await Json(await teacher.PostAsJsonAsync($"api/v1/bookings/schedules/{scheduleId}/slots",
            new { from = start, until = start.AddMinutes(25), minutes = 10, gapMinutes = 5 }))).GetInt32()); // overlaps are left out
        Assert.Equal(HttpStatusCode.BadRequest, (await teacher.PostAsJsonAsync($"api/v1/bookings/schedules/{scheduleId}/slots",
            new { from = DateTime.UtcNow.AddDays(-1), until = DateTime.UtcNow, minutes = 10, gapMinutes = 0 })).StatusCode);

        // Mum sees it for both children; Dad only for Sara (Omar is not in the class). Students do not see a family schedule.
        var open = await Json(await mum.GetAsync("api/v1/bookings/open"));
        var forMum = open.GetProperty("schedules").EnumerateArray().Single(x => x.GetProperty("id").GetGuid() == scheduleId);
        Assert.Equal(4, forMum.GetProperty("freeSlots").GetInt32());
        Assert.Equal(2, forMum.GetProperty("for").GetArrayLength());
        var forDad = (await Json(await dad.GetAsync("api/v1/bookings/open"))).GetProperty("schedules").EnumerateArray().Single(x => x.GetProperty("id").GetGuid() == scheduleId);
        Assert.Equal(1, forDad.GetProperty("for").GetArrayLength());
        var aliStudent = Client("Student", seed.AliUser, seed.AliProfile);
        Assert.DoesNotContain((await Json(await aliStudent.GetAsync("api/v1/bookings/open"))).GetProperty("schedules").EnumerateArray(), x => x.GetProperty("id").GetGuid() == scheduleId);
        Assert.Equal(HttpStatusCode.NotFound, (await aliStudent.GetAsync($"api/v1/bookings/schedules/{scheduleId}")).StatusCode);

        var detail = await Json(await mum.GetAsync($"api/v1/bookings/schedules/{scheduleId}"));
        var slots = detail.GetProperty("slots").EnumerateArray().Select(x => x.GetProperty("id").GetGuid()).ToList();
        Assert.Equal(4, slots.Count);

        // Mum must say which child; she books for Ali, then moves Ali's booking.
        Assert.Equal(HttpStatusCode.BadRequest, (await mum.PostAsJsonAsync($"api/v1/bookings/slots/{slots[0]}/book", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await dad.PostAsJsonAsync($"api/v1/bookings/slots/{slots[0]}/book", new { studentProfileId = seed.OutsiderProfile })).StatusCode);
        var first = await Json(await mum.PostAsJsonAsync($"api/v1/bookings/slots/{slots[0]}/book", new { studentProfileId = seed.AliProfile, note = "About reading" }));
        Assert.Equal(("Room 12", "About reading"), (first.GetProperty("location").GetString(), first.GetProperty("note").GetString()));
        var moved = await Json(await mum.PostAsJsonAsync($"api/v1/bookings/slots/{slots[1]}/book", new { studentProfileId = seed.AliProfile }));
        var zoya = await Json(await mum.PostAsJsonAsync($"api/v1/bookings/slots/{slots[0]}/book", new { studentProfileId = seed.ZoyaProfile }));
        // Dad cannot take a booked time; he takes another.
        Assert.Equal(HttpStatusCode.Conflict, (await dad.PostAsJsonAsync($"api/v1/bookings/slots/{slots[1]}/book", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await dad.PostAsJsonAsync($"api/v1/bookings/slots/{slots[2]}/book", new { })).StatusCode);

        // Mum's own view: her two bookings; Dad's booking is hidden from her (only "not free").
        var mine = (await Json(await mum.GetAsync("api/v1/bookings/open"))).GetProperty("myBookings").EnumerateArray().ToList();
        Assert.Equal(2, mine.Count);
        var mumDetail = await Json(await mum.GetAsync($"api/v1/bookings/schedules/{scheduleId}"));
        Assert.DoesNotContain(mumDetail.GetProperty("slots").EnumerateArray(), x => x.GetProperty("id").GetGuid() == slots[2]);
        // The teacher sees everyone, and the booker's notes.
        var teacherDetail = await Json(await teacher.GetAsync($"api/v1/bookings/schedules/{scheduleId}"));
        Assert.True(teacherDetail.GetProperty("canManage").GetBoolean());
        var booked = teacherDetail.GetProperty("slots").EnumerateArray().Where(x => !x.GetProperty("free").GetBoolean()).ToList();
        Assert.Equal(3, booked.Count);
        Assert.StartsWith("Mum", booked[0].GetProperty("booking").GetProperty("bookedBy").GetString());
        var summary = (await Json(await teacher.GetAsync($"api/v1/bookings/courses/{seed.OfferingId}"))).EnumerateArray().Single();
        Assert.Equal((4, 3), (summary.GetProperty("slots").GetInt32(), summary.GetProperty("booked").GetInt32()));

        // Ali sees the interview his mother booked, but only she (or the school) can cancel it.
        var alisView = (await Json(await aliStudent.GetAsync("api/v1/bookings/open"))).GetProperty("myBookings").EnumerateArray()
            .Single(x => x.GetProperty("id").GetGuid() == moved.GetProperty("id").GetGuid());
        Assert.False(alisView.GetProperty("canCancel").GetBoolean());
        Assert.Equal(HttpStatusCode.Forbidden, (await aliStudent.PostAsync($"api/v1/bookings/{moved.GetProperty("id").GetGuid()}/cancel", null)).StatusCode);

        // Cancelling: Dad cannot cancel Mum's booking; Mum cancels Zoya's; the teacher removes Ali's time (Mum is told).
        Assert.Equal(HttpStatusCode.NotFound, (await dad.PostAsync($"api/v1/bookings/{zoya.GetProperty("id").GetGuid()}/cancel", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await mum.PostAsync($"api/v1/bookings/{zoya.GetProperty("id").GetGuid()}/cancel", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await teacher.DeleteAsync($"api/v1/bookings/slots/{slots[1]}")).StatusCode);
        Assert.Empty((await Json(await mum.GetAsync("api/v1/bookings/open"))).GetProperty("myBookings").EnumerateArray());

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var told = await db.NotificationRecipients.Where(r => r.RecipientUserId == seed.MumId).Select(r => r.Notification.Title).ToListAsync();
        Assert.Contains(told, t => t.StartsWith("Cancelled:"));
        var teacherTold = await db.NotificationRecipients.Where(r => r.RecipientUserId == seed.TeacherId).Select(r => r.Notification.Title).ToListAsync();
        Assert.Contains(teacherTold, t => t.StartsWith("Booking moved:"));
        Assert.Contains(teacherTold, t => t.StartsWith("Booking cancelled:"));
        Assert.Single(await db.SlotBookings.Where(b => b.ScheduleId == scheduleId && b.CancelledAt == null).ToListAsync()); // Dad's
    }

    [Fact]
    public async Task OfficeHours_StudentsBook_AndAreRemindedTheDayBefore()
    {
        var seed = await SeedAsync();
        var teacher = Client("Faculty", seed.TeacherId);
        var ali = Client("Student", seed.AliUser, seed.AliProfile);
        var schedule = await Json(await teacher.PostAsJsonAsync("api/v1/bookings/schedules",
            new { offeringId = seed.OfferingId, title = "Office hours", audience = "Students", meetingLink = "https://meet.example/office", isOpen = true }));
        var id = schedule.GetProperty("id").GetGuid();
        var soon = DateTime.UtcNow.AddHours(5);
        await Json(await teacher.PostAsJsonAsync($"api/v1/bookings/schedules/{id}/slots", new { from = soon, until = soon.AddMinutes(30), minutes = 15, gapMinutes = 0 }));
        var open = (await Json(await ali.GetAsync("api/v1/bookings/open"))).GetProperty("schedules").EnumerateArray().Single(x => x.GetProperty("id").GetGuid() == id);
        Assert.Equal(2, open.GetProperty("freeSlots").GetInt32());
        var slot = (await Json(await ali.GetAsync($"api/v1/bookings/schedules/{id}"))).GetProperty("slots")[0].GetProperty("id").GetGuid();
        var booking = await Json(await ali.PostAsJsonAsync($"api/v1/bookings/slots/{slot}/book", new { }));
        Assert.Equal("https://meet.example/office", booking.GetProperty("meetingLink").GetString());
        // Parents do not book a students' schedule.
        Assert.Equal(HttpStatusCode.NotFound, (await Client("Parent", seed.MumId).PostAsJsonAsync($"api/v1/bookings/slots/{slot}/book", new { studentProfileId = seed.AliProfile })).StatusCode);

        // Closing the schedule stops new bookings.
        await Json(await teacher.PutAsJsonAsync($"api/v1/bookings/schedules/{id}", new { offeringId = seed.OfferingId, title = "Office hours", audience = "Students", isOpen = false }));
        var second = (await Json(await teacher.GetAsync($"api/v1/bookings/schedules/{id}"))).GetProperty("slots").EnumerateArray().First(x => x.GetProperty("free").GetBoolean()).GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.BadRequest, (await ali.PostAsJsonAsync($"api/v1/bookings/slots/{second}/book", new { })).StatusCode);

        using var scope = _factory.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<BookingService>();
        Assert.True(await service.RemindDueAsync(DateTime.UtcNow) >= 1);
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.True(await db.NotificationRecipients.AnyAsync(r => r.RecipientUserId == seed.AliUser && r.Notification.Title == "Reminder: Office hours"));
        Assert.NotNull((await db.SlotBookings.AsNoTracking().SingleAsync(b => b.SlotId == slot)).RemindedAt);

        // Deleting the schedule cancels the booking and tells Ali.
        Assert.Equal(HttpStatusCode.OK, (await teacher.DeleteAsync($"api/v1/bookings/schedules/{id}")).StatusCode);
        Assert.False(await db.BookingSchedules.AnyAsync(x => x.Id == id));
        Assert.True(await db.NotificationRecipients.AnyAsync(r => r.RecipientUserId == seed.AliUser && r.Notification.Title == "Cancelled: Office hours"));
    }
}
