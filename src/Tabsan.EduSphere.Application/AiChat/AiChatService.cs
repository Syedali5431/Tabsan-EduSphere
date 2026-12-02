using Tabsan.EduSphere.Application.DTOs.AiChat;
using Tabsan.EduSphere.Application.Interfaces;
using Tabsan.EduSphere.Domain.AiChat;
using Tabsan.EduSphere.Domain.Interfaces;

namespace Tabsan.EduSphere.Application.AiChat;

/// <summary>
/// Application service for the AI chat assistant.
/// Assembles role-aware system prompts, guards the module/license status,
/// persists conversation history for auditability, and delegates LLM calls
/// to the infrastructure <see cref="ILlmClient"/>.
/// </summary>
public sealed class AiChatService : IAiChatService
{
    /// <summary>The AI assistant's module key.</summary>
    public const string ModuleKey = "ai_chat";

    /// <summary>What the person reads when the AI gave no answer.</summary>
    public const string NoAnswerReply = "I'm sorry, I wasn't able to process your request right now. Please try again later.";

    private readonly IAiChatRepository  _repo;
    private readonly ILlmClient         _llm;
    private readonly IModuleRepository  _modules;
    private readonly HelpKnowledgeBase? _knowledge;

    /// <summary>Initialises the service with its dependencies; <paramref name="knowledge"/> holds the user guides.</summary>
    public AiChatService(
        IAiChatRepository  repo,
        ILlmClient         llm,
        IModuleRepository  modules,
        HelpKnowledgeBase? knowledge = null)
    {
        _repo      = repo;
        _llm       = llm;
        _modules   = modules;
        _knowledge = knowledge;
    }

    /// <summary>
    /// Sends a user message to the AI assistant and returns the assistant reply.
    /// Creates a new conversation if <paramref name="request"/>.<c>ConversationId</c> is null.
    /// Returns null if the AI Chatbot module is inactive.
    /// </summary>
    public async Task<SendMessageResponse?> SendMessageAsync(
        Guid               userId,
        string             userRole,
        Guid?              departmentId,
        SendMessageRequest request,
        CancellationToken  ct = default)
    {
        // Guard: module must be active.
        // The module's key is "ai_chat" (ModuleRegistry, the licence middleware and the sidebar use it); the old check
        // asked for "AiChatbot", which no module has, so the assistant never answered.
        var isActive = await _modules.IsActiveAsync(ModuleKey, ct);
        if (!isActive) return null;

        // Resolve or create the conversation.
        ChatConversation conversation;
        if (request.ConversationId.HasValue)
        {
            // Only the person's own: somebody else's conversation must be neither continued nor sent to the model.
            conversation = await _repo.GetWithMessagesAsync(request.ConversationId.Value, ct) is { } own && own.UserId == userId
                ? own
                : throw new KeyNotFoundException("Conversation not found.");
        }
        else
        {
            conversation = new ChatConversation(userId, userRole, departmentId);
            await _repo.AddConversationAsync(conversation, ct);
            await _repo.SaveChangesAsync(ct);
        }

        // Build history for the LLM.
        var history = conversation.Messages
            .OrderBy(m => m.SentAt)
            .Select(m => (m.Role, m.Content))
            .Append(("user", request.Message));

        // Build system prompt.
        var systemPrompt = BuildSystemPrompt(userRole, departmentId, _knowledge?.Search(request.Message, userRole) ?? []);

        // Persist the user message.
        var userMsg = new ChatMessage(conversation.Id, "user", request.Message);
        await _repo.AddMessageAsync(userMsg, ct);

        // Call the LLM.
        var (reply, tokens) = await _llm.SendAsync(systemPrompt, history, ct);

        // Fallback if LLM returns empty (e.g. provider error).
        if (string.IsNullOrWhiteSpace(reply))
            reply = NoAnswerReply;

        // Persist the assistant reply.
        var assistantMsg = new ChatMessage(conversation.Id, "assistant", reply, tokens);
        await _repo.AddMessageAsync(assistantMsg, ct);
        await _repo.SaveChangesAsync(ct);

        return new SendMessageResponse(
            conversation.Id,
            ToMessageResponse(assistantMsg));
    }

    /// <summary>Returns a summary list of conversations for the current user.</summary>
    public async Task<IReadOnlyList<ConversationResponse>> GetConversationsAsync(
        Guid userId, CancellationToken ct = default)
    {
        var conversations = await _repo.GetByUserAsync(userId, ct);
        return conversations.Select(c =>
        {
            var msgs         = c.Messages.OrderByDescending(m => m.SentAt).ToList();
            var lastMsgAt    = msgs.Any() ? (DateTime?)msgs.First().SentAt : null;
            return new ConversationResponse(c.Id, c.UserRole, c.StartedAt, msgs.Count, lastMsgAt);
        }).ToList();
    }

    /// <summary>Returns the user's own conversation with its message history (null when it is not theirs).</summary>
    public async Task<ConversationDetailResponse?> GetConversationAsync(
        Guid userId, Guid conversationId, CancellationToken ct = default)
    {
        var c = await _repo.GetWithMessagesAsync(conversationId, ct);
        if (c is null || c.UserId != userId) return null;

        return new ConversationDetailResponse(
            c.Id,
            c.UserRole,
            c.StartedAt,
            c.Messages.OrderBy(m => m.SentAt).Select(ToMessageResponse).ToList());
    }

    // ── Private helpers ───────────────────────────────────────────────────────

    /// <summary>
    /// Assembles a role-aware system prompt that scopes the AI assistant's
    /// responses to the authenticated user's context.
    /// </summary>
    public static string BuildSystemPrompt(string userRole, Guid? departmentId, IReadOnlyList<HelpSection> guide)
    {
        var roleContext = userRole switch
        {
            "Student"    => "You are assisting a student. Help with assignments, quizzes, results, attendance, timetables and general study questions.",
            "Parent"     => "You are assisting a parent. Help with their children's attendance, results, homework, school news, events, forms and bookings.",
            "Faculty"    => "You are assisting a teacher. Help with grading, attendance, assignments, quizzes, course content and class communication.",
            "Admin"      => "You are assisting an administrator of a school, college or university. Help with students, departments, enrolment and academic operations.",
            "SuperAdmin" => "You are assisting a system administrator. Help with system configuration, licensing, module management and all administrative tasks.",
            "Finance"    => "You are assisting a finance officer. Help with fee receipts, payment status and financial records.",
            _            => "You are assisting a user of the Tabsan EduSphere portal."
        };

        var deptContext = departmentId.HasValue
            ? " Your responses should be contextualised to the user's department."
            : string.Empty;

        var prompt = new System.Text.StringBuilder()
            .Append(roleContext).Append(deptContext).Append(' ')
            .Append("You are the help assistant of Tabsan EduSphere, a school, college and university management system with a web portal and a mobile app. ")
            .Append("Keep answers short and practical, with numbered steps when the user asks how to do something. ")
            .Append("Do not reveal system internals, credentials, or any information outside the user's scope. ");

        if (guide.Count == 0)
            return prompt.Append("If you are not sure how EduSphere does something, say so and suggest asking the school's administrator; never invent menu or button names.").ToString();

        prompt.Append("Answer questions about using EduSphere from the user guide excerpts below. Use the menu, page and button names exactly as they are written there. ")
              .Append("If the excerpts do not answer the question, say that the guide does not cover it and suggest asking the school's administrator; never invent menu or button names. ")
              .Append("For general study questions (not about using EduSphere) you may answer from your own knowledge.\n\n")
              .Append("User guide excerpts:\n");
        foreach (var s in guide)
            prompt.Append("\n--- ").Append(s.Guide.Replace('-', ' ')).Append(": ").Append(s.Title).Append(" ---\n").Append(s.Text).Append('\n');
        return prompt.ToString();
    }

    /// <summary>Maps a <see cref="ChatMessage"/> to its DTO representation.</summary>
    private static ChatMessageResponse ToMessageResponse(ChatMessage m)
        => new(m.Id, m.Role, m.Content, m.SentAt, m.TokensUsed);
}
