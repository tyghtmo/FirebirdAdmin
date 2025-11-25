using FirebirdAdmin.Persistence;
using FirebirdAdmin.Domain.Monitoring;
using FirebirdAdmin.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FirebirdAdmin.Services.Collector
{
    public class MonitoringCollector(
        IEnumerable<ICollector> collectors,
        FirebirdAdminDbContext dbContext,
        ILogger<MonitoringCollector> logger) : IMonitoringCollector
    {
        private readonly IEnumerable<ICollector> _collectors = collectors;
        private readonly FirebirdAdminDbContext _dbContext = dbContext;
        private readonly ILogger<MonitoringCollector> _logger = logger;

        public async Task CollectAllAsync(CancellationToken cancellationToken)
        {
            var databases = await _dbContext.FirebirdDatabases.ToListAsync(cancellationToken);

            foreach (var database in databases)
            {
                try
                {
                    await CollectForDatabaseAsync(database, cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error collecting monitoring data for database {DatabaseName}", database.Name);
                }
            }
        }

        private async Task CollectForDatabaseAsync(FirebirdDatabase database, CancellationToken cancellationToken)
        {
            var run = new FBMonitoringRun
            {
                Id = Guid.NewGuid(),
                DatabaseId = database.Id,
                StartedAt = DateTimeOffset.UtcNow
            };

            _dbContext.FBMonitoringRuns.Add(run);
            await _dbContext.SaveChangesAsync(cancellationToken);

            foreach (var collector in _collectors)
            {
                try 
                {
                    await collector.CollectAsync(run, cancellationToken);
                }
                catch (Exception ex)
                {
                     _logger.LogError(ex, "Error running collector {CollectorType} for database {DatabaseName}", collector.GetType().Name, database.Name);
                }
            }

            run.CompletedAt = DateTimeOffset.UtcNow;
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
