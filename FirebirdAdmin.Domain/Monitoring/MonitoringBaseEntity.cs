using System;

namespace FirebirdAdmin.Domain.Monitoring
{
    public class MonitoringBaseEntity
    {
        public Guid Id { get; init; }
        public DateTimeOffset RecordedAt { get; init; }
        public Guid DatabaseId { get; init; }

        // Reference Navigation Property
        public FirebirdDatabase Database { get; init; } = null!;
    }
}
