using DevAssist.Application.Exceptions;
using DevAssist.Application.Tasks.Dtos;
using DevAssist.Application.Time;
using DevAssist.Domain.Ai;
using DevAssist.Domain.Tasks;

namespace DevAssist.Application.Tasks;

public sealed class TaskDecompositionService
{
    private readonly ITaskRepository _repo;
    private readonly IAiAssistant _ai;
    private readonly IClock _clock;

    public TaskDecompositionService(ITaskRepository repo, IAiAssistant ai, IClock clock)
    {
        _repo = repo;
        _ai = ai;
        _clock = clock;
    }

    public async Task<TaskResponse> DecomposeAsync(Guid taskId, CancellationToken ct)
    {
        var task = await _repo.GetByIdAsync(taskId, ct)
            ?? throw new NotFoundException("Task", taskId);

        var result = await _ai.DecomposeAsync(task.Title, task.Description, task.CodeContext, ct);

        // ApplyDecomposition throws InvalidOperationException if already decomposed —
        // the controller maps that to 409.
        task.ApplyDecomposition(result.Subtasks, _clock.UtcNow);

        await _repo.UpdateAsync(task, ct);
        return task.ToResponse();
    }
}
