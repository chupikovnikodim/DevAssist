using DevAssist.Application.Tasks.Dtos;
using DevAssist.Domain.Tasks;

namespace DevAssist.Application.Tasks;

public static class TaskMappingExtensions
{
    public static TaskResponse ToResponse(this DevTask task) => new(
        task.Id,
        task.Title,
        task.Description,
        task.CodeContext,
        task.Status,
        task.CreatedAt,
        task.UpdatedAt,
        task.DecomposedAt,
        task.Subtasks
            .OrderBy(s => s.Order)
            .Select(s => new SubtaskResponse(s.Id, s.Title, s.Order, s.Status))
            .ToList());
}
