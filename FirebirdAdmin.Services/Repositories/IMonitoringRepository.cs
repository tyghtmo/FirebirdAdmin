using FirebirdAdmin.Domain.Monitoring;
using Gridify;

namespace FirebirdAdmin.Services.Repositories;

public interface IMonitoringRepository
{
    Task<Paging<FBMonitoringRun>> GetMonitoringRunsByDatabaseAsync(
        Guid databaseId, 
        IGridifyQuery gridifyQuery, 
        CancellationToken cancellationToken = default);
    
    Task<FBMonitoringRun?> GetMonitoringRunByIdAsync(
        Guid id, 
        CancellationToken cancellationToken = default);
    
    Task<Paging<FBAttachments>> GetAttachmentsByMonitoringRunAsync(
        Guid monitoringRunId, 
        Guid databaseId,
        IGridifyQuery gridifyQuery, 
        CancellationToken cancellationToken = default);
    
    Task<Paging<FBTransactions>> GetTransactionsByMonitoringRunAsync(
        Guid monitoringRunId, 
        Guid databaseId,
        IGridifyQuery gridifyQuery, 
        CancellationToken cancellationToken = default);
}
