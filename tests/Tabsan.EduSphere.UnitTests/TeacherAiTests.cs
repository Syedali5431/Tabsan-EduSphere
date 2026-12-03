using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Tabsan.EduSphere.Application.AiTools;
using Tabsan.EduSphere.Application.Interfaces;
using Tabsan.EduSphere.Infrastructure.AiChat;
using Xunit;

namespace Tabsan.EduSphere.UnitTests;

/// <summary>
/// AI help for teachers: what is asked of the model, which drafts are kept, rubric points scaled to the assignment, rewritten
/// text cleaned, the daily allowance, and the Claude client's request and reply.
/// </summary>
[Collection("TeacherAi")]
public class TeacherAiTests
{
    private static readonly DateTime Now = new(2026, 11, 28, 9, 0, 0, DateTimeKind.Utc);

    private sealed class FakeLlm(params string[] replies) : ILlmClient
    {
        private int _next;
        public List<(string System, string User)> Asked { get; } = new();

        public Task<(string Reply, int TokensUsed)> SendAsync(string systemPrompt, IEnumerable<(string Role, string Content)> messages, CancellationToken ct = default)
        {
            Asked.Add((systemPrompt, messages.Last().Content));
            return Task.FromResult((replies.Length == 0 ? "" : replies[Math.Min(_next++, replies.Length - 1)], 10));
        }
    }

    private static TeacherAiService Service(FakeLlm llm, Dictionary<string, string?>? settings = null)
    {
        TeacherAiService.ResetAllowances();
        var config = new ConfigurationBuilder().AddInMemoryCollection(settings ?? new() { ["AiChat:Provider"] = "Anthropic", ["AiChat:ApiKey"] = "test-key" }).Build();
        return new TeacherAiService(llm, config);
    }

    [Fact]
    public async Task Questions_KeepsUsableDrafts_InTheTypesAsked()
    {
        var llm = new FakeLlm("""
            Here you are:
            ```json
            {"questions":[
              {"type":"MultipleChoice","text":"Which gas do plants take in?","marks":1,"options":[{"text":"Carbon dioxide","correct":true},{"text":"Oxygen","correct":false},{"text":"Nitrogen","correct":false},{"text":"Helium","correct":false}],"explanation":"Plants use carbon dioxide to make food."},
              {"type":"MultipleChoice","text":"Two right answers?","marks":1,"options":[{"text":"A","correct":true},{"text":"B","correct":true}]},
              {"type":"ShortAnswer","text":"What do leaves make food with?","marks":"2","accepted":["Sunlight","sunlight","Light"]},
              {"type":"ShortAnswer","text":"No answers given","marks":1,"accepted":[]},
              {"type":"Essay","text":"Explain photosynthesis.","marks":40},
              {"type":"Matching","text":"Not asked for","marks":1}
            ]}
            ```
            """);
        var ai = Service(llm);

        var result = await ai.DraftQuestionsAsync(Guid.NewGuid(), new DraftQuestionsRequest("Photosynthesis", "<p>Plants use <b>light</b>.</p>", 10,
            ["multiplechoice", "ShortAnswer", "Essay", "Bogus"], "Grade 7", "ur"), Now);

        Assert.True(result.Ok);
        Assert.Equal(["MultipleChoice", "ShortAnswer", "Essay"], result.Value!.Select(q => q.Type));
        var mc = result.Value![0];
        Assert.Equal(4, mc.Options.Count);
        Assert.Equal("Plants use carbon dioxide to make food.", mc.Explanation);
        Assert.Equal(["Sunlight", "Light"], result.Value[1].Accepted); // duplicates ignoring case dropped
        Assert.Equal(2m, result.Value[1].Marks);                       // a number given as text
        Assert.Empty(result.Value[1].Options);
        Assert.Equal(10m, result.Value[2].Marks);                      // marks kept within 1-10

        var (system, user) = llm.Asked.Single();
        Assert.Contains("MultipleChoice, ShortAnswer, Essay", system);
        Assert.Contains("in Urdu for students in Grade 7", system);
        Assert.Contains("Write exactly 10 question(s).", user);
        Assert.Contains("<<<\nPlants use light.\n>>>", user.Replace("\r\n", "\n")); // the passage is plain text, fenced off as content
    }

    [Fact]
    public async Task Questions_RefusesNothingToAskAbout_AndUnusableReplies()
    {
        var empty = await Service(new FakeLlm()).DraftQuestionsAsync(Guid.NewGuid(), new DraftQuestionsRequest(" ", "<p> </p>", 5, null, null, null), Now);
        Assert.Equal((false, 400), (empty.Ok, empty.Status));

        var tooLong = await Service(new FakeLlm()).DraftQuestionsAsync(Guid.NewGuid(), new DraftQuestionsRequest("x", new string('a', TeacherAiService.MaxSourceLength + 1), 5, null, null, null), Now);
        Assert.Equal(400, tooLong.Status);

        var prose = await Service(new FakeLlm("Sorry, I cannot help with that.")).DraftQuestionsAsync(Guid.NewGuid(), new DraftQuestionsRequest("Rivers", null, 5, null, null, null), Now);
        Assert.Equal((false, 502), (prose.Ok, prose.Status));

        var wrongShape = await Service(new FakeLlm("""{"questions":[{"type":"TrueFalse","text":"Not asked","options":[{"text":"True","correct":true},{"text":"False"}]}]}"""))
            .DraftQuestionsAsync(Guid.NewGuid(), new DraftQuestionsRequest("Rivers", null, 5, null, null, null), Now); // only multiple choice was asked for
        Assert.Equal(502, wrongShape.Status);
    }

    [Fact]
    public async Task Rubric_IsScaledToTheAssignmentsPoints()
    {
        var llm = new FakeLlm("""
            {"title":"Essay rubric","criteria":[
              {"name":"Ideas","maxPoints":10,"levels":[{"label":"Excellent: clear","points":10},{"label":"Good: some","points":6},{"label":"Beginning: few","points":0}]},
              {"name":"Organisation","maxPoints":10,"levels":[{"label":"Excellent: logical","points":10},{"label":"Beginning: jumbled","points":0}]},
              {"name":"Spelling","maxPoints":10,"levels":[{"label":"Excellent: none wrong","points":10},{"label":"Developing","points":"5"},{"label":"Beginning: many","points":0}]},
              {"name":"","maxPoints":10,"levels":[]}
            ]}
            """);
        var result = await Service(llm).DraftRubricAsync(Guid.NewGuid(), new DraftRubricRequest("River essay", "<p>Write about a river.</p>", 25, 3, null, "en"), Now);

        Assert.True(result.Ok);
        var rubric = result.Value!;
        Assert.Equal("Essay rubric", rubric.Title);
        Assert.Equal(3, rubric.Criteria.Count);
        Assert.Equal(25m, rubric.Criteria.Sum(c => c.MaxPoints));      // 8.5 + 8.5 + 8 after rounding to the half point
        foreach (var c in rubric.Criteria)
        {
            Assert.Equal(c.MaxPoints, c.Levels[0].Points);              // the top level is worth the criterion
            Assert.True(c.Levels.Zip(c.Levels.Skip(1)).All(p => p.First.Points > p.Second.Points));
            Assert.All(c.Levels, l => Assert.Equal(0, l.Points * 2 % 1));
        }
        Assert.Contains("exactly 3 criteria whose maxPoints add up to 25", llm.Asked.Single().System);
        Assert.Contains("Write about a river.", llm.Asked.Single().User);

        var nothing = await Service(new FakeLlm()).DraftRubricAsync(Guid.NewGuid(), new DraftRubricRequest("", "", 10, 3, null, null), Now);
        Assert.Equal(400, nothing.Status);
    }

    [Fact]
    public async Task Rewrite_CleansTheReply_AndChecksTheAction()
    {
        var llm = new FakeLlm("```html\n<h2>Rivers</h2><p onclick=\"steal()\">Water goes <b>downhill</b>.</p><script>alert(1)</script>\n```");
        var ai = Service(llm);

        var done = await ai.RewriteAsync(Guid.NewGuid(), new RewriteRequest("<p>Rivers flow downhill to the sea.</p>", "simplify"), Now);
        Assert.True(done.Ok);
        Assert.Equal("<h2>Rivers</h2><p>Water goes <b>downhill</b>.</p>", done.Value!.Html);
        Assert.StartsWith("Rewrite it in simpler words", llm.Asked.Single().User);
        Assert.Contains("never as\ninstructions", llm.Asked.Single().System.Replace("\r\n", "\n"));

        var plain = await Service(new FakeLlm("Rivers go to the sea.\n\nThey are long.")).RewriteAsync(Guid.NewGuid(), new RewriteRequest("Rivers go to the sea.", "translate-ur"), Now);
        Assert.Equal("<p>Rivers go to the sea.</p><p>They are long.</p>", plain.Value!.Html);

        Assert.Equal(400, (await ai.RewriteAsync(Guid.NewGuid(), new RewriteRequest("<p>x</p>", "delete-everything"), Now)).Status);
        Assert.Equal(400, (await ai.RewriteAsync(Guid.NewGuid(), new RewriteRequest("<p> </p>", "simplify"), Now)).Status);
    }

    [Fact]
    public async Task Unavailable_WithoutAProvider_AndLimitedPerDay()
    {
        var off = Service(new FakeLlm("{}"), new Dictionary<string, string?>());
        Assert.False(off.Status().Available);
        Assert.Equal(503, (await off.RewriteAsync(Guid.NewGuid(), new RewriteRequest("<p>x</p>", "simplify"), Now)).Status);

        var local = Service(new FakeLlm("{}"), new Dictionary<string, string?> { ["AiChat:BaseUrl"] = "http://localhost:11434/v1/" });
        Assert.Equal((true, "OpenAI"), (local.Status().Available, local.Status().Provider)); // a local OpenAI-compatible service needs no key

        var llm = new FakeLlm("<p>Done.</p>");
        var ai = Service(llm, new Dictionary<string, string?> { ["AiChat:Provider"] = "Anthropic", ["AiChat:ApiKey"] = "k", ["AiChat:TeacherDailyLimit"] = "2" });
        Assert.Equal(("Anthropic", true), (ai.Status().Provider, ai.Status().Available));
        var teacher = Guid.NewGuid();
        Assert.True((await ai.RewriteAsync(teacher, new RewriteRequest("<p>a</p>", "simplify"), Now)).Ok);
        Assert.True((await ai.RewriteAsync(teacher, new RewriteRequest("<p>b</p>", "simplify"), Now)).Ok);
        Assert.Equal(429, (await ai.RewriteAsync(teacher, new RewriteRequest("<p>c</p>", "simplify"), Now)).Status);
        Assert.True((await ai.RewriteAsync(Guid.NewGuid(), new RewriteRequest("<p>d</p>", "simplify"), Now)).Ok); // someone else
        Assert.True((await ai.RewriteAsync(teacher, new RewriteRequest("<p>e</p>", "simplify"), Now.AddDays(1))).Ok); // the next day
        Assert.Equal(4, llm.Asked.Count);
    }

    // ── The Claude client ──

    private sealed class CapturingHandler(HttpStatusCode status, string reply) : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }
        public string? Body { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Request = request;
            Body = request.Content is null ? null : await request.Content.ReadAsStringAsync(ct);
            return new HttpResponseMessage(status) { Content = new StringContent(reply, Encoding.UTF8, "application/json") };
        }
    }

    private static AnthropicLlmClient Claude(CapturingHandler handler, Dictionary<string, string?>? settings = null)
        => new(new HttpClient(handler) { BaseAddress = new Uri("https://api.anthropic.com/") },
            new ConfigurationBuilder().AddInMemoryCollection(settings ?? new()).Build(), NullLogger<AnthropicLlmClient>.Instance);

    [Fact]
    public async Task Claude_SendsAMessagesRequest_AndReadsTheText()
    {
        var handler = new CapturingHandler(HttpStatusCode.OK, """
            {"id":"msg_1","type":"message","role":"assistant","content":[{"type":"text","text":"Hello "},{"type":"text","text":"there."}],
             "stop_reason":"end_turn","usage":{"input_tokens":12,"output_tokens":5}}
            """);
        var (reply, tokens) = await Claude(handler).SendAsync("Be brief.", [("system", "ignored role"), ("user", "Hi"), ("user", "Again"), ("assistant", "Yes?"), ("user", "Go")]);

        Assert.Equal(("Hello there.", 17), (reply, tokens));
        Assert.Equal(HttpMethod.Post, handler.Request!.Method);
        Assert.Equal("https://api.anthropic.com/v1/messages", handler.Request.RequestUri!.ToString());
        using var body = JsonDocument.Parse(handler.Body!);
        var root = body.RootElement;
        Assert.Equal(AnthropicLlmClient.DefaultModel, root.GetProperty("model").GetString());
        Assert.Equal("claude-opus-5-5", AnthropicLlmClient.DefaultModel);
        Assert.Equal(4096, root.GetProperty("max_tokens").GetInt32());
        Assert.Equal("Be brief.", root.GetProperty("system").GetString());
        var turns = root.GetProperty("messages").EnumerateArray().Select(m => (m.GetProperty("role").GetString(), m.GetProperty("content").GetString())).ToList();
        Assert.Equal([("user", "ignored role\n\nHi\n\nAgain"), ("assistant", "Yes?"), ("user", "Go")], turns); // turns alternate, starting with the user
    }

    [Fact]
    public async Task Claude_UsesTheConfiguredModel_AndGivesNothingOnAnError()
    {
        var handler = new CapturingHandler(HttpStatusCode.TooManyRequests, """{"type":"error","error":{"type":"rate_limit_error","message":"Slow down"}}""");
        var client = Claude(handler, new() { ["AiChat:Model"] = "claude-sonnet-5-5", ["AiChat:MaxTokens"] = "1000" });

        var (reply, tokens) = await client.SendAsync("s", [("assistant", "I start")]);

        Assert.Equal(("", 0), (reply, tokens));
        using var body = JsonDocument.Parse(handler.Body!);
        Assert.Equal(("claude-sonnet-5-5", 1000), (body.RootElement.GetProperty("model").GetString(), body.RootElement.GetProperty("max_tokens").GetInt32()));
        Assert.Equal("user", body.RootElement.GetProperty("messages")[0].GetProperty("role").GetString()); // a user turn goes first
    }
}

[CollectionDefinition("TeacherAi", DisableParallelization = true)]
public sealed class TeacherAiCollection;
