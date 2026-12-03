using System.Windows;
using System.Windows.Controls;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;
using EVODYX.App.ViewModels;
using EVODYX.Core.Models;
using System.Collections.ObjectModel;

namespace EVODYX.App.Views
{
    public partial class DashboardView : UserControl
    {
        private readonly DashboardViewModel _viewModel;
        private readonly ObservableCollection<double> _cpuHistory = new();
        private readonly ObservableCollection<double> _ramHistory = new();
        private const int MaxHistoryPoints = 60;

        public DashboardView()
        {
            InitializeComponent();
            _viewModel = new DashboardViewModel();
            DataContext = _viewModel;

            InitializeCharts();
        }

        private void InitializeCharts()
        {
            for (int i = 0; i < MaxHistoryPoints; i++)
            {
                _cpuHistory.Add(0);
                _ramHistory.Add(0);
            }

            var cpuSeries = new LineSeries<double>
            {
                Values = _cpuHistory,
                Fill = null,
                Stroke = new SolidColorPaint(new SKColor(0, 255, 136), 3),
                GeometrySize = 0,
                LineSmoothness = 0.5
            };

            var ramSeries = new LineSeries<double>
            {
                Values = _ramHistory,
                Fill = null,
                Stroke = new SolidColorPaint(new SKColor(0, 170, 255), 3),
                GeometrySize = 0,
                LineSmoothness = 0.5
            };

            CpuChart.Series = new ISeries[] { cpuSeries };
            CpuChart.YAxes = new Axis[]
            {
                new Axis
                {
                    MinLimit = 0,
                    MaxLimit = 100,
                    LabelsPaint = new SolidColorPaint(SKColors.Gray),
                    TextSize = 10,
                    SeparatorsPaint = new SolidColorPaint(new SKColor(42, 42, 42))
                }
            };
            CpuChart.XAxes = new Axis[]
            {
                new Axis
                {
                    LabelsPaint = new SolidColorPaint(SKColors.Transparent),
                    SeparatorsPaint = new SolidColorPaint(SKColors.Transparent)
                }
            };

            RamChart.Series = new ISeries[] { ramSeries };
            RamChart.YAxes = new Axis[]
            {
                new Axis
                {
                    MinLimit = 0,
                    MaxLimit = 100,
                    LabelsPaint = new SolidColorPaint(SKColors.Gray),
                    TextSize = 10,
                    SeparatorsPaint = new SolidColorPaint(new SKColor(42, 42, 42))
                }
            };
            RamChart.XAxes = new Axis[]
            {
                new Axis
                {
                    LabelsPaint = new SolidColorPaint(SKColors.Transparent),
                    SeparatorsPaint = new SolidColorPaint(SKColors.Transparent)
                }
            };

            _viewModel.CpuSeries = CpuChart.Series?.ToArray() ?? Array.Empty<ISeries>();
            _viewModel.CpuYAxis = CpuChart.YAxes?.OfType<Axis>().ToArray() ?? Array.Empty<Axis>();
            _viewModel.CpuXAxis = CpuChart.XAxes?.OfType<Axis>().ToArray() ?? Array.Empty<Axis>();
            _viewModel.RamSeries = RamChart.Series?.ToArray() ?? Array.Empty<ISeries>();
            _viewModel.RamYAxis = RamChart.YAxes?.OfType<Axis>().ToArray() ?? Array.Empty<Axis>();
            _viewModel.RamXAxis = RamChart.XAxes?.OfType<Axis>().ToArray() ?? Array.Empty<Axis>();
        }

        public void UpdatePerformance(SystemPerformanceInfo performance)
        {
            Dispatcher.Invoke(() =>
            {
                CpuUsageText.Text = $"{performance.CpuUsagePercent:F1}%";
                GpuUsageText.Text = $"{performance.GpuUsagePercent:F1}%";
                RamUsageText.Text = $"{performance.RamUsagePercent:F1}%";

                var cpuTemp = performance.CpuTemperatureCelsius.HasValue ? $"{performance.CpuTemperatureCelsius.Value:F1}°C" : "N/A";
                var gpuTemp = performance.GpuTemperatureCelsius.HasValue ? $"{performance.GpuTemperatureCelsius.Value:F1}°C" : "N/A";
                CpuDetailText.Text = $"{cpuTemp} • {performance.LogicalProcessorCount} cores";
                GpuDetailText.Text = $"{gpuTemp} • {performance.GpuName ?? "N/A"}";

                var usedRamGB = performance.UsedRamBytes / (1024.0 * 1024.0 * 1024.0);
                var totalRamGB = performance.TotalRamBytes / (1024.0 * 1024.0 * 1024.0);
                RamDetailText.Text = $"{usedRamGB:F1} GB / {totalRamGB:F1} GB";

                _cpuHistory.Add(performance.CpuUsagePercent);
                if (_cpuHistory.Count > MaxHistoryPoints)
                    _cpuHistory.RemoveAt(0);

                _ramHistory.Add(performance.RamUsagePercent);
                if (_ramHistory.Count > MaxHistoryPoints)
                    _ramHistory.RemoveAt(0);

                var status = performance.CpuUsagePercent > 80 || performance.RamUsagePercent > 85 ? "HIGH LOAD" : "OPTIMAL";
                var statusColor = status == "OPTIMAL" ? "#00FF88" : "#FF3366";
                SystemStatusText.Text = status;
                SystemStatusText.Foreground = new System.Windows.Media.SolidColorBrush(
                    (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(statusColor));
            });
        }

        public void UpdateEmulator(EmulatorInfo? emulator)
        {
            Dispatcher.Invoke(() =>
            {
                if (emulator != null)
                {
                    EmulatorNameText.Text = emulator.DisplayName;
                    EmulatorDetailText.Text = $"Running • {emulator.Processes.Count} processes";
                    EmulatorDetailsPanel.Visibility = Visibility.Visible;

                    EmulatorProcessCountText.Text = emulator.Processes.Count.ToString();
                    EmulatorMemoryText.Text = $"{emulator.TotalMemoryBytes / (1024 * 1024):F0} MB";
                    EmulatorVersionText.Text = string.IsNullOrEmpty(emulator.Version) ? "Unknown" : emulator.Version;
                }
                else
                {
                    EmulatorNameText.Text = "None Detected";
                    EmulatorDetailText.Text = "Start an emulator to begin optimization";
                    EmulatorDetailsPanel.Visibility = Visibility.Collapsed;
                }
            });
        }

        public void UpdateGamingModeState(GamingModeState state, int suspendedCount)
        {
            Dispatcher.Invoke(() =>
            {
                var isActive = state == GamingModeState.Active;
                BtnStartGaming.IsEnabled = !isActive;
                BtnStopGaming.IsEnabled = isActive;

                if (isActive)
                {
                    ProfileStatusText.Text = $"Gaming Mode Active • {suspendedCount} processes suspended";
                    ProfileStatusText.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Colors.LimeGreen);
                }
                else if (state == GamingModeState.Activating || state == GamingModeState.Deactivating)
                {
                    ProfileStatusText.Text = state == GamingModeState.Activating ? "Activating Gaming Mode..." : "Deactivating Gaming Mode...";
                    ProfileStatusText.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Colors.Orange);
                }
                else
                {
                    ProfileStatusText.Text = "Ready for Gaming Mode";
                    ProfileStatusText.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Colors.Gray);
                }
            });
        }

        private void BtnStartGaming_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is MainViewModel vm)
            {
                _ = vm.StartGamingAsync();
            }
        }

        private void BtnStopGaming_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is MainViewModel vm)
            {
                _ = vm.StopGamingAsync();
            }
        }

        private void BtnOptimizeNow_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is MainViewModel vm)
            {
                _ = vm.OptimizeNowAsync();
            }
        }

        private void BtnRestoreSystem_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is MainViewModel vm)
            {
                _ = vm.RestoreSystemAsync();
            }
        }

        private void BtnCreateBackup_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is MainViewModel vm)
            {
                _ = vm.CreateBackupAsync();
            }
        }
    }
}