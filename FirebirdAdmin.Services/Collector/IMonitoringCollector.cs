namespace FirebirdAdmin.Services.Collector
{
    public interface IMonitoringCollector
    {
        Task CollectAllAsync(CancellationToken cancellationToken);
        Task CollectForDatabaseAsync(Guid databaseId, CancellationToken cancellationToken);
    }
}
