using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using EVODYX.Core.Models;

namespace EVODYX.Core.Interfaces
{
    public interface IMonitoringService
    {
        bool IsMonitoring { get; }
        TimeSpan UpdateInterval { get; set; }
        Task StartAsync();
        Task StopAsync();
        Task<SystemPerformanceInfo> GetCurrentPerformanceAsync();
        Task<GpuInfo[]> GetGpuInfoAsync();
        Task<WindowsVersionInfo> GetWindowsVersionAsync();
        event EventHandler<PerformanceUpdatedEventArgs> PerformanceUpdated;
        event EventHandler<AlertTriggeredEventArgs> AlertTriggered;
    }

    public class PerformanceUpdatedEventArgs : EventArgs
    {
        public SystemPerformanceInfo Performance { get; set; } = new();
    }

    public class AlertTriggeredEventArgs : EventArgs
    {
        public string MetricName { get; set; } = string.Empty;
        public double CurrentValue { get; set; }
        public double ThresholdValue { get; set; }
        public AlertSeverity Severity { get; set; }
    }

    public enum AlertSeverity
    {
        Info,
        Warning,
        Critical
    }

    public interface IPerformanceHistory
    {
        void AddSample(SystemPerformanceInfo sample);
        List<SystemPerformanceInfo> GetHistory(int maxSamples = 60);
        List<SystemPerformanceInfo> GetHistorySince(DateTime since);
        void Clear();
    }
}