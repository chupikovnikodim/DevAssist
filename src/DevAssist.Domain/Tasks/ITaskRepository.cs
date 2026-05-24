namespace DevAssist.Domain.Tasks;

public interface ITaskRepository
{
    System.Threading.Tasks.Task<DevTask?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    System.Threading.Tasks.Task<IReadOnlyList<DevTask>> ListAsync(CancellationToken cancellationToken);
    System.Threading.Tasks.Task AddAsync(DevTask task, CancellationToken cancellationToken);
    System.Threading.Tasks.Task UpdateAsync(DevTask task, CancellationToken cancellationToken);
    System.Threading.Tasks.Task DeleteAsync(DevTask task, CancellationToken cancellationToken);
}
