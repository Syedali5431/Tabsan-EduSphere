using Tabsan.EduSphere.Web.Services;

namespace Tabsan.EduSphere.UnitTests;

public class CourseLabelTests
{
    [Theory]
    [InlineData("Algebra", "Spring 2026", "Algebra (Spring 2026)")]
    [InlineData("Mathematics (Class 9)", "Class 9", "Mathematics (Class 9)")]
    [InlineData("Mathematics (Class 9)", "Class 10", "Mathematics (Class 9) (Class 10)")]
    [InlineData("Algebra", null, "Algebra")]
    public void TheTermIsNamedOnce(string title, string? term, string expected) => Assert.Equal(expected, CourseLabel.For(title, term));
}
