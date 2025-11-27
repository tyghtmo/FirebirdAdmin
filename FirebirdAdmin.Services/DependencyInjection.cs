using FirebirdAdmin.Services.Infrastructure;
using FirebirdAdmin.Services.Security;
using FirebirdAdmin.Services.Collector;
using FirebirdAdmin.Services.Repositories;
using Microsoft.Extensions.DependencyInjection;
using Gridify;

namespace FirebirdAdmin.Services
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplicationServices(this IServiceCollection services)
        {
            GridifyGlobalConfiguration.EnableEntityFrameworkCompatibilityLayer();

            services.AddSingleton<ICredentialManager, CredentialManager>();
            services.AddScoped<FirebirdConnectionFactory>();
            services.AddScoped<IDatabaseRepository, DatabaseRepository>();
            services.AddScoped<IMonitoringRepository, MonitoringRepository>();

            services.AddScoped<FBAttachmentsCollector>();
            services.AddScoped<ICollector<Domain.Monitoring.FBAttachments>>(sp => sp.GetRequiredService<FBAttachmentsCollector>());
            services.AddScoped<ICollector>(sp => sp.GetRequiredService<FBAttachmentsCollector>());

            services.AddScoped<FBTransactionsCollector>();
            services.AddScoped<ICollector<Domain.Monitoring.FBTransactions>>(sp => sp.GetRequiredService<FBTransactionsCollector>());
            services.AddScoped<ICollector>(sp => sp.GetRequiredService<FBTransactionsCollector>());

            services.AddScoped<IMonitoringCollector, MonitoringCollector>();

            return services;
        }
    }
}
