using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace EVODYX.Core
{
    /// <summary>
    /// Registers EVODYX.Core services only. Logging providers are configured by the host
    /// in the application composition root.
    /// </summary>
    public static class DependencyInjection
    {
        public static IServiceCollection AddEVODYXCore(
            this IServiceCollection services,
            Microsoft.Extensions.Configuration.IConfiguration? configuration = null)
        {
            services.AddSingleton<
                EVODYX.Core.Configuration.IConfigurationManager,
                EVODYX.Core.Configuration.ConfigurationManager>();

            services.AddSingleton(sp =>
                sp.GetRequiredService<EVODYX.Core.Configuration.IConfigurationManager>().Configuration);

            // The Generic Host configures logging providers. Core only sets the level.
            services.AddLogging(builder => builder.SetMinimumLevel(LogLevel.Information));

            return services;
        }
    }
}
