using FirebirdAdmin.Domain.Monitoring;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FirebirdAdmin.Persistence.Configuration
{
    public class FBTransactionsConfiguration : IEntityTypeConfiguration<FBTransactions>
    {
        public void Configure(EntityTypeBuilder<FBTransactions> builder)
        {
            builder.ToTable("FBTransactions");

            builder.HasKey(x => x.Id);

            // MonitoringBaseEntity properties
            builder.Property(x => x.Id).ValueGeneratedOnAdd();
            builder.Property(x => x.MonitoringRunId).IsRequired();
            builder.Property(x => x.DatabaseId).IsRequired();

            builder.HasOne(x => x.Database)
                .WithMany()
                .HasForeignKey(x => x.DatabaseId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(x => x.MonitoringRun)
                .WithMany()
                .HasForeignKey(x => x.MonitoringRunId)
                .OnDelete(DeleteBehavior.Cascade);

            // FBTransactions properties
            builder.Property(x => x.TransactionId).IsRequired();
            builder.Property(x => x.AttachmentId).IsRequired();
            builder.Property(x => x.State);
            builder.Property(x => x.Timestamp);
            builder.Property(x => x.TopTransaction);
            builder.Property(x => x.OldestTransaction);
            builder.Property(x => x.OldestActive);
            builder.Property(x => x.IsolationMode);
            builder.Property(x => x.LockTimeout);
            builder.Property(x => x.ReadOnly);
            builder.Property(x => x.AutoCommit);
            builder.Property(x => x.AutoUndo);
            builder.Property(x => x.StatId);

            builder.HasOne(x => x.Attachment)
                .WithMany(x => x.Transactions)
                .HasForeignKey(x => new { x.DatabaseId, x.MonitoringRunId, x.AttachmentId })
                .HasPrincipalKey(x => new { x.DatabaseId, x.MonitoringRunId, x.AttachmentId });
        }
    }
}
