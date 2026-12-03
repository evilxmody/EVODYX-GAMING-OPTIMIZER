using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Management;
using System.Threading;
using System.Threading.Tasks;
using EVODYX.Core.Interfaces;
using EVODYX.Core.Models;
using EVODYX.Core.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EVODYX.Monitoring
{
    public class MonitoringService : IMonitoringService
    {
        private readonly ILogger<MonitoringService> _logger;
        private readonly IPerformanceHistory _performanceHistory;
        private readonly MonitoringSettings _settings;
        private Timer? _monitoringTimer;
        private PerformanceCounter? _cpuCounter;
        private PerformanceCounter? _ramCounter;
        private bool _isMonitoring = false;
        private readonly object _lock = new();
        private SystemPerformanceInfo? _lastPerformance;
        private GpuInfo[]? _cachedGpuInfo;
        private WindowsVersionInfo? _cachedWindowsVersion;

        public bool IsMonitoring => _isMonitoring;

        public TimeSpan UpdateInterval
        {
            get => _settings.Enabled ? TimeSpan.FromMilliseconds(_settings.UpdateIntervalMs) : TimeSpan.FromSeconds(1);
            set => _settings.UpdateIntervalMs = (int)value.TotalMilliseconds;
        }

        public event EventHandler<PerformanceUpdatedEventArgs>? PerformanceUpdated;
        public event EventHandler<AlertTriggeredEventArgs>? AlertTriggered;

        public MonitoringService(
            ILogger<MonitoringService> logger,
            IPerformanceHistory performanceHistory,
            IOptions<EVODYXConfiguration> config)
        {
            _logger = logger;
            _performanceHistory = performanceHistory;
            _settings = config.Value.Monitoring;
        }

        public async Task StartAsync()
        {
            if (_isMonitoring) return;

            try
            {
                InitializeCounters();
                _cachedGpuInfo = await GetGpuInfoInternalAsync();
                _cachedWindowsVersion = await GetWindowsVersionInternalAsync();

                _isMonitoring = true;
                _monitoringTimer = new Timer(async _ => await UpdatePerformanceAsync(), null,
                    TimeSpan.Zero, UpdateInterval);

                _logger.LogInformation("Monitoring service started");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to start monitoring service");
                throw;
            }
        }

        public async Task StopAsync()
        {
            if (!_isMonitoring) return;

            _isMonitoring = false;
            _monitoringTimer?.Dispose();
            _monitoringTimer = null;

            _cpuCounter?.Dispose();
            _ramCounter?.Dispose();

            _logger.LogInformation("Monitoring service stopped");
        }

        public async Task<SystemPerformanceInfo> GetCurrentPerformanceAsync()
        {
            if (_lastPerformance != null)
                return _lastPerformance;

            return await UpdatePerformanceAsync();
        }

        public async Task<GpuInfo[]> GetGpuInfoAsync()
        {
            if (_cachedGpuInfo != null)
                return _cachedGpuInfo;

            _cachedGpuInfo = await GetGpuInfoInternalAsync();
            return _cachedGpuInfo;
        }

        public async Task<WindowsVersionInfo> GetWindowsVersionAsync()
        {
            if (_cachedWindowsVersion != null)
                return _cachedWindowsVersion;

            _cachedWindowsVersion = await GetWindowsVersionInternalAsync();
            return _cachedWindowsVersion;
        }

        private void InitializeCounters()
        {
            try
            {
                _cpuCounter = new PerformanceCounter("Processor", "% Processor Time", "_Total", true);
                _ramCounter = new PerformanceCounter("Memory", "Available MBytes", true);

                _cpuCounter.NextValue();
                _ramCounter.NextValue();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to initialize performance counters");
            }
        }

        private async Task<SystemPerformanceInfo> UpdatePerformanceAsync()
        {
            try
            {
                var performance = new SystemPerformanceInfo
                {
                    Timestamp = DateTime.Now
                };

                performance.CpuUsagePercent = GetCpuUsage();
                performance.GpuUsagePercent = await GetGpuUsageAsync();
                performance.TotalRamBytes = GetTotalRam();
                performance.AvailableRamBytes = GetAvailableRam();
                performance.CpuTemperatureCelsius = await GetCpuTemperatureAsync();
                performance.GpuTemperatureCelsius = await GetGpuTemperatureAsync();
                performance.CpuName = GetCpuName();
                performance.GpuName = _cachedGpuInfo?.FirstOrDefault()?.Name;
                performance.LogicalProcessorCount = Environment.ProcessorCount;
                performance.PhysicalProcessorCount = GetPhysicalProcessorCount();

                _lastPerformance = performance;
                _performanceHistory.AddSample(performance);

                CheckAlerts(performance);

                PerformanceUpdated?.Invoke(this, new PerformanceUpdatedEventArgs { Performance = performance });

                return performance;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating performance");
                return _lastPerformance ?? new SystemPerformanceInfo { Timestamp = DateTime.Now };
            }
        }

        private double GetCpuUsage()
        {
            try
            {
                if (_cpuCounter != null)
                    return Math.Round(_cpuCounter.NextValue(), 1);
            }
            catch { }
            return 0;
        }

        private async Task<double> GetGpuUsageAsync()
        {
            try
            {
                var query = "SELECT LoadPercentage FROM Win32_GPU";
                using var searcher = new ManagementObjectSearcher(query);
                foreach (ManagementObject obj in searcher.Get())
                {
                    var load = obj["LoadPercentage"];
                    if (load != null)
                        return Convert.ToDouble(load);
                }
            }
            catch { }
            return 0;
        }

        private long GetTotalRam()
        {
            try
            {
                var query = "SELECT TotalVisibleMemorySize FROM Win32_OperatingSystem";
                using var searcher = new ManagementObjectSearcher(query);
                foreach (ManagementObject obj in searcher.Get())
                {
                    var kb = Convert.ToInt64(obj["TotalVisibleMemorySize"]);
                    return kb * 1024;
                }
            }
            catch { }
            return 0;
        }

        private long GetAvailableRam()
        {
            try
            {
                if (_ramCounter != null)
                {
                    var mb = _ramCounter.NextValue();
                    return (long)(mb * 1024 * 1024);
                }

                var query = "SELECT FreePhysicalMemory FROM Win32_OperatingSystem";
                using var searcher = new ManagementObjectSearcher(query);
                foreach (ManagementObject obj in searcher.Get())
                {
                    var kb = Convert.ToInt64(obj["FreePhysicalMemory"]);
                    return kb * 1024;
                }
            }
            catch { }
            return 0;
        }

        private async Task<double?> GetCpuTemperatureAsync()
        {
            if (!_settings.ShowCpuTemperature) return null;

            try
            {
                var query = "SELECT CurrentTemperature FROM Win32_TemperatureProbe WHERE Name LIKE '%CPU%'";
                using var searcher = new ManagementObjectSearcher(query);
                foreach (ManagementObject obj in searcher.Get())
                {
                    var temp = obj["CurrentTemperature"];
                    if (temp != null)
                    {
                        var kelvin = Convert.ToDouble(temp);
                        return Math.Round(kelvin - 273.15, 1);
                    }
                }

                var query2 = "SELECT * FROM MSAcpi_ThermalZoneTemperature";
                using var searcher2 = new ManagementObjectSearcher("root\\wmi", query2);
                foreach (ManagementObject obj in searcher2.Get())
                {
                    var temp = obj["CurrentTemperature"];
                    if (temp != null)
                    {
                        var tenthKelvin = Convert.ToInt64(temp);
                        return Math.Round((tenthKelvin / 10.0) - 273.15, 1);
                    }
                }
            }
            catch { }
            return null;
        }

        private async Task<double?> GetGpuTemperatureAsync()
        {
            if (!_settings.ShowGpuTemperature) return null;

            try
            {
                var query = "SELECT * FROM Win32_GPU WHERE AdapterRAM IS NOT NULL";
                using var searcher = new ManagementObjectSearcher(query);
                foreach (ManagementObject obj in searcher.Get())
                {
                    var temp = obj["CurrentTemperature"];
                    if (temp != null)
                    {
                        return Convert.ToDouble(temp);
                    }
                }
            }
            catch { }
            return null;
        }

        private string GetCpuName()
        {
            try
            {
                var query = "SELECT Name FROM Win32_Processor";
                using var searcher = new ManagementObjectSearcher(query);
                foreach (ManagementObject obj in searcher.Get())
                {
                    return obj["Name"]?.ToString()?.Trim() ?? "Unknown CPU";
                }
            }
            catch { }
            return "Unknown CPU";
        }

        private int GetPhysicalProcessorCount()
        {
            try
            {
                var query = "SELECT NumberOfCores FROM Win32_Processor";
                using var searcher = new ManagementObjectSearcher(query);
                int total = 0;
                foreach (ManagementObject obj in searcher.Get())
                {
                    total += Convert.ToInt32(obj["NumberOfCores"]);
                }
                return total > 0 ? total : Environment.ProcessorCount;
            }
            catch { }
            return Environment.ProcessorCount;
        }

        private async Task<GpuInfo[]> GetGpuInfoInternalAsync()
        {
            var gpus = new List<GpuInfo>();

            try
            {
                var query = "SELECT * FROM Win32_VideoController";
                using var searcher = new ManagementObjectSearcher(query);
                foreach (ManagementObject obj in searcher.Get())
                {
                    var gpu = new GpuInfo
                    {
                        Name = obj["Name"]?.ToString()?.Trim() ?? "Unknown GPU",
                        AdapterRam = FormatBytes(Convert.ToInt64(obj["AdapterRAM"] ?? 0)),
                        DriverVersion = obj["DriverVersion"]?.ToString() ?? "Unknown",
                        DriverDate = obj["DriverDate"]?.ToString() ?? "Unknown"
                    };

                    var name = gpu.Name.ToLowerInvariant();
                    gpu.IsNvidia = name.Contains("nvidia") || name.Contains("geforce") || name.Contains("quadro") || name.Contains("rtx") || name.Contains("gtx");
                    gpu.IsAmd = name.Contains("amd") || name.Contains("radeon") || name.Contains("rx ");
                    gpu.IsIntel = name.Contains("intel") || name.Contains("uhd") || name.Contains("iris") || name.Contains("arc");

                    gpus.Add(gpu);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error getting GPU info");
            }

            return gpus.ToArray();
        }

        private async Task<WindowsVersionInfo> GetWindowsVersionInternalAsync()
        {
            var info = new WindowsVersionInfo();

            try
            {
                var query = "SELECT * FROM Win32_OperatingSystem";
                using var searcher = new ManagementObjectSearcher(query);
                foreach (ManagementObject obj in searcher.Get())
                {
                    info.Version = obj["Version"]?.ToString() ?? "";
                    info.Build = obj["BuildNumber"]?.ToString() ?? "";
                    info.Edition = obj["Caption"]?.ToString() ?? "";
                }

                info.Is64Bit = Environment.Is64BitOperatingSystem;

                var versionParts = info.Version.Split('.');
                if (versionParts.Length >= 2)
                {
                    var major = int.Parse(versionParts[0]);
                    var minor = int.Parse(versionParts[1]);
                    var build = int.Parse(info.Build);

                    info.IsWindows10 = major == 10 && build < 22000;
                    info.IsWindows11 = major == 10 && build >= 22000;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error getting Windows version");
            }

            return info;
        }

        private void CheckAlerts(SystemPerformanceInfo performance)
        {
            var thresholds = _settings.AlertThresholds;

            if (performance.CpuUsagePercent >= thresholds.CpuUsagePercent)
            {
                AlertTriggered?.Invoke(this, new AlertTriggeredEventArgs
                {
                    MetricName = "CPU Usage",
                    CurrentValue = performance.CpuUsagePercent,
                    ThresholdValue = thresholds.CpuUsagePercent,
                    Severity = performance.CpuUsagePercent >= thresholds.CpuUsagePercent + 10 ? AlertSeverity.Critical : AlertSeverity.Warning
                });
            }

            if (performance.RamUsagePercent >= thresholds.RamUsagePercent)
            {
                AlertTriggered?.Invoke(this, new AlertTriggeredEventArgs
                {
                    MetricName = "RAM Usage",
                    CurrentValue = performance.RamUsagePercent,
                    ThresholdValue = thresholds.RamUsagePercent,
                    Severity = performance.RamUsagePercent >= thresholds.RamUsagePercent + 10 ? AlertSeverity.Critical : AlertSeverity.Warning
                });
            }

            if (performance.CpuTemperatureCelsius.HasValue && performance.CpuTemperatureCelsius.Value >= thresholds.CpuTemperatureCelsius)
            {
                AlertTriggered?.Invoke(this, new AlertTriggeredEventArgs
                {
                    MetricName = "CPU Temperature",
                    CurrentValue = performance.CpuTemperatureCelsius.Value,
                    ThresholdValue = thresholds.CpuTemperatureCelsius,
                    Severity = AlertSeverity.Critical
                });
            }

            if (performance.GpuTemperatureCelsius.HasValue && performance.GpuTemperatureCelsius.Value >= thresholds.GpuTemperatureCelsius)
            {
                AlertTriggered?.Invoke(this, new AlertTriggeredEventArgs
                {
                    MetricName = "GPU Temperature",
                    CurrentValue = performance.GpuTemperatureCelsius.Value,
                    ThresholdValue = thresholds.GpuTemperatureCelsius,
                    Severity = AlertSeverity.Critical
                });
            }
        }

        private string FormatBytes(long bytes)
        {
            string[] suffixes = { "B", "KB", "MB", "GB", "TB" };
            int i = 0;
            double value = bytes;
            while (value >= 1024 && i < suffixes.Length - 1)
            {
                value /= 1024;
                i++;
            }
            return $"{value:F1} {suffixes[i]}";
        }
    }
}