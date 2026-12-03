using System;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using EVODYX.App.ViewModels;
using EVODYX.Core.Models;

namespace EVODYX.App.Views
{
    public partial class GamingModeView : UserControl
    {
        private readonly GamingModeViewModel _viewModel;
        private DispatcherTimer _sessionTimer;
        private TimeSpan _sessionTime;

        public GamingModeView()
        {
            InitializeComponent();
            _viewModel = new GamingModeViewModel();
            DataContext = _viewModel;

            Loaded += GamingModeView_Loaded;
        }

        private void GamingModeView_Loaded(object sender, RoutedEventArgs e)
        {
            if (DataContext is MainViewModel mainVm)
            {
                mainVm.PropertyChanged += MainVm_PropertyChanged;
                UpdateUI(mainVm);
            }

            _sessionTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _sessionTimer.Tick += SessionTimer_Tick;
        }

        private void MainVm_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (DataContext is MainViewModel mainVm)
            {
                UpdateUI(mainVm);
            }
        }

        private void UpdateUI(MainViewModel vm)
        {
            var isActive = vm.IsGamingModeActive;
            var state = vm.GamingModeState;

            // Status indicator
            if (isActive)
            {
                StatusEllipse.Fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#00FF88"));
                StatusIcon.Fill = new SolidColorBrush(Colors.Black);
                StatusIcon.Data = Geometry.Parse("M9 16.17L4.83 12l-1.42 1.41L9 19 21 7l-1.41-1.41L9 16.17z");
                GamingModeTitle.Text = "GAMING MODE ACTIVE";
                GamingModeSubtitle.Text = $"Optimized for {vm.DetectedEmulator?.DisplayName ?? "emulator"}";
                GamingModeTitle.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#00FF88"));

                BtnActivateGaming.IsEnabled = false;
                BtnDeactivateGaming.IsEnabled = true;

                if (!_sessionTimer.IsEnabled)
                {
                    _sessionTime = TimeSpan.Zero;
                    _sessionTimer.Start();
                }
            }
            else if (state == GamingModeState.Activating || state == GamingModeState.Deactivating)
            {
                StatusEllipse.Fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF9900"));
                StatusIcon.Fill = new SolidColorBrush(Colors.Black);
                StatusIcon.Data = Geometry.Parse("M12 4V1L8 5l4 4V6c6 0 10 4 10 10s-4 10-10 10-10-4-10-10V10l4-4-4-4V4z");
                GamingModeTitle.Text = state == GamingModeState.Activating ? "ACTIVATING GAMING MODE" : "DEACTIVATING GAMING MODE";
                GamingModeSubtitle.Text = "Please wait...";
                GamingModeTitle.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF9900"));

                BtnActivateGaming.IsEnabled = false;
                BtnDeactivateGaming.IsEnabled = false;

                ProgressOverlay.Visibility = Visibility.Visible;
                ProgressText.Text = state == GamingModeState.Activating ? "Activating Gaming Mode..." : "Deactivating Gaming Mode...";
                ProgressDetailText.Text = vm.StatusMessage;
            }
            else
            {
                StatusEllipse.Fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#2A2A2A"));
                StatusIcon.Fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#444444"));
                StatusIcon.Data = Geometry.Parse("M12 2L2 7l10 5 10-5-10-5zM2 17l10 5 10-5M2 12l10 5 10-5");
                GamingModeTitle.Text = "GAMING MODE INACTIVE";
                GamingModeSubtitle.Text = "No active gaming session";
                GamingModeTitle.Foreground = new SolidColorBrush(Colors.White);

                BtnActivateGaming.IsEnabled = vm.DetectedEmulator != null;
                BtnDeactivateGaming.IsEnabled = false;

                _sessionTimer.Stop();
                _sessionTime = TimeSpan.Zero;
                SessionTimeText.Text = "00:00:00";

                ProgressOverlay.Visibility = Visibility.Collapsed;
            }

            // Update emulator detection
            if (vm.DetectedEmulator != null)
            {
                DetectedEmulatorName.Text = vm.DetectedEmulator.DisplayName;
                DetectedEmulatorStatus.Text = $"Running • {vm.DetectedEmulator.Processes.Count} processes • {vm.DetectedEmulator.TotalMemoryBytes / (1024 * 1024):F0} MB";
                EmulatorIcon.Fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#00FF88"));
            }
            else
            {
                DetectedEmulatorName.Text = "No emulator detected";
                DetectedEmulatorStatus.Text = "Start BlueStacks, MSI App Player, or GameLoop";
                EmulatorIcon.Fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#2A2A2A"));
            }

            // Session stats
            if (vm.CurrentSession != null)
            {
                StatSuspended.Text = vm.CurrentSession.Statistics.ProcessesSuspended.ToString();
                StatResumed.Text = vm.CurrentSession.Statistics.ProcessesResumed.ToString();
                StatModified.Text = vm.CurrentSession.Statistics.SettingsModified.ToString();
                StatRestored.Text = vm.CurrentSession.Statistics.SettingsRestored.ToString();
            }

            // Suspended processes
            if (vm.CurrentSession != null)
            {
                var suspendedItems = new ObservableCollection<SuspendedProcessItem>();
                foreach (var proc in vm.CurrentSession.SuspendedProcesses.Where(p => !p.WasResumed))
                {
                    suspendedItems.Add(new SuspendedProcessItem
                    {
                        ProcessId = proc.ProcessId,
                        ProcessName = proc.ProcessName,
                        MemoryMB = $"{proc.ProcessId > 0 ? 0 : 0} MB" // Would need actual memory
                    });
                }
                SuspendedProcessesList.ItemsSource = suspendedItems;
                SuspendedCountText.Text = suspendedItems.Count.ToString();
                NoSuspendedText.Visibility = suspendedItems.Count > 0 ? Visibility.Collapsed : Visibility.Visible;
            }

            // Active optimizations
            var optimizations = new[]
            {
                new { Name = "Focus Assist / Do Not Disturb", Active = vm.GamingModeState == GamingModeState.Active },
                new { Name = "High Performance Power Plan", Active = vm.GamingModeState == GamingModeState.Active },
                new { Name = "Windows Game Mode", Active = vm.GamingModeState == GamingModeState.Active },
                new { Name = "Background Process Suspension", Active = vm.GamingModeState == GamingModeState.Active && vm.SuspendedProcessCount > 0 },
                new { Name = "Background App Restrictions", Active = vm.GamingModeState == GamingModeState.Active }
            };
            OptimizationsList.ItemsSource = optimizations;
            NoOptimizationsText.Visibility = vm.GamingModeState == GamingModeState.Active ? Visibility.Collapsed : Visibility.Visible;
        }

        private void SessionTimer_Tick(object? sender, EventArgs e)
        {
            _sessionTime = _sessionTime.Add(TimeSpan.FromSeconds(1));
            SessionTimeText.Text = _sessionTime.ToString(@"hh\:mm\:ss");
        }

        private void BtnRefreshDetection_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is MainViewModel vm)
            {
                _ = vm.DetectEmulatorsAsync();
            }
        }

        private void BtnActivateGaming_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is MainViewModel vm)
            {
                _ = vm.StartGamingAsync();
            }
        }

        private void BtnDeactivateGaming_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is MainViewModel vm)
            {
                _ = vm.StopGamingAsync();
            }
        }

        private void BtnSuspendProcesses_Click(object sender, RoutedEventArgs e)
        {
            // Navigate to Process Manager
            if (DataContext is MainViewModel vm)
            {
                vm.NavigateTo("ProcessManager");
            }
        }

        private void BtnResumeProcesses_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is MainViewModel vm)
            {
                _ = vm.StopGamingAsync();
            }
        }

        private class SuspendedProcessItem
        {
            public int ProcessId { get; set; }
            public string ProcessName { get; set; } = "";
            public string MemoryMB { get; set; } = "";
        }
    }
}