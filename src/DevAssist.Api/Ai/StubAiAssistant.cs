using DevAssist.Domain.Ai;

namespace DevAssist.Api.Ai;

public sealed class StubAiAssistant : IAiAssistant
{
    public Task<DecompositionResult> DecomposeAsync(
        string taskTitle, string? taskDescription, string? codeContext, CancellationToken ct)
    {
        var subtasks = new[]
        {
            new SubtaskDraft($"Stub: analyze \"{taskTitle}\"", 1),
            new SubtaskDraft("Stub: implement core logic", 2),
            new SubtaskDraft("Stub: add unit tests", 3),
            new SubtaskDraft("Stub: wire endpoint and smoke test", 4),
            new SubtaskDraft("Stub: update documentation", 5)
        };
        return Task.FromResult(new DecompositionResult(subtasks, "Stub response for test mode."));
    }
}
