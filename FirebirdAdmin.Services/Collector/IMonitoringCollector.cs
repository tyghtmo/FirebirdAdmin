namespace FirebirdAdmin.Services.Collector
{
    public interface IMonitoringCollector
    {
        Task CollectAllAsync(CancellationToken cancellationToken);
    }
}
