using FirebirdAdmin.Application.Models;
using FirebirdAdmin.Application.Models.Monitoring;
using Microsoft.EntityFrameworkCore;

namespace FirebirdAdmin.Application.Data
{
    public class FirebirdAdminDbContext(DbContextOptions<FirebirdAdminDbContext> options) : DbContext(options)
    {
        public required DbSet<FirebirdDatabase> FirebirdDatabases { get; set; }
        public required DbSet<FBAttachments> FBAttachments { get; set; }
        public required DbSet<FBTransactions> FBTransactions { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.ApplyConfigurationsFromAssembly(typeof(FirebirdAdminDbContext).Assembly);
        }
    }
}
