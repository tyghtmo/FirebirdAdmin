using FirebirdAdmin.Services.Infrastructure;
using FirebirdAdmin.Services.Security;
using FirebirdAdmin.Services.Collector;
using Microsoft.Extensions.DependencyInjection;

namespace FirebirdAdmin.Services
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplicationServices(this IServiceCollection services)
        {
            services.AddSingleton<ICredentialManager, CredentialManager>();
            services.AddScoped<FirebirdConnectionFactory>();
            services.AddScoped<ICollector<Domain.Monitoring.FBAttachments>, FBAttachmentsCollector>();
            services.AddScoped<ICollector<Domain.Monitoring.FBTransactions>, FBTransactionsCollector>();
            return services;
        }
    }
}
