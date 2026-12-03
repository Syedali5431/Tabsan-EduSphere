using Tabsan.EduSphere.Domain.Sports;

namespace Tabsan.EduSphere.Application.Sports;

// ── What people send ─────────────────────────────────────────────────────────

public sealed record SaveTeamRequest(Guid? CampusId, string? Name, string? Sport, string? Season, string? Details, Guid? CoachUserId, Guid? AssistantUserId, bool IsActive = true);
public sealed record AddTeamMembersRequest(IReadOnlyList<Guid>? StudentProfileIds);
public sealed record SaveTeamMemberRequest(string? Position, bool IsCaptain);
/// <param name="Kind">"Match", "Training" or "Other".</param>
/// <param name="Tell">Tell the team and their parents.</param>
public sealed record SaveFixtureRequest(string? Kind, string? Title, bool IsHome, DateTime StartsAt, DateTime EndsAt, string? Place, string? Notes, bool AsksWhoIsComing, bool Tell);
public sealed record CancelFixtureRequest(string? Reason);
public sealed record RecordResultRequest(int? OurScore, int? TheirScore, string? Report, bool Tell);
/// <param name="StudentProfileId">For a parent: which child.</param>
public sealed record FixtureReplyRequest(Guid? StudentProfileId, bool Coming, string? Note);

public sealed record SportOptionRequest(Guid? Id, string? Name, string? Details, int? Places);
public sealed record SaveSportRoundRequest(Guid? CampusId, string? Name, string? Details, int LevelFrom, int LevelTo, int ChoicesEach, DateTime ClosesAt, IReadOnlyList<SportOptionRequest>? Options);
public sealed record SportTellRequest(bool Tell);
/// <param name="KeepGiven">Only students without a sport get one; false gives everybody's out again.</param>
public sealed record AllocateSportsRequest(bool KeepGiven);
public sealed record GiveSportRequest(Guid? OptionId);
public sealed record MakeTeamsRequest(string? Season);
public sealed record ChooseSportsRequest(Guid? StudentProfileId, IReadOnlyList<Guid>? OptionIds);

// ── What they get ────────────────────────────────────────────────────────────

/// <param name="Won">Matches with a score: won, drawn, lost.</param>
/// <param name="Mine">The person (or their child) is in it, or coaches it.</param>
public sealed record TeamSummaryDto(Guid Id, string Name, string Sport, string? Season, Guid? CampusId, string? Campus, string? Coach, int Members, bool IsActive, bool Mine, bool CanManage,
    int Won, int Drawn, int Lost, FixtureDto? Next);

public sealed record TeamMemberDto(Guid StudentProfileId, string Name, string ClassName, string? Position, bool IsCaptain, bool Mine);

/// <param name="Title">The opponent of a match.</param>
/// <param name="Notes">For the team only.</param>
/// <param name="Coming">Coaches and admins: how many are coming, are not, and have not said.</param>
/// <param name="MyAnswers">The person's own answer, or each of their children's who is in the team.</param>
public sealed record FixtureDto(Guid Id, Guid TeamId, string Team, string Sport, string Kind, string? Title, bool IsHome, DateTime StartsAt, DateTime EndsAt, string? Place, string? Notes,
    bool AsksWhoIsComing, string Status, string? CancelReason, int? OurScore, int? TheirScore, string? Outcome, string? Report, int? Coming, int? NotComing, int? NoAnswer,
    IReadOnlyList<MyFixtureAnswerDto> MyAnswers);

/// <param name="Coming">Null until they say.</param>
public sealed record MyFixtureAnswerDto(Guid StudentProfileId, string Student, bool? Coming, string? Note);

public sealed record FixtureReplyDto(Guid FixtureId, Guid StudentProfileId, string Student, bool? Coming, string? Note);

/// <param name="Members">For the team's families, coaches and admins only.</param>
/// <param name="CanCoach">May change members, fixtures and results.</param>
/// <param name="Replies">Coaches and admins: each member's answer to fixtures still to come.</param>
public sealed record TeamDto(TeamSummaryDto Team, string? Details, Guid? CoachUserId, Guid? AssistantUserId, string? Assistant, bool CanCoach, bool Insider, IReadOnlyList<TeamMemberDto> Members,
    IReadOnlyList<FixtureDto> Fixtures, IReadOnlyList<FixtureReplyDto> Replies);

public sealed record SportsStudentDto(Guid StudentProfileId, string Name, string RegistrationNumber, string ClassName);
public sealed record SportsStaffDto(Guid UserId, string Name);
public sealed record SportsCampusDto(Guid Id, string Name);

/// <summary>The sports page: teams, the school's matches and results, and (admins) what a new team needs.</summary>
public sealed record SportsOverviewDto(IReadOnlyList<TeamSummaryDto> Teams, IReadOnlyList<FixtureDto> Upcoming, IReadOnlyList<FixtureDto> Results, bool CanManage,
    IReadOnlyList<SportsCampusDto> Campuses, IReadOnlyList<SportsStaffDto> Coaches, bool WholeSchool);

public sealed record SportOptionDto(Guid Id, string Name, string? Details, int? Places, int FirstChoices, int Given, Guid? TeamId);
public sealed record SportRoundSummaryDto(Guid Id, string Name, string? Campus, int LevelFrom, int LevelTo, int ChoicesEach, DateTime ClosesAt, string Status, bool TakesChoices, int Students, int Chose, int WithoutSport);
public sealed record SportRoundStudentDto(Guid StudentProfileId, string Name, string ClassName, IReadOnlyList<string> Choices, Guid? GivenOptionId, int? GivenChoice);
public sealed record SportRoundDto(SportRoundSummaryDto Round, Guid? CampusId, string? Details, IReadOnlyList<SportOptionDto> Options, IReadOnlyList<SportRoundStudentDto> Students);

public sealed record MySportOptionDto(Guid Id, string Name, string? Details, int? Places);
/// <param name="Given">The sport the student is in, once it is published.</param>
public sealed record MySportRoundDto(Guid RoundId, Guid StudentProfileId, string Student, string Name, string? Details, int ChoicesEach, DateTime ClosesAt, bool TakesChoices, bool Published,
    IReadOnlyList<MySportOptionDto> Options, IReadOnlyList<Guid> Chosen, string? Given, Guid? TeamId);

// ── What the store answers ───────────────────────────────────────────────────

/// <param name="InstitutionType">0 university, 1 school, 2 college.</param>
public sealed record SportsPerson(Guid StudentProfileId, Guid UserId, string Name, string RegistrationNumber, int Level, int InstitutionType, Guid? TenantId, Guid? CampusId)
{
    public string ClassName => InstitutionType == 0 ? $"Semester {Level}" : $"Class {Level}";
}

public interface ISportsStore
{
    Task<List<Team>> TeamsAsync(Guid? tenantId, CancellationToken ct = default);
    Task<Team?> TeamAsync(Guid id, CancellationToken ct = default);
    Task<List<TeamMember>> MembersAsync(IReadOnlyCollection<Guid> teamIds, CancellationToken ct = default);
    Task<List<Fixture>> FixturesAsync(IReadOnlyCollection<Guid> teamIds, CancellationToken ct = default);
    Task<Fixture?> FixtureAsync(Guid id, CancellationToken ct = default);
    Task<List<FixtureReply>> RepliesAsync(IReadOnlyCollection<Guid> fixtureIds, CancellationToken ct = default);
    Task<IReadOnlyDictionary<Guid, SportsPerson>> PeopleAsync(IReadOnlyCollection<Guid> studentProfileIds, CancellationToken ct = default);
    /// <summary>Active students of a school (of a campus, of some year levels, with a name or registration number like the text).</summary>
    Task<IReadOnlyList<SportsPerson>> StudentsAsync(Guid? tenantId, Guid? campusId, int levelFrom, int levelTo, string? search, int take, CancellationToken ct = default);
    Task<IReadOnlyList<SportsCampusDto>> CampusesAsync(Guid? tenantId, CancellationToken ct = default);
    Task<IReadOnlyList<SportsStaffDto>> StaffAsync(Guid? tenantId, CancellationToken ct = default);
    Task<IReadOnlyDictionary<Guid, string>> NamesAsync(IReadOnlyCollection<Guid> userIds, CancellationToken ct = default);
    Task<Guid?> StudentOfUserAsync(Guid userId, CancellationToken ct = default);
    Task<IReadOnlyList<(Guid ParentUserId, Guid StudentProfileId)>> ParentsAsync(IReadOnlyCollection<Guid> studentProfileIds, CancellationToken ct = default);

    Task<List<SportChoiceRound>> RoundsAsync(Guid? tenantId, CancellationToken ct = default);
    Task<SportChoiceRound?> RoundAsync(Guid id, CancellationToken ct = default);
    Task<List<SportOption>> OptionsAsync(IReadOnlyCollection<Guid> roundIds, CancellationToken ct = default);
    Task<List<SportChoice>> ChoicesAsync(IReadOnlyCollection<Guid> roundIds, CancellationToken ct = default);
    void Add(object entity);
    void Remove(object entity);
    Task SaveAsync(CancellationToken ct = default);
}
