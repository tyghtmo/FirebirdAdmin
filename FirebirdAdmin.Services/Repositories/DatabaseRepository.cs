using FirebirdAdmin.Domain;
using FirebirdAdmin.Persistence;
using Gridify;
using Gridify.EntityFramework;
using Microsoft.EntityFrameworkCore;

namespace FirebirdAdmin.Services.Repositories;

public class DatabaseRepository(FirebirdAdminDbContext dbContext) : IDatabaseRepository
{
    public async Task<Paging<FirebirdDatabase>> GetAllAsync(GridifyQuery gridifyQuery, CancellationToken cancellationToken = default)
    {
        return await dbContext.FirebirdDatabases
            .GridifyAsync(gridifyQuery, cancellationToken);
    }

    public async Task<FirebirdDatabase?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await dbContext.FirebirdDatabases.FindAsync(id, cancellationToken);
    }

    public async Task<FirebirdDatabase> AddAsync(FirebirdDatabase database, CancellationToken cancellationToken = default)
    {
        dbContext.FirebirdDatabases.Add(database);
        await dbContext.SaveChangesAsync(cancellationToken);
        return database;
    }

    public async Task UpdateAsync(FirebirdDatabase database, CancellationToken cancellationToken = default)
    {
        // Ensure the entity is tracked if it wasn't retrieved from the context in this scope
        // But typically it is. If not, we might need to Attach or Update.
        // Since we are using EF Core, if we modify the entity retrieved from context, SaveChanges is enough.
        // If the entity is detached, we need to update it.
        // For now, assuming the caller modifies the tracked entity or we just call SaveChanges.
        // However, to be safe and explicit:
        dbContext.FirebirdDatabases.Update(database); 
        // But Update marks all properties as modified.
        
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(FirebirdDatabase database, CancellationToken cancellationToken = default)
    {
        dbContext.FirebirdDatabases.Remove(database);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
