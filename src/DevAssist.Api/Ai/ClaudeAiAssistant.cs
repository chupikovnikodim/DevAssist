using System.Net.Http.Json;
using System.Text.Json;
using DevAssist.Api.Ai.ClaudeProtocol;
using DevAssist.Domain.Ai;
using Microsoft.Extensions.Options;

namespace DevAssist.Api.Ai;

public sealed class ClaudeAiAssistant : IAiAssistant
{
    private readonly HttpClient _http;
    private readonly ClaudeOptions _options;
    private readonly ILogger<ClaudeAiAssistant> _logger;

    private const string SystemPrompt =
        "You are a senior software engineer helping a developer break down a development task into 3-7 actionable subtasks. " +
        "Each subtask must be concrete, implementable in 30 minutes to 2 hours, use imperative form, and be ordered by dependency. " +
        "Return ONLY the result via the provide_decomposition tool. Do not add prose outside the tool call.";

    public ClaudeAiAssistant(HttpClient http, IOptions<ClaudeOptions> options, ILogger<ClaudeAiAssistant> logger)
    {
        _http = http;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<DecompositionResult> DecomposeAsync(
        string taskTitle, string? taskDescription, string? codeContext, CancellationToken ct)
    {
        var userContent = BuildUserMessage(taskTitle, taskDescription, codeContext);

        var request = new ClaudeRequest
        {
            Model = _options.Model,
            MaxTokens = _options.MaxTokens,
            System = SystemPrompt,
            Messages = new List<Message>
            {
                new() { Role = "user", Content = userContent }
            },
            Tools = new List<ToolDefinition> { BuildDecompositionTool() },
            ToolChoice = new { type = "tool", name = "provide_decomposition" }
        };

        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, "/v1/messages")
        {
            Content = JsonContent.Create(request)
        };
        httpRequest.Headers.Add("x-api-key", _options.ApiKey);
        httpRequest.Headers.Add("anthropic-version", _options.ApiVersion);

        using var response = await _http.SendAsync(httpRequest, ct);

        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(ct);
            _logger.LogWarning("Claude returned {Status}: {Body}", (int)response.StatusCode, body);
            response.EnsureSuccessStatusCode();
        }

        var claudeResponse = await response.Content.ReadFromJsonAsync<ClaudeResponse>(ct)
            ?? throw new InvalidOperationException("Empty response body from Claude.");

        var toolBlock = claudeResponse.Content.FirstOrDefault(c => c.Type == "tool_use")
            ?? throw new InvalidOperationException(
                "Claude did not invoke the provide_decomposition tool. " +
                $"Stop reason: {claudeResponse.StopReason}");

        if (toolBlock.Input is null)
            throw new InvalidOperationException("Tool use block had no input.");

        return ParseDecomposition(toolBlock.Input.Value);
    }

    private static string BuildUserMessage(string title, string? description, string? codeContext)
    {
        var parts = new List<string> { $"Task title: {title}" };
        if (!string.IsNullOrWhiteSpace(description))
            parts.Add($"Description: {description}");
        if (!string.IsNullOrWhiteSpace(codeContext))
            parts.Add($"Code context:\n```\n{codeContext}\n```");
        return string.Join("\n\n", parts);
    }

    private static ToolDefinition BuildDecompositionTool() => new()
    {
        Name = "provide_decomposition",
        Description = "Submit a list of subtasks for the given development task.",
        InputSchema = new
        {
            type = "object",
            properties = new
            {
                subtasks = new
                {
                    type = "array",
                    items = new
                    {
                        type = "object",
                        properties = new
                        {
                            title = new { type = "string", maxLength = 120 },
                            order = new { type = "integer", minimum = 1 }
                        },
                        required = new[] { "title", "order" }
                    }
                },
                reasoning = new { type = "string" }
            },
            required = new[] { "subtasks", "reasoning" }
        }
    };

    private static DecompositionResult ParseDecomposition(JsonElement input)
    {
        var reasoning = input.GetProperty("reasoning").GetString() ?? string.Empty;
        var subtasks = new List<SubtaskDraft>();
        foreach (var item in input.GetProperty("subtasks").EnumerateArray())
        {
            var title = item.GetProperty("title").GetString() ?? string.Empty;
            var order = item.GetProperty("order").GetInt32();
            subtasks.Add(new SubtaskDraft(title, order));
        }
        return new DecompositionResult(subtasks, reasoning);
    }
}
