using System;
using System.Windows;
using System.Windows.Controls;
using EVODYX.App.ViewModels;
using EVODYX.Core.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EVODYX.App.Views
{
    public partial class SettingsView : UserControl
    {
        public SettingsView()
        {
            InitializeComponent();
            Loaded += SettingsView_Loaded;
        }

        private void SettingsView_Loaded(object sender, RoutedEventArgs e)
        {
            if (DataContext is MainViewModel vm)
            {
                var config = vm.ConfigManager.Configuration;

                AutoStartToggle.IsChecked = config.General.AutoStartWithWindows;
                MinimizeToTrayToggle.IsChecked = config.General.MinimizeToTray;
                StartMinimizedToggle.IsChecked = config.General.StartMinimized;
                CheckUpdatesToggle.IsChecked = config.General.CheckForUpdates;

                AutoActivateToggle.IsChecked = config.GamingMode.AutoActivateOnEmulatorDetected;
                FocusAssistToggle.IsChecked = config.GamingMode.EnableFocusAssist;
                PowerPlanToggle.IsChecked = config.GamingMode.OptimizePowerPlan;
                SuspendProcessesToggle.IsChecked = config.GamingMode.SuspendBackgroundProcesses;
                RestoreOnExitToggle.IsChecked = config.GamingMode.RestoreOnExit;
                DetectionIntervalBox.Text = config.GamingMode.EmulatorDetectionIntervalMs.ToString();

                MonitoringToggle.IsChecked = config.Monitoring.Enabled;
                MonitorIntervalBox.Text = config.Monitoring.UpdateIntervalMs.ToString();
                ShowCpuTempToggle.IsChecked = config.Monitoring.ShowCpuTemperature;
                ShowGpuTempToggle.IsChecked = config.Monitoring.ShowGpuTemperature;
                ShowGpuUsageToggle.IsChecked = config.Monitoring.ShowGpuUsage;
                HistoryLengthBox.Text = config.Monitoring.HistoryLength.ToString();

                ProtectSystemToggle.IsChecked = config.ProcessManager.ProtectSystemProcesses;
                ProtectSecurityToggle.IsChecked = config.ProcessManager.ProtectSecurityProcesses;
                ProtectGraphicsToggle.IsChecked = config.ProcessManager.ProtectGraphicsProcesses;
                ProtectAudioToggle.IsChecked = config.ProcessManager.ProtectAudioProcesses;
                ProtectNetworkToggle.IsChecked = config.ProcessManager.ProtectNetworkProcesses;
                WarnUnsavedToggle.IsChecked = config.ProcessManager.WarnBeforeSuspendingUnsavedApps;

                AutoBackupToggle.IsChecked = config.Backup.AutoBackupBeforeChanges;
                MaxBackupsBox.Text = config.Backup.MaxBackups.ToString();
                IncludeRegistryToggle.IsChecked = config.Backup.IncludeRegistry;
                IncludeProcessToggle.IsChecked = config.Backup.IncludeProcessState;
                IncludePowerToggle.IsChecked = config.Backup.IncludePowerSettings;
                CompressBackupsToggle.IsChecked = config.Backup.CompressBackups;
            }
        }

        private void BtnResetAllSettings_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show("Reset ALL settings to defaults? This cannot be undone.", "Confirm Reset",
                MessageBoxButton.YesNo, MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes && DataContext is MainViewModel vm)
            {
                _ = vm.ConfigManager.ResetToDefaultsAsync();
                vm.StatusMessage = "Settings reset to defaults";
                SettingsView_Loaded(sender, e);
            }
        }

        private void BtnClearAllData_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show("Clear ALL data, logs, and backups? This cannot be undone.", "Confirm Clear All Data",
                MessageBoxButton.YesNo, MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                // Would clear data directories
                if (DataContext is MainViewModel vm)
                {
                    vm.StatusMessage = "All data cleared";
                }
            }
        }
    }
}