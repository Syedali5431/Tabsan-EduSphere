using Tabsan.EduSphere.Domain.Common;

namespace Tabsan.EduSphere.Domain.Sports;

// Plan M19.12: sports and other activities — teams with fixtures and results, and students choosing a sport for a season.

public enum FixtureKind : byte
{
    Match = 0,
    Training = 1,
    Other = 2
}

public enum FixtureStatus : byte
{
    Planned = 0,
    Played = 1,
    Cancelled = 2
}

public enum FixtureAnswer : byte
{
    Coming = 0,
    NotComing = 1
}

/// <summary>A team or activity group ("Under 15 Cricket", "Debating") with its coaches. Closed, not deleted, at the end of the season.</summary>
public class Team : BaseEntity
{
    public const int MaxNameLength = 100;
    public const int MaxSportLength = 60;
    public const int MaxSeasonLength = 60;
    public const int MaxDetailsLength = 1000;

    public Guid? TenantId { get; private set; }
    /// <summary>The campus it belongs to; null = the whole school.</summary>
    public Guid? CampusId { get; private set; }
    public string Name { get; private set; } = default!;
    public string Sport { get; private set; } = default!;
    public string? Season { get; private set; }
    public string? Details { get; private set; }
    public Guid? CoachUserId { get; private set; }
    public Guid? AssistantUserId { get; private set; }
    public bool IsActive { get; private set; } = true;

    private Team() { }

    public Team(Guid? tenantId, Guid? campusId, string? name, string? sport, string? season, string? details, Guid? coachUserId, Guid? assistantUserId)
    {
        TenantId = tenantId;
        CampusId = campusId;
        Edit(name, sport, season, details, coachUserId, assistantUserId, true);
    }

    public void Edit(string? name, string? sport, string? season, string? details, Guid? coachUserId, Guid? assistantUserId, bool isActive)
    {
        Name = DomainText.Required(name, MaxNameLength, "The team's name");
        Sport = DomainText.Required(sport, MaxSportLength, "The sport");
        Season = DomainText.Optional(season, MaxSeasonLength, "The season");
        Details = DomainText.Optional(details, MaxDetailsLength, "The details");
        CoachUserId = coachUserId;
        AssistantUserId = assistantUserId == coachUserId ? null : assistantUserId;
        IsActive = isActive;
        Touch();
    }

    public bool IsCoach(Guid userId) => CoachUserId == userId || AssistantUserId == userId;
}

public class TeamMember : BaseEntity
{
    public const int MaxPositionLength = 60;

    public Guid TeamId { get; private set; }
    public Guid StudentProfileId { get; private set; }
    public string? Position { get; private set; }
    public bool IsCaptain { get; private set; }

    private TeamMember() { }

    public TeamMember(Guid teamId, Guid studentProfileId)
    {
        TeamId = teamId;
        StudentProfileId = studentProfileId;
    }

    public void Edit(string? position, bool isCaptain)
    {
        Position = DomainText.Optional(position, MaxPositionLength, "The position");
        IsCaptain = isCaptain;
        Touch();
    }
}

/// <summary>A match, training or other meeting of a team, with the result once it is played.</summary>
public class Fixture : BaseEntity
{
    public const int MaxTitleLength = 120;
    public const int MaxPlaceLength = 160;
    public const int MaxNotesLength = 1000;
    public const int MaxReportLength = 4000;

    public Guid TeamId { get; private set; }
    public FixtureKind Kind { get; private set; }
    /// <summary>The opponent of a match; what it is for anything else (may be empty for training).</summary>
    public string? Title { get; private set; }
    public bool IsHome { get; private set; }
    public DateTime StartsAt { get; private set; }
    public DateTime EndsAt { get; private set; }
    public string? Place { get; private set; }
    /// <summary>What to bring, when the bus leaves (for the team).</summary>
    public string? Notes { get; private set; }
    /// <summary>Families say whether the student is coming.</summary>
    public bool AsksWhoIsComing { get; private set; }
    public FixtureStatus Status { get; private set; }
    public string? CancelReason { get; private set; }
    public int? OurScore { get; private set; }
    public int? TheirScore { get; private set; }
    public string? Report { get; private set; }

    private Fixture() { }

    public Fixture(Guid teamId, FixtureKind kind, string? title, bool isHome, DateTime startsAt, DateTime endsAt, string? place, string? notes, bool asksWhoIsComing)
    {
        TeamId = teamId;
        Edit(kind, title, isHome, startsAt, endsAt, place, notes, asksWhoIsComing);
    }

    public void Edit(FixtureKind kind, string? title, bool isHome, DateTime startsAt, DateTime endsAt, string? place, string? notes, bool asksWhoIsComing)
    {
        if (endsAt <= startsAt || endsAt - startsAt > TimeSpan.FromDays(7)) throw new ArgumentException("The end must be after the start (a week at most).");
        Title = kind switch
        {
            FixtureKind.Match => DomainText.Required(title, MaxTitleLength, "The opponent"),
            FixtureKind.Other => DomainText.Required(title, MaxTitleLength, "What it is"),
            _ => DomainText.Optional(title, MaxTitleLength, "The title")
        };
        Kind = kind;
        IsHome = isHome;
        StartsAt = startsAt;
        EndsAt = endsAt;
        Place = DomainText.Optional(place, MaxPlaceLength, "The place");
        Notes = DomainText.Optional(notes, MaxNotesLength, "The notes");
        AsksWhoIsComing = asksWhoIsComing;
        Touch();
    }

    public void Cancel(string? reason)
    {
        if (Status != FixtureStatus.Planned) throw new InvalidOperationException("Only a planned fixture can be cancelled.");
        CancelReason = DomainText.Optional(reason, MaxNotesLength, "The reason");
        Status = FixtureStatus.Cancelled;
        Touch();
    }

    public void Record(int? ourScore, int? theirScore, string? report)
    {
        if (Status == FixtureStatus.Cancelled) throw new InvalidOperationException("This fixture was cancelled.");
        if (ourScore is null != theirScore is null) throw new ArgumentException("Enter both scores, or neither.");
        if (ourScore is < 0 or > 9999 || theirScore is < 0 or > 9999) throw new ArgumentException("A score is 0 to 9999.");
        var text = DomainText.Optional(report, MaxReportLength, "The report");
        if (ourScore is null && text is null) throw new ArgumentException("Enter the score or a report.");
        OurScore = ourScore;
        TheirScore = theirScore;
        Report = text;
        Status = FixtureStatus.Played;
        Touch();
    }

    /// <summary>"Won", "Lost" or "Drawn"; null without a score.</summary>
    public string? Outcome => OurScore is not { } us || TheirScore is not { } them ? null : us > them ? "Won" : us < them ? "Lost" : "Drawn";
}

public class FixtureReply : BaseEntity
{
    public const int MaxNoteLength = 300;

    public Guid FixtureId { get; private set; }
    public Guid StudentProfileId { get; private set; }
    public FixtureAnswer Answer { get; private set; }
    public string? Note { get; private set; }
    public Guid ByUserId { get; private set; }

    private FixtureReply() { }

    public FixtureReply(Guid fixtureId, Guid studentProfileId, FixtureAnswer answer, string? note, Guid byUserId)
    {
        FixtureId = fixtureId;
        StudentProfileId = studentProfileId;
        Set(answer, note, byUserId);
    }

    public void Set(FixtureAnswer answer, string? note, Guid byUserId)
    {
        Answer = answer;
        Note = DomainText.Optional(note, MaxNoteLength, "The note");
        ByUserId = byUserId;
        Touch();
    }
}

public enum SportChoiceStatus : byte
{
    /// <summary>Being prepared; students do not see it.</summary>
    Draft = 0,
    /// <summary>Students choose until the closing time.</summary>
    Open = 1,
    /// <summary>Students see the sport they are in.</summary>
    Published = 2
}

/// <summary>Students of a campus and some year levels choose a sport for a season, best first; the school gives out the places.</summary>
public class SportChoiceRound : BaseEntity
{
    public const int MaxNameLength = 120;
    public const int MaxDetailsLength = 1000;
    public const int MaxOptions = 30;

    public Guid? TenantId { get; private set; }
    public Guid? CampusId { get; private set; }
    public string Name { get; private set; } = default!;
    public string? Details { get; private set; }
    public int LevelFrom { get; private set; }
    public int LevelTo { get; private set; }
    /// <summary>How many sports each student names, best first.</summary>
    public int ChoicesEach { get; private set; }
    public DateTime ClosesAt { get; private set; }
    public SportChoiceStatus Status { get; private set; }
    public Guid CreatedByUserId { get; private set; }

    private SportChoiceRound() { }

    public SportChoiceRound(Guid? tenantId, Guid? campusId, string? name, string? details, int levelFrom, int levelTo, int choicesEach, DateTime closesAt, Guid createdBy)
    {
        TenantId = tenantId;
        CampusId = campusId;
        CreatedByUserId = createdBy;
        Edit(name, details, levelFrom, levelTo, choicesEach, closesAt);
    }

    public void Edit(string? name, string? details, int levelFrom, int levelTo, int choicesEach, DateTime closesAt)
    {
        if (levelFrom < 1 || levelTo < levelFrom || levelTo > 20) throw new ArgumentException("Choose the year levels, from the lower to the higher.");
        if (choicesEach is < 1 or > 5) throw new ArgumentException("Students can name 1 to 5 sports.");
        Name = DomainText.Required(name, MaxNameLength, "The name");
        Details = DomainText.Optional(details, MaxDetailsLength, "The details");
        LevelFrom = levelFrom;
        LevelTo = levelTo;
        ChoicesEach = choicesEach;
        ClosesAt = closesAt;
        Touch();
    }

    public bool TakesChoices(DateTime now) => Status == SportChoiceStatus.Open && ClosesAt > now;

    public void Open()
    {
        Status = SportChoiceStatus.Open;
        Touch();
    }

    public void Publish()
    {
        Status = SportChoiceStatus.Published;
        Touch();
    }
}

public class SportOption : BaseEntity
{
    public const int MaxNameLength = 60;
    public const int MaxDetailsLength = 300;

    public Guid RoundId { get; private set; }
    public string Name { get; private set; } = default!;
    /// <summary>When and where, what it costs.</summary>
    public string? Details { get; private set; }
    /// <summary>Places; null = no limit.</summary>
    public int? Places { get; private set; }
    public int Position { get; private set; }
    /// <summary>The team made from it once the places were published.</summary>
    public Guid? TeamId { get; private set; }

    private SportOption() { }

    public SportOption(Guid roundId, string? name, string? details, int? places, int position)
    {
        RoundId = roundId;
        Edit(name, details, places, position);
    }

    public void Edit(string? name, string? details, int? places, int position)
    {
        if (places is < 1 or > 2000) throw new ArgumentException("Places are 1 to 2000, or empty for no limit.");
        Name = DomainText.Required(name, MaxNameLength, "The sport");
        Details = DomainText.Optional(details, MaxDetailsLength, "The details");
        Places = places;
        Position = position;
        Touch();
    }

    public void MadeTeam(Guid teamId)
    {
        TeamId = teamId;
        Touch();
    }
}

/// <summary>A student's choices in a round (best first) and the sport they were given.</summary>
public class SportChoice : BaseEntity
{
    public const int MaxChoicesLength = 200;

    public Guid RoundId { get; private set; }
    public Guid StudentProfileId { get; private set; }
    /// <summary>The chosen options' ids, best first, separated by commas.</summary>
    public string Choices { get; private set; } = "";
    public Guid? GivenOptionId { get; private set; }
    public DateTime? ChosenAt { get; private set; }

    private SportChoice() { }

    public SportChoice(Guid roundId, Guid studentProfileId)
    {
        RoundId = roundId;
        StudentProfileId = studentProfileId;
    }

    public IReadOnlyList<Guid> ChosenOptionIds => Choices.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(Guid.Parse).ToList();

    public void Choose(IEnumerable<Guid> optionIds, DateTime now)
    {
        Choices = string.Join(',', optionIds.Distinct().Select(i => i.ToString("N")));
        ChosenAt = now;
        Touch();
    }

    public void Give(Guid? optionId)
    {
        GivenOptionId = optionId;
        Touch();
    }
}
