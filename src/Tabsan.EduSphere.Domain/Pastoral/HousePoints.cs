using System.Text.RegularExpressions;
using Tabsan.EduSphere.Domain.Common;

namespace Tabsan.EduSphere.Domain.Pastoral;

// House points: the school's houses, which house each student is in, and points teachers give students (for their house).

/// <summary>A school house (such as Red or Iqbal House).</summary>
public partial class House : BaseEntity
{
    public const int MaxNameLength = 60;

    public Guid? TenantId { get; private set; }
    public string Name { get; private set; } = default!;
    /// <summary>A colour as #RRGGBB.</summary>
    public string Colour { get; private set; } = "#2563EB";
    public string? Motto { get; private set; }
    public bool IsActive { get; private set; } = true;

    private House() { }

    public House(Guid? tenantId, string name, string? colour, string? motto)
    {
        TenantId = tenantId;
        Update(name, colour, motto, true);
    }

    public void Update(string? name, string? colour, string? motto, bool active)
    {
        var n = (name ?? "").Trim();
        if (n.Length == 0 || n.Length > MaxNameLength) throw new ArgumentException($"Give the house a name (up to {MaxNameLength} characters).", nameof(name));
        var c = (colour ?? "").Trim();
        if (c.Length == 0) c = Colour;
        if (!HexColour().IsMatch(c)) throw new ArgumentException("Choose the house colour as #RRGGBB.", nameof(colour));
        var m = (motto ?? "").Trim();
        if (m.Length > 120) throw new ArgumentException("Keep the motto to 120 characters.", nameof(motto));
        Name = n;
        Colour = c.ToUpperInvariant();
        Motto = m.Length == 0 ? null : m;
        IsActive = active;
        Touch();
    }

    [GeneratedRegex("^#[0-9A-Fa-f]{6}$")]
    private static partial Regex HexColour();
}

/// <summary>A student's house (one per student).</summary>
public class HouseMember : BaseEntity
{
    public Guid HouseId { get; private set; }
    public Guid StudentProfileId { get; private set; }

    private HouseMember() { }

    public HouseMember(Guid houseId, Guid studentProfileId)
    {
        HouseId = houseId;
        StudentProfileId = studentProfileId;
    }

    public void MoveTo(Guid houseId) { HouseId = houseId; Touch(); }
}

/// <summary>Points given to a student (counted for their house when given) or to a whole house.</summary>
public class HousePointAward : BaseEntity
{
    public const int MaxPoints = 50;
    public const int MaxReasonLength = 200;

    public Guid HouseId { get; private set; }
    /// <summary>The student the points are for (null = the whole house, such as a sports-day result).</summary>
    public Guid? StudentProfileId { get; private set; }
    public int Points { get; private set; }
    public string Reason { get; private set; } = default!;
    public Guid AwardedByUserId { get; private set; }
    public DateTime AwardedAt { get; private set; }
    public Guid? OfferingId { get; private set; }
    public DateTime? RemovedAt { get; private set; }

    private HousePointAward() { }

    public HousePointAward(Guid houseId, Guid? studentProfileId, int points, string? reason, Guid awardedByUserId, Guid? offeringId, DateTime now)
    {
        if (points == 0 || Math.Abs(points) > MaxPoints) throw new ArgumentException($"Give between 1 and {MaxPoints} points (or take up to {MaxPoints} away).", nameof(points));
        var r = (reason ?? "").Trim();
        if (r.Length == 0 || r.Length > MaxReasonLength) throw new ArgumentException($"Say what the points are for (up to {MaxReasonLength} characters).", nameof(reason));
        HouseId = houseId;
        StudentProfileId = studentProfileId;
        Points = points;
        Reason = r;
        AwardedByUserId = awardedByUserId;
        OfferingId = offeringId;
        AwardedAt = now;
    }

    public bool Counts => RemovedAt is null;

    public void Remove(DateTime now) { RemovedAt ??= now; Touch(); }
}
