using System;
using FirebirdAdmin.Application.Models.Monitoring;

namespace FirebirdAdmin.Application.Collector
{
    public interface ICollector<T> where T : MonitoringBaseEntity
    {
        Task<List<T>> CollectAsync(Guid databaseId, CancellationToken cancellationToken);
    }
}
