using FirebirdAdmin.Domain.Monitoring;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FirebirdAdmin.Persistence.Configuration;

public class FBMonitoringRunConfiguration : IEntityTypeConfiguration<FBMonitoringRun>
{
    public void Configure(EntityTypeBuilder<FBMonitoringRun> builder)
    {
        builder.ToTable("FBMonitoringRuns");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.StartedAt).IsRequired();
        builder.Property(x => x.DatabaseId).IsRequired();
        builder.Property(x => x.CompletedAt);

        builder.HasOne(x => x.Database)
            .WithMany()
            .HasForeignKey(x => x.DatabaseId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
