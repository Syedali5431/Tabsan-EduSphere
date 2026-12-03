using Tabsan.EduSphere.Domain.Pastoral;

namespace Tabsan.EduSphere.Application.Pastoral;

public sealed record HouseActor(Guid UserId, string Role, Guid? TenantId)
{
    public bool IsStaff => Role is "SuperAdmin" or "Admin" or "Faculty";
    public bool IsAdmin => Role is "SuperAdmin" or "Admin";
}

public sealed record HouseStudent(Guid StudentProfileId, string Name, string RegistrationNumber, Guid? TenantId);

public sealed record HouseDto(Guid Id, string Name, string Colour, string? Motto, bool IsActive, int Members, int Points);
public sealed record HouseAwardDto(Guid Id, Guid HouseId, string House, string Colour, Guid? StudentProfileId, string? Student, int Points, string Reason,
    string AwardedBy, DateTime AwardedAt, bool CanRemove);
public sealed record HouseBoardDto(IReadOnlyList<HouseDto> Houses, IReadOnlyList<HouseAwardDto> Recent, DateTime? Since, bool CanAward, bool CanManage, int Unassigned);
public sealed record MyHouseDto(Guid StudentProfileId, string Student, Guid? HouseId, string? House, string? Colour, int HousePoints, int MyPoints, int Rank,
    IReadOnlyList<HouseAwardDto> Recent);
public sealed record HouseMemberDto(Guid StudentProfileId, string Name, string RegistrationNumber, int Points);

public sealed record SaveHouseRequest(string? Name, string? Colour, string? Motto, bool IsActive = true);
public sealed record AssignHouseRequest(Guid HouseId, IReadOnlyList<Guid>? StudentProfileIds, IReadOnlyList<string>? RegistrationNumbers);
public sealed record AwardPointsRequest(IReadOnlyList<Guid>? StudentProfileIds, Guid? HouseId, int Points, string? Reason, Guid? OfferingId);
public sealed record AwardResultDto(int Awarded, IReadOnlyList<string> Skipped);

/// <summary>Reads and keeps houses, members and points (Infrastructure: the database). Reads by id are tracked.</summary>
public interface IHouseStore
{
    Task<List<House>> HousesAsync(Guid? tenantId, CancellationToken ct = default);
    Task<House?> HouseAsync(Guid id, CancellationToken ct = default);
    Task<List<HouseMember>> MembersAsync(IReadOnlyCollection<Guid> houseIds, CancellationToken ct = default);
    Task<HouseMember?> MemberOfAsync(Guid studentProfileId, CancellationToken ct = default);
    Task<IReadOnlyList<HousePointAward>> AwardsAsync(IReadOnlyCollection<Guid> houseIds, DateTime? since, CancellationToken ct = default);
    Task<HousePointAward?> AwardAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyDictionary<Guid, HouseStudent>> StudentsAsync(IReadOnlyCollection<Guid> studentProfileIds, CancellationToken ct = default);
    Task<IReadOnlyList<HouseStudent>> StudentsByNumberAsync(Guid? tenantId, IReadOnlyCollection<string> registrationNumbers, CancellationToken ct = default);
    /// <summary>The school's active students (for sorting into houses).</summary>
    Task<IReadOnlyList<Guid>> ActiveStudentsAsync(Guid? tenantId, CancellationToken ct = default);
    /// <summary>A student themself, or a parent's linked children.</summary>
    Task<IReadOnlyList<Guid>> StudentsForAsync(Guid userId, string role, CancellationToken ct = default);
    Task<IReadOnlyDictionary<Guid, string>> NamesAsync(IReadOnlyCollection<Guid> userIds, CancellationToken ct = default);
    void Add(object entity);
    Task SaveAsync(CancellationToken ct = default);
}

/// <summary>
/// House points: admins set up the school's houses and who is in each (or sort the rest evenly); teachers give points to
/// students (for their house) or to a whole house, with a reason; everyone sees the leaderboard; students and parents see
/// their house and points.
/// </summary>
public sealed class HousePointsService(IHouseStore store)
{
    public const int RecentAwards = 30;

    public async Task<PastoralResult<HouseBoardDto>> BoardAsync(HouseActor actor, DateTime? since, CancellationToken ct = default)
    {
        var houses = (await store.HousesAsync(actor.TenantId, ct)).Where(h => h.IsActive || actor.IsAdmin).ToList();
        var ids = houses.Select(h => h.Id).ToList();
        var members = await store.MembersAsync(ids, ct);
        var awards = await store.AwardsAsync(ids, since, ct);
        var counted = awards.Where(a => a.Counts).ToList();
        var dtos = houses.Select(h => new HouseDto(h.Id, h.Name, h.Colour, h.Motto, h.IsActive, members.Count(m => m.HouseId == h.Id),
            counted.Where(a => a.HouseId == h.Id).Sum(a => a.Points))).OrderByDescending(h => h.Points).ThenBy(h => h.Name).ToList();
        var recent = await AwardDtosAsync(actor, counted.OrderByDescending(a => a.AwardedAt).Take(RecentAwards).ToList(), houses, ct);
        var unassigned = actor.IsAdmin ? (await store.ActiveStudentsAsync(actor.TenantId, ct)).Count(s => members.All(m => m.StudentProfileId != s)) : 0;
        return PastoralResult<HouseBoardDto>.Success(new HouseBoardDto(dtos, recent, since, actor.IsStaff, actor.IsAdmin, unassigned));
    }

    public async Task<PastoralResult<IReadOnlyList<HouseMemberDto>>> MembersAsync(HouseActor actor, Guid houseId, CancellationToken ct = default)
    {
        if (!actor.IsStaff) return PastoralResult<IReadOnlyList<HouseMemberDto>>.Forbidden("This page is for staff.");
        var house = await store.HouseAsync(houseId, ct);
        if (house is null || !SameSchool(actor, house)) return PastoralResult<IReadOnlyList<HouseMemberDto>>.NotFound("House not found.");
        var members = await store.MembersAsync([houseId], ct);
        var students = await store.StudentsAsync(members.Select(m => m.StudentProfileId).ToList(), ct);
        var awards = (await store.AwardsAsync([houseId], null, ct)).Where(a => a.Counts && a.StudentProfileId is not null).ToList();
        IReadOnlyList<HouseMemberDto> list = members.Where(m => students.ContainsKey(m.StudentProfileId)).Select(m => students[m.StudentProfileId])
            .Select(s => new HouseMemberDto(s.StudentProfileId, s.Name, s.RegistrationNumber, awards.Where(a => a.StudentProfileId == s.StudentProfileId).Sum(a => a.Points)))
            .OrderByDescending(m => m.Points).ThenBy(m => m.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        return PastoralResult<IReadOnlyList<HouseMemberDto>>.Success(list);
    }

    public async Task<PastoralResult<HouseDto>> SaveHouseAsync(HouseActor actor, Guid? id, SaveHouseRequest request, CancellationToken ct = default)
    {
        if (!actor.IsAdmin) return PastoralResult<HouseDto>.Forbidden("Only admins set up houses.");
        House? house = null;
        if (id is { } existing)
        {
            house = await store.HouseAsync(existing, ct);
            if (house is null || !SameSchool(actor, house)) return PastoralResult<HouseDto>.NotFound("House not found.");
        }
        var others = (await store.HousesAsync(actor.TenantId, ct)).Where(h => h.Id != id);
        if (others.Any(h => string.Equals(h.Name, (request.Name ?? "").Trim(), StringComparison.OrdinalIgnoreCase)))
            return PastoralResult<HouseDto>.Conflict("There is already a house with that name.");
        try
        {
            if (house is null)
            {
                house = new House(actor.TenantId, request.Name ?? "", request.Colour, request.Motto);
                store.Add(house);
            }
            house.Update(request.Name, request.Colour, request.Motto, request.IsActive);
        }
        catch (ArgumentException ex) { return PastoralResult<HouseDto>.Invalid(ex.Plain()); }
        await store.SaveAsync(ct);
        return PastoralResult<HouseDto>.Success(new HouseDto(house.Id, house.Name, house.Colour, house.Motto, house.IsActive, 0, 0), id is null ? 201 : 200);
    }

    /// <summary>Puts students in a house (moving them from another house); by profile id or registration number.</summary>
    public async Task<PastoralResult<AwardResultDto>> AssignAsync(HouseActor actor, AssignHouseRequest request, CancellationToken ct = default)
    {
        if (!actor.IsAdmin) return PastoralResult<AwardResultDto>.Forbidden("Only admins set up houses.");
        var house = await store.HouseAsync(request.HouseId, ct);
        if (house is null || !SameSchool(actor, house)) return PastoralResult<AwardResultDto>.NotFound("House not found.");
        var skipped = new List<string>();
        var ids = (request.StudentProfileIds ?? []).ToList();
        var numbers = (request.RegistrationNumbers ?? []).Select(n => n.Trim()).Where(n => n.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (numbers.Count > 0)
        {
            var found = await store.StudentsByNumberAsync(actor.TenantId, numbers, ct);
            ids.AddRange(found.Select(f => f.StudentProfileId));
            skipped.AddRange(numbers.Where(n => found.All(f => !string.Equals(f.RegistrationNumber, n, StringComparison.OrdinalIgnoreCase))).Select(n => $"{n}: not found"));
        }
        var students = await store.StudentsAsync(ids.Distinct().ToList(), ct);
        var done = 0;
        foreach (var s in students.Values)
        {
            if (actor.TenantId is { } t && s.TenantId != t) { skipped.Add($"{s.RegistrationNumber}: another school"); continue; }
            if (await store.MemberOfAsync(s.StudentProfileId, ct) is { } member) member.MoveTo(house.Id);
            else store.Add(new HouseMember(house.Id, s.StudentProfileId));
            done++;
        }
        await store.SaveAsync(ct);
        return PastoralResult<AwardResultDto>.Success(new AwardResultDto(done, skipped));
    }

    /// <summary>Sorts the students without a house into the active houses, keeping the houses even.</summary>
    public async Task<PastoralResult<int>> SortUnassignedAsync(HouseActor actor, CancellationToken ct = default)
    {
        if (!actor.IsAdmin) return PastoralResult<int>.Forbidden("Only admins set up houses.");
        var houses = (await store.HousesAsync(actor.TenantId, ct)).Where(h => h.IsActive).ToList();
        if (houses.Count == 0) return PastoralResult<int>.Invalid("Add a house first.");
        var members = await store.MembersAsync(houses.Select(h => h.Id).ToList(), ct);
        var counts = houses.ToDictionary(h => h.Id, h => members.Count(m => m.HouseId == h.Id));
        var assigned = members.Select(m => m.StudentProfileId).ToHashSet();
        var sorted = 0;
        foreach (var student in (await store.ActiveStudentsAsync(actor.TenantId, ct)).Where(s => !assigned.Contains(s)))
        {
            if (await store.MemberOfAsync(student, ct) is not null) continue; // in a house that is not active
            var smallest = counts.OrderBy(c => c.Value).ThenBy(c => houses.First(h => h.Id == c.Key).Name).First().Key;
            store.Add(new HouseMember(smallest, student));
            counts[smallest]++;
            sorted++;
        }
        await store.SaveAsync(ct);
        return PastoralResult<int>.Success(sorted);
    }

    /// <summary>Gives points to students (each for their house) or to a whole house.</summary>
    public async Task<PastoralResult<AwardResultDto>> AwardAsync(HouseActor actor, AwardPointsRequest request, DateTime now, CancellationToken ct = default)
    {
        if (!actor.IsStaff) return PastoralResult<AwardResultDto>.Forbidden("Only staff give house points.");
        var skipped = new List<string>();
        var awards = new List<HousePointAward>();
        try
        {
            if (request.HouseId is { } houseId)
            {
                var house = await store.HouseAsync(houseId, ct);
                if (house is null || !SameSchool(actor, house) || !house.IsActive) return PastoralResult<AwardResultDto>.NotFound("House not found.");
                awards.Add(new HousePointAward(houseId, null, request.Points, request.Reason, actor.UserId, request.OfferingId, now));
            }
            var ids = (request.StudentProfileIds ?? []).Distinct().ToList();
            if (ids.Count > 200) return PastoralResult<AwardResultDto>.Invalid("Give points to up to 200 students at once.");
            if (ids.Count == 0 && request.HouseId is null) return PastoralResult<AwardResultDto>.Invalid("Choose the students or the house.");
            var students = await store.StudentsAsync(ids, ct);
            foreach (var id in ids)
            {
                if (!students.TryGetValue(id, out var s) || (actor.TenantId is { } t && s.TenantId is { } st && t != st)) { skipped.Add("A student was not found."); continue; }
                var member = await store.MemberOfAsync(id, ct);
                var house = member is null ? null : await store.HouseAsync(member.HouseId, ct);
                if (house is null || !house.IsActive) { skipped.Add($"{s.Name} is not in a house yet."); continue; }
                awards.Add(new HousePointAward(house.Id, id, request.Points, request.Reason, actor.UserId, request.OfferingId, now));
            }
        }
        catch (ArgumentException ex) { return PastoralResult<AwardResultDto>.Invalid(ex.Plain()); }
        foreach (var a in awards) store.Add(a);
        await store.SaveAsync(ct);
        return PastoralResult<AwardResultDto>.Success(new AwardResultDto(awards.Count, skipped), awards.Count > 0 ? 201 : 200);
    }

    /// <summary>Takes points back: whoever gave them (within a week) or an admin.</summary>
    public async Task<PastoralResult<bool>> RemoveAwardAsync(HouseActor actor, Guid awardId, DateTime now, CancellationToken ct = default)
    {
        var award = await store.AwardAsync(awardId, ct);
        var house = award is null ? null : await store.HouseAsync(award.HouseId, ct);
        if (award is null || house is null || !award.Counts || !SameSchool(actor, house)) return PastoralResult<bool>.NotFound("Points not found.");
        if (!CanRemove(actor, award, now)) return PastoralResult<bool>.Forbidden("Only the teacher who gave the points (within a week) or an admin can take them back.");
        award.Remove(now);
        await store.SaveAsync(ct);
        return PastoralResult<bool>.Success(true);
    }

    /// <summary>A student's (or a parent's children's) house, points and recent awards.</summary>
    public async Task<PastoralResult<IReadOnlyList<MyHouseDto>>> MineAsync(HouseActor actor, CancellationToken ct = default)
    {
        if (actor.Role is not ("Student" or "Parent")) return PastoralResult<IReadOnlyList<MyHouseDto>>.Forbidden("This is for students and parents.");
        var mine = await store.StudentsForAsync(actor.UserId, actor.Role, ct);
        var students = await store.StudentsAsync(mine, ct);
        var result = new List<MyHouseDto>();
        foreach (var s in students.Values.OrderBy(s => s.Name, StringComparer.CurrentCultureIgnoreCase))
        {
            var member = await store.MemberOfAsync(s.StudentProfileId, ct);
            var house = member is null ? null : await store.HouseAsync(member.HouseId, ct);
            if (house is null) { result.Add(new MyHouseDto(s.StudentProfileId, s.Name, null, null, null, 0, 0, 0, [])); continue; }
            var houses = (await store.HousesAsync(house.TenantId, ct)).Where(h => h.IsActive).ToList();
            var awards = (await store.AwardsAsync(houses.Select(h => h.Id).ToList(), null, ct)).Where(a => a.Counts).ToList();
            var totals = houses.Select(h => (h.Id, Points: awards.Where(a => a.HouseId == h.Id).Sum(a => a.Points))).OrderByDescending(x => x.Points).ToList();
            var rank = totals.FindIndex(x => x.Id == house.Id) + 1;
            var own = awards.Where(a => a.StudentProfileId == s.StudentProfileId).ToList();
            result.Add(new MyHouseDto(s.StudentProfileId, s.Name, house.Id, house.Name, house.Colour, totals.FirstOrDefault(x => x.Id == house.Id).Points,
                own.Sum(a => a.Points), rank, await AwardDtosAsync(actor, own.OrderByDescending(a => a.AwardedAt).Take(10).ToList(), houses, ct)));
        }
        return PastoralResult<IReadOnlyList<MyHouseDto>>.Success(result);
    }

    private static bool SameSchool(HouseActor actor, House h) => actor.TenantId is null || actor.TenantId == h.TenantId;

    private static bool CanRemove(HouseActor actor, HousePointAward a, DateTime now)
        => actor.IsAdmin || (actor.IsStaff && a.AwardedByUserId == actor.UserId && now - a.AwardedAt <= TimeSpan.FromDays(7));

    private async Task<IReadOnlyList<HouseAwardDto>> AwardDtosAsync(HouseActor actor, IReadOnlyList<HousePointAward> awards, IReadOnlyList<House> houses, CancellationToken ct)
    {
        var students = await store.StudentsAsync(awards.Where(a => a.StudentProfileId is not null).Select(a => a.StudentProfileId!.Value).Distinct().ToList(), ct);
        var givers = await store.NamesAsync(awards.Select(a => a.AwardedByUserId).Distinct().ToList(), ct);
        var now = DateTime.UtcNow;
        return awards.Select(a =>
        {
            var h = houses.FirstOrDefault(x => x.Id == a.HouseId);
            return new HouseAwardDto(a.Id, a.HouseId, h?.Name ?? "", h?.Colour ?? "#999999", a.StudentProfileId,
                a.StudentProfileId is { } sid && students.TryGetValue(sid, out var s) ? s.Name : null, a.Points, a.Reason,
                givers.GetValueOrDefault(a.AwardedByUserId, "Staff"), a.AwardedAt, CanRemove(actor, a, now));
        }).ToList();
    }
}
