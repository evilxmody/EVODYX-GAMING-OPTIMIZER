using System;

namespace EVODYX.Core.Models
{
    public class SystemPerformanceInfo
    {
        public double CpuUsagePercent { get; set; }
        public double GpuUsagePercent { get; set; }
        public long TotalRamBytes { get; set; }
        public long AvailableRamBytes { get; set; }
        public long UsedRamBytes => TotalRamBytes - AvailableRamBytes;
        public double RamUsagePercent => TotalRamBytes > 0 ? (double)UsedRamBytes / TotalRamBytes * 100 : 0;
        public double? CpuTemperatureCelsius { get; set; }
        public double? GpuTemperatureCelsius { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.Now;
        public string? CpuName { get; set; }
        public string? GpuName { get; set; }
        public int LogicalProcessorCount { get; set; }
        public int PhysicalProcessorCount { get; set; }
    }

    public class SystemPowerInfo
    {
        public string ActivePowerPlan { get; set; } = string.Empty;
        public string ActivePowerPlanGuid { get; set; } = string.Empty;
        public bool IsHighPerformance { get; set; }
        public bool IsUltimatePerformance { get; set; }
        public DateTime LastChanged { get; set; }
    }

    public class SystemFocusInfo
    {
        public bool FocusAssistEnabled { get; set; }
        public string FocusAssistMode { get; set; } = string.Empty;
        public bool NotificationsSuppressed { get; set; }
        public DateTime? SuppressedSince { get; set; }
    }

    public class WindowsVersionInfo
    {
        public string Version { get; set; } = string.Empty;
        public string Build { get; set; } = string.Empty;
        public bool IsWindows10 { get; set; }
        public bool IsWindows11 { get; set; }
        public bool Is64Bit { get; set; }
        public string Edition { get; set; } = string.Empty;
    }

    public class GpuInfo
    {
        public string Name { get; set; } = string.Empty;
        public string AdapterRam { get; set; } = string.Empty;
        public string DriverVersion { get; set; } = string.Empty;
        public string DriverDate { get; set; } = string.Empty;
        public bool IsNvidia { get; set; }
        public bool IsAmd { get; set; }
        public bool IsIntel { get; set; }
    }
}