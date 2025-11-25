namespace FirebirdAdmin.Domain.Monitoring;

public class FBMonitoringRun
{
    public Guid Id { get; set; }
    public Guid DatabaseId { get; set; }
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }

    // Navigation properties
    public FirebirdDatabase Database { get; set; } = null!;
}
