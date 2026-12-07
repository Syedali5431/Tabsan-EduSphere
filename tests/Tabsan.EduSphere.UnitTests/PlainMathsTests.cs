using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Tabsan.EduSphere.Application.AiTools;
using Xunit;

namespace Tabsan.EduSphere.UnitTests;

/// <summary>AI question drafts: LaTeX a model writes anyway becomes maths a student can read as plain text.</summary>
public class PlainMathsTests
{
    [Theory]
    [InlineData(@"What is \( \frac{1}{4} + \frac{1}{2} \)?", "What is 1/4 + 1/2 ?")]
    [InlineData(@"\(\frac{3}{4}\)", "3/4")]
    [InlineData(@"$x^2 \times 3$", "x² × 3")]
    [InlineData(@"\frac{x+1}{2}", "(x+1)/2")]
    [InlineData(@"\dfrac{\frac{1}{2}}{3}", "(1/2)/3")]
    [InlineData(@"\sqrt{16} \div 2 \neq 3", "√16 ÷ 2 ≠ 3")]
    [InlineData(@"Area = \pi r^{2}", "Area = π r²")]
    [InlineData("1/4 + 1/2 = 3/4", "1/4 + 1/2 = 3/4")]
    public void LaTeX_BecomesPlainMaths(string input, string expected)
        => TeacherAiService.PlainMaths(input).Should().Be(expected);

    [Fact]
    public async Task Drafts_WithTheSameAnswerTwice_AreDropped_AndLaTeXIsMadePlain()
    {
        const string reply = """
            {"questions":[
              {"type":"MultipleChoice","text":"What is 1/4 + 3/4?","marks":1,"options":[{"text":"1","correct":true},{"text":"2/4","correct":false},{"text":"1","correct":false},{"text":"3/4","correct":false}]},
              {"type":"MultipleChoice","text":"What is \\( \\frac{1}{2} + \\frac{1}{4} \\)?","marks":1,"options":[{"text":"\\(\\frac{3}{4}\\)","correct":true},{"text":"2/6","correct":false},{"text":"1/8","correct":false},{"text":"1","correct":false}],"explanation":"\\frac{1}{2} = \\frac{2}{4}"}
            ]}
            """;
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["AiChat:BaseUrl"] = "http://127.0.0.1:11434/" }).Build();
        var service = new TeacherAiService(new FixedLlm(reply), config);

        var result = await service.DraftQuestionsAsync(Guid.NewGuid(), new DraftQuestionsRequest("fractions", null, 2, ["MultipleChoice"], null, "en"), DateTime.UtcNow);

        result.Ok.Should().BeTrue();
        var draft = result.Value!.Should().ContainSingle().Subject;
        draft.Text.Should().Be("What is 1/2 + 1/4 ?");
        draft.Options[0].Text.Should().Be("3/4");
        draft.Explanation.Should().Be("1/2 = 2/4");
    }

    [Fact]
    public async Task OddlyShapedReplies_AreSkipped_NotAServerError()
    {
        const string reply = """{"questions":["What is a numerator?",{"type":"MultipleChoice","text":"Top number?","options":["Numerator","Denominator"]},{"type":"TrueFalse","text":"1/2 = 2/4","options":[{"text":"True","correct":true},{"text":"False","correct":false}]}]}""";
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["AiChat:BaseUrl"] = "http://127.0.0.1:11434/" }).Build();
        var result = await new TeacherAiService(new FixedLlm(reply), config)
            .DraftQuestionsAsync(Guid.NewGuid(), new DraftQuestionsRequest("fractions", null, 3, ["MultipleChoice", "TrueFalse"], null, "en"), DateTime.UtcNow);

        result.Ok.Should().BeTrue();
        result.Value!.Should().ContainSingle().Which.Type.Should().Be("TrueFalse");
    }

    [Fact]
    public async Task ALessonPlan_FillsTheLesson_AndItsPageIsSafeHtml()
    {
        const string reply = """
            {"title":"Fractions <b>day</b>","objectives":["Students will be able to add 1/4 and 1/2"],
             "parts":[{"name":"Starter","minutes":10,"activity":"Recall \\frac{1}{2}"},{"name":"Main","minutes":20,"activity":"Pairs <script>x</script>"},{"name":"Plenary","minutes":10,"activity":"Exit ticket"}],
             "checkForUnderstanding":"Mini whiteboards","support":"Fraction strips","extension":"Add three fractions","resources":["Strips"],"homework":"Page 34"}
            """;
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["AiChat:BaseUrl"] = "http://127.0.0.1:11434/" }).Build();
        var service = new TeacherAiService(new FixedLlm(reply), config);

        var result = await service.DraftLessonPlanAsync(Guid.NewGuid(), new LessonPlanRequest("Adding fractions", "Class 5", 45, null, "en"), DateTime.UtcNow);

        result.Ok.Should().BeTrue();
        var plan = result.Value!;
        plan.Parts.Sum(p => p.Minutes).Should().Be(45, "the parts are shared out to fill the lesson");
        plan.Parts[0].Activity.Should().Be("Recall 1/2");
        plan.Html.Should().Contain("<h2>Fractions &lt;b&gt;day&lt;/b&gt;</h2>").And.Contain("Pairs &lt;script&gt;x&lt;/script&gt;").And.NotContain("<script>");
        plan.Html.Should().Contain("<h3>Support</h3><p>Fraction strips</p>").And.Contain("<strong>45 minutes</strong>");

        (await service.DraftLessonPlanAsync(Guid.NewGuid(), new LessonPlanRequest("", null, 40, null, "en"), DateTime.UtcNow)).Status.Should().Be(400);
    }

    private sealed class FixedLlm(string reply) : Tabsan.EduSphere.Application.Interfaces.ILlmClient
    {
        public Task<(string Reply, int TokensUsed)> SendAsync(string systemPrompt, IEnumerable<(string Role, string Content)> messages, CancellationToken ct = default)
            => Task.FromResult((reply, 0));
    }
}
