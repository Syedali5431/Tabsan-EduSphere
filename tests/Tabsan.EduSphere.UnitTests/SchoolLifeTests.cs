using System.Reflection;
using Tabsan.EduSphere.API.Services;
using Tabsan.EduSphere.Application.Auth;
using Tabsan.EduSphere.Application.Community;
using Tabsan.EduSphere.Application.DTOs.Auth;
using Tabsan.EduSphere.Application.Facilities;
using Tabsan.EduSphere.Application.Interfaces;
using Tabsan.EduSphere.Application.Lms;
using Tabsan.EduSphere.Application.Lms.Activities;
using Tabsan.EduSphere.Application.Messaging;
using Tabsan.EduSphere.Application.Sports;
using Tabsan.EduSphere.Domain.Facilities;
using Tabsan.EduSphere.Domain.Identity;
using Tabsan.EduSphere.Domain.Interfaces;
using Tabsan.EduSphere.Domain.Lms;
using Tabsan.EduSphere.Domain.Messaging;
using Tabsan.EduSphere.Domain.Notifications;
using Tabsan.EduSphere.Domain.Sports;
using Tabsan.EduSphere.Mobile.Core;

namespace Tabsan.EduSphere.UnitTests;

/// <summary>
/// Plan M19.10–M19.14: booking rooms and equipment next to the timetable, message templates and groups, sports teams and choosing
/// a sport, the student's notebook, and signing in with a card.
/// </summary>
public class SchoolLifeTests
{
    private static readonly DateTime Now = new(2026, 12, 3, 9, 0, 0, DateTimeKind.Utc);
    private static readonly Guid School = Guid.NewGuid(), Gulberg = Guid.NewGuid(), Dha = Guid.NewGuid();

    /// <summary>An interface whose methods are given by name; anything else fails the test.</summary>
    public class Fake : DispatchProxy
    {
        public Dictionary<string, Func<object?[], object?>> Does { get; set; } = [];
        public List<(string Method, object?[] Args)> Calls { get; } = [];

        protected override object? Invoke(MethodInfo? method, object?[]? args)
        {
            Calls.Add((method!.Name, args ?? []));
            var r = method.ReturnType;
            var value = Does.TryGetValue(method.Name, out var f) ? f(args ?? []) : r == typeof(Task) || r == typeof(void) ? null : throw new NotSupportedException(method.Name);
            if (r == typeof(void)) return null;
            if (r == typeof(Task)) return Task.CompletedTask;
            return r.IsGenericType && r.GetGenericTypeDefinition() == typeof(Task<>) && value is not Task
                ? typeof(Task).GetMethod(nameof(Task.FromResult))!.MakeGenericMethod(r.GenericTypeArguments[0]).Invoke(null, [value]) : value;
        }

        public static (T Api, Fake Control) Of<T>(Dictionary<string, Func<object?[], object?>>? does = null) where T : class
        {
            var api = DispatchProxy.Create<T, Fake>();
            var fake = (Fake)(object)api;
            fake.Does = does ?? [];
            return (api, fake);
        }
    }

    private static (INotificationService Api, List<(string Title, string Body, NotificationType Type, List<Guid> To)> Sent) Bell()
    {
        var sent = new List<(string, string, NotificationType, List<Guid>)>();
        object? Keep(object?[] a) { sent.Add(((string)a[0]!, (string)a[1]!, (NotificationType)a[2]!, ((IReadOnlyList<Guid>)a[3]!).ToList())); return Guid.NewGuid(); }
        return (Fake.Of<INotificationService>(new() { ["SendSystemAsync"] = Keep, ["SendWithoutAsync"] = Keep }).Api, sent);
    }

    private static CommunityMember Member(string role, Guid? id = null, IReadOnlySet<Guid>? campuses = null, IReadOnlySet<Guid>? adminCampuses = null, IReadOnlyList<CommunityChild>? children = null, string name = "Somebody")
        => new(id ?? Guid.NewGuid(), role, name, role == "SuperAdmin" ? null : School, adminCampuses, campuses ?? new HashSet<Guid> { Gulberg }, new HashSet<Guid>(), new HashSet<Guid>(), children ?? [], new HashSet<Guid>());

    // ═════════════════════════════════════════════════════════════════════════
    // Rooms and equipment
    // ═════════════════════════════════════════════════════════════════════════

    private sealed class Rooms
    {
        public readonly List<BookableResource> Resources = [];
        public readonly List<ResourceBooking> Bookings = [];
        public readonly List<RoomLesson> Lessons = [];
        public readonly List<TimetableRoomDto> TimetableRooms = [];
        public readonly Guid Admin = Guid.NewGuid();
        public readonly FacilityService Service;
        public readonly List<(string Title, string Body, NotificationType Type, List<Guid> To)> Told;

        public Rooms()
        {
            (var bell, Told) = Bell();
            Service = new FacilityService(Fake.Of<IFacilityStore>(new()
            {
                ["ResourcesAsync"] = _ => Resources.ToList(), ["ResourceAsync"] = a => Resources.FirstOrDefault(r => r.Id == (Guid)a[0]!), ["TimetableRoomsAsync"] = _ => TimetableRooms.ToList(),
                ["CampusesAsync"] = _ => new List<FacilityCampusDto> { new(Gulberg, "Gulberg"), new(Dha, "DHA") }, ["SeatsAsync"] = _ => new Dictionary<Guid, int?>(),
                ["LessonsAsync"] = a => Lessons.Where(l => ((IReadOnlyCollection<Guid>)a[0]!).Contains(l.RoomId)).ToList(),
                ["HeldAsync"] = a => Bookings.Where(b => ((IReadOnlyCollection<Guid>)a[0]!).Contains(b.ResourceId) && b.Holds && b.Date >= (DateOnly)a[1]! && b.Date <= (DateOnly)a[2]!).ToList(),
                ["BookingAsync"] = a => Bookings.FirstOrDefault(b => b.Id == (Guid)a[0]!), ["SeriesAsync"] = a => Bookings.Where(b => b.SeriesId == (Guid)a[0]!).OrderBy(b => b.Date).ToList(),
                ["OfUserAsync"] = a => Bookings.Where(b => b.ByUserId == (Guid)a[0]!).ToList(), ["WaitingAsync"] = _ => Bookings.Where(b => b.Status == ResourceBookingStatus.Requested).ToList(),
                ["NamesAsync"] = _ => new Dictionary<Guid, string>(), ["AdminsAsync"] = _ => new List<Guid> { Admin },
                ["Add"] = a => { if (a[0] is BookableResource r) Resources.Add(r); else Bookings.Add((ResourceBooking)a[0]!); return null; },
                ["AloneAsync"] = a => ((Delegate)a[1]!).DynamicInvoke()
            }).Api, Fake.Of<ICommunityStore>(new() { ["CampusAsync"] = a => new AudienceTarget((Guid)a[0]!, School, (Guid)a[0]!, null) }).Api, bell);
        }

        public BookableResource Add(string name, ResourceKind kind = ResourceKind.Room, int quantity = 1, bool approval = false, Guid? room = null, Guid? campus = null)
        {
            var r = new BookableResource(School, campus ?? Gulberg, kind, room, name, null, quantity, approval);
            Resources.Add(r);
            return r;
        }
    }

    private static TimeOnly At(int hour, int minute = 0) => new(hour, minute);
    private static readonly DateOnly Monday = new(2026, 12, 7);

    [Fact]
    public async Task ARoom_IsNotBookedOverALesson_OrTwice_AndWeeksThatAreTakenCanBeLeftOut()
    {
        var w = new Rooms();
        var roomId = Guid.NewGuid();
        var lab = w.Add("Computer Lab", room: roomId);
        w.Lessons.Add(new RoomLesson(roomId, 1, At(11), At(12), "Computer Science", "Mr Khan", new(2026, 4, 1), new(2026, 12, 18)));
        var teacher = Member("Faculty");
        BookResourceRequest Book(DateOnly day, TimeOnly from, TimeOnly to, DateOnly? until = null, bool skip = false) => new(lab.Id, day, from, to, 5, "Robotics", until, skip);

        Assert.Equal(409, (await w.Service.BookAsync(teacher, Book(Monday, At(11, 30), At(12, 30)), Now)).Status);
        Assert.Equal(201, (await w.Service.BookAsync(teacher, Book(Monday, At(12), At(13)), Now)).Status); // right after the lesson
        Assert.Equal(1, w.Bookings[0].Quantity); // a room is one
        Assert.Equal(409, (await w.Service.BookAsync(Member("Faculty"), Book(Monday, At(12, 59), At(14)), Now)).Status);
        // The term ends on 18 December: the 21st has no lesson any more.
        Assert.Equal(201, (await w.Service.BookAsync(teacher, Book(new(2026, 12, 21), At(11), At(12)), Now)).Status);

        var weekly = await w.Service.BookAsync(teacher, Book(Monday, At(12, 30), At(13, 30), new(2026, 12, 28)), Now);
        Assert.Equal((409, "It is taken on: 7 Dec 2026."), (weekly.Status, weekly.Error));
        weekly = await w.Service.BookAsync(teacher, Book(Monday, At(12, 30), At(13, 30), new(2026, 12, 28), skip: true), Now);
        Assert.Equal([Monday], weekly.Value!.Skipped);
        Assert.Equal(3, weekly.Value.Bookings.Count);
        Assert.Equal(400, (await w.Service.BookAsync(teacher, Book(new(2026, 11, 30), At(9), At(10)), Now)).Status); // past
        Assert.Equal(400, (await w.Service.BookAsync(teacher, Book(Monday, At(10), At(9)), Now)).Status);

        // This and the later weeks are cancelled together; the first stays.
        var second = w.Bookings.Where(b => b.SeriesId is not null).OrderBy(b => b.Date).ElementAt(1);
        Assert.Equal(404, (await w.Service.CancelAsync(Member("Faculty"), second.Id, new(null, true))).Status);
        Assert.True((await w.Service.CancelAsync(teacher, second.Id, new(null, true))).Ok);
        Assert.Equal([true, false, false], w.Bookings.Where(b => b.SeriesId is not null).OrderBy(b => b.Date).Select(b => b.Holds));
        Assert.Equal(403, (await w.Service.DayAsync(Member("Student"), Monday)).Status);
    }

    [Fact]
    public async Task Equipment_IsCountedByWhatIsInUseAtOnce_AndAnAdminApproves()
    {
        ResourceUseDto Use(int from, int to, int n) => new("Booking", At(from), At(to), "x", null, n, false, null, false);
        Assert.Equal(20, FacilityService.Free(30, [Use(8, 9, 10), Use(9, 10, 10)], At(8), At(10))); // one after the other, not 20 at once
        Assert.Equal(10, FacilityService.Free(30, [Use(8, 10, 10), Use(9, 11, 10)], At(8), At(11)));
        Assert.Equal(30, FacilityService.Free(30, [Use(8, 9, 10)], At(9), At(10)));

        var w = new Rooms();
        var laptops = w.Add("Laptops", ResourceKind.Equipment, 30, approval: true);
        var teacher = Member("Faculty", name: "Mr Siddiqui");
        Assert.Equal(400, (await w.Service.BookAsync(teacher, new(laptops.Id, Monday, At(9), At(10), 31, "Maths"), Now)).Status);
        var asked = await w.Service.BookAsync(teacher, new(laptops.Id, Monday, At(9), At(10), 20, "Maths"), Now);
        Assert.Equal("Requested", asked.Value!.Bookings[0].Status);
        Assert.Equal(("Booking to approve: Laptops", w.Admin), (w.Told[0].Title, w.Told[0].To.Single()));
        Assert.Equal(409, (await w.Service.BookAsync(teacher, new(laptops.Id, Monday, At(9), At(10), 20, "Maths"), Now)).Status); // held while it waits
        // An admin of the other campus neither sees nor decides it; the own one does, and the teacher hears.
        var other = Member("Admin", campuses: new HashSet<Guid> { Dha }, adminCampuses: new HashSet<Guid> { Dha });
        Assert.Empty((await w.Service.DayAsync(other, Monday)).Value!.Resources);
        Assert.Equal(404, (await w.Service.DecideAsync(other, asked.Value.Bookings[0].Id, new(true, null))).Status);
        Assert.True((await w.Service.DecideAsync(Member("Admin"), asked.Value.Bookings[0].Id, new(false, "Being repaired"))).Ok);
        Assert.Equal(("Booking declined: Laptops", teacher.UserId), (w.Told[1].Title, w.Told[1].To.Single()));
        Assert.Contains("Being repaired", w.Told[1].Body);
        // An admin's own booking needs no approval.
        Assert.Equal("Booked", (await w.Service.BookAsync(Member("Admin"), new(laptops.Id, Monday, At(9), At(10), 30, "Exam"), Now)).Value!.Bookings[0].Status);
    }

    [Fact]
    public async Task TheTimetablesRooms_AreAddedOnce_OfTheAdminsCampuses()
    {
        var w = new Rooms();
        w.TimetableRooms.AddRange([new(Guid.NewGuid(), "Room 1", 35, Gulberg, "Gulberg"), new(Guid.NewGuid(), "Room 2", 35, Gulberg, "Gulberg"), new(Guid.NewGuid(), "Room 1", 30, Dha, "DHA")]);
        var admin = Member("Admin", adminCampuses: new HashSet<Guid> { Gulberg });
        Assert.Equal(2, (await w.Service.AddTimetableRoomsAsync(admin, new(null, false))).Value);
        Assert.Equal(0, (await w.Service.AddTimetableRoomsAsync(admin, new(null, false))).Value);
        Assert.Equal(409, (await w.Service.SaveResourceAsync(Member("Admin"), null, new("Room", w.TimetableRooms[0].RoomId, null, null, null, 1, false))).Status);
        Assert.Equal(400, (await w.Service.SaveResourceAsync(admin, null, new("Equipment", null, Dha, "Cameras", null, 3, false))).Status);
        Assert.Equal(403, (await w.Service.SaveResourceAsync(Member("Faculty"), null, new("Equipment", null, Gulberg, "Cameras", null, 3, false))).Status);
        Assert.Equal(201, (await w.Service.SaveResourceAsync(admin, null, new("Equipment", null, Gulberg, "Cameras", null, 3, false))).Status);
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Message templates and groups
    // ═════════════════════════════════════════════════════════════════════════

    private sealed class Mail
    {
        public readonly Guid Teacher = Guid.NewGuid(), Admin = Guid.NewGuid(), Ali = Guid.NewGuid(), Sara = Guid.NewGuid(), Mum = Guid.NewGuid(), Dad = Guid.NewGuid(), Stranger = Guid.NewGuid(), Course = Guid.NewGuid();
        public readonly List<MessageTemplate> Templates = [];
        public readonly List<MessageGroup> Groups = [];
        public readonly List<MessageGroupMember> Members = [];
        public readonly List<Conversation> Conversations = [];
        public readonly List<ConversationMessage> Messages = [];
        public readonly List<DirectDelivery> Direct = [];
        public readonly List<(string Title, string Body, NotificationType Type, List<Guid> To)> Told;
        public bool EmailReady = true;
        public readonly MessageToolsService Tools;
        public readonly MessagingService Messaging;

        public Mail()
        {
            var people = new Dictionary<Guid, ConversationPersonDto>();
            void P(Guid id, string name, string role) => people[id] = new(id, name, role);
            P(Teacher, "Mr Siddiqui", "Faculty"); P(Admin, "Mr Shah", "Admin"); P(Ali, "Ali Raza", "Student"); P(Sara, "Sara Raza", "Student"); P(Mum, "Nadia Raza", "Parent"); P(Dad, "Omar Raza", "Parent"); P(Stranger, "Zed", "Student");
            MessageContactDto C(Guid id) => new(id, people[id].Name, people[id].Role, null, null);
            // The teacher teaches Ali, not his sister Sara.
            var queries = Fake.Of<IMessagingQueries>(new()
            {
                ["ContactsAsync"] = a => (Guid)a[0]! == Teacher ? new List<MessageContactDto> { C(Ali), C(Mum), C(Admin) } : new List<MessageContactDto> { C(Ali), C(Sara), C(Mum), C(Dad), C(Teacher) },
                ["PeopleAsync"] = a => people.Where(p => ((IReadOnlyCollection<Guid>)a[0]!).Contains(p.Key)).ToDictionary(p => p.Key, p => p.Value),
                ["Add"] = a => { if (a[0] is Conversation c) Conversations.Add(c); else Messages.Add((ConversationMessage)a[0]!); return null; }, ["SaveChangesAsync"] = _ => 1
            }).Api;
            var store = Fake.Of<IMessageToolsStore>(new()
            {
                ["TenantOfAsync"] = a => (Guid)a[0]! == Stranger ? Guid.NewGuid() : School, ["TemplatesAsync"] = a => Templates.Where(t => t.OwnerUserId == (Guid)a[0]! || (t.IsShared && t.TenantId == (Guid?)a[1])).ToList(),
                ["TemplateAsync"] = a => Templates.FirstOrDefault(t => t.Id == (Guid)a[0]!), ["GroupsAsync"] = a => Groups.Where(t => t.OwnerUserId == (Guid)a[0]! || (t.IsShared && t.TenantId == (Guid?)a[1])).ToList(),
                ["GroupAsync"] = a => Groups.FirstOrDefault(t => t.Id == (Guid)a[0]!), ["MembersAsync"] = a => Members.Where(m => ((IReadOnlyCollection<Guid>)a[0]!).Contains(m.GroupId)).ToList(),
                ["OfCourseAsync"] = _ => ((IReadOnlyList<Guid>)new List<Guid> { Ali, Stranger }, (IReadOnlyList<Guid>)new List<Guid> { Mum, Dad }),
                ["CoursesAsync"] = _ => new List<MessageCourseDto> { new(Course, "Maths") }, ["LevelsAsync"] = _ => new List<MessageLevelDto>(), ["CourseNamesAsync"] = _ => new Dictionary<Guid, string> { [Course] = "Maths" },
                ["ChildrenAsync"] = a => new List<(Guid, Guid, string)> { (Mum, Ali, "Ali Raza"), (Mum, Sara, "Sara Raza"), (Dad, Ali, "Ali Raza"), (Dad, Sara, "Sara Raza") }.Where(c => ((IReadOnlyCollection<Guid>)a[0]!).Contains(c.Item1)).ToList(),
                ["Add"] = a => { if (a[0] is MessageTemplate t) Templates.Add(t); else if (a[0] is MessageGroup g) Groups.Add(g); else Members.Add((MessageGroupMember)a[0]!); return null; },
                ["Remove"] = a => { if (a[0] is MessageTemplate t) Templates.Remove(t); else if (a[0] is MessageGroup g) Groups.Remove(g); else Members.Remove((MessageGroupMember)a[0]!); return null; }
            }).Api;
            var direct = Fake.Of<IDirectMessageSender>(new()
            {
                ["get_EmailReady"] = _ => EmailReady, ["get_SmsReady"] = _ => false, ["ReachAsync"] = a => (((IReadOnlyCollection<Guid>)a[0]!).Count, 0), ["Enqueue"] = a => { Direct.Add((DirectDelivery)a[0]!); return null; }
            }).Api;
            (var bell, Told) = Bell();
            Tools = new MessageToolsService(store, queries, direct);
            Messaging = new MessagingService(queries, bell, tools: Tools);
        }
    }

    [Fact]
    public async Task AGroup_FollowsItsCourse_ReachesOnlyContacts_AndEachFamilyReadsItsOwnNames()
    {
        var w = new Mail();
        var group = (await w.Tools.SaveGroupAsync(w.Teacher, "Faculty", null, new("Class 9 families", "Course", "Both", w.Course, null, null, null, true))).Value!;
        Assert.Equal((2, false), (group.People, group.IsShared)); // Ali and his mother: the others are not the teacher's contacts; only admins share
        var sent = await w.Messaging.StartAsync(w.Teacher, "Faculty", new([], "Homework of {student}", "Dear {NAME}, {student} has not handed in.", GroupIds: [group.Id], Email: true, Sms: true), Now);
        Assert.Equal((200, 2, 2, 0), (sent.Status, sent.Value!.ConversationIds.Count, sent.Value.Emails, sent.Value.Phones));
        Assert.Equal(["Dear Ali Raza, Ali Raza has not handed in.", "Dear Nadia Raza, Ali Raza has not handed in."], w.Messages.Select(m => m.Body).Order()); // not her other child
        Assert.All(w.Conversations, c => Assert.Equal("Homework of Ali Raza", c.Subject));
        Assert.Equal(2, w.Direct.Count);
        Assert.Contains(w.Direct, d => d.UserIds.Single() == w.Mum && d is { Email: true, Sms: false, SenderName: "Mr Siddiqui" } && d.Body.Contains("Nadia"));
        Assert.Equal(2, w.Told.Count);

        // The school's office knows both children.
        await w.Messaging.StartAsync(w.Admin, "Admin", new([w.Dad], "Closed", "{student}"), Now);
        Assert.Equal("Ali Raza, Sara Raza", w.Messages[^1].Body);
        // Families' braces stay as they are, and nobody uses somebody else's group.
        Assert.Equal(404, (await w.Messaging.StartAsync(w.Admin, "Admin", new([], "x", "y", GroupIds: [group.Id]), Now)).Status);
        Assert.Equal(400, (await w.Messaging.StartAsync(w.Teacher, "Faculty", new([], "x", "y"), Now)).Status);
    }

    [Fact]
    public async Task Templates_AreTheirOwners_OrTheSchools_AndChosenGroupsKeepOnlyContacts()
    {
        var w = new Mail();
        Assert.Equal(403, (await w.Tools.GetAsync(w.Ali, "Student")).Status);
        Assert.Equal(400, (await w.Tools.SaveTemplateAsync(w.Teacher, "Faculty", null, new("Missing", "", "x", false))).Status);
        var own = (await w.Tools.SaveTemplateAsync(w.Teacher, "Faculty", null, new("Missing", "Homework", "Dear {name}", true))).Value!;
        var school = (await w.Tools.SaveTemplateAsync(w.Admin, "Admin", null, new("Closed", "School closed", "Dear {name}", true))).Value!;
        Assert.False(own.IsShared);
        var seen = (await w.Tools.GetAsync(w.Teacher, "Faculty")).Value!;
        Assert.Equal([(own.Id, true), (school.Id, false)], seen.Templates.Select(t => (t.Id, t.CanChange)));
        Assert.Equal((true, false, false), (seen.Email, seen.Sms, seen.CanShare));
        Assert.Equal(404, (await w.Tools.SaveTemplateAsync(w.Teacher, "Faculty", school.Id, new("x", "x", "x", false))).Status);
        Assert.Equal(404, (await w.Tools.DeleteTemplateAsync(w.Admin, "Admin", own.Id)).Status);
        Assert.True((await w.Tools.DeleteTemplateAsync(w.Teacher, "Faculty", own.Id)).Ok);

        Assert.Equal(400, (await w.Tools.SaveGroupAsync(w.Teacher, "Faculty", null, new("Nobody", "Chosen", null, null, null, null, [w.Stranger], false))).Status);
        var chosen = (await w.Tools.SaveGroupAsync(w.Teacher, "Faculty", null, new("Committee", "Chosen", null, null, null, null, [w.Mum, w.Stranger], false))).Value!;
        Assert.Equal([w.Mum], chosen.MemberIds);
        Assert.Equal([w.Ali], (await w.Tools.SaveGroupAsync(w.Teacher, "Faculty", chosen.Id, new("Committee", "Chosen", null, null, null, null, [w.Ali], false))).Value!.MemberIds);
        Assert.Equal(400, (await w.Tools.SaveGroupAsync(w.Teacher, "Faculty", null, new("Level", "Level", "Parents", null, Guid.NewGuid(), 9, null, false))).Status);
        // Without a mail server nothing is sent that way.
        w.EmailReady = false;
        Assert.Equal(0, (await w.Messaging.StartAsync(w.Teacher, "Faculty", new([w.Mum], "x", "y", Email: true), Now)).Value!.Emails);
        Assert.Empty(w.Direct);
    }

    [Fact]
    public void AnSms_IsAtMostThreeMessagesLong()
    {
        Assert.Equal("Mr Shah: Closed\nNo school tomorrow.", DirectMessageSender.SmsText(new([], "Mr Shah", "Closed", "No school tomorrow.", false, true)));
        Assert.Equal(DirectMessageSender.MaxSmsLength, DirectMessageSender.SmsText(new([], "Mr Shah", "Closed", new string('x', 2000), false, true)).Length);
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Sports
    // ═════════════════════════════════════════════════════════════════════════

    private sealed class Sport
    {
        public readonly List<Team> Teams = [];
        public readonly List<TeamMember> Members = [];
        public readonly List<Fixture> Fixtures = [];
        public readonly List<FixtureReply> Replies = [];
        public readonly List<SportChoiceRound> Rounds = [];
        public readonly List<SportOption> Options = [];
        public readonly List<SportChoice> Choices = [];
        public readonly List<SportsPerson> People = [];
        public readonly List<(Guid Parent, Guid Student)> Parents = [];
        public readonly Guid Coach = Guid.NewGuid();
        public readonly SportsService Service;
        public readonly List<(string Title, string Body, NotificationType Type, List<Guid> To)> Told;

        public Sport()
        {
            (var bell, Told) = Bell();
            bool In(object? ids, Guid id) => ((IReadOnlyCollection<Guid>)ids!).Contains(id);
            Service = new SportsService(Fake.Of<ISportsStore>(new()
            {
                ["TeamsAsync"] = _ => Teams.ToList(), ["TeamAsync"] = a => Teams.FirstOrDefault(t => t.Id == (Guid)a[0]!), ["MembersAsync"] = a => Members.Where(m => In(a[0], m.TeamId)).ToList(),
                ["FixturesAsync"] = a => Fixtures.Where(f => In(a[0], f.TeamId)).ToList(), ["FixtureAsync"] = a => Fixtures.FirstOrDefault(f => f.Id == (Guid)a[0]!), ["RepliesAsync"] = a => Replies.Where(r => In(a[0], r.FixtureId)).ToList(),
                ["PeopleAsync"] = a => People.Where(p => In(a[0], p.StudentProfileId)).ToDictionary(p => p.StudentProfileId),
                ["StudentsAsync"] = a => People.Where(p => p.TenantId == (Guid?)a[0] && (a[1] is null || p.CampusId == (Guid?)a[1]) && p.Level >= (int)a[2]! && p.Level <= (int)a[3]! && (a[4] is not string s || p.Name.Contains(s))).ToList(),
                ["CampusesAsync"] = _ => new List<SportsCampusDto> { new(Gulberg, "Gulberg"), new(Dha, "DHA") }, ["StaffAsync"] = _ => new List<SportsStaffDto> { new(Coach, "Mr Siddiqui") }, ["NamesAsync"] = _ => new Dictionary<Guid, string> { [Coach] = "Mr Siddiqui" },
                ["StudentOfUserAsync"] = a => People.FirstOrDefault(p => p.UserId == (Guid)a[0]!)?.StudentProfileId, ["ParentsAsync"] = a => Parents.Where(p => In(a[0], p.Student)).Select(p => (p.Parent, p.Student)).ToList(),
                ["RoundsAsync"] = _ => Rounds.ToList(), ["RoundAsync"] = a => Rounds.FirstOrDefault(r => r.Id == (Guid)a[0]!), ["OptionsAsync"] = a => Options.Where(o => In(a[0], o.RoundId)).OrderBy(o => o.Position).ToList(), ["ChoicesAsync"] = a => Choices.Where(c => In(a[0], c.RoundId)).ToList(),
                ["Add"] = a => { switch (a[0]) { case Team t: Teams.Add(t); break; case TeamMember m: Members.Add(m); break; case Fixture f: Fixtures.Add(f); break; case FixtureReply r: Replies.Add(r); break; case SportChoiceRound r: Rounds.Add(r); break; case SportOption o: Options.Add(o); break; case SportChoice c: Choices.Add(c); break; } return null; },
                ["Remove"] = a => { if (a[0] is TeamMember m) Members.Remove(m); if (a[0] is SportOption o) Options.Remove(o); if (a[0] is SportChoiceRound r) Rounds.Remove(r); return null; }
            }).Api, Fake.Of<ICommunityStore>(new() { ["CampusAsync"] = a => new AudienceTarget((Guid)a[0]!, School, (Guid)a[0]!, null) }).Api, bell);
        }

        public SportsPerson Student(string name, int level = 9, Guid? campus = null)
        {
            var p = new SportsPerson(Guid.NewGuid(), Guid.NewGuid(), name, "R-" + name, level, 1, School, campus ?? Gulberg);
            People.Add(p);
            return p;
        }

        public CommunityMember As(SportsPerson p) => Member("Student", p.UserId, new HashSet<Guid> { p.CampusId!.Value }, name: p.Name);
        public CommunityMember ParentOf(SportsPerson p)
        {
            var id = Guid.NewGuid();
            Parents.Add((id, p.StudentProfileId));
            return Member("Parent", id, new HashSet<Guid> { p.CampusId!.Value }, children: [new CommunityChild(p.StudentProfileId, p.UserId, p.Name, new HashSet<Guid>(), new HashSet<Guid>(), new HashSet<Guid>())]);
        }
    }

    [Fact]
    public async Task ATeam_ItsFamiliesSeeEverything_OthersOnlyTheMatches_AndTheCoachKeepsIt()
    {
        var w = new Sport();
        SportsPerson ali = w.Student("Ali"), zoya = w.Student("Zoya"), far = w.Student("Far", campus: Dha);
        CommunityMember coach = Member("Faculty", w.Coach), mum = w.ParentOf(ali);
        Assert.Equal(403, (await w.Service.SaveTeamAsync(coach, null, new(Gulberg, "U15", "Cricket", null, null, w.Coach, null), Now)).Status);
        Assert.Equal(400, (await w.Service.SaveTeamAsync(Member("Admin"), null, new(Gulberg, "U15", "Cricket", null, null, Guid.NewGuid(), null), Now)).Status);
        var id = (await w.Service.SaveTeamAsync(Member("Admin"), null, new(Gulberg, "U15", "Cricket", null, null, w.Coach, null), Now)).Value!.Team.Id;
        Assert.Equal(["Ali", "Zoya"], (await w.Service.FindStudentsAsync(coach, id, "class 9")).Value!.Select(s => s.Name)); // of the team's campus
        Assert.Equal(400, (await w.Service.AddMembersAsync(coach, id, new([far.StudentProfileId]), Now)).Status);
        Assert.Equal(404, (await w.Service.AddMembersAsync(Member("Faculty"), id, new([ali.StudentProfileId]), Now)).Status);
        Assert.True((await w.Service.AddMembersAsync(coach, id, new([ali.StudentProfileId]), Now)).Ok);
        Assert.Equal([ali.UserId, mum.UserId], w.Told[0].To.OrderBy(x => x == mum.UserId));

        await w.Service.SaveFixtureAsync(coach, id, null, new("Training", null, true, Now.AddDays(1), Now.AddDays(1).AddHours(1), "Nets", "Bring water", false, false), Now);
        Assert.Equal(400, (await w.Service.SaveFixtureAsync(coach, id, null, new("Match", " ", true, Now.AddDays(2), Now.AddDays(2).AddHours(3), null, null, true, true), Now)).Status);
        await w.Service.SaveFixtureAsync(coach, id, null, new("Match", "City School", true, Now.AddDays(2), Now.AddDays(2).AddHours(3), "Ground", "White kit", true, true), Now);
        Assert.Equal("U15: match against City School", w.Told[1].Title);
        Assert.DoesNotContain(w.Coach, w.Told[1].To);

        var inside = (await w.Service.TeamAsync(w.As(ali), id, Now)).Value!;
        Assert.Equal((true, 1, 2), (inside.Insider, inside.Members.Count, inside.Fixtures.Count));
        var outside = (await w.Service.TeamAsync(w.As(zoya), id, Now)).Value!;
        Assert.Equal((false, 0), (outside.Insider, outside.Members.Count));
        Assert.Equal(("Match", null, 0), (outside.Fixtures.Single().Kind, outside.Fixtures[0].Notes, outside.Fixtures[0].MyAnswers.Count));
        Assert.Equal(404, (await w.Service.TeamAsync(w.As(far), id, Now)).Status);

        var match = w.Fixtures[1];
        Assert.Equal(404, (await w.Service.ReplyAsync(w.As(zoya), match.Id, new(ali.StudentProfileId, true, null), Now)).Status);
        Assert.True((await w.Service.ReplyAsync(w.As(ali), match.Id, new(null, true, null), Now)).Ok);
        Assert.True((await w.Service.ReplyAsync(mum, match.Id, new(ali.StudentProfileId, false, "Dentist"), Now)).Ok);
        var seen = (await w.Service.TeamAsync(coach, id, Now)).Value!;
        Assert.Equal((0, 1, 0), (seen.Fixtures[1].Coming, seen.Fixtures[1].NotComing, seen.Fixtures[1].NoAnswer));
        Assert.Equal("Dentist", seen.Replies.Single().Note);
        Assert.Equal(2, (await w.Service.CalendarAsync(mum, ali.StudentProfileId, Now, Now.AddDays(9))).Count);
        Assert.Empty(await w.Service.CalendarAsync(w.As(zoya), null, Now, Now.AddDays(9)));

        Assert.Equal(400, (await w.Service.RecordResultAsync(coach, match.Id, new(3, 2, null, true), Now)).Status); // before it starts
        var after = Now.AddDays(3);
        Assert.Equal(409, (await w.Service.ReplyAsync(w.As(ali), match.Id, new(null, true, null), after)).Status);
        Assert.Equal(400, (await w.Service.RecordResultAsync(coach, match.Id, new(3, null, null, true), after)).Status);
        Assert.Equal((1, 0), ((await w.Service.RecordResultAsync(coach, match.Id, new(3, 2, null, true), after)).Value!.Team is var t ? (t.Won, t.Lost) : default));
        Assert.Contains("Won 3–2", w.Told[^1].Body);
        Assert.Equal(400, (await w.Service.CancelFixtureAsync(coach, match.Id, new(null), after)).Status);
    }

    [Fact]
    public async Task ChoosingASport_FirstChoicesFirst_ThenPublishedAndMadeTeams()
    {
        var w = new Sport();
        var students = Enumerable.Range(1, 5).Select(i => w.Student("S" + i)).ToList();
        var late = w.Student("Late");
        w.Student("Young", level: 5);
        var admin = Member("Admin");
        SaveSportRoundRequest Round(params SportOptionRequest[] options) => new(Gulberg, "Winter", null, 8, 10, 2, Now.AddDays(5), options);
        Assert.Equal(400, (await w.Service.SaveRoundAsync(admin, null, Round(new(null, "Cricket", null, 2), new(null, "cricket", null, null)), Now)).Status);
        var r = (await w.Service.SaveRoundAsync(admin, null, Round(new(null, "Cricket", null, 2), new(null, "Chess", null, 2), new(null, "Running", null, null)), Now)).Value!;
        Guid id = r.Round.Id, cricket = r.Options[0].Id, chess = r.Options[1].Id, running = r.Options[2].Id;
        Assert.Equal(6, r.Round.Students);
        Assert.Empty((await w.Service.MyRoundsAsync(w.As(late), Now)).Value!);
        await w.Service.OpenRoundAsync(admin, id, new(true), Now);
        Assert.Equal(6, w.Told.Count);
        foreach (var s in students) Assert.True((await w.Service.ChooseAsync(w.As(s), id, new(null, [cricket, chess]), Now)).Ok);
        Assert.Equal(400, (await w.Service.ChooseAsync(w.As(late), id, new(null, [cricket, chess, running]), Now)).Status);
        Assert.Equal(409, (await w.Service.ChooseAsync(w.As(late), id, new(null, [cricket]), Now.AddDays(6))).Status);
        Assert.Equal(404, (await w.Service.ChooseAsync(w.As(w.People.Single(p => p.Name == "Young")), id, new(null, [cricket]), Now)).Status);
        Assert.Equal(409, (await w.Service.SaveRoundAsync(admin, id, Round(new(cricket, "Cricket", null, 2), new(running, "Running", null, null)), Now)).Status); // Chess was chosen

        var given = (await w.Service.AllocateAsync(admin, id, new(false), Now)).Value!;
        Assert.Equal([2, 2, 0], given.Options.Select(o => o.Given)); // five want two sports with two places each
        Assert.Equal(2, given.Round.WithoutSport); // one of them, and the one who did not choose
        var again = (await w.Service.AllocateAsync(admin, id, new(false), Now)).Value!;
        Assert.Equal(given.Students.Select(s => s.GivenOptionId), again.Students.Select(s => s.GivenOptionId)); // the lot is the same
        Assert.True((await w.Service.GiveAsync(admin, id, late.StudentProfileId, new(running), Now)).Ok);
        Assert.Null((await w.Service.MyRoundsAsync(w.As(late), Now)).Value!.Single().Given);
        Assert.Equal(409, (await w.Service.MakeTeamsAsync(admin, id, new("Winter"), Now)).Status);
        w.Told.Clear();
        Assert.True((await w.Service.PublishRoundAsync(admin, id, new(true), Now)).Ok);
        Assert.Equal(5, w.Told.Count); // everybody with a sport
        Assert.Equal("Running", (await w.Service.MyRoundsAsync(w.As(late), Now)).Value!.Single().Given);
        Assert.True((await w.Service.MakeTeamsAsync(admin, id, new("Winter"), Now)).Ok);
        Assert.Equal([2, 2, 1], w.Teams.Select(t => w.Members.Count(m => m.TeamId == t.Id)));
        Assert.Equal(409, (await w.Service.MakeTeamsAsync(admin, id, new("Winter"), Now)).Status);
        Assert.Equal(403, (await w.Service.RoundsAsync(Member("Faculty"), Now)).Status);
    }

    // ═════════════════════════════════════════════════════════════════════════
    // The notebook
    // ═════════════════════════════════════════════════════════════════════════

    [Fact]
    public async Task Notes_AreTheStudentsAlone_AndAChangeOnAnotherDeviceIsNotLost()
    {
        var notes = new List<StudentNote>();
        Guid ali = Guid.NewGuid(), maths = Guid.NewGuid();
        var service = new NotebookService(Fake.Of<INotebookStore>(new()
        {
            ["NotesAsync"] = a => notes.Where(n => n.UserId == (Guid)a[0]!).ToList(), ["NoteAsync"] = a => notes.FirstOrDefault(n => n.Id == (Guid)a[0]!), ["CoursesAsync"] = _ => new List<(Guid, string)> { (maths, "Maths") },
            ["Add"] = a => { notes.Add((StudentNote)a[0]!); return null; }, ["Remove"] = a => { notes.Remove((StudentNote)a[0]!); return null; }
        }).Api);
        Assert.Equal(400, (await service.SaveAsync(ali, null, new(null, " ", " ", null, null, false))).Status);
        Assert.Equal(400, (await service.SaveAsync(ali, null, new(Guid.NewGuid(), null, "x", null, null, false))).Status);
        var note = (await service.SaveAsync(ali, null, new(maths, null, "Pythagoras\r\na² + b² = c²", "Geometry", "/Portal/ModuleItem/1", false))).Value!;
        Assert.Equal(("Pythagoras", "Pythagoras\na² + b² = c²", "Geometry", "Maths"), (note.Title, note.Body, note.PageTitle, note.Course));
        Assert.Null((await service.SaveAsync(ali, null, new(null, "Elsewhere", "x", "Evil", "https://evil.example/Portal/", false))).Value!.PagePath);
        Assert.Equal(404, (await service.SaveAsync(Guid.NewGuid(), note.Id, new(null, "Mine", "x", null, null, false))).Status);
        Assert.Equal(404, (await service.DeleteAsync(Guid.NewGuid(), note.Id)).Status);
        Assert.Equal(409, (await service.SaveAsync(ali, note.Id, new(maths, "Old", "x", null, null, false, note.UpdatedAt.AddMinutes(-5)))).Status);
        Assert.True((await service.SaveAsync(ali, note.Id, new(maths, "Triangles", note.Body, null, null, true, note.UpdatedAt))).Ok);
        Assert.Equal("Triangles", (await service.ListAsync(ali, null, null, "pythagoras tri")).Notes.Single().Title);
        Assert.Single((await service.ListAsync(ali, null, "/portal/moduleitem/1", null)).Notes);
        Assert.Empty((await service.ListAsync(Guid.NewGuid(), null, null, null)).Notes);
        Assert.StartsWith("# Maths\r\n\r\n## Triangles\r\n", await service.ExportAsync(ali, null));
    }

    [Theory]
    [InlineData("/Portal/CourseLms?offeringId=1", true)]
    [InlineData("//evil.example/Portal/", false)]
    [InlineData("/Portal/../Login", false)]
    [InlineData("/Portal/\\evil", false)]
    [InlineData("javascript:alert(1)", false)]
    public void ANote_LinksOnlyInsideThePortal(string path, bool kept) => Assert.Equal(kept, StudentNote.IsPortalPath(path));

    // ═════════════════════════════════════════════════════════════════════════
    // Signing in with a card
    // ═════════════════════════════════════════════════════════════════════════

    private sealed class Cards
    {
        public readonly Guid Teacher = Guid.NewGuid(), Course = Guid.NewGuid(), Department = Guid.NewGuid(), Mum = Guid.NewGuid();
        public readonly List<SignInCard> All = [];
        public readonly List<CardSignInWindow> Windows = [];
        public readonly List<User> Users = [];
        public readonly List<CardPerson> Students = [];
        public bool SsoOnly;
        public readonly CardSignInService Service;
        public readonly Fake Auth;
        public readonly List<(string Title, string Body, NotificationType Type, List<Guid> To)> Told;

        public Cards()
        {
            (var bell, Told) = Bell();
            var (auth, control) = Fake.Of<IAuthService>(new() { ["ExternalLoginAsync"] = _ => LoginResult.Ok(new LoginResponse("token", "refresh", Now, "Student", Guid.NewGuid(), "ali")) });
            Auth = control;
            Service = new CardSignInService(Fake.Of<ICardSignInStore>(new()
            {
                ["OfferingsAsync"] = _ => new List<CardOffering> { Offering }, ["OfferingAsync"] = a => (Guid)a[0]! == Course ? Offering : null, ["StudentsAsync"] = _ => Students.ToList(),
                ["CardsAsync"] = a => All.Where(c => ((IReadOnlyCollection<Guid>)a[0]!).Contains(c.UserId) && !c.OneTime && c.RevokedAt is null).ToList(), ["OneTimeAsync"] = a => All.Where(c => c.UserId == (Guid)a[0]! && c.OneTime && c.RevokedAt is null).ToList(),
                ["ByHashAsync"] = a => All.FirstOrDefault(c => c.CodeHash == (string)a[0]!), ["WindowsAsync"] = _ => Windows.ToList(), ["OpenForAsync"] = a => Windows.Any(x => x.OpenUntil > (DateTime)a[1]!), ["ParentsAsync"] = _ => new List<Guid> { Mum },
                ["Add"] = a => { if (a[0] is SignInCard c) All.Add(c); else Windows.Add((CardSignInWindow)a[0]!); return null; }
            }).Api, Fake.Of<IActivityStore>(new() { ["DepartmentsOfAsync"] = a => (string)a[1]! == "Admin" ? new List<Guid> { Department } : new List<Guid>() }).Api, auth,
                Fake.Of<IUserRepository>(new() { ["GetByIdAsync"] = a => Users.FirstOrDefault(u => u.Id == (Guid)a[0]!) }).Api,
                Fake.Of<ISsoLoginPolicy>(new() { ["IsPasswordLoginBlockedAsync"] = _ => SsoOnly }).Api, bell);
        }

        private CardOffering Offering => new(Course, "Maths (Class 1)", Teacher, Department, School);
        public ActivityActor AsTeacher => new(Teacher, "Faculty", School, null);

        public CardPerson Add(string name, string role = "Student", bool twoFactor = false)
        {
            var u = new User(name, "hash", 4);
            typeof(User).GetProperty(nameof(User.Role))!.SetValue(u, new Role(role, "", false));
            Users.Add(u);
            var p = new CardPerson(Course, Guid.NewGuid(), u.Id, name, "R-" + name, twoFactor);
            Students.Add(p);
            return p;
        }
    }

    [Fact]
    public async Task ACard_WorksWhileItsLessonIsOpen_UntilItIsReplacedOrStopped()
    {
        var w = new Cards();
        var ali = w.Add("ali");
        w.Add("sara", twoFactor: true);
        Assert.Equal(404, (await w.Service.MakeAsync(new(Guid.NewGuid(), "Faculty", School, null), w.Course, new(null, 30, false), Now)).Status); // not their course
        Assert.Equal(404, (await w.Service.MakeAsync(new(w.Teacher, "Faculty", Guid.NewGuid(), null), w.Course, new(null, 30, false), Now)).Status); // another school
        Assert.Equal(403, (await w.Service.MakeAsync(w.AsTeacher, w.Course, new(null, 30, true), Now)).Status);
        Assert.Equal(400, (await w.Service.MakeAsync(w.AsTeacher, w.Course, new([Guid.NewGuid()], 30, false), Now)).Status);
        var made = (await w.Service.MakeAsync(w.AsTeacher, w.Course, new(null, 30, false), Now)).Value!;
        Assert.Equal((1, 1), (made.Cards.Count, made.Skipped)); // an account with an authenticator code has no card
        var code = made.Cards[0].Code;
        Assert.Matches("^[2-9A-HJKMNP-Z]{4}(-[2-9A-HJKMNP-Z]{4}){2}$", code);
        Assert.DoesNotContain(code.Replace("-", ""), w.All[0].CodeHash, StringComparison.OrdinalIgnoreCase);
        Assert.Equal([w.Mum, ali.UserId], w.Told[0].To);

        async Task<(bool In, string? Why)> Use(string c, DateTime? at = null) { var (login, error) = await w.Service.SignInAsync(new(c), "1.2.3.4", at ?? Now); return (login?.IsSuccess == true, error); }
        Assert.Equal((false, "Cards work during lessons only. Ask your teacher to open signing in with cards."), await Use(code));
        await w.Service.OpenWindowAsync(w.AsTeacher, w.Course, new(10), Now);
        Assert.True((await Use(code.ToLowerInvariant().Replace("-", " "))).In);
        Assert.True((await Use(code)).In); // a card is used again and again
        Assert.Equal("Card", w.Auth.Calls[0].Args[1]);
        Assert.False((bool)w.Auth.Calls[0].Args[3]!); // it never stands in for an authenticator code
        Assert.False((await Use(code, Now.AddMinutes(11))).In);
        Assert.False((await Use("AAAA-BBBB-CCCC")).In);
        w.SsoOnly = true;
        Assert.False((await Use(code)).In);
        w.SsoOnly = false;

        var second = (await w.Service.MakeAsync(w.AsTeacher, w.Course, new([ali.StudentProfileId], 30, false), Now)).Value!.Cards[0].Code;
        Assert.False((await Use(code)).In);
        Assert.True((await Use(second)).In);
        Assert.False((await Use(second, Now.AddDays(31))).In);
        await w.Service.StopAsync(w.AsTeacher, w.Course, ali.StudentProfileId, Now);
        Assert.False((await Use(second)).In);
        Assert.False((await w.Service.CourseAsync(w.AsTeacher, w.Course, Now)).Value!.Students.Single(s => s.Name == "ali").HasCard);
    }

    [Fact]
    public async Task ACodeForNow_WorksOnceWithinTenMinutes_AndOnlyForStudents()
    {
        var w = new Cards();
        var ali = w.Add("ali");
        var admin = new ActivityActor(Guid.NewGuid(), "Admin", School, null);
        var first = (await w.Service.OneTimeAsync(admin, w.Course, ali.StudentProfileId, Now)).Value!.Code;
        var code = (await w.Service.OneTimeAsync(admin, w.Course, ali.StudentProfileId, Now)).Value!.Code;
        Assert.Null((await w.Service.SignInAsync(new(first), null, Now)).Login); // the newer one replaced it
        Assert.Null((await w.Service.SignInAsync(new(code), null, Now.AddMinutes(10))).Login);
        Assert.NotNull((await w.Service.SignInAsync(new(code), null, Now.AddMinutes(9))).Login); // no lesson needs to be open
        Assert.Null((await w.Service.SignInAsync(new(code), null, Now.AddMinutes(9))).Login);
        // An account that became a teacher's since does not open with a student's card.
        var other = w.Add("promoted", role: "Faculty");
        var theirs = (await w.Service.OneTimeAsync(admin, w.Course, other.StudentProfileId, Now)).Value!.Code;
        Assert.Null((await w.Service.SignInAsync(new(theirs), null, Now)).Login);
        // Cards that work at any time: admins only.
        var any = (await w.Service.MakeAsync(admin, w.Course, new([ali.StudentProfileId], 30, true), Now)).Value!.Cards[0];
        Assert.False(any.LessonsOnly);
        Assert.NotNull((await w.Service.SignInAsync(new(any.Code), null, Now)).Login);
    }

    [Theory]
    [InlineData("abcd-efgh-jkmn", "ABCDEFGHJKMN")]
    [InlineData("https://school.example/Login/Card#ABCD-EFGH-JKMN", "ABCDEFGHJKMN")]
    [InlineData("edusphere://card?code=ABCDEFGHJKMN", "ABCDEFGHJKMN")]
    [InlineData("ABCD", null)]
    [InlineData(null, null)]
    public void TheApp_FindsACardsCode(string? text, string? code) => Assert.Equal(code, SignInViewModel.CardCode(text));

    [Fact]
    public void TheApp_WordsFixturesRoomsAndChoices()
    {
        AppText.Language = "en";
        var now = DateTime.UtcNow;
        var match = new FixtureItem { Kind = "Match", Title = "City School", Status = "Planned", AsksWhoIsComing = true, StartsAt = now.AddDays(1), EndsAt = now.AddDays(1).AddHours(2), MyAnswers = [new() { Student = "Ali" }] };
        Assert.Equal("v City School", match.What);
        Assert.True(match.Waiting(now));
        match.MyAnswers[0].Coming = false;
        Assert.False(match.Waiting(now));
        Assert.Equal("Won 3–2", new FixtureItem { Status = "Played", Outcome = "Won", OurScore = 3, TheirScore = 2 }.Result);
        Assert.Equal("Training", new FixtureItem { Kind = "Training" }.What);
        Assert.Equal("Free all day", new RoomDayItem().Today);
        Assert.Equal("09:00–10:00 20× Maths · Mr Siddiqui", new RoomUse { Start = At(9), End = At(10), Title = "Maths", Who = "Mr Siddiqui", Quantity = 20 }.Line(equipment: true));
        Assert.Equal("Sport: Cricket", new SportRoundItem { Published = true, Given = "Cricket" }.Status);
        Assert.True(new SportRoundItem { TakesChoices = true }.Waiting);
    }
}
