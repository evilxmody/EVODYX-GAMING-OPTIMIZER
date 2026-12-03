using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using EVODYX.Core.Models;

namespace EVODYX.Core.Interfaces
{
    public interface IProcessManager
    {
        Task<List<ProcessInfo>> GetRunningProcessesAsync();
        Task<List<ProcessInfo>> GetProcessesByNameAsync(string processName);
        Task<ProcessSuspendResult> SuspendProcessAsync(int processId);
        Task<ProcessResumeResult> ResumeProcessAsync(int processId);
        Task<ProcessSuspendResult> SuspendProcessTreeAsync(int rootProcessId);
        Task<ProcessResumeResult> ResumeProcessTreeAsync(int rootProcessId);
        Task<bool> IsProcessSuspendedAsync(int processId);
        Task<bool> IsCriticalProcessAsync(int processId);
        Task<bool> CanSafelySuspendAsync(int processId);
        event EventHandler<ProcessStateChangedEventArgs>? ProcessStateChanged;
    }

    public class ProcessStateChangedEventArgs : EventArgs
    {
        public int ProcessId { get; set; }
        public string ProcessName { get; set; } = string.Empty;
        public ProcessState PreviousState { get; set; }
        public ProcessState CurrentState { get; set; }
        public string? ErrorMessage { get; set; }
    }

    public enum ProcessState
    {
        Running,
        Suspended,
        Resuming,
        Error
    }

    public class ProcessSuspendResult
    {
        public bool Success { get; set; }
        public int ProcessId { get; set; }
        public string ProcessName { get; set; } = string.Empty;
        public string? ErrorMessage { get; set; }
        public List<int> SuspendedChildProcessIds { get; set; } = new();
    }

    public class ProcessResumeResult
    {
        public bool Success { get; set; }
        public int ProcessId { get; set; }
        public string ProcessName { get; set; } = string.Empty;
        public string? ErrorMessage { get; set; }
        public List<int> ResumedChildProcessIds { get; set; } = new();
    }

    public interface IProcessFilter
    {
        bool IsWhitelisted(string processName);
        bool IsBlacklisted(string processName);
        bool IsSystemCritical(int processId, string processName);
        bool IsSecurityProcess(int processId, string processName);
        bool IsGraphicsProcess(int processId, string processName);
        bool IsAudioProcess(int processId, string processName);
        bool IsNetworkProcess(int processId, string processName);
        bool IsInputProcess(int processId, string processName);
        bool IsSelfProcess(int processId);
        bool IsEmulatorProcess(string processName);
        bool CanSafelySuspend(int processId, string processName, EVODYX.Core.Configuration.ProcessManagerSettings settings);
    }
}