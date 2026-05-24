using DevAssist.Domain.Ai;

namespace DevAssist.Application.Tests.Fakes;

public sealed class FakeAiAssistant : IAiAssistant
{
    public DecompositionResult? Next { get; set; }
    public int CallCount { get; private set; }
    public string? LastTitle { get; private set; }

    public Task<DecompositionResult> DecomposeAsync(
        string taskTitle, string? taskDescription, string? codeContext, CancellationToken ct)
    {
        CallCount++;
        LastTitle = taskTitle;
        return Task.FromResult(Next ?? new DecompositionResult(
            new[]
            {
                new SubtaskDraft("Default subtask 1", 1),
                new SubtaskDraft("Default subtask 2", 2)
            },
            "fake reasoning"));
    }
}
