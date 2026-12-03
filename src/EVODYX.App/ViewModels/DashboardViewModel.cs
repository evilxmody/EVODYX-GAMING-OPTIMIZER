using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;
using EVODYX.Core.Models;

namespace EVODYX.App.ViewModels
{
    public partial class DashboardViewModel : ViewModelBase
    {
        private readonly ObservableCollection<double> _cpuHistory = new();
        private readonly ObservableCollection<double> _ramHistory = new();
        private const int MaxHistoryPoints = 60;

        public ISeries[] CpuSeries { get; set; } = Array.Empty<ISeries>();
        public Axis[] CpuYAxis { get; set; } = Array.Empty<Axis>();
        public Axis[] CpuXAxis { get; set; } = Array.Empty<Axis>();
        public ISeries[] RamSeries { get; set; } = Array.Empty<ISeries>();
        public Axis[] RamYAxis { get; set; } = Array.Empty<Axis>();
        public Axis[] RamXAxis { get; set; } = Array.Empty<Axis>();

        public DashboardViewModel()
        {
            for (int i = 0; i < MaxHistoryPoints; i++)
            {
                _cpuHistory.Add(0);
                _ramHistory.Add(0);
            }
        }

        public void UpdatePerformance(SystemPerformanceInfo performance)
        {
            _cpuHistory.Add(performance.CpuUsagePercent);
            if (_cpuHistory.Count > MaxHistoryPoints)
                _cpuHistory.RemoveAt(0);

            _ramHistory.Add(performance.RamUsagePercent);
            if (_ramHistory.Count > MaxHistoryPoints)
                _ramHistory.RemoveAt(0);
        }
    }
}