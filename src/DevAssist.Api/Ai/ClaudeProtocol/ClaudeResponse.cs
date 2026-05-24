using System.Text.Json;
using System.Text.Json.Serialization;

namespace DevAssist.Api.Ai.ClaudeProtocol;

public sealed class ClaudeResponse
{
    [JsonPropertyName("id")] public string Id { get; set; } = string.Empty;
    [JsonPropertyName("type")] public string Type { get; set; } = string.Empty;
    [JsonPropertyName("role")] public string Role { get; set; } = string.Empty;
    [JsonPropertyName("content")] public List<ContentBlock> Content { get; set; } = new();
    [JsonPropertyName("stop_reason")] public string? StopReason { get; set; }
    [JsonPropertyName("model")] public string Model { get; set; } = string.Empty;
}

public sealed class ContentBlock
{
    [JsonPropertyName("type")] public string Type { get; set; } = string.Empty;
    [JsonPropertyName("text")] public string? Text { get; set; }
    [JsonPropertyName("id")] public string? Id { get; set; }
    [JsonPropertyName("name")] public string? Name { get; set; }
    [JsonPropertyName("input")] public JsonElement? Input { get; set; }
}
