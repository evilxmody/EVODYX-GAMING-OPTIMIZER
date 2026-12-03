using Microsoft.Extensions.DependencyInjection;
using EVODYX.Core.Configuration;

namespace EVODYX.Core
{
    /// <summary>
    /// Registers only EVODYX.Core services. Logging providers are configured
    /// by the WPF application's Generic Host composition root.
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

            services.AddSingleton<Microsoft.Extensions.Options.IOptions<EVODYXConfiguration>>(sp =>
                Microsoft.Extensions.Options.Options.Create(
                    sp.GetRequiredService<EVODYXConfiguration>()));

            return services;
        }
    }
}
