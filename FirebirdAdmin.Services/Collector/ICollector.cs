using FirebirdAdmin.Domain.Monitoring;

namespace FirebirdAdmin.Services.Collector
{
    public interface ICollector
    {
        Task CollectAsync(FBMonitoringRun monitoringRun, CancellationToken cancellationToken);
    }

    public interface ICollector<T> : ICollector where T : MonitoringBaseEntity
    {
        new Task<List<T>> CollectAsync(FBMonitoringRun monitoringRun, CancellationToken cancellationToken);
    }
}
