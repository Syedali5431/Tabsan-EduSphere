namespace Tabsan.EduSphere.Mobile.Core;

// Plan M12 — what the app reads from the API (only the fields it shows). Property names follow the API's camelCase JSON.

/// <summary>
/// What the build says. <paramref name="ApiBaseUrl"/> is the server the app starts with: empty in the standard build, where
/// each person enters their institute's server on first start (see <see cref="ServerAddress"/>); an institution's own build
/// sets it, and with <paramref name="ServerLocked"/> nobody can switch it (see mobile/README.md).
/// </summary>
public sealed record AppSettings(string ApiBaseUrl, string AppVersion, string Platform, string AppName = "EduSphere", bool ServerLocked = false)
{
    public string ApiBase => (ApiBaseUrl ?? "").Trim().TrimEnd('/');

    /// <summary>People may choose another server (not on a build locked to its institution's server).</summary>
    public bool CanChangeServer => !(ServerLocked && ApiBase.Length > 0);
}

public sealed record Session(string AccessToken, string RefreshToken, DateTime AccessTokenExpiry, string Role, Guid UserId, string Username);

public sealed class LoginApiResponse
{
    public string AccessToken { get; set; } = "";
    public string RefreshToken { get; set; } = "";
    public DateTime AccessTokenExpiry { get; set; }
    public string Role { get; set; } = "";
    public Guid UserId { get; set; }
    public string Username { get; set; } = "";
    public bool MustChangePassword { get; set; }
}

public sealed class MobileLanguage
{
    public string Code { get; set; } = "en";
    public string Name { get; set; } = "English";
    public string NativeName { get; set; } = "English";
    public bool Rtl { get; set; }
}

public sealed class SsoProvider
{
    public string Provider { get; set; } = "";
    public string DisplayName { get; set; } = "";
}

public sealed class MobileConfig
{
    public string InstitutionName { get; set; } = "EduSphere";
    public string? Subtitle { get; set; }
    public string? LogoUrl { get; set; }
    public string MinimumVersion { get; set; } = "1.0.0";
    public string LatestVersion { get; set; } = "1.0.0";
    public string? AndroidStoreUrl { get; set; }
    public string? IosStoreUrl { get; set; }
    public string? PortalBaseUrl { get; set; }
    public string AppRedirectUri { get; set; } = "edusphere://sso";
    public string DefaultLanguage { get; set; } = "en";
    public List<MobileLanguage> Languages { get; set; } = [];
    public List<SsoProvider> SsoProviders { get; set; } = [];
    public bool PushEnabled { get; set; }
    /// <summary>Demo installations only: the shared demo username; typing it lets people choose the role to open.</summary>
    public string? DemoUsername { get; set; }
    /// <summary>Demo installations only: the roles the demo sign-in can open, in order (Admin, Faculty, Student, Parent).</summary>
    public List<string>? DemoRoles { get; set; }
    /// <summary>Whether the server has a valid licence (null from servers that do not say).</summary>
    public LicenseState? License { get; set; }
}

/// <summary>The licence of the institute's server, as the app tells people about it.</summary>
public sealed class LicenseState
{
    /// <summary>Active, Missing, Expired or Invalid.</summary>
    public string Status { get; set; } = "Active";
    /// <summary>Nothing can be saved until there is a valid licence.</summary>
    public bool ReadOnly { get; set; }

    public bool IsProblem => Status != "Active";
    public string Title => AppText.Get(Status switch { "Missing" => "LicenseMissingTitle", "Expired" => "LicenseExpiredTitle", _ => "LicenseInvalidTitle" });

    /// <summary>What is wrong and what to do: SuperAdmins upload the licence, everybody else asks the school.</summary>
    public string Text(string? role)
    {
        var what = AppText.Get(Status switch { "Missing" => "LicenseMissing", "Expired" => "LicenseExpired", _ => "LicenseInvalid" });
        var who = AppText.Get(role == "SuperAdmin" ? Status == "Expired" ? "LicenseRenewHere" : "LicenseGetHere" : Status == "Expired" ? "LicenseAskRenew" : "LicenseAskGet");
        return string.Join(" ", new[] { what, who, ReadOnly ? AppText.Get("LicenseReadOnly") : null }.Where(x => x is not null));
    }
}

public sealed class ClassSlot
{
    public int DayOfWeek { get; set; }
    public string Day { get; set; } = "";
    public string Start { get; set; } = "";
    public string End { get; set; } = "";
    public string Subject { get; set; } = "";
    public string? CourseCode { get; set; }
    public string? Room { get; set; }
    public string? Building { get; set; }
    public string? Teacher { get; set; }
    public Guid? OfferingId { get; set; }
    public string Where => string.Join(" · ", new[] { Room, Building }.Where(s => !string.IsNullOrWhiteSpace(s)));
    /// <summary>Course code and place: a teacher's day lists the same subject for several classes, told apart by the course.</summary>
    public string Details => string.Join(" · ", new[] { CourseCode, Where }.Where(s => !string.IsNullOrWhiteSpace(s)));
}

public sealed class DueItem
{
    public string Kind { get; set; } = "";
    public Guid Id { get; set; }
    public Guid OfferingId { get; set; }
    public string Title { get; set; } = "";
    public string? CourseTitle { get; set; }
    public DateTime DueAt { get; set; }
    public bool Done { get; set; }
}

public sealed class AnnouncementItem
{
    public Guid Id { get; set; }
    public string Title { get; set; } = "";
    private string _body = "";
    /// <summary>The words only (the portal's content editor may have formatted it).</summary>
    public string Body { get => _body; set => _body = PlainText.Of(value); }
    public DateTime PostedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? CourseTitle { get; set; }
    public string? AuthorName { get; set; }
}

public sealed class StudentSummary
{
    public Guid StudentProfileId { get; set; }
    public string? RegistrationNumber { get; set; }
    public string? ProgramName { get; set; }
    public decimal? AttendancePercent { get; set; }
    /// <summary>University students only (GPA/CGPA is a University measure).</summary>
    public decimal? Cgpa { get; set; }
    public int Courses { get; set; }
    public decimal? OutstandingFees { get; set; }
    /// <summary>Published marks over maximum marks, in percent: how School and College students stand.</summary>
    public decimal? AveragePercent { get; set; }
}

public sealed class TeacherSummary
{
    public int Courses { get; set; }
    public int SubmissionsToGrade { get; set; }
    public int ClassesToday { get; set; }
}

public sealed class ChildSummary
{
    public Guid StudentProfileId { get; set; }
    public string Name { get; set; } = "";
    public string? RegistrationNumber { get; set; }
    public string? ProgramName { get; set; }
    public decimal? AttendancePercent { get; set; }
    public decimal? Cgpa { get; set; }
    public decimal? OutstandingFees { get; set; }
    public int PublishedResults { get; set; }
    public decimal? AveragePercent { get; set; }
}

public sealed class HomeData
{
    public string Role { get; set; } = "";
    public string? DisplayName { get; set; }
    public int UnreadNotifications { get; set; }
    public List<ClassSlot> Today { get; set; } = [];
    public List<DueItem> Due { get; set; } = [];
    public List<AnnouncementItem> Announcements { get; set; } = [];
    public StudentSummary? Student { get; set; }
    public TeacherSummary? Teacher { get; set; }
    public List<ChildSummary>? Children { get; set; }
}

public sealed class CourseOffering
{
    public Guid Id { get; set; }
    public string? CourseCode { get; set; }
    public string? CourseTitle { get; set; }
    public string? SemesterName { get; set; }
    public string Title => string.IsNullOrWhiteSpace(CourseCode) ? CourseTitle ?? "" : $"{CourseCode} — {CourseTitle}";
}

public sealed class AssignmentItem
{
    public Guid Id { get; set; }
    public Guid CourseOfferingId { get; set; }
    public string Title { get; set; } = "";
    private string? _description;
    /// <summary>The words only (the portal's content editor may have formatted it).</summary>
    public string? Description { get => _description; set => _description = value is null ? null : PlainText.Of(value); }
    public DateTime DueDate { get; set; }
    public decimal MaxMarks { get; set; }
    public bool IsPublished { get; set; }
}

public sealed class SubmissionItem
{
    public Guid Id { get; set; }
    public Guid SubmissionId { get; set; }
    public Guid AssignmentId { get; set; }
    public string? AssignmentTitle { get; set; }
    public Guid StudentProfileId { get; set; }
    public string? StudentName { get; set; }
    public string? TextContent { get; set; }
    public DateTime? SubmittedAt { get; set; }
    public decimal? MarksAwarded { get; set; }
    public string? Feedback { get; set; }
    public string? Status { get; set; }
    public Guid Key => SubmissionId != Guid.Empty ? SubmissionId : Id;
}

public sealed class ResultItem
{
    public Guid OfferingId { get; set; }
    public string CourseCode { get; set; } = "";
    public string CourseTitle { get; set; } = "";
    public string? SemesterName { get; set; }
    public string ResultType { get; set; } = "";
    public decimal MarksObtained { get; set; }
    public decimal MaxMarks { get; set; }
    public decimal Percentage { get; set; }
    public decimal? GradePoint { get; set; }
    public DateTime? PublishedAt { get; set; }
}

public sealed class AttendanceCourse
{
    public Guid OfferingId { get; set; }
    public string CourseCode { get; set; } = "";
    public string CourseTitle { get; set; } = "";
    public int Total { get; set; }
    public int Attended { get; set; }
    public int Absent { get; set; }
    public int Late { get; set; }
    public int Excused { get; set; }
    public decimal? Percent { get; set; }
    public DateTime? LastMarked { get; set; }
}

public sealed class NotificationItem
{
    public Guid Id { get; set; }
    public Guid NotificationId { get; set; }
    public string Title { get; set; } = "";
    public string Body { get; set; } = "";
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; }
    /// <summary>When it was sent (the inbox API's "sentAt").</summary>
    public DateTime SentAt { get; set; }
    public DateTime When => SentAt != default ? SentAt : CreatedAt;
    public Guid Key => NotificationId != Guid.Empty ? NotificationId : Id;
}

public sealed class MaterialItem
{
    public Guid Id { get; set; }
    public string Title { get; set; } = "";
    public string? Description { get; set; }
    public string? ExternalUrl { get; set; }
    public string? FileName { get; set; }
}

public sealed class RosterStudent
{
    public Guid StudentProfileId { get; set; }
    public string? StudentName { get; set; }
    public string? RegistrationNumber { get; set; }
}

public sealed record UploadFile(string FileName, string ContentType, Func<Task<Stream>> Open);

public sealed record CrashReport(string Platform, string AppVersion, string? OsVersion, string? DeviceModel, string ExceptionType,
    string Message, string StackTrace, string? Screen, DateTime OccurredAt);

public sealed class CourseSummary
{
    public Guid OfferingId { get; set; }
    public string CourseCode { get; set; } = "";
    public string CourseTitle { get; set; } = "";
    /// <summary>The class (School/College) or semester (University).</summary>
    public string? SemesterName { get; set; }
    public string? Teacher { get; set; }
    public Guid? CampusId { get; set; }
    public string? CampusName { get; set; }
    public Guid? TenantId { get; set; }
    public string? TenantName { get; set; }
    public string Title => string.IsNullOrWhiteSpace(CourseCode) ? CourseTitle : $"{CourseCode} — {CourseTitle}";
}

/// <summary>Someone the user may write to; Role is the role name, Detail data (a course, a child), Group how the list is grouped.</summary>
public sealed class MessageContact : ObservableObject
{
    private bool _selected;
    public Guid UserId { get; set; }
    public string Name { get; set; } = "";
    public string Role { get; set; } = "";
    public string? Detail { get; set; }
    public string? Group { get; set; }
    /// <summary>Ticked on the new-message screen.</summary>
    public bool IsSelected { get => _selected; set => Set(ref _selected, value); }

    /// <summary>"Teacher · Mathematics (Class 9)", "Parent of Fatima Sheikh", "Student · TMS-GUL-09-01".</summary>
    public string Description => Role == "Parent" && !string.IsNullOrWhiteSpace(Detail)
        ? string.Format(AppText.Get("ParentOf"), Detail)
        : string.IsNullOrWhiteSpace(Detail) ? MessageText.Role(Role) : $"{MessageText.Role(Role)} · {Detail}";

    /// <summary>The group's heading: a course title as it is, or Teachers, Office, Students, Parents, Staff in the app's language.</summary>
    public string GroupTitle => Group is "Teachers" or "Office" or "Students" or "Parents" or "Staff" ? AppText.Get("Group" + Group) : Group ?? "";
}

public sealed class ConversationPerson
{
    public Guid UserId { get; set; }
    public string Name { get; set; } = "";
    public string Role { get; set; } = "";
}

public sealed class ConversationSummary
{
    public Guid Id { get; set; }
    public string Subject { get; set; } = "";
    public List<ConversationPerson> With { get; set; } = [];
    public DateTime LastMessageAt { get; set; }
    public string? LastMessage { get; set; }
    public Guid? LastSenderId { get; set; }
    public string? LastSenderName { get; set; }
    public int Unread { get; set; }
    public bool Archived { get; set; }
    public bool LastFromMe { get; set; }
    /// <summary>The last message was removed by the school.</summary>
    public bool LastRemoved { get; set; }

    public string People => string.Join(", ", With.Select(p => p.Name));
    /// <summary>"Ms Khan: See you Friday", "You: Thank you".</summary>
    public string Preview => LastRemoved ? AppText.Get("MessageRemoved") : LastMessage is null ? ""
        : LastFromMe ? $"{AppText.Get("You")}: {LastMessage}"
        : string.IsNullOrWhiteSpace(LastSenderName) ? LastMessage : $"{LastSenderName}: {LastMessage}";
    public bool HasUnread => Unread > 0;
}

public sealed class ConversationMessageItem
{
    private string _body = "";

    public Guid Id { get; set; }
    public Guid SenderUserId { get; set; }
    public string SenderName { get; set; } = "";
    /// <summary>The text, or "This message was removed by the school." when the school removed it.</summary>
    public string Body { get => Removed ? AppText.Get("MessageRemoved") : _body; set => _body = value ?? ""; }
    public DateTime SentAt { get; set; }
    public bool Mine { get; set; }
    public bool Removed { get; set; }
    public string Who => Mine ? AppText.Get("You") : SenderName;
    /// <summary>Someone else's message that is still there can be reported to the school.</summary>
    public bool CanReport => !Mine && !Removed;
}

public sealed class ConversationDetail
{
    public Guid Id { get; set; }
    public string Subject { get; set; } = "";
    public List<ConversationPerson> People { get; set; } = [];
    public List<ConversationMessageItem> Messages { get; set; } = [];
    public bool Archived { get; set; }
}

public sealed class StartedConversations
{
    public List<Guid> ConversationIds { get; set; } = [];
}

public sealed class UnreadMessages
{
    public int Conversations { get; set; }
}

/// <summary>How the app names roles in messages.</summary>
public static class MessageText
{
    public static string Role(string? role) => role switch
    {
        "Faculty" => AppText.Get("Teacher"),
        "Student" => AppText.Get("Student"),
        "Parent" => AppText.Get("Parent"),
        "Finance" => AppText.Get("FinanceOffice"),
        "Admin" or "SuperAdmin" => AppText.Get("SchoolOffice"),
        _ => role ?? ""
    };
}

/// <summary>
/// A calendar entry (times UTC): "Assignment" (homework due), "Quiz" (closes), "LiveClass" or "KeyDate" (all day).
/// Status: Done, Overdue, Cancelled or Draft (teachers); parents' entries name the child.
/// </summary>
public sealed class CalendarEntry
{
    public string Id { get; set; } = "";
    public string Kind { get; set; } = "";
    public string Title { get; set; } = "";
    public DateTime StartsAt { get; set; }
    public DateTime? EndsAt { get; set; }
    public bool AllDay { get; set; }
    public Guid? ItemId { get; set; }
    public Guid? OfferingId { get; set; }
    public string? CourseCode { get; set; }
    public string? CourseTitle { get; set; }
    public string? Status { get; set; }
    public string? Note { get; set; }
    public string? StudentName { get; set; }
    public bool OwnDates { get; set; }
    public int ToMark { get; set; }
    public bool SomeHaveOwnDates { get; set; }

    /// <summary>The day it is on in the phone's time (key dates stay on their date everywhere).</summary>
    public DateTime LocalDay => AllDay ? StartsAt.Date : DateTime.SpecifyKind(StartsAt, DateTimeKind.Utc).ToLocalTime().Date;

    /// <summary>"17:00" in the phone's time, "17:00–17:45" for a live class, or "All day".</summary>
    public string Time
    {
        get
        {
            if (AllDay) return AppText.Get("AllDay");
            var start = DateTime.SpecifyKind(StartsAt, DateTimeKind.Utc).ToLocalTime().ToString("HH:mm");
            return EndsAt is { } end && end > StartsAt ? $"{start}–{DateTime.SpecifyKind(end, DateTimeKind.Utc).ToLocalTime():HH:mm}" : start;
        }
    }

    /// <summary>"Due: Essay", "Quiz closes: Week 3", "Ali: Due: Essay" (parents).</summary>
    public string What
    {
        get
        {
            var prefix = Kind switch
            {
                "Assignment" => AppText.Get("Due"),
                "Quiz" => AppText.Get("QuizCloses"),
                "LiveClass" => AppText.Get("LiveClass"),
                "Event" => AppText.Get("SchoolEvent"),
                "Sport" => AppText.Get("Sport"),
                _ => AppText.Get("KeyDate")
            };
            var text = $"{prefix}: {Title}";
            var child = StudentName?.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
            return string.IsNullOrEmpty(child) ? text : $"{child}: {text}";
        }
    }

    /// <summary>Course, the student's own date, what is left to mark, a key date's description.</summary>
    public string Details => string.Join(" · ", new[]
    {
        Kind == "KeyDate" ? CourseTitle : CourseCode ?? CourseTitle,
        OwnDates ? AppText.Get(Kind == "Quiz" ? "OwnClosingTime" : "OwnDueDate") : null,
        ToMark > 0 ? string.Format(AppText.Get("ToGradeCount"), ToMark) : null,
        SomeHaveOwnDates ? AppText.Get("SomeOwnDates") : null,
        Note
    }.Where(s => !string.IsNullOrWhiteSpace(s)));

    /// <summary>The state to show, or null.</summary>
    public string? StatusText => Status switch
    {
        "Done" => AppText.Get(Kind == "Quiz" ? "Taken" : "HandedIn"),
        "Overdue" => AppText.Get("Overdue"),
        "Cancelled" => AppText.Get("Cancelled"),
        "Draft" => AppText.Get("NotPublished"),
        _ => null
    };
}

public sealed class CalendarEvents
{
    public DateTime From { get; set; }
    public DateTime To { get; set; }
    public List<CalendarEntry> Events { get; set; } = [];
}

/// <summary>The person's private calendar link; <see cref="Path"/> is on the API server.</summary>
public sealed class CalendarFeed
{
    public string Token { get; set; } = "";
    public string Path { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public DateTime? LastUsedAt { get; set; }
}

/// <summary>Homework (an assignment) of one of the user's courses — or a child's for parents.</summary>
public sealed class HomeworkItem
{
    public Guid AssignmentId { get; set; }
    public Guid OfferingId { get; set; }
    public string CourseCode { get; set; } = "";
    public string CourseTitle { get; set; } = "";
    public string? SemesterName { get; set; }
    public string Title { get; set; } = "";
    private string? _description;
    /// <summary>The words only (the portal's content editor may have formatted it).</summary>
    public string? Description { get => _description; set => _description = value is null ? null : PlainText.Of(value); }
    public DateTime DueDate { get; set; }
    public decimal MaxMarks { get; set; }
    public bool Submitted { get; set; }
    public decimal? Marks { get; set; }
    public string? Status { get; set; }
    /// <summary>Teachers: handed-in work without marks yet.</summary>
    public int ToGrade { get; set; }
    public string? Feedback { get; set; }
    /// <summary>Work done in the portal instead of handed in (a SCORM package).</summary>
    public string? PortalPath { get; set; }

    /// <summary>The same homework as the course page's assignment (to open hand-in or grading).</summary>
    public CourseAssignment ToAssignment() => new()
    {
        Id = AssignmentId, Title = Title, Description = Description, DueDate = DueDate, MaxMarks = MaxMarks,
        Submitted = Submitted, Marks = Marks, Status = Status, ToGrade = ToGrade, Feedback = Feedback, PortalPath = PortalPath
    };
}

/// <summary>One marked day of attendance in one course.</summary>
public sealed class AttendanceDay
{
    public DateTime Date { get; set; }
    public Guid OfferingId { get; set; }
    public string CourseCode { get; set; } = "";
    public string CourseTitle { get; set; } = "";
    public string? SemesterName { get; set; }
    /// <summary>Present, Absent, Late or Excused.</summary>
    public string Status { get; set; } = "";
}

/// <summary>An institute and campus the user works in.</summary>
public sealed class ScopeItem
{
    public Guid TenantId { get; set; }
    public string TenantName { get; set; } = "";
    public Guid CampusId { get; set; }
    public string CampusName { get; set; } = "";
    public string Label => $"{TenantName} — {CampusName}";
}

/// <summary>A campus at a glance, for admins.</summary>
public sealed class CampusSummary
{
    public Guid? CampusId { get; set; }
    public string? CampusName { get; set; }
    public string? TenantName { get; set; }
    public int Students { get; set; }
    public int Teachers { get; set; }
    public int Courses { get; set; }
    public int AttendanceTodayMarked { get; set; }
    public decimal? AttendanceTodayPercent { get; set; }
}

public sealed class CourseMaterial
{
    public Guid Id { get; set; }
    public string Title { get; set; } = "";
    public string? Description { get; set; }
    public string Type { get; set; } = "";
    public string? LinkUrl { get; set; }
    public bool HasFile { get; set; }
}

/// <summary>Plan M19.8: whether students may use the AI assistant in a course, and the items that differ.</summary>
public sealed class AiCourseRule
{
    public bool CourseAllowed { get; set; } = true;
    public List<AiItemRule> Items { get; set; } = [];
}

public sealed class AiItemRule
{
    /// <summary>Assignment, Quiz or Activity.</summary>
    public string Kind { get; set; } = "";
    public Guid TargetId { get; set; }
    public bool Allowed { get; set; }
}

public sealed class CourseAssignment
{
    public Guid Id { get; set; }
    public string Title { get; set; } = "";
    private string? _description;
    /// <summary>The words only (the portal's content editor may have formatted it).</summary>
    public string? Description { get => _description; set => _description = value is null ? null : PlainText.Of(value); }
    public DateTime DueDate { get; set; }
    public decimal MaxMarks { get; set; }
    public bool Submitted { get; set; }
    public decimal? Marks { get; set; }
    public string? Feedback { get; set; }
    public string? Status { get; set; }
    /// <summary>Teachers: handed-in work without marks yet (null from an API that does not count it).</summary>
    public int? ToGrade { get; set; }
    /// <summary>Work done in the portal instead of handed in (a SCORM package).</summary>
    public string? PortalPath { get; set; }
}

public sealed class CourseQuiz
{
    public Guid Id { get; set; }
    public string Title { get; set; } = "";
    public DateTime? AvailableFrom { get; set; }
    public DateTime? AvailableUntil { get; set; }
    public int? TimeLimitMinutes { get; set; }
    public int AttemptsUsed { get; set; }
    public int MaxAttempts { get; set; }
}

public sealed class CourseDetail
{
    public CourseSummary Course { get; set; } = new();
    public List<CourseMaterial> Materials { get; set; } = [];
    public List<CourseAssignment> Assignments { get; set; } = [];
    public List<CourseQuiz> Quizzes { get; set; } = [];
    public List<AnnouncementItem> Announcements { get; set; } = [];
    public bool IsTeacher { get; set; }
}

public sealed class ReportCard
{
    public Guid Id { get; set; }
    public string PeriodLabel { get; set; } = "";
    public DateTime GeneratedAt { get; set; }
    public List<ReportCardLine> Lines { get; set; } = [];
}

public sealed class ReportCardLine
{
    public string Label { get; set; } = "";
    public string Value { get; set; } = "";
    public bool IsHeading { get; set; }
}

/// <summary>A course discussion: how teachers and students message each other about a course.</summary>
public sealed class DiscussionThread
{
    public Guid Id { get; set; }
    public Guid OfferingId { get; set; }
    public string Title { get; set; } = "";
    public string AuthorName { get; set; } = "";
    public bool IsPinned { get; set; }
    public bool IsClosed { get; set; }
    public bool IsSolved { get; set; }
    public int ReplyCount { get; set; }
    public DateTime CreatedAt { get; set; }
    public Guid? GroupId { get; set; }
    public List<DiscussionReply> Replies { get; set; } = [];
}

public sealed class DiscussionReply
{
    public Guid Id { get; set; }
    public Guid AuthorId { get; set; }
    public string AuthorName { get; set; } = "";
    private string _body = "";
    /// <summary>The words only (the portal's content editor may have formatted it).</summary>
    public string Body { get => _body; set => _body = PlainText.Of(value); }
    public DateTime CreatedAt { get; set; }
}

// ── School news, events and forms ─────────────────────────────────────────────

public sealed class NewsItem
{
    public Guid Id { get; set; }
    public string Title { get; set; } = "";
    public string? Summary { get; set; }
    public string? ImageUrl { get; set; }
    public DateTime PublishAt { get; set; }
    public bool IsPinned { get; set; }
    public bool IsNew { get; set; }
    public string AuthorName { get; set; } = "";
}

public sealed class NewsPostDetail
{
    public Guid Id { get; set; }
    public string Title { get; set; } = "";
    public string? Summary { get; set; }
    public string Body { get; set; } = "";
    public string? ImageUrl { get; set; }
    public DateTime PublishAt { get; set; }
    public bool IsPinned { get; set; }
    public string AuthorName { get; set; } = "";
    public bool AllowComments { get; set; }
    public bool CanComment { get; set; }
    public List<NewsCommentItem> Comments { get; set; } = [];

    /// <summary>A picture uploaded to the school (it is fetched with the person's sign-in): its id.</summary>
    public Guid? UploadedPictureId => ImageUrl is { } u && u.StartsWith("/Portal/EditorImage/", StringComparison.Ordinal)
        && Guid.TryParse(u["/Portal/EditorImage/".Length..], out var id) ? id : null;
}

public sealed class NewsCommentItem
{
    public Guid Id { get; set; }
    public string AuthorName { get; set; } = "";
    public string Body { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public bool CanRemove { get; set; }
}

public sealed class EventReplyCounts
{
    public int Going { get; set; }
    public int NotGoing { get; set; }
    public int Maybe { get; set; }
    public int Places { get; set; }
}

/// <summary>A school event (times UTC) with the person's reply.</summary>
public sealed class SchoolEventItem
{
    public Guid Id { get; set; }
    public string Title { get; set; } = "";
    public string? Description { get; set; }
    public string? Location { get; set; }
    public DateTime StartsAt { get; set; }
    public DateTime EndsAt { get; set; }
    public bool AllDay { get; set; }
    public string Category { get; set; } = "";
    public string Status { get; set; } = "";
    public string? CancelReason { get; set; }
    public bool RepliesOpen { get; set; }
    public DateTime? RepliesCloseAt { get; set; }
    public int? Capacity { get; set; }
    public int MaxGuests { get; set; }
    public Guid? FormId { get; set; }
    public string? MyAnswer { get; set; }
    public int MyGuests { get; set; }
    public string? MyNote { get; set; }
    public EventReplyCounts? Counts { get; set; }
    public bool CanReply { get; set; }

    public bool IsCancelled => Status == "Cancelled";

    /// <summary>"Fri 5 Dec 09:00 – 11:00 · Main hall" in the phone's time zone (all-day events by date).</summary>
    public string When
    {
        get
        {
            string text;
            if (AllDay)
            {
                text = StartsAt.ToString("ddd d MMM yyyy");
                if (EndsAt.Date > StartsAt.Date) text += " – " + EndsAt.ToString("ddd d MMM");
            }
            else
            {
                var start = StartsAt.ToLocalTime();
                var end = EndsAt.ToLocalTime();
                text = start.ToString("ddd d MMM HH:mm") + " – " + (end.Date == start.Date ? end.ToString("HH:mm") : end.ToString("ddd d MMM HH:mm"));
            }
            return string.IsNullOrWhiteSpace(Location) ? text : $"{text} · {Location}";
        }
    }

    /// <summary>"Your reply: Going (+2)".</summary>
    public string? MyReply => MyAnswer is null ? null
        : $"{AppText.Get("YourReply")}: {AppText.Get(MyAnswer)}{(MyGuests > 0 ? $" (+{MyGuests})" : "")}";

    /// <summary>"12 going · 3 maybe · 20 of 40 places taken".</summary>
    public string? CountsText => Counts is not { } c ? null
        : string.Format(AppText.Get("RepliesSoFar"), c.Going, c.Maybe) + (Capacity is { } cap ? " · " + string.Format(AppText.Get("PlacesTaken"), c.Places, cap) : "");
}

/// <summary>An open form for the person (for a parent: one per child it is for).</summary>
public sealed class FormToFillItem
{
    public Guid FormId { get; set; }
    public string Title { get; set; } = "";
    public DateTime? DueAt { get; set; }
    public Guid? StudentProfileId { get; set; }
    public string? StudentName { get; set; }
    public bool Answered { get; set; }
    public DateTime? AnsweredAt { get; set; }
    public string? AnsweredBy { get; set; }
    public bool Open { get; set; }

    public string State => Answered ? AppText.Get("Answered") : Open ? AppText.Get("ToFillIn") : AppText.Get("FormClosed");
    public string? For => StudentName is null ? null : string.Format(AppText.Get("ForChild"), StudentName);
}

public sealed class FormFieldItem
{
    public Guid Id { get; set; }
    public string Type { get; set; } = "";
    public string Label { get; set; } = "";
    public string? Help { get; set; }
    public bool Required { get; set; }
    public List<string> Options { get; set; } = [];
}

public sealed class FormDetail
{
    public Guid Id { get; set; }
    public string Title { get; set; } = "";
    public string? Description { get; set; }
    public DateTime? DueAt { get; set; }
    public string Status { get; set; } = "";
    public bool TakesAnswers { get; set; }
    public List<FormFieldItem> Fields { get; set; } = [];
    public Guid? StudentProfileId { get; set; }
    public string? StudentName { get; set; }
    public Dictionary<Guid, string> Answers { get; set; } = [];
    public DateTime? AnsweredAt { get; set; }
    public string? AnsweredBy { get; set; }
}

// ── Wellbeing (pastoral care) ─────────────────────────────────────────────────

/// <summary>A note from school shared with the student or their family: praise, a concern, or something to know.</summary>
public sealed class WellbeingNoteItem
{
    public Guid Id { get; set; }
    public string Kind { get; set; } = "";
    /// <summary>Positive, Neutral or Concern.</summary>
    public string Tone { get; set; } = "";
    public string? Category { get; set; }
    public string Summary { get; set; } = "";
    public string? Details { get; set; }
    public string? ActionTaken { get; set; }
    public DateTime OccurredAt { get; set; }
    public string AuthorName { get; set; } = "";
    /// <summary>Set by the app for parents: the child it is about.</summary>
    public string? ChildName { get; set; }

    public bool IsPraise => Tone == "Positive";
    /// <summary>"Excellent effort" or the summary when there is no category.</summary>
    public string Heading => string.IsNullOrWhiteSpace(Category) ? Summary : Category;
    /// <summary>"Ali · Mr Siddiqui · 5 Dec".</summary>
    public string Meta => string.Join(" · ", new[] { ChildName, AuthorName, OccurredAt.ToLocalTime().ToString("d MMM") }.Where(s => !string.IsNullOrWhiteSpace(s)));
}

/// <summary>A support plan shared with the student or their family.</summary>
public sealed class WellbeingPlanItem
{
    public Guid Id { get; set; }
    public string Kind { get; set; } = "";
    public string Title { get; set; } = "";
    public string Strategies { get; set; } = "";
    public DateTime StartsOn { get; set; }
    public DateTime? ReviewOn { get; set; }
    public string OwnerName { get; set; } = "";
}

public sealed class CheckInItem
{
    public Guid Id { get; set; }
    public int Mood { get; set; }
    public string? Note { get; set; }
    public bool WantsToTalk { get; set; }
    public DateTime CheckedInAt { get; set; }
    public DateTime? AcknowledgedAt { get; set; }
    public string? AcknowledgedBy { get; set; }
}

/// <summary>A student's wellbeing: whether they can check in, their check-ins, and what the school shared with them.</summary>
public sealed class MyWellbeing
{
    public bool CheckInsEnabled { get; set; }
    public CheckInItem? Latest { get; set; }
    public List<CheckInItem> History { get; set; } = [];
    public List<WellbeingNoteItem> Records { get; set; } = [];
    public List<WellbeingPlanItem> Plans { get; set; } = [];
}

/// <summary>For parents: what the school shared about one child.</summary>
public sealed class FamilyWellbeing
{
    public Guid StudentProfileId { get; set; }
    public string Name { get; set; } = "";
    public string? ClassName { get; set; }
    public List<WellbeingNoteItem> Records { get; set; } = [];
    public List<WellbeingPlanItem> Plans { get; set; } = [];
}

/// <summary>A day a child was marked absent or late that the family was told about, and its explanation.</summary>
public sealed class AbsenceNoticeItem
{
    public Guid Id { get; set; }
    public Guid StudentProfileId { get; set; }
    public string Student { get; set; } = "";
    public DateTime Date { get; set; }
    public bool WasAbsent { get; set; }
    public int AbsentCount { get; set; }
    public int LateCount { get; set; }
    public string Courses { get; set; } = "";
    /// <summary>Unexplained, Explained, Accepted or NotAccepted.</summary>
    public string Status { get; set; } = "";
    public string? Reason { get; set; }
    public string? Note { get; set; }
    public string? ReviewNote { get; set; }
    public bool CanExplain { get; set; }
}
