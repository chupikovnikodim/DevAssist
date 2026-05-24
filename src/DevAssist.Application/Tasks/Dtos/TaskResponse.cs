using TaskStatus = DevAssist.Domain.Tasks.TaskStatus;

namespace DevAssist.Application.Tasks.Dtos;

public sealed record TaskResponse(
    Guid Id,
    string Title,
    string? Description,
    string? CodeContext,
    TaskStatus Status,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    DateTime? DecomposedAt,
    IReadOnlyList<SubtaskResponse> Subtasks);
