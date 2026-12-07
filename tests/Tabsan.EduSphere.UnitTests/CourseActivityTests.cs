using Tabsan.EduSphere.Domain.Lms;

namespace Tabsan.EduSphere.UnitTests;

/// <summary>
/// Course activities' rules: wiki pages keep versions and clean their text, glossary terms need a meaning, database fields
/// check what is typed into them, lesson questions need answers that lead somewhere, and a lesson attempt's score.
/// </summary>
public class CourseActivityTests
{
    private static readonly DateTime Now = new(2026, 11, 29, 9, 0, 0, DateTimeKind.Utc);
    private static readonly Guid User = Guid.NewGuid();

    [Fact]
    public void Activities_ModuleItemsAndSettings()
    {
        Assert.Contains(ModuleRequirementType.MustScoreAtLeast, ModuleItem.AllowedRequirements(ModuleItemType.Activity));
        Assert.True(ModuleItem.NeedsTarget(ModuleItemType.Activity));
        var lesson = new CourseActivity(Guid.NewGuid(), CourseActivityKind.Lesson, "Rivers", User, Now);
        lesson.Update("Rivers", null, false, true);
        Assert.Equal((true, false), (lesson.StudentsContribute, lesson.NeedsApproval)); // a lesson is always for students; approval only for glossaries and databases
        Assert.False(lesson.IsPublished);
        Assert.Throws<ArgumentException>(() => new CourseActivity(Guid.NewGuid(), (CourseActivityKind)9, "x", User, Now));
    }

    [Fact]
    public void WikiPages_KeepVersions_AndCleanTheirText()
    {
        var page = new WikiPage(Guid.NewGuid(), " Rivers ", "<p>Long</p><script>x()</script>", User, Now);
        Assert.Equal(("Rivers", "<p>Long</p>", 1), (page.Title, page.Body, page.Version));
        page.Edit("<p>Longer</p>", User, Now.AddMinutes(1));
        Assert.Equal(2, page.Version);
        Assert.Equal((2, "<p>Longer</p>"), (new WikiRevision(page, Now).Version, new WikiRevision(page, Now).Body));
        Assert.Throws<ArgumentException>(() => WikiPage.CheckTitle(" "));
    }

    [Fact]
    public void GlossaryEntries_NeedAMeaning()
    {
        Assert.Throws<ArgumentException>(() => new GlossaryEntry(Guid.NewGuid(), "Delta", "<p> </p>", null, User, true, Now));
        var entry = new GlossaryEntry(Guid.NewGuid(), "Delta", "<p>Where a river meets the sea.</p>", "estuary,  mouth , estuary", User, false, Now);
        Assert.Equal(("estuary, mouth", false), (entry.Aliases, entry.Approved));
        entry.Approve();
        Assert.True(entry.Approved);
    }

    [Fact]
    public void DatabaseFields_CheckWhatIsTyped()
    {
        var activity = Guid.NewGuid();
        Assert.Throws<ArgumentException>(() => new DatabaseField(activity, "Country", DatabaseFieldType.Choice, "Pakistan", false, 1));
        var name = new DatabaseField(activity, "River", DatabaseFieldType.Text, null, true, 1);
        var length = new DatabaseField(activity, "Length (km)", DatabaseFieldType.Number, null, false, 2);
        var country = new DatabaseField(activity, "Country", DatabaseFieldType.Choice, "Pakistan\nIndia\nPakistan", false, 3);
        var link = new DatabaseField(activity, "Map", DatabaseFieldType.Url, null, false, 4);
        var seen = new DatabaseField(activity, "Visited", DatabaseFieldType.Date, null, false, 5);
        Assert.Equal(["Pakistan", "India"], country.Choices());
        Assert.Equal((null, "Fill in River."), name.Check(" "));
        Assert.Equal(("3180", null), length.Check("3180"));
        Assert.Equal((null, "Length (km) must be a number."), length.Check("long"));
        Assert.Equal((null, "Choose one of the choices for Country."), country.Check("China"));
        Assert.Equal((null, "Map must be a link that starts with https://."), link.Check("javascript:alert(1)"));
        Assert.Equal(("2026-03-01", null), seen.Check("2026-03-01"));

        var fields = new List<DatabaseField> { name, length, country, link, seen };
        var record = new DatabaseRecord(activity, User, true, Now);
        Assert.Equal(["Fill in River.", "Length (km) must be a number."], record.SetValues(fields, new Dictionary<Guid, string?> { [length.Id] = "far" }));
        Assert.Empty(record.Values()); // nothing kept while there are problems
        Assert.Empty(record.SetValues(fields, new Dictionary<Guid, string?> { [name.Id] = "Indus", [length.Id] = "3180", [country.Id] = "Pakistan" }));
        Assert.Equal("Indus", record.Values()[name.Id]);
        Assert.False(record.Values().ContainsKey(link.Id));
    }

    [Fact]
    public void LessonPages_AndAttempts()
    {
        var page = new LessonPage(Guid.NewGuid(), 1);
        Assert.Throws<ArgumentException>(() => page.Update("Q", null, "Which river?", [new LessonChoice("Indus", true, null, false)]));
        Assert.Throws<ArgumentException>(() => page.Update("Q", null, null, [new LessonChoice("Indus", true, null, false), new LessonChoice("Ravi", false, null, false)]));
        page.Update("Q", "<p>Think</p>", "Which river?", [new LessonChoice(" Indus ", true, null, true), new LessonChoice("Ravi", false, null, false), new LessonChoice(" ", false, null, false)]);
        Assert.True(page.IsQuestion);
        Assert.Equal(["Indus", "Ravi"], page.Choices().Select(c => c.Text));

        var attempt = new LessonAttempt(page.ActivityId, Guid.NewGuid(), page.Id, Now);
        Assert.Equal(100, attempt.ScorePercent);
        attempt.Move(page.Id, false, Now);
        attempt.Move(null, true, Now);
        Assert.Equal((2, 1, 50m), (attempt.Answered, attempt.Correct, attempt.ScorePercent));
        Assert.NotNull(attempt.FinishedAt);
        attempt.Move(page.Id, true, Now); // finished: nothing more counts
        Assert.Equal(2, attempt.Answered);
        Assert.NotNull(new LessonAttempt(page.ActivityId, Guid.NewGuid(), null, Now).FinishedAt); // a lesson with no pages is finished at once
    }
}
