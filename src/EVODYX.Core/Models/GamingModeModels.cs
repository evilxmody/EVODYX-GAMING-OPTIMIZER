using System;
using System.Collections.Generic;
using System.Diagnostics;
using EVODYX.Core.Models;

namespace EVODYX.Core.Models
{
    public enum GamingModeState
    {
        Inactive,
        Activating,
        Active,
        Deactivating,
        Restoring
    }

    public class GamingModeSession
    {
        public string SessionId { get; set; } = Guid.NewGuid().ToString();
        public EmulatorInfo? Emulator { get; set; }
        public GamingModeState State { get; set; } = GamingModeState.Inactive;
        public DateTime StartedAt { get; set; }
        public DateTime? EndedAt { get; set; }
        public TimeSpan Duration => EndedAt.HasValue ? EndedAt.Value - StartedAt : DateTime.Now - StartedAt;
        public List<SuspendedProcessRecord> SuspendedProcesses { get; set; } = new();
        public List<SystemSettingRecord> ModifiedSettings { get; set; } = new();
        public SessionStatistics Statistics { get; set; } = new();
        public bool WasCleanExit { get; set; } = false;
        public string? ExitReason { get; set; }
    }

    public class SuspendedProcessRecord
    {
        public int ProcessId { get; set; }
        public string ProcessName { get; set; } = string.Empty;
        public DateTime SuspendedAt { get; set; }
        public DateTime? ResumedAt { get; set; }
        public bool WasResumed { get; set; } = false;
        public string? ResumeError { get; set; }
        public ProcessPriorityClass OriginalPriority { get; set; }
    }

    public class SystemSettingRecord
    {
        public string SettingName { get; set; } = string.Empty;
        public string SettingPath { get; set; } = string.Empty;
        public object? OriginalValue { get; set; }
        public object? NewValue { get; set; }
        public DateTime ModifiedAt { get; set; }
        public bool WasRestored { get; set; } = false;
        public DateTime? RestoredAt { get; set; }
        public string? RestoreError { get; set; }
    }

    public class SessionStatistics
    {
        public double AverageCpuUsage { get; set; }
        public double PeakCpuUsage { get; set; }
        public double AverageRamUsage { get; set; }
        public double PeakRamUsage { get; set; }
        public double? AverageGpuUsage { get; set; }
        public double? PeakGpuUsage { get; set; }
        public int ProcessesSuspended { get; set; }
        public int ProcessesResumed { get; set; }
        public int SettingsModified { get; set; }
        public int SettingsRestored { get; set; }
        public int ErrorsEncountered { get; set; }
    }

    public class GamingModeResult
    {
        public bool Success { get; set; }
        public GamingModeSession? Session { get; set; }
        public string? ErrorMessage { get; set; }
        public List<string> Warnings { get; set; } = new();
    }
}
