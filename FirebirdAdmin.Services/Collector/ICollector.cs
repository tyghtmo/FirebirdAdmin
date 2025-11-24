using System;
using FirebirdAdmin.Domain.Monitoring;

namespace FirebirdAdmin.Services.Collector
{
    public interface ICollector<T> where T : MonitoringBaseEntity
    {
        Task<List<T>> CollectAsync(Guid databaseId, CancellationToken cancellationToken);
    }
}
