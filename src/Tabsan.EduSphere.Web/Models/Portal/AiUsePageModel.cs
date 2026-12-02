using Tabsan.EduSphere.Application.AiTools;

namespace Tabsan.EduSphere.Web.Models.Portal;

/// <summary>Plan M19.8: a course's AI settings and the AI use log.</summary>
public sealed class AiUsePageModel
{
    public bool IsConnected { get; set; }
    public string? Message { get; set; }
    public Guid? OfferingId { get; set; }
    public string? Feature { get; set; }
    public string? Outcome { get; set; }
    public int Days { get; set; } = 30;
    /// <summary>Teachers choose one of their courses first; admins start with the whole school's log.</summary>
    public bool NeedsCourse { get; set; }
    public List<LookupItem> Offerings { get; set; } = [];
    public AiCourseRulesDto? Rules { get; set; }
    public AiUseLogDto? Log { get; set; }
}
