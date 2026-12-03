using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using EVODYX.Core.Interfaces;
using EVODYX.Core.Models;
using Microsoft.Extensions.Logging;

namespace EVODYX.Services.Detectors
{
    public class MSIAppPlayerDetector : IEmulatorDetector
    {
        private readonly ILogger<MSIAppPlayerDetector> _logger;
        private EmulatorState _currentState = EmulatorState.NotRunning;
        private EmulatorInfo? _currentEmulatorInfo;
        private Timer? _detectionTimer;

        public EmulatorType SupportedType => EmulatorType.MSIAppPlayer;

        public event EventHandler<EmulatorStateChangedEventArgs>? StateChanged;

        public MSIAppPlayerDetector(ILogger<MSIAppPlayerDetector> logger)
        {
            _logger = logger;
        }

        public async Task<EmulatorDetectionResult> DetectAsync()
        {
            try
            {
                var result = new EmulatorDetectionResult();
                var allDetected = new List<EmulatorInfo>();

                var msiProcesses = await FindMSIProcessesAsync();
                if (msiProcesses.Count > 0)
                {
                    var emulatorInfo = await BuildEmulatorInfoAsync(msiProcesses);
                    if (emulatorInfo != null)
                    {
                        allDetected.Add(emulatorInfo);
                        result.Emulator = emulatorInfo;
                        result.Success = true;
                    }
                }

                result.AllDetected = allDetected;
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error detecting MSI App Player");
                return new EmulatorDetectionResult
                {
                    Success = false,
                    ErrorMessage = ex.Message
                };
            }
        }

        public async Task<bool> IsRunningAsync()
        {
            var processes = await FindMSIProcessesAsync();
            return processes.Count > 0;
        }

        public async Task<EmulatorInfo?> GetEmulatorInfoAsync()
        {
            var processes = await FindMSIProcessesAsync();
            if (processes.Count == 0)
                return null;

            return await BuildEmulatorInfoAsync(processes);
        }

        public void StartMonitoring(int intervalMs = 5000)
        {
            _detectionTimer?.Dispose();
            _detectionTimer = new Timer(async _ => await CheckStateAsync(), null, 0, intervalMs);
        }

        public void StopMonitoring()
        {
            _detectionTimer?.Dispose();
            _detectionTimer = null;
        }

        private async Task CheckStateAsync()
        {
            try
            {
                var isRunning = await IsRunningAsync();
                var newState = isRunning ? EmulatorState.Running : EmulatorState.NotRunning;

                if (newState != _currentState)
                {
                    var previousState = _currentState;
                    _currentState = newState;

                    EmulatorInfo? emulatorInfo = null;
                    if (isRunning)
                    {
                        emulatorInfo = await GetEmulatorInfoAsync();
                        _currentEmulatorInfo = emulatorInfo;
                    }
                    else
                    {
                        _currentEmulatorInfo = null;
                    }

                    StateChanged?.Invoke(this, new EmulatorStateChangedEventArgs
                    {
                        EmulatorType = SupportedType,
                        PreviousState = previousState,
                        CurrentState = newState,
                        EmulatorInfo = emulatorInfo
                    });

                    _logger.LogInformation("MSI App Player state changed: {Previous} -> {Current}", previousState, newState);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking MSI App Player state");
            }
        }

        private async Task<List<Process>> FindMSIProcessesAsync()
        {
            var processes = new List<Process>();

            var processNames = new[]
            {
                "MSIAppPlayer",
                "MSI App Player",
                "AppPlayer",
                "Nox",
                "NoxVMHandle",
                "NoxAdb",
                "NoxKeyboard"
            };

            foreach (var name in processNames)
            {
                try
                {
                    var found = Process.GetProcessesByName(name);
                    processes.AddRange(found);
                }
                catch (Exception ex)
                {
                    _logger.LogDebug(ex, "Error getting processes for {Name}", name);
                }
            }

            return processes.DistinctBy(p => p.Id).ToList();
        }

        private async Task<EmulatorInfo?> BuildEmulatorInfoAsync(List<Process> processes)
        {
            try
            {
                var mainProcess = processes.FirstOrDefault(p =>
                    p.ProcessName.Contains("MSIAppPlayer", StringComparison.OrdinalIgnoreCase) ||
                    p.ProcessName.Contains("AppPlayer", StringComparison.OrdinalIgnoreCase) ||
                    p.ProcessName.Contains("Nox", StringComparison.OrdinalIgnoreCase));

                if (mainProcess == null)
                    mainProcess = processes.FirstOrDefault();

                if (mainProcess == null)
                    return null;

                var installPath = GetInstallPath(mainProcess);
                var version = GetVersion(mainProcess);

                var processInfos = new List<ProcessInfo>();
                long totalMemory = 0;

                foreach (var proc in processes)
                {
                    try
                    {
                        var procInfo = new ProcessInfo
                        {
                            ProcessId = proc.Id,
                            ProcessName = proc.ProcessName,
                            MainModulePath = GetMainModulePath(proc),
                            MemoryBytes = proc.WorkingSet64,
                            StartTime = proc.StartTime,
                            Priority = SafePriority(proc),
                            IsEmulatorProcess = IsEmulatorProcess(proc.ProcessName),
                            HasMainWindow = proc.MainWindowHandle != IntPtr.Zero,
                            WindowTitle = proc.MainWindowTitle
                        };

                        processInfos.Add(procInfo);
                        totalMemory += procInfo.MemoryBytes;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogDebug(ex, "Error getting info for process {Id}", proc.Id);
                    }
                }

                return new EmulatorInfo
                {
                    Type = EmulatorType.MSIAppPlayer,
                    Name = "MSIAppPlayer",
                    DisplayName = "MSI App Player",
                    ExecutablePath = mainProcess.MainModule?.FileName ?? string.Empty,
                    InstallPath = installPath,
                    Version = version,
                    Processes = processInfos,
                    State = _currentState,
                    LastDetectedAt = DateTime.Now,
                    TotalMemoryBytes = totalMemory,
                    Metadata = new Dictionary<string, object>
                    {
                        { "processCount", processes.Count },
                        { "mainProcessId", mainProcess.Id }
                    }
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error building MSI App Player emulator info");
                return null;
            }
        }

        private string GetInstallPath(Process process)
        {
            try
            {
                var modulePath = process.MainModule?.FileName;
                if (!string.IsNullOrEmpty(modulePath))
                {
                    var dir = Path.GetDirectoryName(modulePath);
                    while (dir != null &&
                           !Directory.GetFiles(dir, "MSIAppPlayer.exe").Any() &&
                           !Directory.GetFiles(dir, "AppPlayer.exe").Any() &&
                           !Directory.GetFiles(dir, "Nox.exe").Any())
                    {
                        var parent = Directory.GetParent(dir);
                        if (parent == null) break;
                        dir = parent.FullName;
                    }
                    return dir ?? string.Empty;
                }
            }
            catch { }
            return string.Empty;
        }

        private string GetVersion(Process process)
        {
            try
            {
                var modulePath = process.MainModule?.FileName;
                if (!string.IsNullOrEmpty(modulePath) && File.Exists(modulePath))
                {
                    var versionInfo = FileVersionInfo.GetVersionInfo(modulePath);
                    return versionInfo.FileVersion ?? string.Empty;
                }
            }
            catch { }
            return string.Empty;
        }

        private static System.Diagnostics.ProcessPriorityClass SafePriority(Process process)
        {
            try { return process.PriorityClass; }
            catch { return System.Diagnostics.ProcessPriorityClass.Normal; }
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

        private bool IsEmulatorProcess(string processName)
        {
            var emulatorProcessNames = new[]
            {
                "MSIAppPlayer", "AppPlayer", "Nox",
                "NoxVMHandle", "NoxAdb", "NoxKeyboard"
            };
            return emulatorProcessNames.Any(n =>
                processName.Contains(n, StringComparison.OrdinalIgnoreCase));
        }
    }
}