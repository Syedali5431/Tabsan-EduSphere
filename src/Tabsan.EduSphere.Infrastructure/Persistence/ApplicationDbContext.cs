using Microsoft.EntityFrameworkCore;
using Tabsan.EduSphere.Domain.Academic;
using Tabsan.EduSphere.Domain.Activity;
using Tabsan.EduSphere.Domain.AiChat;
using Tabsan.EduSphere.Domain.Backup;
using Tabsan.EduSphere.Domain.DataProtection;
using Tabsan.EduSphere.Domain.Documents;
using Tabsan.EduSphere.Domain.Incidents;
using Tabsan.EduSphere.Domain.Assignments;
using Tabsan.EduSphere.Domain.Attendance;
using Tabsan.EduSphere.Domain.Auditing;
using Tabsan.EduSphere.Domain.Fyp;
using Tabsan.EduSphere.Domain.Helpdesk;
using Tabsan.EduSphere.Domain.Identity;
using Tabsan.EduSphere.Domain.Licensing;
using Tabsan.EduSphere.Domain.Modules;
using Tabsan.EduSphere.Domain.Notifications;
using Tabsan.EduSphere.Domain.Permissions;
using Tabsan.EduSphere.Domain.Quizzes;
using Tabsan.EduSphere.Domain.Settings;
using Tabsan.EduSphere.Domain.Lms;
using Tabsan.EduSphere.Domain.StudentLifecycle;
using Tabsan.EduSphere.Domain.StudyPlanner;
using Tabsan.EduSphere.Domain.Tenancy;

namespace Tabsan.EduSphere.Infrastructure.Persistence;

/// <summary>
/// Central EF Core DbContext for the University Portal application database.
/// All entity configurations are loaded from the Configurations sub-folder
/// using the fluent API (IEntityTypeConfiguration) rather than data annotations
/// to keep domain entities free of infrastructure concerns.
/// </summary>
public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options) { }

    // ── Identity ───────────────────────────────────────────────────────────
    /// <summary>All system users (students, faculty, admins, super admins).</summary>
    public DbSet<User> Users => Set<User>();

    /// <summary>Top-level tenant organizations.</summary>
    public DbSet<Tenant> Tenants => Set<Tenant>();

    /// <summary>Tenant campuses used for data scoping within a tenant.</summary>
    public DbSet<Campus> Campuses => Set<Campus>();

    /// <summary>Predefined system roles seeded at startup.</summary>
    public DbSet<Role> Roles => Set<Role>();

    /// <summary>Active refresh-token sessions per user.</summary>
    public DbSet<UserSession> UserSessions => Set<UserSession>();

    /// <summary>Plan M1: links between users and external SSO identities.</summary>
    public DbSet<ExternalLogin> ExternalLogins => Set<ExternalLogin>();

    /// <summary>Plan M1: per-tenant SSO identity provider settings.</summary>
    public DbSet<SsoProviderSetting> SsoProviderSettings => Set<SsoProviderSetting>();

    // ── Academic Core ──────────────────────────────────────────────────────
    /// <summary>University departments — the root organisational unit.</summary>
    public DbSet<Department> Departments => Set<Department>();

    // ── Licensing ──────────────────────────────────────────────────────────
    /// <summary>Single-row table holding the current validated license state.</summary>
    public DbSet<LicenseState> LicenseStates => Set<LicenseState>();

    /// <summary>Records VerificationKey hashes that have been consumed to prevent replay attacks.</summary>
    public DbSet<ConsumedVerificationKey> ConsumedVerificationKeys => Set<ConsumedVerificationKey>();

    // ── Modules ────────────────────────────────────────────────────────────
    /// <summary>Module definitions seeded at startup.</summary>
    public DbSet<Module> Modules => Set<Module>();

    /// <summary>Per-module activation state managed by Super Admin.</summary>
    public DbSet<ModuleStatus> ModuleStatuses => Set<ModuleStatus>();

    // ── Audit ──────────────────────────────────────────────────────────────
    /// <summary>Append-only audit log for privileged actions.</summary>
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    // ── Activity (Phase 3) ─────────────────────────────────────────────────
    /// <summary>Append-only login activity log for security monitoring.</summary>
    public DbSet<LoginActivityLog> LoginActivityLogs => Set<LoginActivityLog>();

    // ── Backup (Phase 4) ───────────────────────────────────────────────────
    /// <summary>Backup operation log for DR compliance.</summary>
    public DbSet<BackupLog> BackupLogs => Set<BackupLog>();

    // ── Data Protection (Phase 5) ──────────────────────────────────────────
    /// <summary>Data classification entries for ISO 27001 A.8.2.1.</summary>
    public DbSet<DataClassificationEntry> DataClassificationEntries => Set<DataClassificationEntry>();

    // ── Incidents (Phase 6) ────────────────────────────────────────────────
    /// <summary>Security incident logs for ISO 27001 A.16.1.5.</summary>
    public DbSet<IncidentLog> IncidentLogs => Set<IncidentLog>();

    // ── Documents (Phase 7) ────────────────────────────────────────────────
    /// <summary>Versioned policy documents for ISO 9001 7.5.</summary>
    public DbSet<PolicyDocument> PolicyDocuments => Set<PolicyDocument>();
    /// <summary>Version history for policy documents.</summary>
    public DbSet<PolicyDocumentVersion> PolicyDocumentVersions => Set<PolicyDocumentVersion>();

    // ── Backup Verification (Phase 8) ─────────────────────────────────────
    /// <summary>Backup verification and restore test logs for ISO 27001 A.17.1.3.</summary>
    public DbSet<BackupVerificationLog> BackupVerificationLogs => Set<BackupVerificationLog>();

    // ── RBAC Permissions ──────────────────────────────────────────────────
    /// <summary>Action-level permissions per role per resource (View, Add, Edit, etc.).</summary>
    public DbSet<RoleResourcePermission> RoleResourcePermissions => Set<RoleResourcePermission>();

    // ── Phase 2: Academic Core ─────────────────────────────────────────────
    /// <summary>Degree programmes offered by departments.</summary>
    public DbSet<AcademicProgram> AcademicPrograms => Set<AcademicProgram>();

    /// <summary>Academic terms (semesters). Locked once closed.</summary>
    public DbSet<Semester> Semesters => Set<Semester>();

    /// <summary>Course catalogue definitions.</summary>
    public DbSet<Course> Courses => Set<Course>();

    /// <summary>Course offerings — a course scheduled for a specific semester and faculty.</summary>
    public DbSet<CourseOffering> CourseOfferings => Set<CourseOffering>();

    // Final-Touches Phase 15 Stage 15.1 — CoursePrerequisite: prerequisite enrollment rules
    /// <summary>Prerequisite links — courses that must be passed before another course can be enrolled in.</summary>
    public DbSet<CoursePrerequisite> CoursePrerequisites => Set<CoursePrerequisite>();

    /// <summary>Extended academic profile for students.</summary>
    public DbSet<StudentProfile> StudentProfiles => Set<StudentProfile>();

    /// <summary>Student enrollment records — permanent academic history, never deleted.</summary>
    public DbSet<Enrollment> Enrollments => Set<Enrollment>();

    /// <summary>Pre-approved registration entries for student self-registration.</summary>
    public DbSet<RegistrationWhitelist> RegistrationWhitelist => Set<RegistrationWhitelist>();

    /// <summary>Faculty ↔ department access assignments.</summary>
    public DbSet<FacultyDepartmentAssignment> FacultyDepartmentAssignments => Set<FacultyDepartmentAssignment>();

    /// <summary>Admin ↔ department access assignments.</summary>
    public DbSet<AdminDepartmentAssignment> AdminDepartmentAssignments => Set<AdminDepartmentAssignment>();

    // ── Phase 3: Assignments and Results ───────────────────────────────────────
    /// <summary>Faculty-created assignments for course offerings.</summary>
    public DbSet<Assignment> Assignments => Set<Assignment>();

    /// <summary>Student submissions for assignments — permanent academic evidence.</summary>
    public DbSet<AssignmentSubmission> AssignmentSubmissions => Set<AssignmentSubmission>();
    // Plan M3 — submission history, comments, annotations, moderated grading.
    public DbSet<SubmissionAttempt> SubmissionAttempts => Set<SubmissionAttempt>();
    public DbSet<SubmissionFile> SubmissionFiles => Set<SubmissionFile>();
    public DbSet<SubmissionComment> SubmissionComments => Set<SubmissionComment>();
    public DbSet<SubmissionAnnotation> SubmissionAnnotations => Set<SubmissionAnnotation>();
    public DbSet<ProvisionalGrade> ProvisionalGrades => Set<ProvisionalGrade>();
    // Plan M5 — LTI 1.3 platform.
    public DbSet<Tabsan.EduSphere.Domain.Lti.LtiTool> LtiTools => Set<Tabsan.EduSphere.Domain.Lti.LtiTool>();
    public DbSet<Tabsan.EduSphere.Domain.Lti.LtiToolDeployment> LtiToolDeployments => Set<Tabsan.EduSphere.Domain.Lti.LtiToolDeployment>();
    public DbSet<Tabsan.EduSphere.Domain.Lti.LtiResourceLink> LtiResourceLinks => Set<Tabsan.EduSphere.Domain.Lti.LtiResourceLink>();
    public DbSet<Tabsan.EduSphere.Domain.Lti.LtiLineItem> LtiLineItems => Set<Tabsan.EduSphere.Domain.Lti.LtiLineItem>();
    public DbSet<Tabsan.EduSphere.Domain.Lti.LtiScore> LtiScores => Set<Tabsan.EduSphere.Domain.Lti.LtiScore>();
    public DbSet<Tabsan.EduSphere.Domain.Lti.LtiLaunch> LtiLaunches => Set<Tabsan.EduSphere.Domain.Lti.LtiLaunch>();
    public DbSet<Tabsan.EduSphere.Domain.Lti.LtiUsedNonce> LtiUsedNonces => Set<Tabsan.EduSphere.Domain.Lti.LtiUsedNonce>();
    public DbSet<Tabsan.EduSphere.Domain.Lti.LtiAccessToken> LtiAccessTokens => Set<Tabsan.EduSphere.Domain.Lti.LtiAccessToken>();

    // Plan M6 — learning outcomes & mastery
    public DbSet<Tabsan.EduSphere.Domain.Outcomes.Outcome> Outcomes => Set<Tabsan.EduSphere.Domain.Outcomes.Outcome>();
    public DbSet<Tabsan.EduSphere.Domain.Outcomes.OutcomeRatingLevel> OutcomeRatingLevels => Set<Tabsan.EduSphere.Domain.Outcomes.OutcomeRatingLevel>();
    public DbSet<Tabsan.EduSphere.Domain.Outcomes.OutcomeMapping> OutcomeMappings => Set<Tabsan.EduSphere.Domain.Outcomes.OutcomeMapping>();
    public DbSet<Tabsan.EduSphere.Domain.Outcomes.OutcomeAlignment> OutcomeAlignments => Set<Tabsan.EduSphere.Domain.Outcomes.OutcomeAlignment>();
    public DbSet<Tabsan.EduSphere.Domain.Outcomes.StudentOutcomeResult> StudentOutcomeResults => Set<Tabsan.EduSphere.Domain.Outcomes.StudentOutcomeResult>();

    // Plan M7 — module items, progress and release conditions
    public DbSet<Tabsan.EduSphere.Domain.Lms.ModuleItem> ModuleItems => Set<Tabsan.EduSphere.Domain.Lms.ModuleItem>();
    public DbSet<Tabsan.EduSphere.Domain.Lms.ModuleItemProgress> ModuleItemProgress => Set<Tabsan.EduSphere.Domain.Lms.ModuleItemProgress>();
    public DbSet<Tabsan.EduSphere.Domain.Lms.ModulePrerequisite> ModulePrerequisites => Set<Tabsan.EduSphere.Domain.Lms.ModulePrerequisite>();

    // Plan M8 — late policy, overrides, student groups and peer review
    public DbSet<LatePolicy> LatePolicies => Set<LatePolicy>();
    public DbSet<AssignmentOverride> AssignmentOverrides => Set<AssignmentOverride>();
    public DbSet<GroupSet> GroupSets => Set<GroupSet>();
    public DbSet<StudentGroup> StudentGroups => Set<StudentGroup>();
    public DbSet<StudentGroupMember> StudentGroupMembers => Set<StudentGroupMember>();
    public DbSet<PeerReview> PeerReviews => Set<PeerReview>();

    // Plan M9 — similarity checking
    public DbSet<Tabsan.EduSphere.Domain.Similarity.SimilaritySetting> SimilaritySettings => Set<Tabsan.EduSphere.Domain.Similarity.SimilaritySetting>();
    public DbSet<Tabsan.EduSphere.Domain.Similarity.SimilarityCheck> SimilarityChecks => Set<Tabsan.EduSphere.Domain.Similarity.SimilarityCheck>();
    public DbSet<Tabsan.EduSphere.Domain.Similarity.SimilarityDocument> SimilarityDocuments => Set<Tabsan.EduSphere.Domain.Similarity.SimilarityDocument>();
    public DbSet<Tabsan.EduSphere.Domain.Similarity.SimilarityFingerprint> SimilarityFingerprints => Set<Tabsan.EduSphere.Domain.Similarity.SimilarityFingerprint>();

    // Plan M10 — live classes
    public DbSet<Tabsan.EduSphere.Domain.LiveClasses.ConferenceSetting> ConferenceSettings => Set<Tabsan.EduSphere.Domain.LiveClasses.ConferenceSetting>();
    public DbSet<Tabsan.EduSphere.Domain.LiveClasses.LiveSession> LiveSessions => Set<Tabsan.EduSphere.Domain.LiveClasses.LiveSession>();
    public DbSet<Tabsan.EduSphere.Domain.LiveClasses.LiveSessionAttendance> LiveSessionAttendances => Set<Tabsan.EduSphere.Domain.LiveClasses.LiveSessionAttendance>();
    // Microsoft Teams link: attendance from Teams classes and the saved Teams chat.
    public DbSet<Tabsan.EduSphere.Domain.Teams.TeamsSetting> TeamsSettings => Set<Tabsan.EduSphere.Domain.Teams.TeamsSetting>();
    public DbSet<Tabsan.EduSphere.Domain.Teams.TeamsAccountLink> TeamsAccountLinks => Set<Tabsan.EduSphere.Domain.Teams.TeamsAccountLink>();
    public DbSet<Tabsan.EduSphere.Domain.Teams.TeamsChannelLink> TeamsChannelLinks => Set<Tabsan.EduSphere.Domain.Teams.TeamsChannelLink>();
    public DbSet<Tabsan.EduSphere.Domain.Teams.TeamsMeetingImport> TeamsMeetingImports => Set<Tabsan.EduSphere.Domain.Teams.TeamsMeetingImport>();
    public DbSet<Tabsan.EduSphere.Domain.Teams.TeamsChatMessage> TeamsChatMessages => Set<Tabsan.EduSphere.Domain.Teams.TeamsChatMessage>();
    // Plan M12 — mobile app
    public DbSet<Tabsan.EduSphere.Domain.Mobile.MobileDevice> MobileDevices => Set<Tabsan.EduSphere.Domain.Mobile.MobileDevice>();
    public DbSet<Tabsan.EduSphere.Domain.Mobile.MobileCrashReport> MobileCrashReports => Set<Tabsan.EduSphere.Domain.Mobile.MobileCrashReport>();
    // Plan M14.3 — personal access tokens
    public DbSet<Tabsan.EduSphere.Domain.Identity.ApiToken> ApiTokens => Set<Tabsan.EduSphere.Domain.Identity.ApiToken>();
    // Plan M13 — SCORM packages and the xAPI statement store
    public DbSet<Tabsan.EduSphere.Domain.Lms.ScormPackage> ScormPackages => Set<Tabsan.EduSphere.Domain.Lms.ScormPackage>();
    public DbSet<Tabsan.EduSphere.Domain.Lms.ScormAttempt> ScormAttempts => Set<Tabsan.EduSphere.Domain.Lms.ScormAttempt>();
    public DbSet<Tabsan.EduSphere.Domain.Lms.XapiCredential> XapiCredentials => Set<Tabsan.EduSphere.Domain.Lms.XapiCredential>();
    public DbSet<Tabsan.EduSphere.Domain.Lms.XapiStatement> XapiStatements => Set<Tabsan.EduSphere.Domain.Lms.XapiStatement>();
    // Plan M4.3 — Web Push.
    public DbSet<Tabsan.EduSphere.Domain.Notifications.PushSubscription> PushSubscriptions => Set<Tabsan.EduSphere.Domain.Notifications.PushSubscription>();
    public DbSet<Tabsan.EduSphere.Domain.Notifications.NotificationPreference> NotificationPreferences => Set<Tabsan.EduSphere.Domain.Notifications.NotificationPreference>();
    /// <summary>Plan M19.6: email summaries of unread notifications.</summary>
    public DbSet<Tabsan.EduSphere.Domain.Notifications.EmailDigestSetting> EmailDigestSettings => Set<Tabsan.EduSphere.Domain.Notifications.EmailDigestSetting>();
    // Calendar feed links and the due-date reminders already sent.
    public DbSet<Tabsan.EduSphere.Domain.Calendar.CalendarFeedToken> CalendarFeedTokens => Set<Tabsan.EduSphere.Domain.Calendar.CalendarFeedToken>();
    public DbSet<Tabsan.EduSphere.Domain.Calendar.DueReminderLog> DueReminderLogs => Set<Tabsan.EduSphere.Domain.Calendar.DueReminderLog>();
    // Messaging between teachers, students, parents and staff.
    public DbSet<Tabsan.EduSphere.Domain.Messaging.Conversation> Conversations => Set<Tabsan.EduSphere.Domain.Messaging.Conversation>();
    public DbSet<Tabsan.EduSphere.Domain.Messaging.ConversationParticipant> ConversationParticipants => Set<Tabsan.EduSphere.Domain.Messaging.ConversationParticipant>();
    public DbSet<Tabsan.EduSphere.Domain.Messaging.ConversationMessage> ConversationMessages => Set<Tabsan.EduSphere.Domain.Messaging.ConversationMessage>();
    public DbSet<Tabsan.EduSphere.Domain.Messaging.MessageReport> MessageReports => Set<Tabsan.EduSphere.Domain.Messaging.MessageReport>();
    public DbSet<Tabsan.EduSphere.Domain.Messaging.MessagingPause> MessagingPauses => Set<Tabsan.EduSphere.Domain.Messaging.MessagingPause>();
    public DbSet<Tabsan.EduSphere.Domain.Messaging.MessagingSettings> MessagingSettings => Set<Tabsan.EduSphere.Domain.Messaging.MessagingSettings>();
    public DbSet<Tabsan.EduSphere.Domain.Achievements.Badge> Badges => Set<Tabsan.EduSphere.Domain.Achievements.Badge>();
    public DbSet<Tabsan.EduSphere.Domain.Achievements.BadgeAward> BadgeAwards => Set<Tabsan.EduSphere.Domain.Achievements.BadgeAward>();
    public DbSet<Tabsan.EduSphere.Domain.Achievements.Portfolio> Portfolios => Set<Tabsan.EduSphere.Domain.Achievements.Portfolio>();
    public DbSet<Tabsan.EduSphere.Domain.Achievements.PortfolioEntry> PortfolioEntries => Set<Tabsan.EduSphere.Domain.Achievements.PortfolioEntry>();
    public DbSet<Tabsan.EduSphere.Domain.Lms.CourseActivity> CourseActivities => Set<Tabsan.EduSphere.Domain.Lms.CourseActivity>();
    public DbSet<Tabsan.EduSphere.Domain.Lms.WikiPage> WikiPages => Set<Tabsan.EduSphere.Domain.Lms.WikiPage>();
    public DbSet<Tabsan.EduSphere.Domain.Lms.WikiRevision> WikiRevisions => Set<Tabsan.EduSphere.Domain.Lms.WikiRevision>();
    public DbSet<Tabsan.EduSphere.Domain.Lms.GlossaryEntry> GlossaryEntries => Set<Tabsan.EduSphere.Domain.Lms.GlossaryEntry>();
    public DbSet<Tabsan.EduSphere.Domain.Lms.DatabaseField> DatabaseFields => Set<Tabsan.EduSphere.Domain.Lms.DatabaseField>();
    public DbSet<Tabsan.EduSphere.Domain.Lms.DatabaseRecord> DatabaseRecords => Set<Tabsan.EduSphere.Domain.Lms.DatabaseRecord>();
    public DbSet<Tabsan.EduSphere.Domain.Lms.LessonPage> LessonPages => Set<Tabsan.EduSphere.Domain.Lms.LessonPage>();
    public DbSet<Tabsan.EduSphere.Domain.Lms.LessonAttempt> LessonAttempts => Set<Tabsan.EduSphere.Domain.Lms.LessonAttempt>();
    public DbSet<Tabsan.EduSphere.Domain.Lms.VideoCaption> VideoCaptions => Set<Tabsan.EduSphere.Domain.Lms.VideoCaption>();
    public DbSet<Tabsan.EduSphere.Domain.Lms.VideoQuestion> VideoQuestions => Set<Tabsan.EduSphere.Domain.Lms.VideoQuestion>();
    public DbSet<Tabsan.EduSphere.Domain.Lms.VideoQuestionAnswer> VideoQuestionAnswers => Set<Tabsan.EduSphere.Domain.Lms.VideoQuestionAnswer>();
    // Insights: students at risk (the kept checks) and custom reports.
    public DbSet<Tabsan.EduSphere.Domain.Insights.StudentRiskFlag> StudentRiskFlags => Set<Tabsan.EduSphere.Domain.Insights.StudentRiskFlag>();
    public DbSet<Tabsan.EduSphere.Domain.Insights.CustomReport> CustomReports => Set<Tabsan.EduSphere.Domain.Insights.CustomReport>();
    // Bookings: parent–teacher interviews and office hours.
    public DbSet<Tabsan.EduSphere.Domain.Community.BookingSchedule> BookingSchedules => Set<Tabsan.EduSphere.Domain.Community.BookingSchedule>();
    public DbSet<Tabsan.EduSphere.Domain.Community.BookingSlot> BookingSlots => Set<Tabsan.EduSphere.Domain.Community.BookingSlot>();
    public DbSet<Tabsan.EduSphere.Domain.Community.SlotBooking> SlotBookings => Set<Tabsan.EduSphere.Domain.Community.SlotBooking>();
    // Comments on school news.
    public DbSet<Tabsan.EduSphere.Domain.Community.NewsComment> NewsComments => Set<Tabsan.EduSphere.Domain.Community.NewsComment>();
    // House points.
    public DbSet<Tabsan.EduSphere.Domain.Pastoral.House> Houses => Set<Tabsan.EduSphere.Domain.Pastoral.House>();
    public DbSet<Tabsan.EduSphere.Domain.Pastoral.HouseMember> HouseMembers => Set<Tabsan.EduSphere.Domain.Pastoral.HouseMember>();
    public DbSet<Tabsan.EduSphere.Domain.Pastoral.HousePointAward> HousePointAwards => Set<Tabsan.EduSphere.Domain.Pastoral.HousePointAward>();
    // Course copy: courses shared as templates, and the copies made into each course.
    public DbSet<Tabsan.EduSphere.Domain.Lms.CourseTemplate> CourseTemplates => Set<Tabsan.EduSphere.Domain.Lms.CourseTemplate>();
    public DbSet<Tabsan.EduSphere.Domain.Lms.CourseCopyRun> CourseCopyRuns => Set<Tabsan.EduSphere.Domain.Lms.CourseCopyRun>();
    public DbSet<Tabsan.EduSphere.Domain.Lms.CourseTemplateFollower> CourseTemplateFollowers => Set<Tabsan.EduSphere.Domain.Lms.CourseTemplateFollower>();
    public DbSet<Tabsan.EduSphere.Domain.Lms.CourseCopyLink> CourseCopyLinks => Set<Tabsan.EduSphere.Domain.Lms.CourseCopyLink>();
    // School community: news, events with replies, online forms with answers.
    public DbSet<Tabsan.EduSphere.Domain.Community.NewsPost> NewsPosts => Set<Tabsan.EduSphere.Domain.Community.NewsPost>();
    public DbSet<Tabsan.EduSphere.Domain.Community.NewsRead> NewsReads => Set<Tabsan.EduSphere.Domain.Community.NewsRead>();
    public DbSet<Tabsan.EduSphere.Domain.Community.SchoolEvent> SchoolEvents => Set<Tabsan.EduSphere.Domain.Community.SchoolEvent>();
    public DbSet<Tabsan.EduSphere.Domain.Community.EventReply> EventReplies => Set<Tabsan.EduSphere.Domain.Community.EventReply>();
    public DbSet<Tabsan.EduSphere.Domain.Community.SchoolForm> SchoolForms => Set<Tabsan.EduSphere.Domain.Community.SchoolForm>();
    // Plan M19.7: polls.
    public DbSet<Tabsan.EduSphere.Domain.Community.SchoolPoll> SchoolPolls => Set<Tabsan.EduSphere.Domain.Community.SchoolPoll>();
    public DbSet<Tabsan.EduSphere.Domain.Community.PollOption> PollOptions => Set<Tabsan.EduSphere.Domain.Community.PollOption>();
    public DbSet<Tabsan.EduSphere.Domain.Community.PollVote> PollVotes => Set<Tabsan.EduSphere.Domain.Community.PollVote>();
    public DbSet<Tabsan.EduSphere.Domain.Community.FormField> FormFields => Set<Tabsan.EduSphere.Domain.Community.FormField>();
    public DbSet<Tabsan.EduSphere.Domain.Community.FormResponse> FormResponses => Set<Tabsan.EduSphere.Domain.Community.FormResponse>();
    // Pictures added in the content editor.
    public DbSet<Tabsan.EduSphere.Domain.Lms.EditorImage> EditorImages => Set<Tabsan.EduSphere.Domain.Lms.EditorImage>();
    // Pastoral care and wellbeing: notes, follow-ups, support plans, check-ins and each school's wellbeing team.
    public DbSet<Tabsan.EduSphere.Domain.Pastoral.PastoralRecord> PastoralRecords => Set<Tabsan.EduSphere.Domain.Pastoral.PastoralRecord>();
    public DbSet<Tabsan.EduSphere.Domain.Pastoral.PastoralNote> PastoralNotes => Set<Tabsan.EduSphere.Domain.Pastoral.PastoralNote>();
    public DbSet<Tabsan.EduSphere.Domain.Pastoral.SupportPlan> SupportPlans => Set<Tabsan.EduSphere.Domain.Pastoral.SupportPlan>();
    public DbSet<Tabsan.EduSphere.Domain.Pastoral.WellbeingCheckIn> WellbeingCheckIns => Set<Tabsan.EduSphere.Domain.Pastoral.WellbeingCheckIn>();
    public DbSet<Tabsan.EduSphere.Domain.Pastoral.PastoralTeamMember> PastoralTeamMembers => Set<Tabsan.EduSphere.Domain.Pastoral.PastoralTeamMember>();
    public DbSet<Tabsan.EduSphere.Domain.Pastoral.PastoralCategory> PastoralCategories => Set<Tabsan.EduSphere.Domain.Pastoral.PastoralCategory>();
    public DbSet<Tabsan.EduSphere.Domain.Pastoral.PastoralSettings> PastoralSettings => Set<Tabsan.EduSphere.Domain.Pastoral.PastoralSettings>();

    /// <summary>Published and draft result marks per student per course offering.</summary>
    public DbSet<Result> Results => Set<Result>();

    /// <summary>Configured GPA score thresholds used to derive grade points.</summary>
    public DbSet<GpaScaleRule> GpaScaleRules => Set<GpaScaleRule>();

    /// <summary>Configured assessment components and their score weightages.</summary>
    public DbSet<ResultComponentRule> ResultComponentRules => Set<ResultComponentRule>();

    /// <summary>Audit log of every transcript export request.</summary>
    public DbSet<TranscriptExportLog> TranscriptExportLogs => Set<TranscriptExportLog>();

    // ── Phase 2: Safe Data Storage Strategy ──────────────────────────────────
    /// <summary>Template metadata for degree/transcript document generation.</summary>
    public DbSet<AcademicDocumentTemplate> AcademicDocumentTemplates => Set<AcademicDocumentTemplate>();
    /// <summary>Persisted degree certificate generation records.</summary>
    public DbSet<DegreeDocumentRecord> DegreeDocuments => Set<DegreeDocumentRecord>();
    /// <summary>Persisted transcript generation records.</summary>
    public DbSet<TranscriptDocumentRecord> TranscriptDocuments => Set<TranscriptDocumentRecord>();

    // ── Phase 4: Notifications and Attendance ──────────────────────────────────
    /// <summary>Notification headers created by users or the system.</summary>
    public DbSet<Notification> Notifications => Set<Notification>();

    /// <summary>Per-user delivery and read-state records for notifications.</summary>
    public DbSet<NotificationRecipient> NotificationRecipients => Set<NotificationRecipient>();

    /// <summary>Daily per-student session attendance records.</summary>
    public DbSet<AttendanceRecord> AttendanceRecords => Set<AttendanceRecord>();
    /// <summary>Absence alerts: one notice per student and day, told to the parents, with the family's explanation.</summary>
    public DbSet<AbsenceNotice> AbsenceNotices => Set<AbsenceNotice>();

    // ── Plan M19.4: medical records ────────────────────────────────────────────
    public DbSet<Tabsan.EduSphere.Domain.Medical.MedicalCondition> MedicalConditions => Set<Tabsan.EduSphere.Domain.Medical.MedicalCondition>();
    public DbSet<Tabsan.EduSphere.Domain.Medical.StudentMedication> StudentMedications => Set<Tabsan.EduSphere.Domain.Medical.StudentMedication>();
    public DbSet<Tabsan.EduSphere.Domain.Medical.MedicalProfile> MedicalProfiles => Set<Tabsan.EduSphere.Domain.Medical.MedicalProfile>();
    public DbSet<Tabsan.EduSphere.Domain.Medical.SickBayVisit> SickBayVisits => Set<Tabsan.EduSphere.Domain.Medical.SickBayVisit>();

    // ── Plan M19.5: excursions ─────────────────────────────────────────────────
    public DbSet<Tabsan.EduSphere.Domain.Community.Excursion> Excursions => Set<Tabsan.EduSphere.Domain.Community.Excursion>();
    public DbSet<Tabsan.EduSphere.Domain.Community.ExcursionApproval> ExcursionApprovals => Set<Tabsan.EduSphere.Domain.Community.ExcursionApproval>();
    public DbSet<Tabsan.EduSphere.Domain.Community.ExcursionPermission> ExcursionPermissions => Set<Tabsan.EduSphere.Domain.Community.ExcursionPermission>();

    // ── Phase 5: Quizzes ───────────────────────────────────────────────────────
    /// <summary>Quiz headers authored by faculty for course offerings.</summary>
    public DbSet<Quiz> Quizzes => Set<Quiz>();

    /// <summary>Questions belonging to quizzes.</summary>
    public DbSet<QuizQuestion> QuizQuestions => Set<QuizQuestion>();

    /// <summary>Answer options for MCQ and TrueFalse questions.</summary>
    public DbSet<QuizOption> QuizOptions => Set<QuizOption>();

    /// <summary>Student attempt records for quizzes.</summary>
    public DbSet<QuizAttempt> QuizAttempts => Set<QuizAttempt>();

    /// <summary>Per-question answers submitted by students within an attempt.</summary>
    public DbSet<QuizAnswer> QuizAnswers => Set<QuizAnswer>();

    // ── Plan M2: Quiz engine upgrade ───────────────────────────────────────
    public DbSet<QuizAnswerSelection> QuizAnswerSelections => Set<QuizAnswerSelection>();
    public DbSet<QuizAttemptItem> QuizAttemptItems => Set<QuizAttemptItem>();
    public DbSet<QuestionBank> QuestionBanks => Set<QuestionBank>();
    public DbSet<QuizQuestionGroup> QuizQuestionGroups => Set<QuizQuestionGroup>();
    public DbSet<QuizAccommodation> QuizAccommodations => Set<QuizAccommodation>();
    public DbSet<QuizAvailabilityOverride> QuizAvailabilityOverrides => Set<QuizAvailabilityOverride>();

    // ── Phase 5: FYP ──────────────────────────────────────────────────────────
    /// <summary>Final Year Projects proposed and managed by students.</summary>
    public DbSet<FypProject> FypProjects => Set<FypProject>();

    /// <summary>Faculty panel members (supervisors, co-supervisors, examiners) per project.</summary>
    public DbSet<FypPanelMember> FypPanelMembers => Set<FypPanelMember>();

    /// <summary>Supervision and review meetings scheduled for FYP projects.</summary>
    public DbSet<FypMeeting> FypMeetings => Set<FypMeeting>();

    // ── Phase 6: AI Chat ──────────────────────────────────────────────────────────
    /// <summary>AI chat conversations initiated by users.</summary>
    public DbSet<ChatConversation> ChatConversations => Set<ChatConversation>();
    /// <summary>Plan M19.8: where students may use the AI assistant.</summary>
    public DbSet<AiRule> AiRules => Set<AiRule>();
    /// <summary>Plan M19.8: every use of AI (without the words).</summary>
    public DbSet<AiUse> AiUses => Set<AiUse>();
    // Plan M19.9: the class builder.
    public DbSet<Tabsan.EduSphere.Domain.Classes.ClassPlan> ClassPlans => Set<Tabsan.EduSphere.Domain.Classes.ClassPlan>();
    public DbSet<Tabsan.EduSphere.Domain.Classes.PlannedClass> PlannedClasses => Set<Tabsan.EduSphere.Domain.Classes.PlannedClass>();
    public DbSet<Tabsan.EduSphere.Domain.Classes.ClassPlanStudent> ClassPlanStudents => Set<Tabsan.EduSphere.Domain.Classes.ClassPlanStudent>();
    public DbSet<Tabsan.EduSphere.Domain.Classes.ClassRequest> ClassRequests => Set<Tabsan.EduSphere.Domain.Classes.ClassRequest>();
    // Plan M19.10: booking rooms and equipment.
    public DbSet<Tabsan.EduSphere.Domain.Facilities.BookableResource> BookableResources => Set<Tabsan.EduSphere.Domain.Facilities.BookableResource>();
    public DbSet<Tabsan.EduSphere.Domain.Facilities.ResourceBooking> ResourceBookings => Set<Tabsan.EduSphere.Domain.Facilities.ResourceBooking>();
    // Plan M19.11: message templates and groups.
    public DbSet<Tabsan.EduSphere.Domain.Messaging.MessageTemplate> MessageTemplates => Set<Tabsan.EduSphere.Domain.Messaging.MessageTemplate>();
    public DbSet<Tabsan.EduSphere.Domain.Messaging.MessageGroup> MessageGroups => Set<Tabsan.EduSphere.Domain.Messaging.MessageGroup>();
    public DbSet<Tabsan.EduSphere.Domain.Messaging.MessageGroupMember> MessageGroupMembers => Set<Tabsan.EduSphere.Domain.Messaging.MessageGroupMember>();
    // Plan M19.12: sports teams, fixtures and choosing a sport.
    public DbSet<Tabsan.EduSphere.Domain.Sports.Team> Teams => Set<Tabsan.EduSphere.Domain.Sports.Team>();
    public DbSet<Tabsan.EduSphere.Domain.Sports.TeamMember> TeamMembers => Set<Tabsan.EduSphere.Domain.Sports.TeamMember>();
    public DbSet<Tabsan.EduSphere.Domain.Sports.Fixture> Fixtures => Set<Tabsan.EduSphere.Domain.Sports.Fixture>();
    public DbSet<Tabsan.EduSphere.Domain.Sports.FixtureReply> FixtureReplies => Set<Tabsan.EduSphere.Domain.Sports.FixtureReply>();
    public DbSet<Tabsan.EduSphere.Domain.Sports.SportChoiceRound> SportChoiceRounds => Set<Tabsan.EduSphere.Domain.Sports.SportChoiceRound>();
    public DbSet<Tabsan.EduSphere.Domain.Sports.SportOption> SportOptions => Set<Tabsan.EduSphere.Domain.Sports.SportOption>();
    public DbSet<Tabsan.EduSphere.Domain.Sports.SportChoice> SportChoices => Set<Tabsan.EduSphere.Domain.Sports.SportChoice>();
    // Plan M19.13: students' notebooks (read by nobody but the student).
    public DbSet<Tabsan.EduSphere.Domain.Lms.StudentNote> StudentNotes => Set<Tabsan.EduSphere.Domain.Lms.StudentNote>();
    // Plan M19.14: sign-in cards.
    public DbSet<Tabsan.EduSphere.Domain.Identity.SignInCard> SignInCards => Set<Tabsan.EduSphere.Domain.Identity.SignInCard>();

    // Plan M20.1: school reports.
    public DbSet<Tabsan.EduSphere.Domain.SchoolReports.ReportRound> ReportRounds => Set<Tabsan.EduSphere.Domain.SchoolReports.ReportRound>();
    public DbSet<Tabsan.EduSphere.Domain.SchoolReports.ReportCourse> ReportCourses => Set<Tabsan.EduSphere.Domain.SchoolReports.ReportCourse>();
    public DbSet<Tabsan.EduSphere.Domain.SchoolReports.SubjectReport> SubjectReports => Set<Tabsan.EduSphere.Domain.SchoolReports.SubjectReport>();
    public DbSet<Tabsan.EduSphere.Domain.SchoolReports.StudentReport> StudentReports => Set<Tabsan.EduSphere.Domain.SchoolReports.StudentReport>();
    public DbSet<Tabsan.EduSphere.Domain.SchoolReports.ReportClassTeacher> ReportClassTeachers => Set<Tabsan.EduSphere.Domain.SchoolReports.ReportClassTeacher>();
    public DbSet<Tabsan.EduSphere.Domain.SchoolReports.ReportPhrase> ReportPhrases => Set<Tabsan.EduSphere.Domain.SchoolReports.ReportPhrase>();
    public DbSet<Tabsan.EduSphere.Domain.Identity.CardSignInWindow> CardSignInWindows => Set<Tabsan.EduSphere.Domain.Identity.CardSignInWindow>();

    /// <summary>Individual message turns (user and assistant) within a chat conversation.</summary>
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();

    // ── Phase 8: Student Lifecycle ─────────────────────────────────────────────────
    /// <summary>Requests from students/teachers to modify their profile information.</summary>
    public DbSet<AdminChangeRequest> AdminChangeRequests => Set<AdminChangeRequest>();

    /// <summary>Requests from teachers to modify attendance or result records.</summary>
    public DbSet<TeacherModificationRequest> TeacherModificationRequests => Set<TeacherModificationRequest>();

    /// <summary>Payment receipts issued to students for fee collection.</summary>
    public DbSet<PaymentReceipt> PaymentReceipts => Set<PaymentReceipt>();

    // ── Phase 9: Timetable, Report Settings, Module Roles ─────────────────────────
    /// <summary>Department/semester timetables created by admins.</summary>
    public DbSet<Timetable> Timetables => Set<Timetable>();

    /// <summary>Individual scheduled slots within a timetable.</summary>
    public DbSet<TimetableEntry> TimetableEntries => Set<TimetableEntry>();

    /// <summary>Physical campus buildings — managed by Admin/SuperAdmin, used in timetable dropdowns.</summary>
    public DbSet<Building> Buildings => Set<Building>();

    /// <summary>Rooms within buildings — managed by Admin/SuperAdmin, used in timetable dropdowns.</summary>
    public DbSet<Room> Rooms => Set<Room>();

    /// <summary>Report definitions configurable by Super Admin (name, purpose, active flag).</summary>
    public DbSet<ReportDefinition> ReportDefinitions => Set<ReportDefinition>();

    /// <summary>Per-role visibility assignments for each report definition.</summary>
    public DbSet<ReportRoleAssignment> ReportRoleAssignments => Set<ReportRoleAssignment>();

    /// <summary>Per-role access assignments for each module (beyond mandatory/licensed).</summary>
    public DbSet<ModuleRoleAssignment> ModuleRoleAssignments => Set<ModuleRoleAssignment>();

    /// <summary>Sidebar navigation menu items (top-level and sub-menus).</summary>
    public DbSet<SidebarMenuItem> SidebarMenuItems => Set<SidebarMenuItem>();

    /// <summary>Per-role visibility assignments for each sidebar menu item.</summary>
    public DbSet<SidebarMenuRoleAccess> SidebarMenuRoleAccesses => Set<SidebarMenuRoleAccess>();

    /// <summary>Key-value pairs for institution-wide portal branding (university name, brand initials, etc.).</summary>
    public DbSet<PortalSetting> PortalSettings => Set<PortalSetting>();

    // ── Phase 10: Security & Email Infrastructure ──────────────────────────────
    /// <summary>Append-only log of previous password hashes for reuse-prevention policy.</summary>
    public DbSet<PasswordHistoryEntry> PasswordHistory => Set<PasswordHistoryEntry>();

    /// <summary>Append-only log of all outbound email send attempts and their outcome.</summary>
    public DbSet<OutboundEmailLog> OutboundEmailLogs => Set<OutboundEmailLog>();

    // ── Phase 12: Academic Calendar ────────────────────────────────────────────
    /// <summary>Named academic deadlines attached to semesters (census dates, exam periods, etc.).</summary>
    public DbSet<AcademicDeadline> AcademicDeadlines => Set<AcademicDeadline>();

    // ── Phase 14: Helpdesk / Support Ticketing ─────────────────────────────────
    /// <summary>Support tickets submitted by Students and Faculty.</summary>
    public DbSet<SupportTicket> SupportTickets => Set<SupportTicket>();
    /// <summary>Thread messages on support tickets.</summary>
    public DbSet<SupportTicketMessage> SupportTicketMessages => Set<SupportTicketMessage>();

    // ── Phase 16: Faculty Grading — Rubric-Based Grading ──────────────────────
    /// <summary>Rubrics attached to assignments for structured grading.</summary>
    public DbSet<Rubric> Rubrics => Set<Rubric>();
    /// <summary>Criteria rows within a rubric (e.g. Clarity, Depth).</summary>
    public DbSet<RubricCriterion> RubricCriteria => Set<RubricCriterion>();
    /// <summary>Performance levels for a rubric criterion (e.g. Excellent / Good / Poor).</summary>
    public DbSet<RubricLevel> RubricLevels => Set<RubricLevel>();
    /// <summary>Records which level was selected for each criterion per student submission.</summary>
    public DbSet<RubricStudentGrade> RubricStudentGrades => Set<RubricStudentGrade>();

    // ── Phase 17: Degree Audit System ─────────────────────────────────────────
    /// <summary>Graduation requirement rules defined per academic program.</summary>
    public DbSet<DegreeRule> DegreeRules => Set<DegreeRule>();
    /// <summary>Individual required courses within a degree rule.</summary>
    public DbSet<DegreeRuleRequiredCourse> DegreeRuleRequiredCourses => Set<DegreeRuleRequiredCourse>();

    // ── Phase 18: Graduation Workflow ──────────────────────────────────────────
    /// <summary>Student graduation applications subject to multi-stage approval.</summary>
    public DbSet<GraduationApplication> GraduationApplications => Set<GraduationApplication>();
    /// <summary>Individual approval records per stage within a graduation application.</summary>
    public DbSet<GraduationApplicationApproval> GraduationApplicationApprovals => Set<GraduationApplicationApproval>();

    // ── Phase 19: Advanced Course Creation & Grading Config ────────────────────
    /// <summary>Per-course grading configurations (pass threshold, grade ranges).</summary>
    public DbSet<CourseGradingConfig> CourseGradingConfigs => Set<CourseGradingConfig>();

    // ── Phase 20: Learning Management System (LMS) ─────────────────────────────
    /// <summary>Week-based course content modules for a course offering.</summary>
    public DbSet<CourseContentModule> CourseContentModules => Set<CourseContentModule>();
    /// <summary>Video attachments for a course content module.</summary>
    public DbSet<ContentVideo> ContentVideos => Set<ContentVideo>();
    /// <summary>Forum discussion threads per course offering.</summary>
    public DbSet<DiscussionThread> DiscussionThreads => Set<DiscussionThread>();
    /// <summary>Replies within a discussion thread.</summary>
    public DbSet<DiscussionReply> DiscussionReplies => Set<DiscussionReply>();
    /// <summary>Announcements for a course offering or department-wide.</summary>
    public DbSet<CourseAnnouncement> CourseAnnouncements => Set<CourseAnnouncement>();
    /// <summary>Tenant/campus scoped course materials (file/link) for department/program/semester/subject-course slices.</summary>
    public DbSet<CourseMaterial> CourseMaterials => Set<CourseMaterial>();

    // Final-Touches Phase 21 Stage 21.1 — Study Planner
    /// <summary>Student semester study plans.</summary>
    public DbSet<StudyPlan> StudyPlans => Set<StudyPlan>();
    /// <summary>Course line items within a student study plan.</summary>
    public DbSet<StudyPlanCourse> StudyPlanCourses => Set<StudyPlanCourse>();

    // ── Phase 22: External Integrations ───────────────────────────────────────
    /// <summary>Accreditation / government report templates defined by SuperAdmin.</summary>
    public DbSet<AccreditationTemplate> AccreditationTemplates => Set<AccreditationTemplate>();

    // ── Phase 25: Academic Engine Unification ──────────────────────────────────
    /// <summary>Institution-level grading profiles (pass threshold + grade bands) per institution type.</summary>
    public DbSet<InstitutionGradingProfile> InstitutionGradingProfiles => Set<InstitutionGradingProfile>();

    // ── Phase 26: School and College Functional Expansion ─────────────────────
    /// <summary>School stream master records (Science/Commerce/Arts etc.).</summary>
    public DbSet<SchoolStream> SchoolStreams => Set<SchoolStream>();
    /// <summary>Links students to streams for school-mode subject constraints.</summary>
    public DbSet<StudentStreamAssignment> StudentStreamAssignments => Set<StudentStreamAssignment>();
    /// <summary>Generated report-card snapshots per student and period.</summary>
    public DbSet<StudentReportCard> StudentReportCards => Set<StudentReportCard>();
    /// <summary>Bulk promotion batch headers.</summary>
    public DbSet<BulkPromotionBatch> BulkPromotionBatches => Set<BulkPromotionBatch>();
    /// <summary>Per-student bulk promotion batch entries.</summary>
    public DbSet<BulkPromotionEntry> BulkPromotionEntries => Set<BulkPromotionEntry>();
    /// <summary>Parent to student read-only access links.</summary>
    public DbSet<ParentStudentLink> ParentStudentLinks => Set<ParentStudentLink>();

    /// <summary>
    /// Scans the current assembly for all IEntityTypeConfiguration implementations
    /// and applies them automatically. This keeps OnModelCreating clean as the
    /// schema grows across phases.
    /// </summary>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Discover and apply all entity configurations in this assembly automatically.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }

    /// <summary>
    /// Intercepts SaveChanges to automatically update the UpdatedAt timestamp
    /// on any BaseEntity that has been modified.
    /// </summary>
    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        EnforceImmutableAuditLogs();
        SetAuditTimestamps();
        return base.SaveChangesAsync(cancellationToken);
    }

    private void EnforceImmutableAuditLogs()
    {
        foreach (var entry in ChangeTracker.Entries<AuditLog>())
        {
            if (entry.State == EntityState.Modified || entry.State == EntityState.Deleted)
            {
                throw new InvalidOperationException("Audit logs are immutable and cannot be updated or deleted.");
            }
        }
    }

    /// <summary>
    /// Iterates all tracked entries that implement BaseEntity and updates
    /// their UpdatedAt timestamp before writing to the database.
    /// </summary>
    private void SetAuditTimestamps()
    {
        foreach (var entry in ChangeTracker.Entries<Domain.Common.BaseEntity>())
        {
            if (entry.State == EntityState.Added || entry.State == EntityState.Modified)
                entry.Entity.Touch();
        }
    }
}
