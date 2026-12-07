using Tabsan.EduSphere.Application.Classes;

namespace Tabsan.EduSphere.Web.Models.Portal;

/// <summary>Plan M19.9: the class builder — the list of plans, or one plan with its board.</summary>
public sealed class ClassBuilderPageModel
{
    public bool IsConnected { get; set; }
    public string? Message { get; set; }
    public List<ClassPlanSummaryDto> Plans { get; set; } = [];
    public List<ClassPlanLevelDto> Levels { get; set; } = [];
    public ClassPlanBoardDto? Board { get; set; }
    /// <summary>Published plans: the courses a class can be enrolled in, those of the classes' level first.</summary>
    public List<EnrollmentWorkspaceOffering> Offerings { get; set; } = [];
    public BulkEnrollmentResult? Enrolled { get; set; }
}

/// <summary>Plan M19.9: a student's friends and class, or a teacher's requests about students they teach.</summary>
public sealed class ClassRequestsPageModel
{
    public bool IsConnected { get; set; }
    public string? Message { get; set; }
    public bool IsTeacher { get; set; }
    public List<FamilyClassPlanDto> Mine { get; set; } = [];
    public List<TeacherClassPlanDto> Teaching { get; set; } = [];
}
