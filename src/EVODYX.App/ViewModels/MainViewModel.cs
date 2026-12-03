using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EVODYX.Core.Interfaces;
using EVODYX.Core.Models;
using EVODYXConfigManager = EVODYX.Core.Configuration.IConfigurationManager;
using EVODYX.Profiles;
using Microsoft.Extensions.Logging;

namespace EVODYX.App.ViewModels
{
    public partial class MainViewModel : ViewModelBase
    {
        private readonly ILogger<MainViewModel> _logger;
        private readonly IEmulatorDetectorFactory _detectorFactory;
        private readonly IGamingModeService _gamingModeService;
        private readonly IMonitoringService _monitoringService;
        private readonly IProcessManager _processManager;
        private readonly IProfileManager _profileManager;
        private readonly IBackupService _backupService;
        private readonly EVODYXConfigManager _configManager;
        private readonly IOptimizationService _optimizationService;

        public IBackupService BackupService => _backupService;
        public IProcessManager ProcessManager => _processManager;
        public IProfileManager ProfileManager => _profileManager;
        public IMonitoringService MonitoringService => _monitoringService;
        public IGamingModeService GamingModeService => _gamingModeService;
        public EVODYXConfigManager ConfigManager => _configManager;
        public IOptimizationService OptimizationService => _optimizationService;
        public GamingModeSession? CurrentSession => _gamingModeService.CurrentSession;
        public IProfileManager GetProfileManager() => _profileManager;

        [ObservableProperty]
        private string _currentPage = "Dashboard";

        [ObservableProperty]
        private SystemPerformanceInfo _systemPerformance = new();

        [ObservableProperty]
        private EmulatorInfo? _detectedEmulator;

        [ObservableProperty]
        private GamingModeState _gamingModeState = GamingModeState.Inactive;

        [ObservableProperty]
        private bool _isGamingModeActive;

        [ObservableProperty]
        private int _suspendedProcessCount;

        public MainViewModel(
            ILogger<MainViewModel> logger,
            IEmulatorDetectorFactory detectorFactory,
            IGamingModeService gamingModeService,
            IMonitoringService monitoringService,
            IProcessManager processManager,
            IProfileManager profileManager,
            IBackupService backupService,
            EVODYXConfigManager configManager,
            IOptimizationService optimizationService)
        {
            _logger = logger;
            _detectorFactory = detectorFactory;
            _gamingModeService = gamingModeService;
            _monitoringService = monitoringService;
            _processManager = processManager;
            _profileManager = profileManager;
            _backupService = backupService;
            _configManager = configManager;
            _optimizationService = optimizationService;

            _gamingModeService.StateChanged += OnGamingModeStateChanged;
            _gamingModeService.ProgressChanged += OnGamingModeProgressChanged;
            _monitoringService.PerformanceUpdated += OnPerformanceUpdated;

            _ = InitializeAsync();
        }

        private async Task InitializeAsync()
        {
            try
            {
                StatusMessage = "Initializing...";
                await _monitoringService.StartAsync();
                _detectorFactory.StartAllMonitoring(5000);

                foreach (var detector in _detectorFactory.GetAllDetectors())
                {
                    detector.StateChanged += OnEmulatorStateChanged;
                }

                await DetectEmulatorsAsync();
                StatusMessage = "Ready";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to initialize");
                StatusMessage = $"Error: {ex.Message}";
            }
        }

        public void NavigateTo(string page)
        {
            CurrentPage = page;
        }

        public async Task DetectEmulatorsAsync()
        {
            var emulator = await _detectorFactory.DetectAnyAsync();
            if (emulator != null)
            {
                DetectedEmulator = emulator;
                _logger.LogInformation("Detected emulator: {Type}", emulator.Type);
            }
        }

        [RelayCommand]
        public async Task StartGamingAsync()
        {
            if (DetectedEmulator == null)
            {
                StatusMessage = "No emulator detected";
                return;
            }

            IsBusy = true;
            StatusMessage = "Activating Gaming Mode...";

            var result = await _gamingModeService.ActivateAsync(DetectedEmulator);

            if (result.Success)
            {
                StatusMessage = "Gaming Mode Active";
                SuspendedProcessCount = result.Session?.SuspendedProcesses.Count ?? 0;
            }
            else
            {
                StatusMessage = $"Failed: {result.ErrorMessage}";
            }

            IsBusy = false;
        }

        [RelayCommand]
        public async Task StopGamingAsync()
        {
            IsBusy = true;
            StatusMessage = "Deactivating Gaming Mode...";

            var result = await _gamingModeService.DeactivateAsync("User requested");

            if (result.Success)
            {
                StatusMessage = "Gaming Mode Deactivated";
                SuspendedProcessCount = 0;
            }
            else
            {
                StatusMessage = $"Failed: {result.ErrorMessage}";
            }

            IsBusy = false;
        }

        [RelayCommand]
        public async Task OptimizeNowAsync()
        {
            IsBusy = true;
            StatusMessage = "Applying optimizations...";

            try
            {
                var statuses = await _optimizationService.GetAllOptimizationStatusesAsync();
                foreach (var status in statuses.Where(s => !s.IsApplied && !s.RequiresAdmin))
                {
                    await _optimizationService.ApplyOptimizationAsync(status.Type);
                }

                StatusMessage = "Optimizations applied";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error: {ex.Message}";
            }

            IsBusy = false;
        }

        [RelayCommand]
        public async Task RestoreSystemAsync()
        {
            IsBusy = true;
            StatusMessage = "Restoring system...";

            try
            {
                await _gamingModeService.DeactivateAsync("System restore requested");
                StatusMessage = "System restored";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error: {ex.Message}";
            }

            IsBusy = false;
        }

        [RelayCommand]
        public async Task CreateBackupAsync()
        {
            IsBusy = true;
            StatusMessage = "Creating backup...";

            var result = await _backupService.CreateBackupAsync("Manual Backup", "User initiated backup");

            if (result.Success)
            {
                StatusMessage = "Backup created successfully";
            }
            else
            {
                StatusMessage = $"Backup failed: {result.ErrorMessage}";
            }

            IsBusy = false;
        }

        public void Shutdown()
        {
            _detectorFactory.StopAllMonitoring();
            _monitoringService.StopAsync().Wait();

            if (IsGamingModeActive)
            {
                _gamingModeService.DeactivateAsync("Application shutdown").Wait();
            }
        }

        private void OnGamingModeStateChanged(object? sender, GamingModeStateChangedEventArgs e)
        {
            Dispatcher.Invoke(() =>
            {
                GamingModeState = e.CurrentState;
                IsGamingModeActive = e.CurrentState == GamingModeState.Active;

                if (e.Session != null)
                {
                    SuspendedProcessCount = e.Session.SuspendedProcesses.Count(s => !s.WasResumed);
                }
            });
        }

        private void OnGamingModeProgressChanged(object? sender, GamingModeProgressEventArgs e)
        {
            Dispatcher.Invoke(() =>
            {
                StatusMessage = $"{e.Step} ({e.ProgressPercent}%)";
            });
        }

        private void OnPerformanceUpdated(object? sender, PerformanceUpdatedEventArgs e)
        {
            Dispatcher.Invoke(() =>
            {
                SystemPerformance = e.Performance;
            });
        }

        private void OnEmulatorStateChanged(object? sender, EmulatorStateChangedEventArgs e)
        {
            Dispatcher.Invoke(async () =>
            {
                if (e.CurrentState == EmulatorState.Running && e.EmulatorInfo != null)
                {
                    DetectedEmulator = e.EmulatorInfo;
                    if (_configManager.Configuration.GamingMode.AutoActivateOnEmulatorDetected && !IsGamingModeActive)
                    {
                        await StartGamingAsync();
                    }
                }
                else if (e.CurrentState == EmulatorState.NotRunning)
                {
                    if (e.EmulatorType == DetectedEmulator?.Type)
                    {
                        DetectedEmulator = null;
                        if (IsGamingModeActive && _configManager.Configuration.GamingMode.RestoreOnExit)
                        {
                            await StopGamingAsync();
                        }
                    }
                }
            });
        }

        private System.Windows.Threading.Dispatcher Dispatcher => System.Windows.Application.Current.Dispatcher;
    }
}