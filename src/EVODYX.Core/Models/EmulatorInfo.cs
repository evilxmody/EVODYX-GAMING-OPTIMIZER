using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace EVODYX.Core.Models
{
    public enum EmulatorType
    {
        Unknown,
        BlueStacks,
        MSIAppPlayer,
        GameLoop
    }

    public enum EmulatorState
    {
        NotRunning,
        Starting,
        Running,
        Stopping,
        Crashed
    }

    public class EmulatorInfo
    {
        public EmulatorType Type { get; set; } = EmulatorType.Unknown;
        public string Name { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string ExecutablePath { get; set; } = string.Empty;
        public string InstallPath { get; set; } = string.Empty;
        public string Version { get; set; } = string.Empty;
        public List<ProcessInfo> Processes { get; set; } = new();
        public EmulatorState State { get; set; } = EmulatorState.NotRunning;
        public DateTime? StartedAt { get; set; }
        public DateTime? LastDetectedAt { get; set; }
        public long TotalMemoryBytes { get; set; }
        public double CpuUsagePercent { get; set; }
        public bool IsGamingModeActive { get; set; }
        public Dictionary<string, object> Metadata { get; set; } = new();
    }

    public class ProcessInfo
    {
        public int ProcessId { get; set; }
        public string ProcessName { get; set; } = string.Empty;
        public string MainModulePath { get; set; } = string.Empty;
        public long MemoryBytes { get; set; }
        public double CpuUsagePercent { get; set; }
        public DateTime StartTime { get; set; }
        public ProcessPriorityClass Priority { get; set; }
        public bool IsEmulatorProcess { get; set; }
        public bool IsChildProcess { get; set; }
        public int ParentProcessId { get; set; }
        public string WindowTitle { get; set; } = string.Empty;
        public bool HasMainWindow { get; set; }
    }

    public class EmulatorDetectionResult
    {
        public bool Success { get; set; }
        public EmulatorInfo? Emulator { get; set; }
        public string? ErrorMessage { get; set; }
        public List<EmulatorInfo> AllDetected { get; set; } = new();
    }
}