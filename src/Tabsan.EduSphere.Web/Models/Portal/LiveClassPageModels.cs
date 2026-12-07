using Tabsan.EduSphere.Application.LiveClasses;

namespace Tabsan.EduSphere.Web.Models.Portal;

// Plan M10 — live classes pages.

public sealed class LiveClassesPageModel
{
    public bool IsConnected { get; set; }
    public string? Message { get; set; }
    public bool ModuleOff { get; set; }
    public bool IsStaff { get; set; }
    public Guid OfferingId { get; set; }
    public List<(Guid Id, string Label)> Offerings { get; set; } = [];
    public List<LiveSessionDto> Sessions { get; set; } = [];
    public List<LiveTimetableSlotDto> Slots { get; set; } = [];
    public Guid? EditingId { get; set; }
}

public sealed class LiveSessionAttendancePageModel
{
    public bool IsConnected { get; set; }
    public string? Message { get; set; }
    public Guid OfferingId { get; set; }
    public LiveAttendanceReportDto? Report { get; set; }
    /// <summary>The class's Teams meeting: who Teams reported and how each was matched.</summary>
    public Tabsan.EduSphere.Application.Teams.TeamsSessionDto? Teams { get; set; }
}

public sealed class LiveClassSettingsPageModel
{
    public bool IsConnected { get; set; }
    public string? Message { get; set; }
    public bool ModuleOff { get; set; }
    public bool IsSuperAdmin { get; set; }
    public bool InstallationDefault { get; set; }
    public ConferenceSettingsDto? Settings { get; set; }
}

/// <summary>The "Live classes" card on the dashboard and calendar.</summary>
public sealed class UpcomingLiveClassesModel
{
    public List<LiveSessionDto> Sessions { get; set; } = [];
    public string ReturnUrl { get; set; } = "/";
}

public static class LiveFormat
{
    /// <summary>The API sends UTC times without a zone; ToUniversalTime would read them as the server's local time.</summary>
    public static DateTime Utc(DateTime v) => AssignmentPolicyFormat.Utc(v);

    public static string When(LiveSessionDto s) => $"{Utc(s.StartsAt):ddd dd MMM, HH:mm}–{Utc(s.EndsAt):HH:mm} UTC";

    public static string StateBadge(string state) => state switch
    {
        "Live" => "bg-danger",
        "Upcoming" => "bg-primary",
        "Cancelled" => "bg-secondary",
        _ => "bg-light text-dark border"
    };
}

public sealed class TeamsSettingsPageModel
{
    public bool IsConnected { get; set; }
    public string? Message { get; set; }
    public bool ModuleOff { get; set; }
    public bool IsSuperAdmin { get; set; }
    public bool InstallationDefault { get; set; }
    public Tabsan.EduSphere.Application.Teams.TeamsSettingsDto? Settings { get; set; }
}

public sealed class TeamsChatPageModel
{
    public bool IsConnected { get; set; }
    public string? Message { get; set; }
    public bool ModuleOff { get; set; }
    public bool IsStaff { get; set; }
    public Guid OfferingId { get; set; }
    public Guid? SessionId { get; set; }
    public Guid? ChannelId { get; set; }
    public string? Search { get; set; }
    public List<(Guid Id, string Label)> Offerings { get; set; } = [];
    public Tabsan.EduSphere.Application.Teams.TeamsArchiveDto? Archive { get; set; }
}
