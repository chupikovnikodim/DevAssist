namespace DevAssist.Api.Ai;

public sealed class GeminiOptions
{
    public const string SectionName = "Gemini";

    public string ApiKey { get; set; } = string.Empty;
    public string Model { get; set; } = "gemini-2.5-flash";
    public int MaxOutputTokens { get; set; } = 1024;
    public string ApiBaseUrl { get; set; } = "https://generativelanguage.googleapis.com";
    public double Temperature { get; set; } = 0.4;
}
