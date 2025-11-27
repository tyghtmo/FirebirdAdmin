using FirebirdAdmin.Domain.Monitoring;
using FirebirdAdmin.Persistence;
using Gridify;
using Gridify.EntityFramework;
using Microsoft.EntityFrameworkCore;

namespace FirebirdAdmin.Services.Repositories;

public class MonitoringRepository(FirebirdAdminDbContext dbContext) : IMonitoringRepository
{
    private readonly FirebirdAdminDbContext _dbContext = dbContext;

    public async Task<Paging<FBMonitoringRun>> GetMonitoringRunsByDatabaseAsync(
        Guid databaseId,
        IGridifyQuery gridifyQuery,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.FBMonitoringRuns
            .Include(r => r.Database)
            .Where(r => r.DatabaseId == databaseId)
            .AsNoTracking();

        return await query.GridifyAsync(gridifyQuery, cancellationToken);
    }

    public async Task<FBMonitoringRun?> GetMonitoringRunByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.FBMonitoringRuns
            .Include(r => r.Database)
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
    }

    public async Task<Paging<FBAttachments>> GetAttachmentsByMonitoringRunAsync(
        Guid monitoringRunId,
        Guid databaseId,
        IGridifyQuery gridifyQuery,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.FBAttachments
            .Include(a => a.Transactions)
            .Where(a => a.MonitoringRunId == monitoringRunId && a.DatabaseId == databaseId)
            .AsNoTracking();

        return await query.GridifyAsync(gridifyQuery, cancellationToken);
    }

    public async Task<Paging<FBTransactions>> GetTransactionsByMonitoringRunAsync(
        Guid monitoringRunId,
        Guid databaseId,
        IGridifyQuery gridifyQuery,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.FBTransactions
            .Where(t => t.MonitoringRunId == monitoringRunId && t.DatabaseId == databaseId)
            .AsNoTracking();

        return await query.GridifyAsync(gridifyQuery, cancellationToken);
    }
}
