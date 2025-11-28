using FirebirdAdmin.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FirebirdAdmin.Extensions
{
    public static class MigrationExtensions
    {
        public static WebApplication RunMigrations(this WebApplication app)
        {
            using (var scope = app.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<FirebirdAdminDbContext>();
                dbContext.Database.Migrate();
            }

            return app;
        }
    }
}
