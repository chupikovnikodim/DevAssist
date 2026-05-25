using System.Net.Http.Json;
using System.Text.Json;
using DevAssist.Api.Ai.GeminiProtocol;
using DevAssist.Domain.Ai;
using Microsoft.Extensions.Options;

namespace DevAssist.Api.Ai;

public sealed class GeminiAiAssistant : IAiAssistant
{
    private readonly HttpClient _http;
    private readonly GeminiOptions _options;
    private readonly ILogger<GeminiAiAssistant> _logger;

    private const string SystemPrompt =
        "You are a senior software engineer helping a developer break down a development task into 5-7 actionable subtasks. " +
        "Each subtask must be concrete, implementable in 30 minutes to 2 hours, use imperative form, and be ordered by dependency. " +
        "Return ONLY a JSON object matching the provided schema. Do not add prose, markdown, or code fences.";

    public GeminiAiAssistant(HttpClient http, IOptions<GeminiOptions> options, ILogger<GeminiAiAssistant> logger)
    {
        _http = http;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<DecompositionResult> DecomposeAsync(
        string taskTitle, string? taskDescription, string? codeContext, CancellationToken ct)
    {
        var userText = BuildUserMessage(taskTitle, taskDescription, codeContext);

        var request = new GeminiRequest
        {
            Contents = new List<Content>
            {
                new() { Role = "user", Parts = new List<Part> { new() { Text = userText } } }
            },
            SystemInstruction = new Content
            {
                Parts = new List<Part> { new() { Text = SystemPrompt } }
            },
            GenerationConfig = new GenerationConfig
            {
                ResponseMimeType = "application/json",
                ResponseSchema = BuildResponseSchema(),
                MaxOutputTokens = _options.MaxOutputTokens,
                Temperature = _options.Temperature
            }
        };

        var path = $"/v1beta/models/{_options.Model}:generateContent";
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, path)
        {
            Content = JsonContent.Create(request)
        };
        httpRequest.Headers.Add("x-goog-api-key", _options.ApiKey);

        using var response = await _http.SendAsync(httpRequest, ct);

        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(ct);
            _logger.LogWarning("Gemini returned {Status}: {Body}", (int)response.StatusCode, body);
            response.EnsureSuccessStatusCode();
        }

        var geminiResponse = await response.Content.ReadFromJsonAsync<GeminiResponse>(ct)
            ?? throw new InvalidOperationException("Empty response body from Gemini.");

        var candidate = geminiResponse.Candidates.FirstOrDefault()
            ?? throw new InvalidOperationException("Gemini returned no candidates.");

        var jsonText = candidate.Content?.Parts.FirstOrDefault()?.Text
            ?? throw new InvalidOperationException(
                $"Gemini candidate has no text content. Finish reason: {candidate.FinishReason}");

        return ParseDecomposition(jsonText);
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

    // Gemini's responseSchema uses an OpenAPI 3.0 subset with uppercase type names.
    private static object BuildResponseSchema() => new
    {
        type = "OBJECT",
        properties = new
        {
            reasoning = new { type = "STRING" },
            subtasks = new
            {
                type = "ARRAY",
                items = new
                {
                    type = "OBJECT",
                    properties = new
                    {
                        order = new { type = "INTEGER", minimum = 1 },
                        title = new { type = "STRING", maxLength = 120 }
                    },
                    required = new[] { "order", "title" },
                    propertyOrdering = new[] { "order", "title" }
                }
            }
        },
        required = new[] { "reasoning", "subtasks" },
        propertyOrdering = new[] { "reasoning", "subtasks" }
    };

    private static DecompositionResult ParseDecomposition(string jsonText)
    {
        using var doc = JsonDocument.Parse(jsonText);
        var root = doc.RootElement;

        var reasoning = root.GetProperty("reasoning").GetString() ?? string.Empty;
        var subtasks = new List<SubtaskDraft>();
        foreach (var item in root.GetProperty("subtasks").EnumerateArray())
        {
            var title = item.GetProperty("title").GetString() ?? string.Empty;
            var order = item.GetProperty("order").GetInt32();
            subtasks.Add(new SubtaskDraft(title, order));
        }
        return new DecompositionResult(subtasks, reasoning);
    }
}
