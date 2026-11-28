using Tabsan.EduSphere.Application.Insights;

namespace Tabsan.EduSphere.Web.Models.Portal;

/// <summary>Students at risk: the courses running now with how many students are at risk, and students at risk in several courses.</summary>
public sealed class AtRiskPageModel
{
    public bool IsConnected { get; set; }
    public string? Message { get; set; }
    public RiskOverviewDto? Overview { get; set; }
    public bool IsAdmin { get; set; }
    /// <summary>Super admins see every school: the courses show their school.</summary>
    public bool IsSuperAdmin { get; set; }
}

/// <summary>One course's students with their risk score, level and reasons.</summary>
public sealed class AtRiskCoursePageModel
{
    public bool IsConnected { get; set; }
    public string? Message { get; set; }
    public Guid OfferingId { get; set; }
    public CourseRiskDto? Course { get; set; }
    /// <summary>"risk" (medium and high only, the default) or "all".</summary>
    public string Show { get; set; } = "risk";
}

/// <summary>The reports the user made and the ones shared with them.</summary>
public sealed class ReportBuilderPageModel
{
    public bool IsConnected { get; set; }
    public string? Message { get; set; }
    public List<CustomReportDto> Reports { get; set; } = [];
}

/// <summary>The report builder: a new or saved report's definition, and its preview.</summary>
public sealed class ReportBuilderEditModel
{
    public const int FilterRows = 6;

    public bool IsConnected { get; set; }
    public string? Message { get; set; }
    public Guid? Id { get; set; }
    public ReportSourceDef Source { get; set; } = ReportSources.All[0];
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public List<string> Columns { get; set; } = [];
    public List<ReportFilter> Filters { get; set; } = [];
    public string? SortColumn { get; set; }
    public bool SortDescending { get; set; }
    public string? GroupBy { get; set; }
    public string Aggregate { get; set; } = "avg";
    public List<string> SharedWithRoles { get; set; } = [];
    public string Schedule { get; set; } = "None";
    public ReportRunDto? Preview { get; set; }
    /// <summary>The user's role (who they may share with).</summary>
    public string Role { get; set; } = "Faculty";
}

/// <summary>A saved report's results.</summary>
public sealed class ReportRunPageModel
{
    public bool IsConnected { get; set; }
    public string? Message { get; set; }
    public CustomReportDto? Report { get; set; }
    public ReportRunDto? Run { get; set; }
}
