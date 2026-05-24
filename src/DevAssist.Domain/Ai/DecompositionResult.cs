namespace DevAssist.Domain.Ai;

public sealed record DecompositionResult(IReadOnlyList<SubtaskDraft> Subtasks, string Reasoning);
