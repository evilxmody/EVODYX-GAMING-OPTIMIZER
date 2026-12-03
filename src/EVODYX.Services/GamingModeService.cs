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
    public class GamingModeService : IGamingModeService
    {
        private readonly ILogger<GamingModeService> _logger;
        private readonly IProcessManager _processManager;
        private readonly IBackupService _backupService;
        private readonly IRecoveryJournal _recoveryJournal;
        private readonly IOptimizationService _optimizationService;
        private readonly GamingModeSettings _settings;
        private GamingModeState _currentState = GamingModeState.Inactive;
        private GamingModeSession? _currentSession;
        private readonly object _lock = new();

        public GamingModeState CurrentState => _currentState;
        public GamingModeSession? CurrentSession => _currentSession;

        public event EventHandler<GamingModeStateChangedEventArgs>? StateChanged;
        public event EventHandler<GamingModeProgressEventArgs>? ProgressChanged;

        public GamingModeService(
            ILogger<GamingModeService> logger,
            IProcessManager processManager,
            IBackupService backupService,
            IRecoveryJournal recoveryJournal,
            IOptimizationService optimizationService,
            IOptions<EVODYXConfiguration> config)
        {
            _logger = logger;
            _processManager = processManager;
            _backupService = backupService;
            _recoveryJournal = recoveryJournal;
            _optimizationService = optimizationService;
            _settings = config.Value.GamingMode;
        }

        public async Task<GamingModeResult> ActivateAsync(EmulatorInfo emulator)
        {
            lock (_lock)
            {
                if (_currentState != GamingModeState.Inactive)
                {
                    return new GamingModeResult
                    {
                        Success = false,
                        ErrorMessage = "Gaming Mode is already active"
                    };
                }

                _currentState = GamingModeState.Activating;
            }

            var session = new GamingModeSession
            {
                Emulator = emulator,
                State = GamingModeState.Activating,
                StartedAt = DateTime.Now
            };

            _currentSession = session;

            OnStateChanged(GamingModeState.Inactive, GamingModeState.Activating, session);

            var result = new GamingModeResult { Session = session };
            var warnings = new List<string>();

            try
            {
                await ReportProgress("Creating pre-change backup", 10, "Saving system state before modifications");
                var backupResult = await _backupService.CreatePreChangeBackupAsync($"Gaming Mode activation for {emulator.DisplayName}");
                if (backupResult.Success)
                {
                    session.ModifiedSettings.Add(new SystemSettingRecord
                    {
                        SettingName = "Pre-change Backup",
                        SettingPath = "backup",
                        OriginalValue = null,
                        NewValue = backupResult.BackupId,
                        ModifiedAt = DateTime.Now
                    });
                }
                else
                {
                    warnings.Add($"Backup creation failed: {backupResult.ErrorMessage}");
                }

                await ReportProgress("Activating Focus Assist / Do Not Disturb", 20, "Suppressing notifications");
                if (_settings.EnableFocusAssist)
                {
                    var focusResult = await _optimizationService.ApplyOptimizationAsync(OptimizationType.FocusAssist);
                    if (focusResult.Success)
                    {
                        session.ModifiedSettings.Add(new SystemSettingRecord
                        {
                            SettingName = "Focus Assist",
                            SettingPath = "focus_assist",
                            OriginalValue = focusResult.PreviousValue,
                            NewValue = focusResult.NewValue,
                            ModifiedAt = DateTime.Now
                        });
                    }
                    else
                    {
                        warnings.Add($"Focus Assist: {focusResult.ErrorMessage}");
                    }
                }

                await ReportProgress("Optimizing power plan", 30, "Setting high performance power plan");
                if (_settings.OptimizePowerPlan)
                {
                    var powerResult = await _optimizationService.ApplyOptimizationAsync(OptimizationType.PowerPlan);
                    if (powerResult.Success)
                    {
                        session.ModifiedSettings.Add(new SystemSettingRecord
                        {
                            SettingName = "Power Plan",
                            SettingPath = "power_plan",
                            OriginalValue = powerResult.PreviousValue,
                            NewValue = powerResult.NewValue,
                            ModifiedAt = DateTime.Now
                        });
                    }
                    else
                    {
                        warnings.Add($"Power Plan: {powerResult.ErrorMessage}");
                    }
                }

                await ReportProgress("Enabling Windows Game Mode", 40, "Optimizing system for gaming");
                var gameModeResult = await _optimizationService.ApplyOptimizationAsync(OptimizationType.GameMode);
                if (gameModeResult.Success)
                {
                    session.ModifiedSettings.Add(new SystemSettingRecord
                    {
                        SettingName = "Game Mode",
                        SettingPath = "game_mode",
                        OriginalValue = gameModeResult.PreviousValue,
                        NewValue = gameModeResult.NewValue,
                        ModifiedAt = DateTime.Now
                    });
                }
                else
                {
                    warnings.Add($"Game Mode: {gameModeResult.ErrorMessage}");
                }

                await ReportProgress("Suspending background processes", 60, "Freeing resources for the emulator");
                if (_settings.SuspendBackgroundProcesses)
                {
                    var processes = await _processManager.GetRunningProcessesAsync();
                    var suspendableProcesses = new List<ProcessInfo>();

                    foreach (var proc in processes)
                    {
                        if (await _processManager.CanSafelySuspendAsync(proc.ProcessId))
                        {
                            suspendableProcesses.Add(proc);
                        }
                    }

                    foreach (var proc in suspendableProcesses)
                    {
                        var suspendResult = await _processManager.SuspendProcessAsync(proc.ProcessId);
                        if (suspendResult.Success)
                        {
                            session.SuspendedProcesses.Add(new SuspendedProcessRecord
                            {
                                ProcessId = proc.ProcessId,
                                ProcessName = proc.ProcessName,
                                SuspendedAt = DateTime.Now,
                                OriginalPriority = proc.Priority
                            });
                            session.Statistics.ProcessesSuspended++;
                        }
                        else
                        {
                            warnings.Add($"Failed to suspend {proc.ProcessName}: {suspendResult.ErrorMessage}");
                            session.Statistics.ErrorsEncountered++;
                        }
                    }
                }

                await ReportProgress("Applying background app optimizations", 80, "Managing startup and background apps");
                var bgResult = await _optimizationService.ApplyOptimizationAsync(OptimizationType.BackgroundApps);
                if (bgResult.Success)
                {
                    session.ModifiedSettings.Add(new SystemSettingRecord
                    {
                        SettingName = "Background Apps",
                        SettingPath = "background_apps",
                        OriginalValue = bgResult.PreviousValue,
                        NewValue = bgResult.NewValue,
                        ModifiedAt = DateTime.Now
                    });
                }
                else
                {
                    warnings.Add($"Background Apps: {bgResult.ErrorMessage}");
                }

                await ReportProgress("Finalizing Gaming Mode", 95, "Completing activation");

                lock (_lock)
                {
                    _currentState = GamingModeState.Active;
                    session.State = GamingModeState.Active;
                    emulator.IsGamingModeActive = true;
                }

                await ReportProgress("Gaming Mode activated", 100, $"Optimized for {emulator.DisplayName}");

                var recoveryEntry = new RecoveryEntry
                {
                    SessionId = session.SessionId,
                    BackupId = backupResult.BackupId ?? "",
                    CreatedAt = DateTime.Now,
                    SessionState = GamingModeState.Active,
                    SuspendedProcesses = session.SuspendedProcesses,
                    ModifiedSettings = session.ModifiedSettings,
                    IsComplete = false
                };
                await _recoveryJournal.SaveRecoveryEntryAsync(recoveryEntry);

                result.Success = true;
                result.Warnings = warnings;
                session.Statistics.SettingsModified = session.ModifiedSettings.Count;

                OnStateChanged(GamingModeState.Activating, GamingModeState.Active, session);

                _logger.LogInformation("Gaming Mode activated for {Emulator}", emulator.DisplayName);

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to activate Gaming Mode");

                lock (_lock)
                {
                    _currentState = GamingModeState.Inactive;
                    session.State = GamingModeState.Inactive;
                }

                result.Success = false;
                result.ErrorMessage = ex.Message;
                result.Warnings = warnings;

                OnStateChanged(GamingModeState.Activating, GamingModeState.Inactive, session);

                return result;
            }
        }

        public async Task<GamingModeResult> DeactivateAsync(string? reason = null)
        {
            lock (_lock)
            {
                if (_currentState == GamingModeState.Inactive)
                {
                    return new GamingModeResult
                    {
                        Success = true,
                        ErrorMessage = "Gaming Mode is not active"
                    };
                }

                _currentState = GamingModeState.Deactivating;
            }

            var session = _currentSession;
            if (session == null)
            {
                return new GamingModeResult
                {
                    Success = false,
                    ErrorMessage = "No active session to deactivate"
                };
            }

            session.State = GamingModeState.Deactivating;
            session.ExitReason = reason ?? "Manual deactivation";

            OnStateChanged(GamingModeState.Active, GamingModeState.Deactivating, session);

            var result = new GamingModeResult { Session = session };
            var warnings = new List<string>();

            try
            {
                await ReportProgress("Restoring suspended processes", 20, "Resuming background applications");
                foreach (var suspended in session.SuspendedProcesses.Where(s => !s.WasResumed))
                {
                    var resumeResult = await _processManager.ResumeProcessAsync(suspended.ProcessId);
                    if (resumeResult.Success)
                    {
                        suspended.WasResumed = true;
                        suspended.ResumedAt = DateTime.Now;
                        session.Statistics.ProcessesResumed++;
                    }
                    else
                    {
                        suspended.ResumeError = resumeResult.ErrorMessage;
                        warnings.Add($"Failed to resume {suspended.ProcessName}: {resumeResult.ErrorMessage}");
                        session.Statistics.ErrorsEncountered++;
                    }
                }

                await ReportProgress("Restoring system settings", 50, "Reverting optimizations");
                foreach (var setting in session.ModifiedSettings.Where(s => !s.WasRestored))
                {
                    try
                    {
                        var optType = GetOptimizationType(setting.SettingPath);
                        if (optType.HasValue)
                        {
                            var revertResult = await _optimizationService.RevertOptimizationAsync(optType.Value);
                            if (revertResult.Success)
                            {
                                setting.WasRestored = true;
                                setting.RestoredAt = DateTime.Now;
                                session.Statistics.SettingsRestored++;
                            }
                            else
                            {
                                setting.RestoreError = revertResult.ErrorMessage;
                                warnings.Add($"Failed to restore {setting.SettingName}: {revertResult.ErrorMessage}");
                                session.Statistics.ErrorsEncountered++;
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        setting.RestoreError = ex.Message;
                        warnings.Add($"Error restoring {setting.SettingName}: {ex.Message}");
                        session.Statistics.ErrorsEncountered++;
                    }
                }

                await ReportProgress("Finalizing restoration", 80, "Completing deactivation");

                lock (_lock)
                {
                    _currentState = GamingModeState.Inactive;
                    session.State = GamingModeState.Inactive;
                    session.EndedAt = DateTime.Now;
                    session.WasCleanExit = true;

                    if (session.Emulator != null)
                        session.Emulator.IsGamingModeActive = false;
                }

                await _recoveryJournal.MarkRecoveryCompleteAsync(session.SessionId);

                await ReportProgress("Gaming Mode deactivated", 100, "System restored to previous state");

                result.Success = true;
                result.Warnings = warnings;

                OnStateChanged(GamingModeState.Deactivating, GamingModeState.Inactive, session);

                _logger.LogInformation("Gaming Mode deactivated: {Reason}", reason);

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to deactivate Gaming Mode");

                lock (_lock)
                {
                    _currentState = GamingModeState.Inactive;
                    session.State = GamingModeState.Inactive;
                    session.EndedAt = DateTime.Now;
                    session.WasCleanExit = false;
                }

                result.Success = false;
                result.ErrorMessage = ex.Message;
                result.Warnings = warnings;

                OnStateChanged(GamingModeState.Deactivating, GamingModeState.Inactive, session);

                return result;
            }
        }

        public async Task<bool> IsEmulatorRunningAsync(EmulatorType type)
        {
            return false;
        }

        private async Task ReportProgress(string step, int percent, string? details = null)
        {
            ProgressChanged?.Invoke(this, new GamingModeProgressEventArgs
            {
                Step = step,
                ProgressPercent = percent,
                Details = details
            });
            await Task.Delay(50);
        }

        private void OnStateChanged(GamingModeState previous, GamingModeState current, GamingModeSession? session)
        {
            StateChanged?.Invoke(this, new GamingModeStateChangedEventArgs
            {
                PreviousState = previous,
                CurrentState = current,
                Session = session
            });
        }

        private OptimizationType? GetOptimizationType(string settingPath)
        {
            return settingPath switch
            {
                "focus_assist" => OptimizationType.FocusAssist,
                "power_plan" => OptimizationType.PowerPlan,
                "game_mode" => OptimizationType.GameMode,
                "background_apps" => OptimizationType.BackgroundApps,
                "startup_apps" => OptimizationType.StartupApps,
                "temp_files" => OptimizationType.TempFiles,
                "network_optimization" => OptimizationType.NetworkOptimization,
                "nvidia_settings" => OptimizationType.NvidiaSettings,
                _ => null
            };
        }
    }
}