using System.Text.Json.Serialization;

namespace DevAssist.Api.Ai.GeminiProtocol;

public sealed class GeminiRequest
{
    [JsonPropertyName("contents")] public List<Content> Contents { get; set; } = new();
    [JsonPropertyName("systemInstruction")] public Content? SystemInstruction { get; set; }
    [JsonPropertyName("generationConfig")] public GenerationConfig? GenerationConfig { get; set; }
}

public sealed class Content
{
    [JsonPropertyName("role")] public string? Role { get; set; }
    [JsonPropertyName("parts")] public List<Part> Parts { get; set; } = new();
}

public sealed class Part
{
    [JsonPropertyName("text")] public string Text { get; set; } = string.Empty;
}

public sealed class GenerationConfig
{
    [JsonPropertyName("responseMimeType")] public string? ResponseMimeType { get; set; }
    [JsonPropertyName("responseSchema")] public object? ResponseSchema { get; set; }
    [JsonPropertyName("maxOutputTokens")] public int? MaxOutputTokens { get; set; }
    [JsonPropertyName("temperature")] public double? Temperature { get; set; }
}
