using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tabsan.EduSphere.Application.AiChat;
using Tabsan.EduSphere.Application.AiTools;
using Tabsan.EduSphere.Application.DTOs.AiChat;
using Tabsan.EduSphere.Application.Interfaces;
using Tabsan.EduSphere.Domain.AiChat;

namespace Tabsan.EduSphere.API.Controllers;

/// <summary>
/// Provides AI chat assistant endpoints for all authenticated users.
/// Access is blocked automatically when the AI Chatbot module is inactive.
/// </summary>
[ApiController]
[Route("api/ai")]
[Route("api/v1/ai")]
[Authorize]
public sealed class AiChatController : ControllerBase
{
    private readonly IAiChatService _chatService;
    private readonly AiGovernanceService _governance;
    private readonly IAccessScopeResolver _scope;

    /// <summary>Initialises the controller with the AI chat service and the rules on where students may use it.</summary>
    public AiChatController(IAiChatService chatService, AiGovernanceService governance, IAccessScopeResolver scope)
    {
        _chatService = chatService;
        _governance = governance;
        _scope = scope;
    }

    /// <summary>
    /// Sends a message to the AI assistant; creates a new conversation if none is specified.
    /// Returns 503 when the AI module is inactive, and 403 with the reason where a teacher has turned the assistant off
    /// for students (Plan M19.8). Every question is logged, without its words.
    /// </summary>
    [HttpPost("message")]
    public async Task<IActionResult> SendMessage(
        [FromBody] SendMessageRequest request,
        CancellationToken ct)
    {
        var userId       = GetCurrentUserId();
        var userRole     = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
        var departmentId = GetDepartmentId();

        var actor = await _governance.ActorOfAsync(User, _scope, ct);
        var decision = await _governance.DecideAsync(actor, request.PlaceKind, request.PlaceId, DateTime.UtcNow, ct);
        if (!decision.Allowed)
        {
            await _governance.RecordAsync(actor, AiFeature.Assistant, AiOutcome.Refused, decision.Place, 0, DateTime.UtcNow, ct);
            return StatusCode(403, new { message = decision.Message });
        }

        SendMessageResponse? result;
        try { result = await _chatService.SendMessageAsync(userId, userRole, departmentId, request, ct); }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        if (result is null)
            return StatusCode(503, "The AI Chatbot module is currently inactive.");

        var answered = result.AssistantMessage.Content != AiChatService.NoAnswerReply;
        await _governance.RecordAsync(actor, AiFeature.Assistant, answered ? AiOutcome.Answered : AiOutcome.Failed, decision.Place,
            result.AssistantMessage.TokensUsed, DateTime.UtcNow, ct);
        return Ok(result);
    }

    /// <summary>Returns a list of past conversations for the current user.</summary>
    [HttpGet("conversations")]
    public async Task<IActionResult> GetConversations(CancellationToken ct)
        => Ok(await _chatService.GetConversationsAsync(GetCurrentUserId(), ct));

    /// <summary>Returns the full message history of a specific conversation.</summary>
    [HttpGet("conversations/{conversationId:guid}")]
    public async Task<IActionResult> GetConversation(Guid conversationId, CancellationToken ct)
    {
        var result = await _chatService.GetConversationAsync(GetCurrentUserId(), conversationId, ct);
        return result is null ? NotFound() : Ok(result);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    /// <summary>Extracts the authenticated user ID from the NameIdentifier JWT claim.</summary>
    private Guid GetCurrentUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out var id) ? id : Guid.Empty;
    }

    /// <summary>Extracts the optional department ID from the "departmentId" JWT claim.</summary>
    private Guid? GetDepartmentId()
    {
        var value = User.FindFirstValue("departmentId");
        return Guid.TryParse(value, out var id) ? id : null;
    }
}
