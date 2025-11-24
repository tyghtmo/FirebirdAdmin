using FirebirdAdmin.Application.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FirebirdAdmin.Application.Data.Configuration
{
    public class FirebirdDatabaseConfiguration : IEntityTypeConfiguration<FirebirdDatabase>
    {
        public void Configure(EntityTypeBuilder<FirebirdDatabase> builder)
        {
            builder.HasKey(x => x.Id);

            builder.Property(x => x.Name)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(x => x.DatabasePath)
                .IsRequired()
                .HasMaxLength(500);

            builder.Property(x => x.Server)
                .IsRequired()
                .HasMaxLength(200);

            builder.Property(x => x.Username)
                .IsRequired()
                .HasMaxLength(50);

            builder.Property(x => x.EncryptedPassword)
                .IsRequired()
                .HasMaxLength(500);

            builder.Property(x => x.Charset)
                .HasMaxLength(20);

            builder.Property(x => x.Role)
                .HasMaxLength(50);
        }
    }
}
