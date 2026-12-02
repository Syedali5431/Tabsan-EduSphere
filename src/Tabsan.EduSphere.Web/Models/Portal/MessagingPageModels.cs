using Tabsan.EduSphere.Application.Messaging;

namespace Tabsan.EduSphere.Web.Models.Portal;

/// <summary>The inbox (or the archived conversations).</summary>
public sealed class MessagesPageModel
{
    public bool IsConnected { get; set; }
    public string? Message { get; set; }
    public bool Archived { get; set; }
    public bool IsStaff { get; set; }
    public List<ConversationSummaryDto> Conversations { get; set; } = [];
}

/// <summary>One conversation with its messages and the reply box.</summary>
public sealed class MessageThreadPageModel
{
    public bool IsConnected { get; set; }
    public string? Message { get; set; }
    public ConversationDto? Conversation { get; set; }
}

/// <summary>Writing a new message: the people the user may write to (narrowed by a search), subject and text.</summary>
public sealed class NewMessagePageModel
{
    public bool IsConnected { get; set; }
    public string? Message { get; set; }
    public string? Search { get; set; }
    public List<MessageContactDto> Contacts { get; set; } = [];
    public HashSet<Guid> Selected { get; set; } = [];
    /// <summary>Staff: templates, groups, and whether the server sends emails and SMS (Plan M19.11).</summary>
    public MessageToolsDto? Tools { get; set; }
    public HashSet<Guid> Groups { get; set; } = [];
    public bool Email { get; set; }
    public bool Sms { get; set; }
    public string? Subject { get; set; }
    public string? Body { get; set; }
}

/// <summary>How the portal names roles and contact groups in messages.</summary>
public static class MessageFormat
{
    /// <summary>The English text (a translation key) for a role.</summary>
    public static string RoleLabel(string? role) => role switch
    {
        "Faculty" => "Teacher",
        "Student" => "Student",
        "Parent" => "Parent",
        "Finance" => "Finance",
        "Admin" or "SuperAdmin" => "School office",
        _ => role ?? ""
    };

    /// <summary>The groups the API sends as words (others are course titles, shown as they are).</summary>
    public static bool IsKnownGroup(string? group) => group is "Teachers" or "Office" or "Students" or "Parents" or "Staff";
}

/// <summary>Message safeguarding: open (or reviewed) reports, paused messaging and the school's message settings.</summary>
public sealed class MessageSafeguardingPageModel
{
    public bool IsConnected { get; set; }
    public string? Message { get; set; }
    public bool Closed { get; set; }
    public int Page { get; set; }
    public SafeguardingQueueDto? Queue { get; set; }
    public MessagingSettingsDto? Settings { get; set; }
}

/// <summary>One report with the messages around it, and its review.</summary>
public sealed class MessageReportPageModel
{
    public bool IsConnected { get; set; }
    public string? Message { get; set; }
    public MessageReportDto? Report { get; set; }
}

/// <summary>Badges of a course (or of the school), with the chosen badge's awards.</summary>
public sealed class BadgesPageModel
{
    public bool IsConnected { get; set; }
    public string? Message { get; set; }
    public List<Tabsan.EduSphere.Web.Models.Portal.LookupItem> Offerings { get; set; } = [];
    public Guid? OfferingId { get; set; }
    public Tabsan.EduSphere.Application.Achievements.CourseBadgesDto? Badges { get; set; }
    public Guid? BadgeId { get; set; }
    public string? Search { get; set; }
    public Tabsan.EduSphere.Application.Achievements.BadgeAwardsDto? Awards { get; set; }
    public bool IsAdmin { get; set; }
}

public sealed class MyBadgesPageModel
{
    public bool IsConnected { get; set; }
    public string? Message { get; set; }
    public List<Tabsan.EduSphere.Application.Achievements.MyBadgeDto> Badges { get; set; } = [];
}

/// <summary>The student's portfolios, or (staff) the portfolios shared with the school.</summary>
public sealed class PortfoliosPageModel
{
    public bool IsConnected { get; set; }
    public string? Message { get; set; }
    public bool IsStaff { get; set; }
    public string? Search { get; set; }
    public List<Tabsan.EduSphere.Application.Achievements.PortfolioSummaryDto> Mine { get; set; } = [];
    public List<Tabsan.EduSphere.Application.Achievements.PortfolioSummaryDto> Shared { get; set; } = [];
}

public sealed class PortfolioPageModel
{
    public bool IsConnected { get; set; }
    public string? Message { get; set; }
    public Tabsan.EduSphere.Application.Achievements.PortfolioDto? Portfolio { get; set; }
    public List<Tabsan.EduSphere.Application.Achievements.PortfolioWorkDto> Work { get; set; } = [];
    public List<Tabsan.EduSphere.Application.Achievements.MyBadgeDto> Badges { get; set; } = [];
    /// <summary>The portal's own address, for the portfolio's share link.</summary>
    public string? BaseUrl { get; set; }
}
