using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using EVODYX.Core.Interfaces;
using EVODYX.Core.Models;
using EVODYX.Core.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Win32;

namespace EVODYX.Services
{
    public class OptimizationService : IOptimizationService
    {
        private readonly ILogger<OptimizationService> _logger;
        private readonly GamingModeSettings _gamingSettings;
        private readonly Dictionary<OptimizationType, object?> _previousValues = new();
        private readonly object _lock = new();

        public event EventHandler<OptimizationChangedEventArgs>? OptimizationChanged;

        public OptimizationService(
            ILogger<OptimizationService> logger,
            IOptions<EVODYXConfiguration> config)
        {
            _logger = logger;
            _gamingSettings = config.Value.GamingMode;
        }

        public async Task<OptimizationResult> ApplyOptimizationAsync(OptimizationType type)
        {
            return await Task.Run(() =>
            {
                try
                {
                    return type switch
                    {
                        OptimizationType.PowerPlan => ApplyPowerPlanOptimization(),
                        OptimizationType.FocusAssist => ApplyFocusAssistOptimization(),
                        OptimizationType.GameMode => ApplyGameModeOptimization(),
                        OptimizationType.StartupApps => ApplyStartupAppsOptimization(),
                        OptimizationType.TempFiles => ApplyTempFilesOptimization(),
                        OptimizationType.BackgroundApps => ApplyBackgroundAppsOptimization(),
                        OptimizationType.NetworkOptimization => ApplyNetworkOptimization(),
                        OptimizationType.NvidiaSettings => ApplyNvidiaOptimization(),
                        _ => new OptimizationResult { Success = false, Type = type, ErrorMessage = "Unknown optimization type" }
                    };
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error applying optimization {Type}", type);
                    return new OptimizationResult { Success = false, Type = type, ErrorMessage = ex.Message };
                }
            });
        }

        public async Task<OptimizationResult> RevertOptimizationAsync(OptimizationType type)
        {
            return await Task.Run(() =>
            {
                try
                {
                    lock (_lock)
                    {
                        if (!_previousValues.TryGetValue(type, out var previousValue))
                        {
                            return new OptimizationResult
                            {
                                Success = false,
                                Type = type,
                                ErrorMessage = "No previous value stored for this optimization"
                            };
                        }

                        var result = type switch
                        {
                            OptimizationType.PowerPlan => RevertPowerPlanOptimization(previousValue),
                            OptimizationType.FocusAssist => RevertFocusAssistOptimization(previousValue),
                            OptimizationType.GameMode => RevertGameModeOptimization(previousValue),
                            OptimizationType.StartupApps => RevertStartupAppsOptimization(previousValue),
                            OptimizationType.TempFiles => new OptimizationResult { Success = true, Type = type, PreviousValue = previousValue, NewValue = "N/A (cleanup not reversible)" },
                            OptimizationType.BackgroundApps => RevertBackgroundAppsOptimization(previousValue),
                            OptimizationType.NetworkOptimization => RevertNetworkOptimization(previousValue),
                            OptimizationType.NvidiaSettings => RevertNvidiaOptimization(previousValue),
                            _ => new OptimizationResult { Success = false, Type = type, ErrorMessage = "Unknown optimization type" }
                        };

                        if (result.Success)
                        {
                            _previousValues.Remove(type);
                        }

                        return result;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error reverting optimization {Type}", type);
                    return new OptimizationResult { Success = false, Type = type, ErrorMessage = ex.Message };
                }
            });
        }

        public async Task<OptimizationStatus> GetOptimizationStatusAsync(OptimizationType type)
        {
            return await Task.Run(() =>
            {
                lock (_lock)
                {
                    var isApplied = _previousValues.ContainsKey(type);
                    return new OptimizationStatus
                    {
                        Type = type,
                        IsApplied = isApplied,
                        CurrentValue = isApplied ? "Optimized" : "Default",
                        DefaultValue = "System Default",
                        Description = GetOptimizationDescription(type),
                        RequiresAdmin = RequiresAdmin(type),
                        RequiresRestart = RequiresRestart(type)
                    };
                }
            });
        }

        public async Task<List<OptimizationStatus>> GetAllOptimizationStatusesAsync()
        {
            var statuses = new List<OptimizationStatus>();
            var types = Enum.GetValues<OptimizationType>();

            foreach (var type in types)
            {
                statuses.Add(await GetOptimizationStatusAsync(type));
            }

            return statuses;
        }

        private OptimizationResult ApplyPowerPlanOptimization()
        {
            var currentPlan = GetActivePowerPlanGuid();
            var targetPlan = GetPowerPlanGuid(_gamingSettings.PreferredPowerPlan);

            lock (_lock)
            {
                _previousValues[OptimizationType.PowerPlan] = currentPlan;
            }

            if (string.IsNullOrEmpty(targetPlan))
            {
                return new OptimizationResult
                {
                    Success = false,
                    Type = OptimizationType.PowerPlan,
                    ErrorMessage = $"Power plan '{_gamingSettings.PreferredPowerPlan}' not found",
                    PreviousValue = currentPlan
                };
            }

            var psi = new ProcessStartInfo
            {
                FileName = "powercfg.exe",
                Arguments = $"/setactive {targetPlan}",
                UseShellExecute = false,
                CreateNoWindow = true
            };

            var proc = Process.Start(psi);
            if (proc != null)
            {
                proc.WaitForExit();
                if (proc.ExitCode == 0)
                {
                    return new OptimizationResult
                    {
                        Success = true,
                        Type = OptimizationType.PowerPlan,
                        PreviousValue = currentPlan,
                        NewValue = _gamingSettings.PreferredPowerPlan
                    };
                }
            }

            return new OptimizationResult
            {
                Success = false,
                Type = OptimizationType.PowerPlan,
                ErrorMessage = "Failed to set power plan",
                PreviousValue = currentPlan
            };
        }

        private OptimizationResult RevertPowerPlanOptimization(object? previousValue)
        {
            var previousGuid = previousValue as string;
            if (string.IsNullOrEmpty(previousGuid))
            {
                return new OptimizationResult
                {
                    Success = false,
                    Type = OptimizationType.PowerPlan,
                    ErrorMessage = "No previous power plan GUID stored"
                };
            }

            var psi = new ProcessStartInfo
            {
                FileName = "powercfg.exe",
                Arguments = $"/setactive {previousGuid}",
                UseShellExecute = false,
                CreateNoWindow = true
            };

            var proc = Process.Start(psi);
            if (proc != null)
            {
                proc.WaitForExit();
                if (proc.ExitCode == 0)
                {
                    return new OptimizationResult
                    {
                        Success = true,
                        Type = OptimizationType.PowerPlan,
                        PreviousValue = previousValue,
                        NewValue = GetActivePowerPlanName()
                    };
                }
            }

            return new OptimizationResult
            {
                Success = false,
                Type = OptimizationType.PowerPlan,
                ErrorMessage = "Failed to restore power plan",
                PreviousValue = previousValue
            };
        }

        private OptimizationResult ApplyFocusAssistOptimization()
        {
            var currentState = GetFocusAssistState();

            lock (_lock)
            {
                _previousValues[OptimizationType.FocusAssist] = currentState;
            }

            try
            {
                using var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Notifications\Settings", true);
                if (key != null)
                {
                    key.SetValue("NOC_GAME_DND", 1, RegistryValueKind.DWord);
                    key.SetValue("NOC_DND", 1, RegistryValueKind.DWord);
                }

                return new OptimizationResult
                {
                    Success = true,
                    Type = OptimizationType.FocusAssist,
                    PreviousValue = currentState,
                    NewValue = "Focus Assist Enabled (Alarms Only)"
                };
            }
            catch (Exception ex)
            {
                return new OptimizationResult
                {
                    Success = false,
                    Type = OptimizationType.FocusAssist,
                    ErrorMessage = ex.Message,
                    PreviousValue = currentState
                };
            }
        }

        private OptimizationResult RevertFocusAssistOptimization(object? previousValue)
        {
            var previousState = previousValue as string ?? "Off";

            try
            {
                using var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Notifications\Settings", true);
                if (key != null)
                {
                    key.SetValue("NOC_GAME_DND", 0, RegistryValueKind.DWord);
                    key.SetValue("NOC_DND", 0, RegistryValueKind.DWord);
                }

                return new OptimizationResult
                {
                    Success = true,
                    Type = OptimizationType.FocusAssist,
                    PreviousValue = previousValue,
                    NewValue = previousState
                };
            }
            catch (Exception ex)
            {
                return new OptimizationResult
                {
                    Success = false,
                    Type = OptimizationType.FocusAssist,
                    ErrorMessage = ex.Message,
                    PreviousValue = previousValue
                };
            }
        }

        private OptimizationResult ApplyGameModeOptimization()
        {
            var currentState = GetGameModeState();

            lock (_lock)
            {
                _previousValues[OptimizationType.GameMode] = currentState;
            }

            try
            {
                using var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\GameBar", true);
                if (key != null)
                {
                    key.SetValue("AutoGameModeEnabled", 1, RegistryValueKind.DWord);
                    key.SetValue("GameModeEnabled", 1, RegistryValueKind.DWord);
                }

                using var key2 = Registry.LocalMachine.CreateSubKey(@"SOFTWARE\Microsoft\GameBar", true);
                if (key2 != null)
                {
                    key2.SetValue("AllowAutoGameMode", 1, RegistryValueKind.DWord);
                }

                return new OptimizationResult
                {
                    Success = true,
                    Type = OptimizationType.GameMode,
                    PreviousValue = currentState,
                    NewValue = "Game Mode Enabled"
                };
            }
            catch (Exception ex)
            {
                return new OptimizationResult
                {
                    Success = false,
                    Type = OptimizationType.GameMode,
                    ErrorMessage = ex.Message,
                    PreviousValue = currentState
                };
            }
        }

        private OptimizationResult RevertGameModeOptimization(object? previousValue)
        {
            var previousState = previousValue as string ?? "Off";

            try
            {
                using var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\GameBar", true);
                if (key != null)
                {
                    key.SetValue("AutoGameModeEnabled", 0, RegistryValueKind.DWord);
                    key.SetValue("GameModeEnabled", 0, RegistryValueKind.DWord);
                }

                return new OptimizationResult
                {
                    Success = true,
                    Type = OptimizationType.GameMode,
                    PreviousValue = previousValue,
                    NewValue = previousState
                };
            }
            catch (Exception ex)
            {
                return new OptimizationResult
                {
                    Success = false,
                    Type = OptimizationType.GameMode,
                    ErrorMessage = ex.Message,
                    PreviousValue = previousValue
                };
            }
        }

        private OptimizationResult ApplyStartupAppsOptimization()
        {
            var currentApps = GetStartupApps();

            lock (_lock)
            {
                _previousValues[OptimizationType.StartupApps] = currentApps;
            }

            try
            {
                var disabled = DisableNonEssentialStartupApps();
                return new OptimizationResult
                {
                    Success = true,
                    Type = OptimizationType.StartupApps,
                    PreviousValue = currentApps,
                    NewValue = $"Disabled {disabled} non-essential startup apps"
                };
            }
            catch (Exception ex)
            {
                return new OptimizationResult
                {
                    Success = false,
                    Type = OptimizationType.StartupApps,
                    ErrorMessage = ex.Message,
                    PreviousValue = currentApps
                };
            }
        }

        private OptimizationResult RevertStartupAppsOptimization(object? previousValue)
        {
            var previousApps = previousValue as List<string> ?? new();

            try
            {
                RestoreStartupApps(previousApps);
                return new OptimizationResult
                {
                    Success = true,
                    Type = OptimizationType.StartupApps,
                    PreviousValue = previousValue,
                    NewValue = "Startup apps restored"
                };
            }
            catch (Exception ex)
            {
                return new OptimizationResult
                {
                    Success = false,
                    Type = OptimizationType.StartupApps,
                    ErrorMessage = ex.Message,
                    PreviousValue = previousValue
                };
            }
        }

        private OptimizationResult ApplyTempFilesOptimization()
        {
            try
            {
                var cleaned = CleanTempFiles();
                return new OptimizationResult
                {
                    Success = true,
                    Type = OptimizationType.TempFiles,
                    PreviousValue = "N/A",
                    NewValue = $"Cleaned {cleaned} MB of temporary files"
                };
            }
            catch (Exception ex)
            {
                return new OptimizationResult
                {
                    Success = false,
                    Type = OptimizationType.TempFiles,
                    ErrorMessage = ex.Message
                };
            }
        }

        private OptimizationResult ApplyBackgroundAppsOptimization()
        {
            var currentState = GetBackgroundAppsState();

            lock (_lock)
            {
                _previousValues[OptimizationType.BackgroundApps] = currentState;
            }

            try
            {
                using var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications", true);
                if (key != null)
                {
                    key.SetValue("GlobalUserDisabled", 1, RegistryValueKind.DWord);
                }

                return new OptimizationResult
                {
                    Success = true,
                    Type = OptimizationType.BackgroundApps,
                    PreviousValue = currentState,
                    NewValue = "Background apps restricted"
                };
            }
            catch (Exception ex)
            {
                return new OptimizationResult
                {
                    Success = false,
                    Type = OptimizationType.BackgroundApps,
                    ErrorMessage = ex.Message,
                    PreviousValue = currentState
                };
            }
        }

        private OptimizationResult RevertBackgroundAppsOptimization(object? previousValue)
        {
            var previousState = previousValue as string ?? "Default";

            try
            {
                using var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications", true);
                if (key != null)
                {
                    key.SetValue("GlobalUserDisabled", 0, RegistryValueKind.DWord);
                }

                return new OptimizationResult
                {
                    Success = true,
                    Type = OptimizationType.BackgroundApps,
                    PreviousValue = previousValue,
                    NewValue = previousState
                };
            }
            catch (Exception ex)
            {
                return new OptimizationResult
                {
                    Success = false,
                    Type = OptimizationType.BackgroundApps,
                    ErrorMessage = ex.Message,
                    PreviousValue = previousValue
                };
            }
        }

        private OptimizationResult ApplyNetworkOptimization()
        {
            var currentState = GetNetworkOptimizationState();

            lock (_lock)
            {
                _previousValues[OptimizationType.NetworkOptimization] = currentState;
            }

            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "netsh.exe",
                    Arguments = "interface tcp set global autotuninglevel=normal",
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                Process.Start(psi)?.WaitForExit();

                return new OptimizationResult
                {
                    Success = true,
                    Type = OptimizationType.NetworkOptimization,
                    PreviousValue = currentState,
                    NewValue = "Network TCP autotuning set to normal"
                };
            }
            catch (Exception ex)
            {
                return new OptimizationResult
                {
                    Success = false,
                    Type = OptimizationType.NetworkOptimization,
                    ErrorMessage = ex.Message,
                    PreviousValue = currentState
                };
            }
        }

        private OptimizationResult RevertNetworkOptimization(object? previousValue)
        {
            var previousState = previousValue as string ?? "Default";

            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "netsh.exe",
                    Arguments = "interface tcp set global autotuninglevel=normal",
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                Process.Start(psi)?.WaitForExit();

                return new OptimizationResult
                {
                    Success = true,
                    Type = OptimizationType.NetworkOptimization,
                    PreviousValue = previousValue,
                    NewValue = previousState
                };
            }
            catch (Exception ex)
            {
                return new OptimizationResult
                {
                    Success = false,
                    Type = OptimizationType.NetworkOptimization,
                    ErrorMessage = ex.Message,
                    PreviousValue = previousValue
                };
            }
        }

        private OptimizationResult ApplyNvidiaOptimization()
        {
            var currentState = GetNvidiaState();

            lock (_lock)
            {
                _previousValues[OptimizationType.NvidiaSettings] = currentState;
            }

            return new OptimizationResult
            {
                Success = true,
                Type = OptimizationType.NvidiaSettings,
                PreviousValue = currentState,
                NewValue = "NVIDIA settings guidance applied (manual action required)",
                Warnings = new List<string> { "NVIDIA optimization requires manual configuration via NVIDIA Control Panel" }
            };
        }

        private OptimizationResult RevertNvidiaOptimization(object? previousValue)
        {
            return new OptimizationResult
            {
                Success = true,
                Type = OptimizationType.NvidiaSettings,
                PreviousValue = previousValue,
                NewValue = "NVIDIA settings restored to defaults (manual action required)",
                Warnings = new List<string> { "Manual reset required via NVIDIA Control Panel" }
            };
        }

        private string GetActivePowerPlanGuid()
        {
            try
            {
                using var searcher = new System.Management.ManagementObjectSearcher("SELECT InstanceID FROM Win32_PowerPlan WHERE IsActive = true");
                foreach (System.Management.ManagementObject obj in searcher.Get())
                {
                    return obj["InstanceID"]?.ToString()?.Split(':').Last() ?? "";
                }
            }
            catch { }
            return "";
        }

        private string GetActivePowerPlanName()
        {
            try
            {
                using var searcher = new System.Management.ManagementObjectSearcher("SELECT ElementName FROM Win32_PowerPlan WHERE IsActive = true");
                foreach (System.Management.ManagementObject obj in searcher.Get())
                {
                    return obj["ElementName"]?.ToString() ?? "Unknown";
                }
            }
            catch { }
            return "Unknown";
        }

        private string GetPowerPlanGuid(string planName)
        {
            try
            {
                using var searcher = new System.Management.ManagementObjectSearcher("SELECT InstanceID, ElementName FROM Win32_PowerPlan");
                foreach (System.Management.ManagementObject obj in searcher.Get())
                {
                    var name = obj["ElementName"]?.ToString();
                    var id = obj["InstanceID"]?.ToString()?.Split(':').Last();
                    if (name != null && name.Contains(planName, StringComparison.OrdinalIgnoreCase) && id != null)
                    {
                        return id;
                    }
                }
            }
            catch { }
            return "";
        }

        private string GetFocusAssistState()
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Notifications\Settings");
                var dnd = key?.GetValue("NOC_DND") as int? ?? 0;
                return dnd == 1 ? "Enabled" : "Disabled";
            }
            catch { }
            return "Unknown";
        }

        private string GetGameModeState()
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\GameBar");
                var gm = key?.GetValue("GameModeEnabled") as int? ?? 0;
                return gm == 1 ? "Enabled" : "Disabled";
            }
            catch { }
            return "Unknown";
        }

        private List<string> GetStartupApps()
        {
            var apps = new List<string>();
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");
                if (key != null)
                {
                    foreach (var name in key.GetValueNames())
                    {
                        apps.Add($"{name}={key.GetValue(name)}");
                    }
                }
            }
            catch { }
            return apps;
        }

        private int DisableNonEssentialStartupApps()
        {
            var essential = new[]
            {
                "SecurityHealth", "WindowsDefender", "Realtek", "NVIDIA", "Intel",
                "Synaptics", "Elan", "Audio", "Touchpad", "Mouse", "Keyboard"
            };

            int disabled = 0;
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true);
                if (key != null)
                {
                    foreach (var name in key.GetValueNames())
                    {
                        if (!essential.Any(e => name.Contains(e, StringComparison.OrdinalIgnoreCase)))
                        {
                            var value = key.GetValue(name)?.ToString();
                            if (!string.IsNullOrEmpty(value))
                            {
                                key.DeleteValue(name);
                                disabled++;
                            }
                        }
                    }
                }
            }
            catch { }
            return disabled;
        }

        private void RestoreStartupApps(List<string> apps)
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true);
                if (key != null)
                {
                    foreach (var app in apps)
                    {
                        var parts = app.Split('=', 2);
                        if (parts.Length == 2)
                        {
                            key.SetValue(parts[0], parts[1]);
                        }
                    }
                }
            }
            catch { }
        }

        private string GetBackgroundAppsState()
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications");
                var disabled = key?.GetValue("GlobalUserDisabled") as int? ?? 0;
                return disabled == 1 ? "Restricted" : "Allowed";
            }
            catch { }
            return "Unknown";
        }

        private int CleanTempFiles()
        {
            long totalBytes = 0;
            var tempPaths = new[]
            {
                Path.GetTempPath(),
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) + @"\Temp",
                Environment.GetFolderPath(Environment.SpecialFolder.Windows) + @"\Temp"
            };

            foreach (var path in tempPaths)
            {
                try
                {
                    if (Directory.Exists(path))
                    {
                        var files = Directory.GetFiles(path, "*", SearchOption.AllDirectories);
                        foreach (var file in files)
                        {
                            try
                            {
                                var info = new FileInfo(file);
                                totalBytes += info.Length;
                                File.Delete(file);
                            }
                            catch { }
                        }
                    }
                }
                catch { }
            }

            return (int)(totalBytes / (1024 * 1024));
        }

        private string GetNetworkOptimizationState()
        {
            return "Default";
        }

        private string GetNvidiaState()
        {
            return "Default";
        }

        private string GetOptimizationDescription(OptimizationType type)
        {
            return type switch
            {
                OptimizationType.PowerPlan => "Sets system power plan to Ultimate Performance or High Performance for maximum CPU/GPU performance",
                OptimizationType.FocusAssist => "Enables Focus Assist (Do Not Disturb) to suppress notifications during gaming",
                OptimizationType.GameMode => "Enables Windows Game Mode to prioritize gaming processes",
                OptimizationType.StartupApps => "Disables non-essential startup applications to free resources",
                OptimizationType.TempFiles => "Cleans temporary files to free disk space",
                OptimizationType.BackgroundApps => "Restricts background apps from using system resources",
                OptimizationType.NetworkOptimization => "Optimizes network TCP settings for lower latency",
                OptimizationType.NvidiaSettings => "Provides guidance for NVIDIA Control Panel settings (manual)",
                _ => "Unknown optimization"
            };
        }

        private bool RequiresAdmin(OptimizationType type)
        {
            return type switch
            {
                OptimizationType.PowerPlan => true,
                OptimizationType.NetworkOptimization => true,
                _ => false
            };
        }

        private bool RequiresRestart(OptimizationType type)
        {
            return type switch
            {
                OptimizationType.NetworkOptimization => true,
                _ => false
            };
        }
    }
}