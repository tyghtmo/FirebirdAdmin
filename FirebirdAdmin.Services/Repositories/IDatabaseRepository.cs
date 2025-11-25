using FirebirdAdmin.Domain;

namespace FirebirdAdmin.Services.Repositories;

public interface IDatabaseRepository
{
    Task<IEnumerable<FirebirdDatabase>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<FirebirdDatabase?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<FirebirdDatabase> AddAsync(FirebirdDatabase database, CancellationToken cancellationToken = default);
    Task UpdateAsync(FirebirdDatabase database, CancellationToken cancellationToken = default);
    Task DeleteAsync(FirebirdDatabase database, CancellationToken cancellationToken = default);
}
