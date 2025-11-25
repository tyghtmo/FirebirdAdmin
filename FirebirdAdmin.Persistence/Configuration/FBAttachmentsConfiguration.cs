using FirebirdAdmin.Domain.Monitoring;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FirebirdAdmin.Persistence.Configuration
{
    public class FBAttachmentsConfiguration : IEntityTypeConfiguration<FBAttachments>
    {
        public void Configure(EntityTypeBuilder<FBAttachments> builder)
        {
            builder.ToTable("FBAttachments");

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

            // FBAttachments properties
            builder.Property(x => x.AttachmentId).IsRequired();
            builder.Property(x => x.ServerPid);
            builder.Property(x => x.State);
            builder.Property(x => x.AttachmentName).HasMaxLength(255);
            builder.Property(x => x.User).HasMaxLength(64);
            builder.Property(x => x.Role).HasMaxLength(64);
            builder.Property(x => x.RemoteProtocol).HasMaxLength(10);
            builder.Property(x => x.RemoteAddress).HasMaxLength(255);
            builder.Property(x => x.RemotePid);
            builder.Property(x => x.CharacterSetId);
            builder.Property(x => x.Timestamp);
            builder.Property(x => x.GarbageCollection);
            builder.Property(x => x.RemoteProcess).HasMaxLength(255);
            builder.Property(x => x.StatId);
            builder.Property(x => x.ClientVersion).HasMaxLength(255);
            builder.Property(x => x.RemoteVersion).HasMaxLength(255);
            builder.Property(x => x.RemoteHost).HasMaxLength(255);
            builder.Property(x => x.RemoteOsUser).HasMaxLength(255);
            builder.Property(x => x.AuthMethod).HasMaxLength(255);
            builder.Property(x => x.SystemFlag);
            builder.Property(x => x.IdleTimeout);
            builder.Property(x => x.IdleTimer);
            builder.Property(x => x.StatementTimeout);
            builder.Property(x => x.WireCompressed);
            builder.Property(x => x.WireEncrypted);
            builder.Property(x => x.WireCryptPlugin).HasMaxLength(64);
            builder.Property(x => x.SessionTimezone).HasMaxLength(64);
            builder.Property(x => x.ParallelWorkers);
        }
    }
}
