using FluentAssertions;
using Tabsan.EduSphere.Application.AiChat;
using Tabsan.EduSphere.Application.DTOs.AiChat;
using Xunit;

namespace Tabsan.EduSphere.UnitTests;

/// <summary>The AI assistant's knowledge: the user guides, split at headings and searched per role.</summary>
public class HelpKnowledgeBaseTests
{
    private static HelpKnowledgeBase Sample() => new([
        ("Student-Guide.md", "# Student Guide\n\n## 5.2 Handing in an assignment\n\nOpen **Assignments**, choose the homework and click **Hand in**. You can add a file or a Google document.\n\n## 6.1 Viewing results\n\nOpen **Results** to see your marks for each course."),
        ("Faculty-Guide.md", "# Faculty Guide\n\n## 10.2 Grading\n\nOpen the **Grading workspace** from an assignment, enter marks and feedback, then **Post grades**."),
        ("SuperAdmin-Guide.md", "# SuperAdmin Guide\n\n## 9.1 Licence\n\nUpload the licence file on **License Update**."),
        ("User Guide.md", "# User Guide\n\n## Signing in\n\nType your username and password on the sign-in page and click **Sign in**."),
        ("README.md", "# Change log\n\n## Grading\n\nv1.2 changed grading."),
        ("License-KeyGen-Guide.md", "# Key generator\n\n## Grading secret\n\nInternal grading key steps."),
    ]);

    [Fact]
    public void Guides_AreSplitAtTheirHeadings_AndTheChangeLogAndKeyGeneratorAreLeftOut()
    {
        var kb = Sample();
        kb.Count.Should().Be(5);
        kb.Search("grading", "SuperAdmin", 10).Should().NotContain(s => s.Guide == "README" || s.Guide == "License-KeyGen-Guide");
    }

    [Fact]
    public void Search_FindsTheSectionThatAnswersTheQuestion_WithItsHeadingPath()
    {
        var hit = Sample().Search("How do I hand in my homework?", "Student")[0];
        hit.Guide.Should().Be("Student-Guide");
        hit.Title.Should().Be("Student Guide › 5.2 Handing in an assignment");
        hit.Text.Should().Contain("**Hand in**");
    }

    [Fact]
    public void Search_MatchesOtherFormsOfAWord()
    {
        Sample().Search("where are my grades posted", "Faculty")[0].Title.Should().Contain("Grading");
    }

    [Fact]
    public void EachRole_SearchesOnlyTheGuidesWrittenForIt_PlusTheGeneralOnes()
    {
        var kb = Sample();
        kb.Search("grading workspace marks feedback", "Student").Should().NotContain(s => s.Guide == "Faculty-Guide");
        kb.Search("licence upload", "Admin").Should().NotContain(s => s.Guide == "SuperAdmin-Guide");
        kb.Search("licence upload", "SuperAdmin").Should().Contain(s => s.Guide == "SuperAdmin-Guide");
        kb.Search("sign in password", "Parent").Should().Contain(s => s.Guide == "User Guide");
    }

    [Fact]
    public void ManualSections_AreForTheRolesTheirForLineNames()
    {
        var kb = new HelpKnowledgeBase([("User-Manual.md",
            "## Report Builder\n\nFor: Admin, SuperAdmin.\n\nBuild a report from a source.\n\n" +
            "## Videos\n\nFor: Faculty; students watch.\n\nAdd captions to a video report.\n\n" +
            "## Signing in\n\nFor: All roles.\n\nType your username to open a report.")]);
        kb.Search("report", "Student", 10).Select(s => s.Title).Should().BeEquivalentTo("Videos", "Signing in");
        kb.Search("report", "Admin", 10).Select(s => s.Title).Should().BeEquivalentTo("Report Builder", "Signing in");
        kb.Search("report", "SuperAdmin", 10).Should().HaveCount(3);
    }

    [Fact]
    public void Search_ReturnsNothing_ForAQuestionWithNoMatchingWords()
    {
        Sample().Search("the and of", "Student").Should().BeEmpty();
    }

    [Fact]
    public void LongSections_AreCutAtParagraphs()
    {
        var para = string.Join(' ', Enumerable.Repeat("attendance register present absent", 30));
        var kb = new HelpKnowledgeBase([("User Guide.md", "## Attendance\n\n" + para + "\n\n" + para + "\n\n" + para)]);
        kb.Count.Should().BeGreaterThan(1);
        kb.Search("attendance", "Student", 10).Should().OnlyContain(s => s.Text.Length <= 1700 && s.Title == "Attendance");
    }

    [Fact]
    public void AMissingFolder_GivesAnEmptyKnowledgeBase()
    {
        HelpKnowledgeBase.FromFolder(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString())).Count.Should().Be(0);
    }

    [Fact]
    public async Task TheAssistant_AnswersWhenTheAiChatModuleIsOn_WithTheGuideExcerptsInItsInstructions()
    {
        var llm = new CapturingLlm();
        var service = new AiChatService(new MemoryChatRepository(), llm, new ModulesOn("ai_chat"), Sample());

        var reply = await service.SendMessageAsync(Guid.NewGuid(), "Student", null, new SendMessageRequest(null, "How do I hand in homework?"));

        reply.Should().NotBeNull("the assistant's module key is ai_chat; the old check asked for a key no module has");
        reply!.AssistantMessage.Content.Should().Be("Open Assignments.");
        llm.SystemPrompt.Should().Contain("5.2 Handing in an assignment");
    }

    [Fact]
    public async Task TheAssistant_IsOff_WhenTheAiChatModuleIsOff()
    {
        var service = new AiChatService(new MemoryChatRepository(), new CapturingLlm(), new ModulesOn(), Sample());
        (await service.SendMessageAsync(Guid.NewGuid(), "Student", null, new SendMessageRequest(null, "hi"))).Should().BeNull();
    }

    private sealed class CapturingLlm : Tabsan.EduSphere.Application.Interfaces.ILlmClient
    {
        public string SystemPrompt { get; private set; } = "";
        public Task<(string Reply, int TokensUsed)> SendAsync(string systemPrompt, IEnumerable<(string Role, string Content)> messages, CancellationToken ct = default)
        {
            SystemPrompt = systemPrompt;
            return Task.FromResult(("Open Assignments.", 5));
        }
    }

    private sealed class ModulesOn(params string[] keys) : Tabsan.EduSphere.Domain.Interfaces.IModuleRepository
    {
        public Task<bool> IsActiveAsync(string moduleKey, CancellationToken ct = default) => Task.FromResult(keys.Contains(moduleKey));
        public Task<IReadOnlyList<Tabsan.EduSphere.Domain.Modules.Module>> GetAllWithStatusAsync(CancellationToken ct = default) => throw new NotSupportedException();
        public Task<Tabsan.EduSphere.Domain.Modules.ModuleStatus?> GetStatusByKeyAsync(string moduleKey, CancellationToken ct = default) => throw new NotSupportedException();
        public void UpdateStatus(Tabsan.EduSphere.Domain.Modules.ModuleStatus status) => throw new NotSupportedException();
        public Task<int> SaveChangesAsync(CancellationToken ct = default) => Task.FromResult(0);
    }

    private sealed class MemoryChatRepository : Tabsan.EduSphere.Domain.Interfaces.IAiChatRepository
    {
        private readonly List<Tabsan.EduSphere.Domain.AiChat.ChatConversation> _conversations = [];
        public Task<Tabsan.EduSphere.Domain.AiChat.ChatConversation?> GetByIdAsync(Guid id, CancellationToken ct = default) => Task.FromResult(_conversations.FirstOrDefault(c => c.Id == id));
        public Task<IReadOnlyList<Tabsan.EduSphere.Domain.AiChat.ChatConversation>> GetByUserAsync(Guid userId, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<Tabsan.EduSphere.Domain.AiChat.ChatConversation>>(_conversations);
        public Task<Tabsan.EduSphere.Domain.AiChat.ChatConversation?> GetWithMessagesAsync(Guid id, CancellationToken ct = default) => GetByIdAsync(id, ct);
        public Task AddConversationAsync(Tabsan.EduSphere.Domain.AiChat.ChatConversation conversation, CancellationToken ct = default) { _conversations.Add(conversation); return Task.CompletedTask; }
        public Task AddMessageAsync(Tabsan.EduSphere.Domain.AiChat.ChatMessage message, CancellationToken ct = default) => Task.CompletedTask;
        public Task SaveChangesAsync(CancellationToken ct = default) => Task.CompletedTask;
    }

    [Fact]
    public void ThePrompt_CarriesTheExcerpts_AndTellsTheModelNotToInventMenuNames()
    {
        var sections = Sample().Search("hand in homework", "Student");
        var prompt = AiChatService.BuildSystemPrompt("Student", null, sections);
        prompt.Should().Contain("User guide excerpts").And.Contain("**Hand in**").And.Contain("never invent menu or button names");

        var bare = AiChatService.BuildSystemPrompt("Parent", null, []);
        bare.Should().Contain("assisting a parent").And.NotContain("User guide excerpts").And.Contain("never invent");
    }
}
