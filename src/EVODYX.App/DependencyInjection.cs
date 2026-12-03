using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using EVODYX.Core;
using EVODYX.Core.Interfaces;
using EVODYX.Services;
using EVODYX.Services.Detectors;
using EVODYX.Monitoring;
using EVODYX.ProcessManager;
using EVODYX.Profiles;
using EVODYX.Backup;

namespace EVODYX.App
{
    /// <summary>
    /// Composition root for EVODYX application.
    /// Registers all application-layer services, monitors, process managers, profiles, and backup services.
    /// This is the only place that references all implementation projects.
    /// </summary>
    public static class DependencyInjection
    {
        public static IServiceCollection AddEVODYXApplication(this IServiceCollection services, IConfiguration? configuration = null)
        {
            // Register Core first
            services.AddEVODYXCore(configuration);

            // Register Services layer
            services.AddSingleton<IEmulatorDetectorFactory, EmulatorDetectorFactory>();
            services.AddSingleton<IProcessManager, EVODYX.ProcessManager.ProcessManager>();
            services.AddSingleton<IProcessFilter, ProcessFilter>();
            services.AddSingleton<IMonitoringService, MonitoringService>();
            services.AddSingleton<IPerformanceHistory, PerformanceHistory>();
            services.AddSingleton<IBackupService, BackupService>();
            services.AddSingleton<IRecoveryJournal, RecoveryJournal>();
            services.AddSingleton<IGamingModeService, GamingModeService>();
            services.AddSingleton<IOptimizationService, OptimizationService>();

            services.AddSingleton<BlueStacksDetector>();
            services.AddSingleton<MSIAppPlayerDetector>();
            services.AddSingleton<GameLoopDetector>();

            // Register Profiles layer
            services.AddSingleton<IProfileManager, ProfileManager>();
            services.AddSingleton<BlueStacksProfile>();
            services.AddSingleton<MSIAppPlayerProfile>();
            services.AddSingleton<GameLoopProfile>();

            return services;
        }
    }
}
