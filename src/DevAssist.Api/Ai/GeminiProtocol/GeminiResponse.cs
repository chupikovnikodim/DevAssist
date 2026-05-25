using System.Text.Json.Serialization;

namespace DevAssist.Api.Ai.GeminiProtocol;

public sealed class GeminiResponse
{
    [JsonPropertyName("candidates")] public List<Candidate> Candidates { get; set; } = new();
}

public sealed class Candidate
{
    [JsonPropertyName("content")] public Content? Content { get; set; }
    [JsonPropertyName("finishReason")] public string? FinishReason { get; set; }
}
