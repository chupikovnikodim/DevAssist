namespace DevAssist.Domain.Tasks;

public sealed class Subtask
{
    public Guid Id { get; private set; }
    public Guid TaskId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public int Order { get; private set; }
    public SubtaskStatus Status { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private Subtask() { }  // EF Core needs a parameterless ctor

    internal Subtask(Guid taskId, string title, int order, DateTime now)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("Subtask title is required.", nameof(title));
        if (title.Length > 120)
            throw new ArgumentException("Subtask title must be 120 chars or fewer.", nameof(title));

        Id = Guid.NewGuid();
        TaskId = taskId;
        Title = title.Trim();
        Order = order;
        Status = SubtaskStatus.Pending;
        CreatedAt = now;
    }

    public void MarkDone() => Status = SubtaskStatus.Done;
    public void MarkPending() => Status = SubtaskStatus.Pending;
}
