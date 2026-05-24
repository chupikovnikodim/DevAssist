namespace DevAssist.Domain.Ai;

public interface IAiAssistant
{
    Task<DecompositionResult> DecomposeAsync(
        string taskTitle,
        string? taskDescription,
        string? codeContext,
        CancellationToken cancellationToken);
}
