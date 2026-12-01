using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Tabsan.EduSphere.Application.Interfaces;

namespace Tabsan.EduSphere.Infrastructure.AiChat;

/// <summary>
/// Anthropic's Claude through the Messages API (<c>POST v1/messages</c>). Chosen with <c>AiChat:Provider = Anthropic</c>;
/// the key is <c>AiChat:ApiKey</c> and the model <c>AiChat:Model</c> (default <see cref="DefaultModel"/>).
/// </summary>
public sealed class AnthropicLlmClient : ILlmClient
{
    public const string DefaultModel = "claude-opus-5-5";
    public const string ApiVersion = "2023-06-01";

    private readonly HttpClient _http;
    private readonly string _model;
    private readonly int _maxTokens;
    private readonly ILogger<AnthropicLlmClient> _logger;

    public AnthropicLlmClient(HttpClient http, IConfiguration config, ILogger<AnthropicLlmClient> logger)
    {
        _http = http;
        _model = string.IsNullOrWhiteSpace(config["AiChat:Model"]) ? DefaultModel : config["AiChat:Model"]!;
        _maxTokens = int.TryParse(config["AiChat:MaxTokens"], out var max) && max > 0 ? max : 4096;
        _logger = logger;
    }

    public async Task<(string Reply, int TokensUsed)> SendAsync(string systemPrompt, IEnumerable<(string Role, string Content)> messages, CancellationToken ct = default)
    {
        // The Messages API takes turns that alternate, starting with the user: neighbours of the same role are joined.
        var turns = new List<(string Role, string Content)>();
        foreach (var (role, content) in messages)
        {
            var r = string.Equals(role, "assistant", StringComparison.OrdinalIgnoreCase) ? "assistant" : "user";
            if (turns.Count > 0 && turns[^1].Role == r) turns[^1] = (r, turns[^1].Content + "\n\n" + content);
            else turns.Add((r, content));
        }
        if (turns.Count == 0 || turns[0].Role != "user") turns.Insert(0, ("user", "(start)"));

        var payload = new
        {
            model = _model,
            max_tokens = _maxTokens,
            system = systemPrompt,
            messages = turns.Select(t => new { role = t.Role, content = t.Content })
        };
        try
        {
            using var response = await _http.PostAsJsonAsync("v1/messages", payload, ct);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Claude request failed with {Status} for model {Model}: {Body}", (int)response.StatusCode, _model,
                    await response.Content.ReadAsStringAsync(ct));
                return (string.Empty, 0);
            }
            var result = await response.Content.ReadFromJsonAsync<MessageResponse>(cancellationToken: ct);
            var text = string.Concat(result?.Content?.Where(c => c.Type == "text").Select(c => c.Text) ?? []);
            return (text, (result?.Usage?.InputTokens ?? 0) + (result?.Usage?.OutputTokens ?? 0));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Claude request failed for model {Model}", _model);
            return (string.Empty, 0);
        }
    }

    private sealed class MessageResponse
    {
        [JsonPropertyName("content")] public List<Block>? Content { get; set; }
        [JsonPropertyName("usage")] public TokenUsage? Usage { get; set; }
    }

    private sealed class Block
    {
        [JsonPropertyName("type")] public string? Type { get; set; }
        [JsonPropertyName("text")] public string? Text { get; set; }
    }

    private sealed class TokenUsage
    {
        [JsonPropertyName("input_tokens")] public int InputTokens { get; set; }
        [JsonPropertyName("output_tokens")] public int OutputTokens { get; set; }
    }
}
