using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;
using EVODYX.App.ViewModels;
using EVODYX.Core.Models;
using System.Collections.ObjectModel;

namespace EVODYX.App.Views
{
    public partial class PerformanceMonitorView : UserControl
    {
        private readonly ObservableCollection<double> _cpuHistory = new();
        private readonly ObservableCollection<double> _ramHistory = new();
        private const int MaxHistoryPoints = 60;
        private DateTime _startTime = DateTime.Now;

        public PerformanceMonitorView()
        {
            InitializeComponent();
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
                Fill = new SolidColorPaint(new SKColor(0, 255, 136, 50)),
                Stroke = new SolidColorPaint(new SKColor(0, 255, 136), 3),
                GeometrySize = 0,
                LineSmoothness = 0.5
            };

            var ramSeries = new LineSeries<double>
            {
                Values = _ramHistory,
                Fill = new SolidColorPaint(new SKColor(0, 170, 255, 50)),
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
        }

        public void UpdatePerformance(SystemPerformanceInfo performance)
        {
            Dispatcher.Invoke(() =>
            {
                CpuValue.Text = $"{performance.CpuUsagePercent:F1}%";
                GpuValue.Text = $"{performance.GpuUsagePercent:F1}%";
                RamValue.Text = $"{performance.RamUsagePercent:F1}%";

                CpuDetail.Text = $"{performance.CpuName ?? "Unknown"} • {performance.LogicalProcessorCount} cores";
                GpuDetail.Text = performance.GpuName ?? "N/A";

                var usedRamGB = performance.UsedRamBytes / (1024.0 * 1024.0 * 1024.0);
                var totalRamGB = performance.TotalRamBytes / (1024.0 * 1024.0 * 1024.0);
                RamDetail.Text = $"{usedRamGB:F1} GB / {totalRamGB:F1} GB";

                CpuTempValue.Text = performance.CpuTemperatureCelsius.HasValue ? $"{performance.CpuTemperatureCelsius.Value:F1}" : "N/A";
                GpuTempValue.Text = performance.GpuTemperatureCelsius.HasValue ? $"{performance.GpuTemperatureCelsius.Value:F1}" : "N/A";

                var uptime = DateTime.Now - _startTime;
                UptimeValue.Text = uptime.ToString(@"hh\:mm\:ss");

                _cpuHistory.Add(performance.CpuUsagePercent);
                if (_cpuHistory.Count > MaxHistoryPoints)
                    _cpuHistory.RemoveAt(0);

                _ramHistory.Add(performance.RamUsagePercent);
                if (_ramHistory.Count > MaxHistoryPoints)
                    _ramHistory.RemoveAt(0);

                // Update system info
                OsInfo.Text = $"{performance.CpuName}";
                CpuInfo.Text = $"{performance.CpuName} ({performance.LogicalProcessorCount} logical, {performance.PhysicalProcessorCount} physical)";
                GpuInfo.Text = performance.GpuName ?? "N/A";
                LogicalCoresInfo.Text = performance.LogicalProcessorCount.ToString();
                PhysicalCoresInfo.Text = performance.PhysicalProcessorCount.ToString();
                TotalRamInfo.Text = $"{totalRamGB:F1} GB";

                // Session stats (would come from history)
            });
        }

        public void UpdateGpuInfo(GpuInfo[] gpus)
        {
            Dispatcher.Invoke(() =>
            {
                if (gpus.Length > 0)
                {
                    var gpu = gpus[0];
                    GpuNameInfo.Text = gpu.Name;
                    GpuVramInfo.Text = gpu.AdapterRam;
                    GpuDriverInfo.Text = gpu.DriverVersion;
                    GpuDriverDateInfo.Text = gpu.DriverDate;
                }
            });
        }

        public void UpdateSessionStats(double avgCpu, double peakCpu, double avgRam, double peakRam, double? avgGpu, double? peakGpu)
        {
            Dispatcher.Invoke(() =>
            {
                AvgCpuStat.Text = $"{avgCpu:F1}%";
                PeakCpuStat.Text = $"{peakCpu:F1}%";
                AvgRamStat.Text = $"{avgRam:F1}%";
                PeakRamStat.Text = $"{peakRam:F1}%";
                AvgGpuStat.Text = avgGpu.HasValue ? $"{avgGpu.Value:F1}%" : "N/A";
                PeakGpuStat.Text = peakGpu.HasValue ? $"{peakGpu.Value:F1}%" : "N/A";
            });
        }
    }
}