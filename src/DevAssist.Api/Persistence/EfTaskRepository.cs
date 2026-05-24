using DevAssist.Domain.Tasks;
using Microsoft.EntityFrameworkCore;

namespace DevAssist.Api.Persistence;

public sealed class EfTaskRepository : ITaskRepository
{
    private readonly DevAssistDbContext _db;

    public EfTaskRepository(DevAssistDbContext db) => _db = db;

    public Task<DevTask?> GetByIdAsync(Guid id, CancellationToken ct) =>
        _db.Tasks
           .Include(t => t.Subtasks)
           .FirstOrDefaultAsync(t => t.Id == id, ct);

    public async Task<IReadOnlyList<DevTask>> ListAsync(CancellationToken ct) =>
        await _db.Tasks
                 .Include(t => t.Subtasks)
                 .AsSplitQuery()
                 .OrderByDescending(t => t.CreatedAt)
                 .ToListAsync(ct);

    public async Task AddAsync(DevTask task, CancellationToken ct)
    {
        _db.Tasks.Add(task);
        await _db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(DevTask task, CancellationToken ct)
    {
        // EF Core tracks the DevTask entity via the change tracker (loaded in same DbContext scope).
        // New Subtask entities added to the _subtasks backing field after the initial load are not
        // automatically tracked with PropertyAccessMode.Field — explicitly mark them as Added.
        foreach (var subtask in task.Subtasks)
        {
            if (_db.Entry(subtask).State == EntityState.Detached)
                _db.Entry(subtask).State = EntityState.Added;
        }
        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(DevTask task, CancellationToken ct)
    {
        _db.Tasks.Remove(task);
        await _db.SaveChangesAsync(ct);
    }
}
