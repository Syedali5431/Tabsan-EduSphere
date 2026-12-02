using Tabsan.EduSphere.Application.Community;
using Tabsan.EduSphere.Application.Medical;

namespace Tabsan.EduSphere.Web.Models.Portal;

/// <summary>Medical records (admins): the students with medical information, medicines expiring soon, and one student's record.</summary>
public sealed class MedicalRecordsPageModel
{
    public bool IsConnected { get; set; }
    public string? Message { get; set; }
    public string? Query { get; set; }
    public MedicalOverviewDto? Overview { get; set; }
    public MedicalRecordDto? Record { get; set; }
}

/// <summary>Medical alerts: what staff must know about the students they teach.</summary>
public sealed class MedicalAlertsPageModel
{
    public bool IsConnected { get; set; }
    public string? Message { get; set; }
    public List<MedicalAlertDto> Alerts { get; set; } = [];
}

/// <summary>Excursions: the list, the planning form, and one excursion with its approvals, families and roll.</summary>
public sealed class ExcursionsPageModel
{
    public bool IsConnected { get; set; }
    public string? Message { get; set; }
    public List<ExcursionDto> Excursions { get; set; } = [];
    public ExcursionTrackingDto? Excursion { get; set; }
    /// <summary>Planning a new excursion: the events to choose from.</summary>
    public bool Planning { get; set; }
    public List<ExcursionEventOptionDto> EventOptions { get; set; } = [];
    public List<string> Steps { get; set; } = [];
}
