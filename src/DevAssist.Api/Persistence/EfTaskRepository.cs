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
        // No explicit Update(task) call: the entity was loaded by GetByIdAsync within the same
        // scoped DbContext, so EF Core's change tracker has already observed mutations.
        // Calling Update would mark every property Modified and may conflict with tracked state.
        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(DevTask task, CancellationToken ct)
    {
        _db.Tasks.Remove(task);
        await _db.SaveChangesAsync(ct);
    }
}
