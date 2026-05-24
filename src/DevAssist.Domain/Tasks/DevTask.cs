using DevAssist.Domain.Ai;

namespace DevAssist.Domain.Tasks;

public sealed class DevTask
{
    private readonly List<Subtask> _subtasks = new();

    public Guid Id { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public string? CodeContext { get; private set; }
    public TaskStatus Status { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public DateTime? DecomposedAt { get; private set; }
    public IReadOnlyCollection<Subtask> Subtasks => _subtasks.AsReadOnly();

    private DevTask() { }  // EF Core

    public static DevTask Create(string title, string? description, string? codeContext, DateTime now)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("Task title is required.", nameof(title));
        if (title.Length > 200)
            throw new ArgumentException("Task title must be 200 chars or fewer.", nameof(title));
        if (description is not null && description.Length > 2000)
            throw new ArgumentException("Description must be 2000 chars or fewer.", nameof(description));
        if (codeContext is not null && codeContext.Length > 10000)
            throw new ArgumentException("Code context must be 10000 chars or fewer.", nameof(codeContext));

        return new DevTask
        {
            Id = Guid.NewGuid(),
            Title = title.Trim(),
            Description = description?.Trim(),
            CodeContext = codeContext,
            Status = TaskStatus.Draft,
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    public void ApplyDecomposition(IEnumerable<SubtaskDraft> drafts, DateTime now)
    {
        if (Status != TaskStatus.Draft)
            throw new InvalidOperationException(
                $"Task is already decomposed (status={Status}). Re-decomposition is not supported in MVP.");

        var ordered = drafts.OrderBy(d => d.Order).ToList();
        if (ordered.Count == 0)
            throw new ArgumentException("Decomposition must contain at least one subtask.", nameof(drafts));

        foreach (var draft in ordered)
        {
            _subtasks.Add(new Subtask(Id, draft.Title, draft.Order, now));
        }

        Status = TaskStatus.Decomposed;
        DecomposedAt = now;
        UpdatedAt = now;
    }

    public void StartWork(DateTime now)
    {
        if (Status != TaskStatus.Decomposed)
            throw new InvalidOperationException(
                $"Cannot start work — task is in status {Status}, expected Decomposed.");
        Status = TaskStatus.InProgress;
        UpdatedAt = now;
    }

    public void MarkSubtaskDone(Guid subtaskId, DateTime now)
    {
        var subtask = _subtasks.SingleOrDefault(s => s.Id == subtaskId)
            ?? throw new InvalidOperationException($"Subtask {subtaskId} not found on task {Id}.");

        subtask.MarkDone();

        if (Status == TaskStatus.Decomposed)
            Status = TaskStatus.InProgress;

        if (_subtasks.All(s => s.Status == SubtaskStatus.Done))
            Status = TaskStatus.Completed;

        UpdatedAt = now;
    }

    public void MarkSubtaskPending(Guid subtaskId, DateTime now)
    {
        var subtask = _subtasks.SingleOrDefault(s => s.Id == subtaskId)
            ?? throw new InvalidOperationException($"Subtask {subtaskId} not found on task {Id}.");

        subtask.MarkPending();

        if (Status == TaskStatus.Completed)
            Status = TaskStatus.InProgress;

        UpdatedAt = now;
    }

    public void Rename(string title, DateTime now)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("Task title is required.", nameof(title));
        if (title.Length > 200)
            throw new ArgumentException("Task title must be 200 chars or fewer.", nameof(title));

        Title = title.Trim();
        UpdatedAt = now;
    }

    public void UpdateDescription(string? description, DateTime now)
    {
        if (description is not null && description.Length > 2000)
            throw new ArgumentException("Description must be 2000 chars or fewer.", nameof(description));
        Description = description?.Trim();
        UpdatedAt = now;
    }

    public void UpdateCodeContext(string? codeContext, DateTime now)
    {
        if (codeContext is not null && codeContext.Length > 10000)
            throw new ArgumentException("Code context must be 10000 chars or fewer.", nameof(codeContext));
        CodeContext = codeContext;
        UpdatedAt = now;
    }
}
