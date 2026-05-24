using System.Text.Json.Serialization;

namespace DevAssist.Api.Ai.ClaudeProtocol;

public sealed class ToolDefinition
{
    [JsonPropertyName("name")] public string Name { get; set; } = string.Empty;
    [JsonPropertyName("description")] public string Description { get; set; } = string.Empty;
    [JsonPropertyName("input_schema")] public object InputSchema { get; set; } = new();
}
