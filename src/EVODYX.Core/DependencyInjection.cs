using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using EVODYX.Core.Configuration;
using EVODYX.Core.Interfaces;

namespace EVODYX.Core
{
    /// <summary>
    /// Core dependency injection extensions.
    /// EVODYX.Core only registers its own interfaces and implementations.
    /// Application-layer services (Services, Monitoring, ProcessManager, Profiles, Backup)
    /// are registered in the composition root (EVODYX.App).
    /// </summary>
    public static class DependencyInjection
    {
        public static IServiceCollection AddEVODYXCore(this IServiceCollection services, IConfiguration? configuration = null)
        {
            services.AddSingleton<IConfigurationManager, ConfigurationManager>();
            services.AddSingleton(sp => sp.GetRequiredService<IConfigurationManager>().Configuration);

            services.AddLogging(builder =>
            {
                builder.AddConsole();
                builder.AddDebug();
                builder.SetMinimumLevel(LogLevel.Information);
            });

            return services;
        }
    }
}
