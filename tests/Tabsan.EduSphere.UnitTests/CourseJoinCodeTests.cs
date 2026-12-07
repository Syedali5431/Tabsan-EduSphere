using Tabsan.EduSphere.Domain.Academic;

namespace Tabsan.EduSphere.UnitTests;

/// <summary>Course join codes: what they look like, and how typed codes are read.</summary>
public class CourseJoinCodeTests
{
    [Fact]
    public void Codes_AreUnambiguous_AndTypedCodesAreTidied()
    {
        var offering = new CourseOffering(Guid.NewGuid(), Guid.NewGuid(), 30);
        var codes = Enumerable.Range(0, 50).Select(_ => offering.NewJoinCode()).ToList();
        Assert.All(codes, c => Assert.Matches("^[A-HJ-NP-Z2-9]{7}$", c));
        Assert.True(codes.Distinct().Count() > 45);
        Assert.Equal(codes[^1], offering.JoinCode);
        offering.RemoveJoinCode();
        Assert.Null(offering.JoinCode);

        Assert.Equal("ABC2345", CourseOffering.NormalizeJoinCode(" abc-2345 "));
        Assert.Equal("ABC2345", CourseOffering.NormalizeJoinCode("ABC 2345"));
        Assert.Null(CourseOffering.NormalizeJoinCode("abc"));
        Assert.Null(CourseOffering.NormalizeJoinCode("ABC234567890123"));
        Assert.Null(CourseOffering.NormalizeJoinCode("ABC'; --"));
        Assert.Null(CourseOffering.NormalizeJoinCode(null));
    }
}
