using Tabsan.EduSphere.Domain.Common;

namespace Tabsan.EduSphere.Domain.SchoolReports;

// Plan M20.1: school reports — teachers write about each student, the school checks it, and each family gets its report.

public enum ReportRoundStatus : byte
{
    /// <summary>Only the admins see it.</summary>
    Draft = 0,
    /// <summary>Teachers write; the admins approve or send back.</summary>
    Writing = 1,
    /// <summary>Families have their reports. Admins can still correct one.</summary>
    Published = 2
}

public enum ReportCourseStatus : byte
{
    Writing = 0,
    HandedIn = 1,
    SentBack = 2,
    Approved = 3
}

/// <summary>How a student worked, or behaved, in a course.</summary>
public enum ReportRating : byte
{
    Excellent = 1,
    Good = 2,
    Satisfactory = 3,
    NeedsImprovement = 4
}

/// <summary>The reports of some year levels for one part of the year ("Mid-year report 2026").</summary>
public class ReportRound : BaseEntity
{
    public const int MaxNameLength = 120;
    public const int MaxMessageLength = 1000;
    public const int MaxResultTypesLength = 1000;
    public const int MaxLevel = 20;

    public Guid? TenantId { get; private set; }
    /// <summary>Null = the whole school.</summary>
    public Guid? CampusId { get; private set; }
    /// <summary>0 university, 1 school, 2 college: the same numbers are other levels there.</summary>
    public int InstitutionType { get; private set; }
    public string Name { get; private set; } = default!;
    public int LevelFrom { get; private set; }
    public int LevelTo { get; private set; }
    /// <summary>Attendance is counted from here to <see cref="PeriodTo"/>, and courses that run then are reported on.</summary>
    public DateOnly PeriodFrom { get; private set; }
    public DateOnly PeriodTo { get; private set; }
    /// <summary>When the teachers' comments are due.</summary>
    public DateTime DueAt { get; private set; }
    /// <summary>The kinds of results shown ("Midterm"), one per line; null = every published result.</summary>
    public string? ResultTypes { get; private set; }
    public bool ShowsAttendance { get; private set; }
    public bool ShowsOutcomes { get; private set; }
    public bool AsksRatings { get; private set; }
    /// <summary>The same words on every report (from the head of the school, or about the next term).</summary>
    public string? Message { get; private set; }
    public ReportRoundStatus Status { get; private set; }
    public DateTime? PublishedAt { get; private set; }
    public Guid CreatedByUserId { get; private set; }

    private ReportRound() { }

    public ReportRound(Guid? tenantId, Guid? campusId, int institutionType, int levelFrom, int levelTo, Guid createdByUserId)
    {
        if (institutionType is < 0 or > 2) throw new ArgumentException("Choose the kind of school.");
        if (levelFrom < 1 || levelTo > MaxLevel || levelFrom > levelTo) throw new ArgumentException("Choose the first and the last class or semester.");
        TenantId = tenantId;
        CampusId = campusId;
        InstitutionType = institutionType;
        LevelFrom = levelFrom;
        LevelTo = levelTo;
        CreatedByUserId = createdByUserId;
    }

    public IReadOnlyList<string> Types => ResultTypes?.Split('\n', StringSplitOptions.RemoveEmptyEntries) ?? [];

    public void Edit(string? name, DateOnly from, DateOnly to, DateTime dueAt, IEnumerable<string>? resultTypes, bool attendance, bool outcomes, bool ratings, string? message)
    {
        if (Status == ReportRoundStatus.Published) throw new ArgumentException("The reports are published already.");
        if (from == default || to < from) throw new ArgumentException("The end of the period is before its start.");
        if (to.DayNumber - from.DayNumber > 400) throw new ArgumentException("The period can be up to 400 days.");
        Name = DomainText.Required(name, MaxNameLength, "The name");
        Message = DomainText.Optional(message, MaxMessageLength, "The message");
        var types = string.Join('\n', (resultTypes ?? []).Select(t => (t ?? "").Trim()).Where(t => t.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase));
        if (types.Length > MaxResultTypesLength) throw new ArgumentException("There are too many kinds of results.");
        ResultTypes = types.Length == 0 ? null : types;
        PeriodFrom = from;
        PeriodTo = to;
        DueAt = dueAt;
        ShowsAttendance = attendance;
        ShowsOutcomes = outcomes;
        AsksRatings = ratings;
        Touch();
    }

    public void Open()
    {
        if (Status != ReportRoundStatus.Draft) throw new ArgumentException("The teachers are writing already.");
        Status = ReportRoundStatus.Writing;
        Touch();
    }

    public void Publish(DateTime now)
    {
        if (Status != ReportRoundStatus.Writing) throw new ArgumentException(Status == ReportRoundStatus.Published ? "The reports are published already." : "Open the writing first.");
        Status = ReportRoundStatus.Published;
        PublishedAt = now;
        Touch();
    }
}

/// <summary>How far the comments of one course are (made when its teacher starts).</summary>
public class ReportCourse : BaseEntity
{
    public const int MaxNoteLength = 1000;

    public Guid RoundId { get; private set; }
    public Guid CourseOfferingId { get; private set; }
    public ReportCourseStatus Status { get; private set; }
    public DateTime? HandedInAt { get; private set; }
    /// <summary>What to change, when it was sent back.</summary>
    public string? Note { get; private set; }
    public Guid? DecidedByUserId { get; private set; }

    private ReportCourse() { }

    public ReportCourse(Guid roundId, Guid courseOfferingId)
    {
        RoundId = roundId;
        CourseOfferingId = courseOfferingId;
    }

    /// <summary>The teacher can write (not while the school looks at it, nor after it was approved).</summary>
    public bool TeacherWrites => Status is ReportCourseStatus.Writing or ReportCourseStatus.SentBack;

    public void HandIn(DateTime now)
    {
        Status = ReportCourseStatus.HandedIn;
        HandedInAt = now;
        Note = null;
        Touch();
    }

    public void Approve(Guid byUserId)
    {
        Status = ReportCourseStatus.Approved;
        Note = null;
        DecidedByUserId = byUserId;
        Touch();
    }

    public void SendBack(string? note, Guid byUserId)
    {
        Note = DomainText.Required(note, MaxNoteLength, "What to change");
        Status = ReportCourseStatus.SentBack;
        DecidedByUserId = byUserId;
        Touch();
    }
}

/// <summary>What a teacher writes about a student in a course.</summary>
public class SubjectReport : BaseEntity
{
    public const int MaxCommentLength = 1000;

    public Guid RoundId { get; private set; }
    public Guid CourseOfferingId { get; private set; }
    public Guid StudentProfileId { get; private set; }
    public string? Comment { get; private set; }
    public ReportRating? Effort { get; private set; }
    public ReportRating? Behaviour { get; private set; }
    public Guid WrittenByUserId { get; private set; }

    private SubjectReport() { }

    public SubjectReport(Guid roundId, Guid courseOfferingId, Guid studentProfileId)
    {
        RoundId = roundId;
        CourseOfferingId = courseOfferingId;
        StudentProfileId = studentProfileId;
    }

    /// <summary>True when something changed.</summary>
    public bool Write(string? comment, ReportRating? effort, ReportRating? behaviour, Guid byUserId)
    {
        var text = DomainText.Optional(comment, MaxCommentLength, "A comment");
        if (text == Comment && effort == Effort && behaviour == Behaviour) return false;
        (Comment, Effort, Behaviour, WrittenByUserId) = (text, effort, behaviour, byUserId);
        Touch();
        return true;
    }
}

/// <summary>A student's report: the general comment, and once published the whole report as the family gets it.</summary>
public class StudentReport : BaseEntity
{
    public const int MaxCommentLength = 2000;
    public const int MaxReasonLength = 300;

    public Guid RoundId { get; private set; }
    public Guid StudentProfileId { get; private set; }
    public string? GeneralComment { get; private set; }
    public Guid? GeneralByUserId { get; private set; }
    /// <summary>Not given to the family for now (a student who has left, an open question).</summary>
    public bool Held { get; private set; }
    public string? HeldReason { get; private set; }
    /// <summary>The report as it was published (later marks and changed names do not alter it).</summary>
    public string? ContentJson { get; private set; }
    public DateTime? PublishedAt { get; private set; }
    /// <summary>When the school corrected it after publishing.</summary>
    public DateTime? CorrectedAt { get; private set; }
    /// <summary>When a parent (or the student, where nobody is linked) first opened it.</summary>
    public DateTime? SeenAt { get; private set; }

    private StudentReport() { }

    public StudentReport(Guid roundId, Guid studentProfileId)
    {
        RoundId = roundId;
        StudentProfileId = studentProfileId;
    }

    public bool IsWithFamily => PublishedAt is not null && !Held;

    public bool Write(string? comment, Guid byUserId)
    {
        var text = DomainText.Optional(comment, MaxCommentLength, "The general comment");
        if (text == GeneralComment) return false;
        GeneralComment = text;
        GeneralByUserId = text is null ? null : byUserId;
        Touch();
        return true;
    }

    public void Hold(bool held, string? reason)
    {
        HeldReason = held ? DomainText.Optional(reason, MaxReasonLength, "The reason") : null;
        Held = held;
        Touch();
    }

    public void Publish(string contentJson, DateTime now)
    {
        if (PublishedAt is null) PublishedAt = now;
        else { CorrectedAt = now; SeenAt = null; }
        ContentJson = contentJson;
        Touch();
    }

    public void Seen(DateTime now) => SeenAt ??= now;
}

/// <summary>The teacher who writes the general comments of a class (a department's students in one level).</summary>
public class ReportClassTeacher : BaseEntity
{
    public Guid RoundId { get; private set; }
    public Guid DepartmentId { get; private set; }
    public int Level { get; private set; }
    public Guid TeacherUserId { get; private set; }

    private ReportClassTeacher() { }

    public ReportClassTeacher(Guid roundId, Guid departmentId, int level, Guid teacherUserId)
    {
        RoundId = roundId;
        DepartmentId = departmentId;
        Level = level;
        TeacherUserId = teacherUserId;
    }

    public void Change(Guid teacherUserId) { TeacherUserId = teacherUserId; Touch(); }
}

/// <summary>A sentence a teacher uses again; {name} becomes the student's first name.</summary>
public class ReportPhrase : BaseEntity
{
    public const int MaxTextLength = 500;
    public const int MaxEach = 100;

    public Guid OwnerUserId { get; private set; }
    public string Text { get; private set; } = default!;

    private ReportPhrase() { }

    public ReportPhrase(Guid ownerUserId, string? text)
    {
        OwnerUserId = ownerUserId;
        Text = DomainText.Required(text, MaxTextLength, "The sentence");
    }
}
