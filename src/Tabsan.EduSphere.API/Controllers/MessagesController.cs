using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tabsan.EduSphere.Application.Messaging;

namespace Tabsan.EduSphere.API.Controllers;

/// <summary>
/// Messages between teachers, students, parents and the school office (/api/v1/messages). Everyone signed in has an inbox;
/// who they may write to follows their role (contacts). Conversations are visible only to the people in them.
/// </summary>
[ApiController]
[Route("api/v1/messages")]
[Authorize]
public sealed class MessagesController : ControllerBase
{
    private readonly MessagingService _messages;
    private readonly MessageSafeguardingService _safeguarding;

    public MessagesController(MessagingService messages, MessageSafeguardingService safeguarding)
    {
        _messages = messages;
        _safeguarding = safeguarding;
    }

    /// <summary>The people the user may write to (?search= narrows by name, username, course or child).</summary>
    [HttpGet("contacts")]
    public async Task<IActionResult> Contacts([FromQuery] string? search, CancellationToken ct)
        => Ok(await _messages.ContactsAsync(UserId(), Role(), search, ct));

    /// <summary>The inbox, newest first (?archived=true for archived conversations; ?page= for older ones, 50 a page).</summary>
    [HttpGet("conversations")]
    public async Task<IActionResult> Inbox([FromQuery] bool archived, [FromQuery] int page, CancellationToken ct)
        => Ok(await _messages.InboxAsync(UserId(), archived, page, ct));

    /// <summary>How many conversations have messages the user has not read.</summary>
    [HttpGet("unread")]
    public async Task<IActionResult> Unread(CancellationToken ct) => Ok(await _messages.UnreadAsync(UserId(), ct));

    /// <summary>A conversation with its latest messages (marks it read).</summary>
    [HttpGet("conversations/{id:guid}")]
    public async Task<IActionResult> Open(Guid id, CancellationToken ct) => Answer(await _messages.OpenAsync(UserId(), id, DateTime.UtcNow, ct));

    /// <summary>A new message: each student or parent gets their own conversation; staff recipients share one.</summary>
    [HttpPost("conversations")]
    public async Task<IActionResult> Start([FromBody] StartConversationRequest request, CancellationToken ct)
        => Answer(await _messages.StartAsync(UserId(), Role(), request, DateTime.UtcNow, ct));

    [HttpPost("conversations/{id:guid}/messages")]
    public async Task<IActionResult> Reply(Guid id, [FromBody] ReplyRequest request, CancellationToken ct)
        => Answer(await _messages.ReplyAsync(UserId(), id, request.Body, DateTime.UtcNow, ct));

    [HttpPost("conversations/{id:guid}/archive")]
    public async Task<IActionResult> Archive(Guid id, CancellationToken ct) => Answer(await _messages.ArchiveAsync(UserId(), id, true, DateTime.UtcNow, ct));

    [HttpPost("conversations/{id:guid}/unarchive")]
    public async Task<IActionResult> Unarchive(Guid id, CancellationToken ct) => Answer(await _messages.ArchiveAsync(UserId(), id, false, DateTime.UtcNow, ct));

    /// <summary>Reports a message to the school (anyone in the conversation, about someone else's message).</summary>
    [HttpPost("conversations/{id:guid}/messages/{messageId:guid}/report")]
    public async Task<IActionResult> Report(Guid id, Guid messageId, [FromBody] ReportMessageRequest request, CancellationToken ct)
        => Answer(await _safeguarding.ReportAsync(UserId(), id, messageId, request, DateTime.UtcNow, ct));

    private IActionResult Answer<T>(MessagingResult<T> result)
        => result.Ok ? Ok(result.Value) : StatusCode(result.Status, new { message = result.Error });

    // ── Templates and groups (staff; Plan M19.11) ──

    [HttpGet("tools")]
    public async Task<IActionResult> Tools([FromServices] MessageToolsService tools, CancellationToken ct) => Answer(await tools.GetAsync(UserId(), Role(), ct));

    /// <summary>The courses and classes a group can follow.</summary>
    [HttpGet("groups/options")]
    public async Task<IActionResult> GroupOptions([FromServices] MessageToolsService tools, CancellationToken ct) => Answer(await tools.OptionsAsync(UserId(), Role(), ct));

    [HttpPost("templates")]
    public async Task<IActionResult> AddTemplate([FromServices] MessageToolsService tools, [FromBody] SaveMessageTemplateRequest request, CancellationToken ct)
        => Answer(await tools.SaveTemplateAsync(UserId(), Role(), null, request, ct));

    [HttpPut("templates/{id:guid}")]
    public async Task<IActionResult> SaveTemplate([FromServices] MessageToolsService tools, Guid id, [FromBody] SaveMessageTemplateRequest request, CancellationToken ct)
        => Answer(await tools.SaveTemplateAsync(UserId(), Role(), id, request, ct));

    [HttpDelete("templates/{id:guid}")]
    public async Task<IActionResult> DeleteTemplate([FromServices] MessageToolsService tools, Guid id, CancellationToken ct) => Answer(await tools.DeleteTemplateAsync(UserId(), Role(), id, ct));

    [HttpPost("groups")]
    public async Task<IActionResult> AddGroup([FromServices] MessageToolsService tools, [FromBody] SaveMessageGroupRequest request, CancellationToken ct)
        => Answer(await tools.SaveGroupAsync(UserId(), Role(), null, request, ct));

    [HttpPut("groups/{id:guid}")]
    public async Task<IActionResult> SaveGroup([FromServices] MessageToolsService tools, Guid id, [FromBody] SaveMessageGroupRequest request, CancellationToken ct)
        => Answer(await tools.SaveGroupAsync(UserId(), Role(), id, request, ct));

    [HttpDelete("groups/{id:guid}")]
    public async Task<IActionResult> DeleteGroup([FromServices] MessageToolsService tools, Guid id, CancellationToken ct) => Answer(await tools.DeleteGroupAsync(UserId(), Role(), id, ct));

    private Guid UserId()
        => Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var id) ? id : Guid.Empty;

    private string Role() => User.FindFirstValue(ClaimTypes.Role) ?? User.FindFirstValue("role") ?? string.Empty;
}
