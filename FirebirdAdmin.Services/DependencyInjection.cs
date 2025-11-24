using FirebirdAdmin.Services.Infrastructure;
using FirebirdAdmin.Services.Security;
using Microsoft.Extensions.DependencyInjection;

namespace FirebirdAdmin.Services
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplicationServices(this IServiceCollection services)
        {
            services.AddSingleton<ICredentialManager, CredentialManager>();
            services.AddSingleton<FirebirdConnectionFactory>();
            return services;
        }
    }
}
