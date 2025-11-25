using FirebirdAdmin.Domain;
using FirebirdAdmin.Domain.Monitoring;
using Microsoft.EntityFrameworkCore;

namespace FirebirdAdmin.Persistence
{
    public class FirebirdAdminDbContext(DbContextOptions<FirebirdAdminDbContext> options) : DbContext(options)
    {
        public DbSet<FirebirdDatabase> FirebirdDatabases { get; set; } = null!;
        public DbSet<FBAttachments> FBAttachments { get; set; } = null!;
        public DbSet<FBTransactions> FBTransactions { get; set; } = null!;
        public DbSet<FBMonitoringRun> FBMonitoringRuns { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.ApplyConfigurationsFromAssembly(typeof(FirebirdAdminDbContext).Assembly);
        }
    }
}
