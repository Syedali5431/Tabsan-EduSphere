using Tabsan.EduSphere.Domain.Common;

namespace Tabsan.EduSphere.Domain.Classes;

// Plan M19.9: the class builder — next year's classes from families' and teachers' requests, balanced, and changed by hand.

public enum ClassPlanStatus : byte
{
    /// <summary>The admins are working on it; families see only whether requests are open.</summary>
    Draft = 0,
    /// <summary>Families and teachers see each student's class.</summary>
    Published = 1
}

public enum ClassRequestKind : byte
{
    Together = 0,
    Apart = 1
}

public enum ClassRequestSource : byte
{
    Student = 0,
    Parent = 1,
    Staff = 2
}

internal static class ClassPlanText
{
    public static string Required(string? value, int max, string what)
    {
        var t = (value ?? "").Trim();
        if (t.Length == 0) throw new ArgumentException($"{what} is required.");
        if (t.Length > max) throw new ArgumentException($"{what} can be up to {max} characters.");
        return t;
    }

    public static string? Optional(string? value, int max, string what)
    {
        var t = (value ?? "").Trim();
        if (t.Length > max) throw new ArgumentException($"{what} can be up to {max} characters.");
        return t.Length == 0 ? null : t;
    }
}

/// <summary>The classes of one year level of a programme: the students in <see cref="Level"/> now, for <see cref="TargetLevel"/>.</summary>
public class ClassPlan : BaseEntity
{
    public const int MaxNameLength = 120;
    public const int MaxClasses = 20;

    public Guid? TenantId { get; private set; }
    public Guid DepartmentId { get; private set; }
    public Guid ProgramId { get; private set; }
    public string Name { get; private set; } = default!;
    /// <summary>The level the students are in when the plan is made.</summary>
    public int Level { get; private set; }
    /// <summary>The level the classes are for (the next one, or the same one when classes are regrouped).</summary>
    public int TargetLevel { get; private set; }
    /// <summary>The most students in one class.</summary>
    public int MaxSize { get; private set; }
    /// <summary>How many friends each student (and each parent, for a child) may name; 0 = families are not asked.</summary>
    public int FriendsEach { get; private set; }
    public ClassPlanStatus Status { get; private set; }
    /// <summary>Families may send requests until then (null = not open).</summary>
    public DateTime? RequestsUntil { get; private set; }
    public DateTime? PublishedAt { get; private set; }
    public Guid CreatedByUserId { get; private set; }

    private ClassPlan() { }

    public ClassPlan(Guid? tenantId, Guid departmentId, Guid programId, string? name, int level, bool moveUp, int maxSize, int friendsEach, Guid createdBy)
    {
        TenantId = tenantId;
        DepartmentId = departmentId;
        ProgramId = programId;
        Level = level;
        TargetLevel = moveUp ? level + 1 : level;
        CreatedByUserId = createdBy;
        Edit(name, maxSize, friendsEach);
    }

    public void Edit(string? name, int maxSize, int friendsEach)
    {
        if (maxSize is < 1 or > 200) throw new ArgumentException("The most students in a class must be 1 to 200.");
        if (friendsEach is < 0 or > 5) throw new ArgumentException("Families can name 0 to 5 friends.");
        Name = ClassPlanText.Required(name, MaxNameLength, "The name");
        MaxSize = maxSize;
        FriendsEach = friendsEach;
        Touch();
    }

    public bool RequestsOpen(DateTime now) => Status == ClassPlanStatus.Draft && RequestsUntil is { } until && until > now;

    public void OpenRequests(DateTime until)
    {
        RequestsUntil = until;
        Touch();
    }

    public void CloseRequests()
    {
        RequestsUntil = null;
        Touch();
    }

    public void Publish(DateTime now)
    {
        Status = ClassPlanStatus.Published;
        PublishedAt = now;
        RequestsUntil = null;
        Touch();
    }

    /// <summary>Back to a draft: families stop seeing the classes until it is published again.</summary>
    public void Reopen()
    {
        Status = ClassPlanStatus.Draft;
        PublishedAt = null;
        Touch();
    }
}

/// <summary>One of the planned classes ("10A"), with the teacher in charge of it.</summary>
public class PlannedClass : BaseEntity
{
    public const int MaxNameLength = 40;

    public Guid PlanId { get; private set; }
    public string Name { get; private set; } = default!;
    public Guid? TeacherUserId { get; private set; }
    public int Position { get; private set; }

    private PlannedClass() { }

    public PlannedClass(Guid planId, string? name, Guid? teacherUserId, int position)
    {
        PlanId = planId;
        Edit(name, teacherUserId, position);
    }

    public void Edit(string? name, Guid? teacherUserId, int position)
    {
        Name = ClassPlanText.Required(name, MaxNameLength, "The class name");
        TeacherUserId = teacherUserId;
        Position = position;
        Touch();
    }
}

/// <summary>A student in a plan and the class they are in so far.</summary>
public class ClassPlanStudent : BaseEntity
{
    public const int MaxLabelLength = 30;

    public Guid PlanId { get; private set; }
    public Guid StudentProfileId { get; private set; }
    public Guid? ClassId { get; private set; }
    /// <summary>Balancing leaves the student where they are.</summary>
    public bool Locked { get; private set; }
    /// <summary>A group the school spreads over the classes (for example "Girls", "Boys", "Urdu first language").</summary>
    public string? Label { get; private set; }
    /// <summary>The class the family was told about.</summary>
    public Guid? ToldClassId { get; private set; }

    private ClassPlanStudent() { }

    public ClassPlanStudent(Guid planId, Guid studentProfileId)
    {
        PlanId = planId;
        StudentProfileId = studentProfileId;
    }

    public void Place(Guid? classId)
    {
        ClassId = classId;
        if (classId is null) Locked = false;
        Touch();
    }

    public void Edit(bool locked, string? label)
    {
        Label = ClassPlanText.Optional(label, MaxLabelLength, "The group");
        Locked = locked && ClassId is not null;
        Touch();
    }

    public void MarkTold()
    {
        ToldClassId = ClassId;
        Touch();
    }
}

/// <summary>
/// A request about two students: in the same class, or not. Families type the other student's name (they are not shown who
/// is in the year); when it is exactly one student of the plan the request is linked, otherwise an admin links it.
/// </summary>
public class ClassRequest : BaseEntity
{
    public const int MaxOtherLength = 120;
    public const int MaxNoteLength = 500;
    /// <summary>How many students a parent may ask to keep their child apart from.</summary>
    public const int MaxApart = 3;

    public Guid PlanId { get; private set; }
    public Guid StudentProfileId { get; private set; }
    public Guid? OtherStudentProfileId { get; private set; }
    /// <summary>The name as the family typed it (or the student's name, when chosen from the list).</summary>
    public string OtherName { get; private set; } = default!;
    public ClassRequestKind Kind { get; private set; }
    public ClassRequestSource Source { get; private set; }
    public Guid ByUserId { get; private set; }
    public string? Note { get; private set; }
    /// <summary>Must be kept (otherwise it is a wish, met when the classes allow it).</summary>
    public bool Must { get; private set; }
    /// <summary>An admin set it aside: it is not used.</summary>
    public bool Declined { get; private set; }

    private ClassRequest() { }

    public ClassRequest(Guid planId, Guid studentProfileId, Guid? otherStudentProfileId, string? otherName, ClassRequestKind kind, ClassRequestSource source,
        Guid byUserId, string? note, bool must)
    {
        PlanId = planId;
        StudentProfileId = studentProfileId;
        OtherStudentProfileId = otherStudentProfileId;
        OtherName = ClassPlanText.Required(otherName, MaxOtherLength, "The student's name");
        Kind = kind;
        Source = source;
        ByUserId = byUserId;
        Note = ClassPlanText.Optional(note, MaxNoteLength, "The note");
        Must = must;
    }

    public bool Counts => !Declined && OtherStudentProfileId is not null;

    public void Decide(bool must, bool declined)
    {
        Must = must;
        Declined = declined;
        Touch();
    }

    public void Link(Guid? otherStudentProfileId)
    {
        OtherStudentProfileId = otherStudentProfileId;
        Touch();
    }
}
