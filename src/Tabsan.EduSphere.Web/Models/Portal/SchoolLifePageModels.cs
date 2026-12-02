using Tabsan.EduSphere.Application.Auth;
using Tabsan.EduSphere.Application.Community;
using Tabsan.EduSphere.Application.Facilities;
using Tabsan.EduSphere.Application.Lms;
using Tabsan.EduSphere.Application.Messaging;
using Tabsan.EduSphere.Application.Sports;

namespace Tabsan.EduSphere.Web.Models.Portal;

/// <summary>Plan M19.10: one day's rooms or equipment, the person's bookings, those to approve, or what can be booked.</summary>
public sealed class RoomBookingsPageModel
{
    public bool IsConnected { get; set; }
    public string? Message { get; set; }
    public bool IsAdmin { get; set; }
    /// <summary>day, mine, waiting or manage.</summary>
    public string Tab { get; set; } = "day";
    public DateOnly Date { get; set; }
    public string Kind { get; set; } = "Room";
    public Guid? CampusId { get; set; }
    public TimeOnly? From { get; set; }
    public TimeOnly? To { get; set; }
    public bool OnlyFree { get; set; }
    public FacilityDayDto? Day { get; set; }
    public List<ResourceBookingDto> Mine { get; set; } = [];
    public List<ResourceBookingDto> Waiting { get; set; } = [];
    public FacilityManageDto? Manage { get; set; }

    public IReadOnlyList<(Guid Id, string Name)> Campuses => (Day?.Resources ?? []).Where(r => r.Resource.CampusId is not null).Select(r => (r.Resource.CampusId!.Value, r.Resource.Campus ?? "—")).Distinct().OrderBy(c => c.Item2).ToList();

    public IReadOnlyList<ResourceDayDto> Shown => (Day?.Resources ?? []).Where(r => r.Resource.Kind == Kind && (CampusId is null || r.Resource.CampusId is null || r.Resource.CampusId == CampusId)
        && (!OnlyFree || FacilityService.Free(r.Resource.Quantity, r.Uses, From!.Value, To!.Value) > 0)).ToList();

    /// <summary>The hours of the day's chart: 07:00–18:00, longer when something is earlier or later.</summary>
    public (int From, int To) Hours
    {
        get
        {
            var uses = Shown.SelectMany(r => r.Uses).ToList();
            return (Math.Min(7, uses.Select(u => u.Start.Hour).DefaultIfEmpty(7).Min()), Math.Max(18, uses.Select(u => u.End.Minute > 0 ? u.End.Hour + 1 : u.End.Hour).DefaultIfEmpty(18).Max()));
        }
    }
}

/// <summary>Plan M19.11: templates and groups to write with.</summary>
public sealed class MessageToolsPageModel
{
    public bool IsConnected { get; set; }
    public string? Message { get; set; }
    public MessageToolsDto? Tools { get; set; }
    public MessageGroupOptionsDto? Options { get; set; }
    public List<MessageContactDto> Contacts { get; set; } = [];
    public Guid? EditTemplateId { get; set; }
    public Guid? EditGroupId { get; set; }
}

/// <summary>Plan M19.12: the school's sports, one team, or one choice of sports (admins).</summary>
public sealed class SportsPageModel
{
    public bool IsConnected { get; set; }
    public string? Message { get; set; }
    public bool IsAdmin { get; set; }
    public SportsOverviewDto? Overview { get; set; }
    public List<SportRoundSummaryDto> Rounds { get; set; } = [];
    public List<MySportRoundDto> MyRounds { get; set; } = [];
}

public sealed class SportsTeamPageModel
{
    public string? Message { get; set; }
    public bool IsAdmin { get; set; }
    public TeamDto Team { get; set; } = default!;
    public string? Search { get; set; }
    public List<SportsStudentDto> Found { get; set; } = [];
    public List<SportsStaffDto> Coaches { get; set; } = [];
    public Guid? EditFixtureId { get; set; }
}

public sealed class SportChoicePageModel
{
    public string? Message { get; set; }
    public SportRoundDto? Round { get; set; }
    public List<SportsCampusDto> Campuses { get; set; } = [];
    public bool WholeSchool { get; set; }
}

/// <summary>Plan M19.13: the student's notebook.</summary>
public sealed class NotebookPageModel
{
    public bool IsConnected { get; set; }
    public string? Message { get; set; }
    public NotebookDto? Notebook { get; set; }
    public Guid? OfferingId { get; set; }
    public string? Search { get; set; }
    public Guid? NoteId { get; set; }
}

/// <summary>The notes panel on a course's pages.</summary>
public sealed record NotebookPaneModel(NotebookDto Notebook, Guid? OfferingId, string? PagePath, string? PageTitle);

/// <summary>Plan M19.14: sign-in cards of the courses a person teaches or looks after.</summary>
public sealed class SignInCardsPageModel
{
    public bool IsConnected { get; set; }
    public string? Message { get; set; }
    public List<CardCourseDto> Courses { get; set; } = [];
    public CardCourseDetailDto? Course { get; set; }
}

/// <summary>Cards to print, or one code for right now; with the address the QR codes open.</summary>
public sealed class PrintSignInCardsPageModel
{
    public string Course { get; set; } = "";
    public string Address { get; set; } = "";
    public List<(MadeCardDto Card, string Svg)> Cards { get; set; } = [];
    public int Skipped { get; set; }
    public bool Now { get; set; }
    public Guid OfferingId { get; set; }
}
