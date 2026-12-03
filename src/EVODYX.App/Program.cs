using System;
using System.IO;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using EVODYX.App.ViewModels;
using EVODYX.App.Views;
using EVODYX.Core;
using EVODYX.Core.Configuration;
using EVODYX.Core.Interfaces;
using EVODYX.Services;
using EVODYX.Monitoring;
using EVODYX.ProcessManager;
using EVODYX.Profiles;
using EVODYX.Backup;

namespace EVODYX.App
{
    public partial class App : Application
    {
        private IHost? _host;
        public static IServiceProvider Services { get; private set; } = null!;

        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            _host = CreateHostBuilder().Build();

            Services = _host.Services;
            await _host.StartAsync();

            var mainWindow = _host.Services.GetRequiredService<MainWindow>();
            mainWindow.Show();
        }

        protected override async void OnExit(ExitEventArgs e)
        {
            if (_host != null)
            {
                await _host.StopAsync();
                _host.Dispose();
            }
            base.OnExit(e);
        }

        private static IHostBuilder CreateHostBuilder()
        {
            return Host.CreateDefaultBuilder()
                .ConfigureServices((context, services) =>
                {
                    services.AddEVODYXApplication(context.Configuration);

                    services.AddSingleton<MainViewModel>();
                    services.AddSingleton<MainWindow>();

                    services.AddTransient<DashboardView>();
                    services.AddTransient<GamingModeView>();
                    services.AddTransient<EmulatorProfilesView>();
                    services.AddTransient<ProcessManagerView>();
                    services.AddTransient<PerformanceMonitorView>();
                    services.AddTransient<OptimizationView>();
                    services.AddTransient<BackupRestoreView>();
                    services.AddTransient<SettingsView>();
                })
                .ConfigureLogging(logging =>
                {
                    logging.ClearProviders();
                    logging.AddConsole();
                    logging.AddDebug();
                    logging.SetMinimumLevel(LogLevel.Information);
                });
        }
    }
}
