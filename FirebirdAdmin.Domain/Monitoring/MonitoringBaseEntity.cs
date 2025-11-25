namespace FirebirdAdmin.Domain.Monitoring
{
    public class MonitoringBaseEntity
    {
        public Guid Id { get; init; }
        public Guid DatabaseId { get; init; }
        public Guid MonitoringRunId { get; init; }

        // Reference Navigation Property
        public FirebirdDatabase Database { get; init; } = null!;
        public FBMonitoringRun MonitoringRun { get; init; } = null!;
    }
}
