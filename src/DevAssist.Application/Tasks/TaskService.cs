using DevAssist.Application.Exceptions;
using DevAssist.Application.Tasks.Dtos;
using DevAssist.Application.Time;
using DevAssist.Domain.Tasks;
using TaskStatus = DevAssist.Domain.Tasks.TaskStatus;

namespace DevAssist.Application.Tasks;

public sealed class TaskService
{
    private readonly ITaskRepository _repo;
    private readonly IClock _clock;

    public TaskService(ITaskRepository repo, IClock clock)
    {
        _repo = repo;
        _clock = clock;
    }

    public async Task<TaskResponse> CreateAsync(CreateTaskRequest request, CancellationToken ct)
    {
        var task = DevTask.Create(request.Title, request.Description, request.CodeContext, _clock.UtcNow);
        await _repo.AddAsync(task, ct);
        return task.ToResponse();
    }

    public async Task<IReadOnlyList<TaskResponse>> ListAsync(CancellationToken ct)
    {
        var tasks = await _repo.ListAsync(ct);
        return tasks.Select(t => t.ToResponse()).ToList();
    }

    public async Task<TaskResponse> GetByIdAsync(Guid id, CancellationToken ct)
    {
        var task = await _repo.GetByIdAsync(id, ct)
            ?? throw new NotFoundException("Task", id);
        return task.ToResponse();
    }

    public async Task<TaskResponse> UpdateAsync(Guid id, UpdateTaskRequest request, CancellationToken ct)
    {
        var task = await _repo.GetByIdAsync(id, ct)
            ?? throw new NotFoundException("Task", id);

        var now = _clock.UtcNow;
        if (request.Title is not null) task.Rename(request.Title, now);
        if (request.Description is not null) task.UpdateDescription(request.Description, now);
        if (request.CodeContext is not null) task.UpdateCodeContext(request.CodeContext, now);

        if (request.Status is TaskStatus.InProgress)
            task.StartWork(now);
        else if (request.Status is { } s && s != task.Status)
            throw new InvalidStateException(
                $"Cannot transition Task from {task.Status} to {s} via PATCH. " +
                "Status changes are restricted to InProgress (manual start) or driven by subtask actions.");

        await _repo.UpdateAsync(task, ct);
        return task.ToResponse();
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct)
    {
        var task = await _repo.GetByIdAsync(id, ct)
            ?? throw new NotFoundException("Task", id);
        await _repo.DeleteAsync(task, ct);
    }

    public async Task<TaskResponse> ToggleSubtaskAsync(
        Guid taskId, Guid subtaskId, SubtaskStatus newStatus, CancellationToken ct)
    {
        var task = await _repo.GetByIdAsync(taskId, ct)
            ?? throw new NotFoundException("Task", taskId);

        if (task.Subtasks.All(s => s.Id != subtaskId))
            throw new NotFoundException("Subtask", subtaskId);

        var now = _clock.UtcNow;
        if (newStatus == SubtaskStatus.Done)
            task.MarkSubtaskDone(subtaskId, now);
        else
            task.MarkSubtaskPending(subtaskId, now);

        await _repo.UpdateAsync(task, ct);
        return task.ToResponse();
    }
}
