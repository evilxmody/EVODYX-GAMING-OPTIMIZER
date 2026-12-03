using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using EVODYX.Core.Interfaces;
using EVODYX.Core.Models;
using EVODYX.Core.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EVODYX.ProcessManager
{
    public class ProcessManager : IProcessManager
    {
        private readonly ILogger<ProcessManager> _logger;
        private readonly IProcessFilter _processFilter;
        private readonly ProcessManagerSettings _settings;
        private readonly Dictionary<int, SuspendedProcessInfo> _suspendedProcesses = new();
        private readonly object _lock = new();

        public event EventHandler<ProcessStateChangedEventArgs>? ProcessStateChanged;

        public ProcessManager(
            ILogger<ProcessManager> logger,
            IProcessFilter processFilter,
            IOptions<EVODYXConfiguration> config)
        {
            _logger = logger;
            _processFilter = processFilter;
            _settings = config.Value.ProcessManager;
        }

        public async Task<List<ProcessInfo>> GetRunningProcessesAsync()
        {
            return await Task.Run(() =>
            {
                var processes = new List<ProcessInfo>();
                var allProcesses = Process.GetProcesses();

                foreach (var proc in allProcesses)
                {
                    try
                    {
                        var info = new ProcessInfo
                        {
                            ProcessId = proc.Id,
                            ProcessName = proc.ProcessName,
                            MainModulePath = GetMainModulePath(proc),
                            MemoryBytes = proc.WorkingSet64,
                            StartTime = proc.StartTime,
                            Priority = SafePriority(proc),
                            HasMainWindow = proc.MainWindowHandle != IntPtr.Zero,
                            WindowTitle = proc.MainWindowTitle
                        };

                        info.IsEmulatorProcess = _processFilter.IsEmulatorProcess(proc.ProcessName);
                        info.IsChildProcess = false;

                        processes.Add(info);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogDebug(ex, "Error getting info for process {Id}", proc.Id);
                    }
                }

                return processes.OrderByDescending(p => p.MemoryBytes).ToList();
            });
        }

        public async Task<List<ProcessInfo>> GetProcessesByNameAsync(string processName)
        {
            return await Task.Run(() =>
            {
                var processes = new List<ProcessInfo>();
                try
                {
                    var found = Process.GetProcessesByName(processName);
                    foreach (var proc in found)
                    {
                        try
                        {
                            processes.Add(new ProcessInfo
                            {
                                ProcessId = proc.Id,
                                ProcessName = proc.ProcessName,
                                MainModulePath = GetMainModulePath(proc),
                                MemoryBytes = proc.WorkingSet64,
                                StartTime = proc.StartTime,
                                Priority = SafePriority(proc),
                                HasMainWindow = proc.MainWindowHandle != IntPtr.Zero,
                                WindowTitle = proc.MainWindowTitle,
                                IsEmulatorProcess = _processFilter.IsEmulatorProcess(proc.ProcessName)
                            });
                        }
                        catch { }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogDebug(ex, "Error getting processes by name {Name}", processName);
                }
                return processes;
            });
        }

        public async Task<ProcessSuspendResult> SuspendProcessAsync(int processId)
        {
            return await Task.Run(() =>
            {
                lock (_lock)
                {
                    if (_suspendedProcesses.ContainsKey(processId))
                    {
                        return new ProcessSuspendResult
                        {
                            Success = false,
                            ProcessId = processId,
                            ErrorMessage = "Process already suspended"
                        };
                    }

                    try
                    {
                        var process = Process.GetProcessById(processId);
                        var processName = process.ProcessName;

                        if (!_processFilter.CanSafelySuspend(processId, processName, _settings))
                        {
                            return new ProcessSuspendResult
                            {
                                Success = false,
                                ProcessId = processId,
                                ProcessName = processName,
                                ErrorMessage = "Process cannot be safely suspended (protected)"
                            };
                        }

                        var originalPriority = process.BasePriority;
                        var suspendedChildren = new List<int>();

                        if (SuspendProcessNative(processId))
                        {
                            var suspendedInfo = new SuspendedProcessInfo
                            {
                                ProcessId = processId,
                                ProcessName = processName,
                                OriginalPriority = (ProcessPriorityClass)originalPriority,
                                SuspendedAt = DateTime.Now
                            };

                            _suspendedProcesses[processId] = suspendedInfo;

                            OnProcessStateChanged(processId, processName, ProcessState.Running, ProcessState.Suspended);

                            _logger.LogInformation("Suspended process {ProcessId} ({ProcessName})", processId, processName);

                            return new ProcessSuspendResult
                            {
                                Success = true,
                                ProcessId = processId,
                                ProcessName = processName,
                                SuspendedChildProcessIds = suspendedChildren
                            };
                        }
                        else
                        {
                            return new ProcessSuspendResult
                            {
                                Success = false,
                                ProcessId = processId,
                                ProcessName = processName,
                                ErrorMessage = "Failed to suspend process (native call failed)"
                            };
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error suspending process {ProcessId}", processId);
                        return new ProcessSuspendResult
                        {
                            Success = false,
                            ProcessId = processId,
                            ErrorMessage = ex.Message
                        };
                    }
                }
            });
        }

        public async Task<ProcessResumeResult> ResumeProcessAsync(int processId)
        {
            return await Task.Run(() =>
            {
                lock (_lock)
                {
                    if (!_suspendedProcesses.TryGetValue(processId, out var suspendedInfo))
                    {
                        return new ProcessResumeResult
                        {
                            Success = false,
                            ProcessId = processId,
                            ErrorMessage = "Process was not suspended by this manager"
                        };
                    }

                    try
                    {
                        if (ResumeProcessNative(processId))
                        {
                            suspendedInfo.ResumedAt = DateTime.Now;
                            suspendedInfo.WasResumed = true;

                            OnProcessStateChanged(processId, suspendedInfo.ProcessName, ProcessState.Suspended, ProcessState.Running);

                            _suspendedProcesses.Remove(processId);

                            _logger.LogInformation("Resumed process {ProcessId} ({ProcessName})", processId, suspendedInfo.ProcessName);

                            return new ProcessResumeResult
                            {
                                Success = true,
                                ProcessId = processId,
                                ProcessName = suspendedInfo.ProcessName,
                                ResumedChildProcessIds = new List<int>()
                            };
                        }
                        else
                        {
                            suspendedInfo.ResumeError = "Failed to resume process (native call failed)";
                            return new ProcessResumeResult
                            {
                                Success = false,
                                ProcessId = processId,
                                ProcessName = suspendedInfo.ProcessName,
                                ErrorMessage = "Failed to resume process (native call failed)"
                            };
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error resuming process {ProcessId}", processId);
                        suspendedInfo.ResumeError = ex.Message;
                        return new ProcessResumeResult
                        {
                            Success = false,
                            ProcessId = processId,
                            ProcessName = suspendedInfo.ProcessName,
                            ErrorMessage = ex.Message
                        };
                    }
                }
            });
        }

        public async Task<ProcessSuspendResult> SuspendProcessTreeAsync(int rootProcessId)
        {
            return await Task.Run(() =>
            {
                var suspendedChildren = new List<int>();

                try
                {
                    var children = GetChildProcesses(rootProcessId);
                    foreach (var childId in children)
                    {
                        var result = SuspendProcessAsync(childId).Result;
                        if (result.Success)
                        {
                            suspendedChildren.Add(childId);
                        }
                    }

                    var rootResult = SuspendProcessAsync(rootProcessId).Result;
                    if (rootResult.Success)
                    {
                        suspendedChildren.Insert(0, rootProcessId);
                    }

                    return new ProcessSuspendResult
                    {
                        Success = rootResult.Success,
                        ProcessId = rootProcessId,
                        ProcessName = rootResult.ProcessName,
                        ErrorMessage = rootResult.ErrorMessage,
                        SuspendedChildProcessIds = suspendedChildren
                    };
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error suspending process tree {ProcessId}", rootProcessId);
                    return new ProcessSuspendResult
                    {
                        Success = false,
                        ProcessId = rootProcessId,
                        ErrorMessage = ex.Message
                    };
                }
            });
        }

        public async Task<ProcessResumeResult> ResumeProcessTreeAsync(int rootProcessId)
        {
            return await Task.Run(() =>
            {
                var resumedChildren = new List<int>();

                try
                {
                    lock (_lock)
                    {
                        var suspendedKeys = _suspendedProcesses.Keys.Where(k =>
                            IsChildOf(k, rootProcessId) || k == rootProcessId).ToList();

                        foreach (var pid in suspendedKeys)
                        {
                            var result = ResumeProcessAsync(pid).Result;
                            if (result.Success)
                            {
                                resumedChildren.Add(pid);
                            }
                        }
                    }

                    return new ProcessResumeResult
                    {
                        Success = resumedChildren.Count > 0,
                        ProcessId = rootProcessId,
                        ResumedChildProcessIds = resumedChildren
                    };
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error resuming process tree {ProcessId}", rootProcessId);
                    return new ProcessResumeResult
                    {
                        Success = false,
                        ProcessId = rootProcessId,
                        ErrorMessage = ex.Message
                    };
                }
            });
        }

        public async Task<bool> IsProcessSuspendedAsync(int processId)
        {
            return await Task.Run(() =>
            {
                lock (_lock)
                {
                    return _suspendedProcesses.ContainsKey(processId);
                }
            });
        }

        public async Task<bool> IsCriticalProcessAsync(int processId)
        {
            return await Task.Run(() =>
            {
                try
                {
                    var process = Process.GetProcessById(processId);
                    return _processFilter.IsSystemCritical(processId, process.ProcessName);
                }
                catch
                {
                    return true;
                }
            });
        }

        public async Task<bool> CanSafelySuspendAsync(int processId)
        {
            return await Task.Run(() =>
            {
                try
                {
                    var process = Process.GetProcessById(processId);
                    return _processFilter.CanSafelySuspend(processId, process.ProcessName, _settings);
                }
                catch
                {
                    return false;
                }
            });
        }

        private static ProcessPriorityClass SafePriority(Process process)
        {
            try { return process.PriorityClass; }
            catch { return ProcessPriorityClass.Normal; }
        }

        public List<SuspendedProcessInfo> GetSuspendedProcesses()
        {
            lock (_lock)
            {
                return _suspendedProcesses.Values.ToList();
            }
        }

        public void ClearSuspendedTracking()
        {
            lock (_lock)
            {
                _suspendedProcesses.Clear();
            }
        }

        private bool SuspendProcessNative(int processId)
        {
            try
            {
                var handle = OpenProcess(PROCESS_SUSPEND_RESUME, false, processId);
                if (handle == IntPtr.Zero)
                {
                    var error = Marshal.GetLastWin32Error();
                    _logger.LogWarning("OpenProcess failed for {ProcessId}: {Error}", processId, error);
                    return false;
                }

                var result = NtSuspendProcess(handle);
                CloseHandle(handle);

                return result >= 0;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Native suspend failed for {ProcessId}", processId);
                return false;
            }
        }

        private bool ResumeProcessNative(int processId)
        {
            try
            {
                var handle = OpenProcess(PROCESS_SUSPEND_RESUME, false, processId);
                if (handle == IntPtr.Zero)
                {
                    var error = Marshal.GetLastWin32Error();
                    _logger.LogWarning("OpenProcess failed for {ProcessId}: {Error}", processId, error);
                    return false;
                }

                var result = NtResumeProcess(handle);
                CloseHandle(handle);

                return result >= 0;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Native resume failed for {ProcessId}", processId);
                return false;
            }
        }

        private List<int> GetChildProcesses(int parentProcessId)
        {
            var children = new List<int>();
            try
            {
                var query = $"SELECT ProcessId FROM Win32_Process WHERE ParentProcessId = {parentProcessId}";
                using var searcher = new System.Management.ManagementObjectSearcher(query);
                foreach (ManagementObject obj in searcher.Get())
                {
                    var pid = Convert.ToInt32(obj["ProcessId"]);
                    children.Add(pid);
                    children.AddRange(GetChildProcesses(pid));
                }
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "Error getting child processes for {ParentId}", parentProcessId);
            }
            return children;
        }

        private bool IsChildOf(int processId, int ancestorId)
        {
            try
            {
                var query = $"SELECT ParentProcessId FROM Win32_Process WHERE ProcessId = {processId}";
                using var searcher = new System.Management.ManagementObjectSearcher(query);
                foreach (ManagementObject obj in searcher.Get())
                {
                    var parentId = Convert.ToInt32(obj["ParentProcessId"]);
                    if (parentId == ancestorId)
                        return true;
                    if (parentId > 0)
                        return IsChildOf(parentId, ancestorId);
                }
            }
            catch { }
            return false;
        }

        private string GetMainModulePath(Process process)
        {
            try
            {
                return process.MainModule?.FileName ?? string.Empty;
            }
            catch
            {
                return string.Empty;
            }
        }

        private void OnProcessStateChanged(int processId, string processName, ProcessState previous, ProcessState current, string? error = null)
        {
            ProcessStateChanged?.Invoke(this, new ProcessStateChangedEventArgs
            {
                ProcessId = processId,
                ProcessName = processName,
                PreviousState = previous,
                CurrentState = current,
                ErrorMessage = error
            });
        }

        private const int PROCESS_SUSPEND_RESUME = 0x0800;

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(int dwDesiredAccess, bool bInheritHandle, int dwProcessId);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr hObject);

        [DllImport("ntdll.dll")]
        private static extern int NtSuspendProcess(IntPtr ProcessHandle);

        [DllImport("ntdll.dll")]
        private static extern int NtResumeProcess(IntPtr ProcessHandle);

        public class SuspendedProcessInfo
        {
            public int ProcessId { get; set; }
            public string ProcessName { get; set; } = string.Empty;
            public ProcessPriorityClass OriginalPriority { get; set; }
            public DateTime SuspendedAt { get; set; }
            public DateTime? ResumedAt { get; set; }
            public bool WasResumed { get; set; }
            public string? ResumeError { get; set; }
        }
    }
}