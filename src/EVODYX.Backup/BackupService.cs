using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Management;
using System.Text.Json;
using System.Threading.Tasks;
using EVODYX.Core.Interfaces;
using EVODYX.Core.Models;
using EVODYXConfigManager = EVODYX.Core.Configuration.IConfigurationManager;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;

namespace EVODYX.Backup
{
    public class BackupService : IBackupService
    {
        private readonly ILogger<BackupService> _logger;
        private readonly EVODYXConfigManager _configManager;
        private readonly IRecoveryJournal _recoveryJournal;
        private readonly string _backupDirectory;
        private readonly object _lock = new();

        public event EventHandler<BackupEventArgs>? BackupCreated;
        public event EventHandler<BackupEventArgs>? BackupRestored;

        public BackupService(
            ILogger<BackupService> logger,
            EVODYXConfigManager configManager,
            IRecoveryJournal recoveryJournal)
        {
            _logger = logger;
            _configManager = configManager;
            _recoveryJournal = recoveryJournal;

            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            _backupDirectory = Path.Combine(baseDir, _configManager.Configuration.Backup.BackupDirectory);
            Directory.CreateDirectory(_backupDirectory);
        }

        public async Task<BackupResult> CreateBackupAsync(string name, string description = "")
        {
            var backupId = Guid.NewGuid().ToString();
            var timestamp = DateTime.Now;
            var backupDir = Path.Combine(_backupDirectory, backupId);

            try
            {
                Directory.CreateDirectory(backupDir);

                var includedItems = new List<string>();
                var warnings = new List<string>();

                if (_configManager.Configuration.Backup.IncludeRegistry)
                {
                    var registryResult = await BackupRegistryAsync(backupDir);
                    includedItems.AddRange(registryResult.Items);
                    warnings.AddRange(registryResult.Warnings);
                }

                if (_configManager.Configuration.Backup.IncludeProcessState)
                {
                    var processResult = await BackupProcessStateAsync(backupDir);
                    includedItems.AddRange(processResult.Items);
                    warnings.AddRange(processResult.Warnings);
                }

                if (_configManager.Configuration.Backup.IncludePowerSettings)
                {
                    var powerResult = await BackupPowerSettingsAsync(backupDir);
                    includedItems.AddRange(powerResult.Items);
                    warnings.AddRange(powerResult.Warnings);
                }

                var metadata = new BackupMetadata
                {
                    BackupId = backupId,
                    Name = name,
                    Description = description,
                    CreatedAt = timestamp,
                    Type = BackupType.Manual,
                    IncludedItems = includedItems,
                    IsCompressed = _configManager.Configuration.Backup.CompressBackups
                };

                var metadataPath = Path.Combine(backupDir, "metadata.json");
                var json = JsonSerializer.Serialize(metadata, new JsonSerializerOptions { WriteIndented = true });
                await File.WriteAllTextAsync(metadataPath, json);

                long sizeBytes = 0;
                if (_configManager.Configuration.Backup.CompressBackups)
                {
                    var zipPath = backupDir + ".zip";
                    ZipFile.CreateFromDirectory(backupDir, zipPath, CompressionLevel.Optimal, false);
                    Directory.Delete(backupDir, true);
                    sizeBytes = new FileInfo(zipPath).Length;
                    metadata.IsCompressed = true;
                }
                else
                {
                    sizeBytes = Directory.GetFiles(backupDir, "*", SearchOption.AllDirectories).Sum(f => new FileInfo(f).Length);
                }

                metadata.SizeBytes = sizeBytes;

                await CleanupOldBackupsAsync();

                var backupInfo = new BackupInfo
                {
                    BackupId = backupId,
                    Name = name,
                    Description = description,
                    CreatedAt = timestamp,
                    SizeBytes = sizeBytes,
                    IsCompressed = metadata.IsCompressed,
                    Type = BackupType.Manual,
                    IncludedItems = includedItems
                };

                BackupCreated?.Invoke(this, new BackupEventArgs { Backup = backupInfo });

                _logger.LogInformation("Backup created: {BackupId} ({Size} bytes)", backupId, sizeBytes);

                return new BackupResult
                {
                    Success = true,
                    BackupId = backupId,
                    Warnings = warnings
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create backup");
                if (Directory.Exists(backupDir))
                    Directory.Delete(backupDir, true);

                return new BackupResult
                {
                    Success = false,
                    ErrorMessage = ex.Message
                };
            }
        }

        public async Task<BackupResult> CreatePreChangeBackupAsync(string changeDescription)
        {
            var name = $"Pre-change: {changeDescription}";
            var description = $"Automatic backup before: {changeDescription}";
            var result = await CreateBackupInternalAsync(name, description, BackupType.PreChange);
            return result;
        }

        private async Task<BackupResult> CreateBackupInternalAsync(string name, string description, BackupType type)
        {
            var backupId = Guid.NewGuid().ToString();
            var timestamp = DateTime.Now;
            var backupDir = Path.Combine(_backupDirectory, backupId);

            try
            {
                Directory.CreateDirectory(backupDir);

                var includedItems = new List<string>();
                var warnings = new List<string>();

                if (_configManager.Configuration.Backup.IncludeRegistry)
                {
                    var registryResult = await BackupRegistryAsync(backupDir);
                    includedItems.AddRange(registryResult.Items);
                    warnings.AddRange(registryResult.Warnings);
                }

                if (_configManager.Configuration.Backup.IncludeProcessState)
                {
                    var processResult = await BackupProcessStateAsync(backupDir);
                    includedItems.AddRange(processResult.Items);
                    warnings.AddRange(processResult.Warnings);
                }

                if (_configManager.Configuration.Backup.IncludePowerSettings)
                {
                    var powerResult = await BackupPowerSettingsAsync(backupDir);
                    includedItems.AddRange(powerResult.Items);
                    warnings.AddRange(powerResult.Warnings);
                }

                var metadata = new BackupMetadata
                {
                    BackupId = backupId,
                    Name = name,
                    Description = description,
                    CreatedAt = timestamp,
                    Type = type,
                    IncludedItems = includedItems,
                    IsCompressed = _configManager.Configuration.Backup.CompressBackups
                };

                var metadataPath = Path.Combine(backupDir, "metadata.json");
                var json = JsonSerializer.Serialize(metadata, new JsonSerializerOptions { WriteIndented = true });
                await File.WriteAllTextAsync(metadataPath, json);

                long sizeBytes = 0;
                if (_configManager.Configuration.Backup.CompressBackups)
                {
                    var zipPath = backupDir + ".zip";
                    ZipFile.CreateFromDirectory(backupDir, zipPath, CompressionLevel.Optimal, false);
                    Directory.Delete(backupDir, true);
                    sizeBytes = new FileInfo(zipPath).Length;
                }
                else
                {
                    sizeBytes = Directory.GetFiles(backupDir, "*", SearchOption.AllDirectories).Sum(f => new FileInfo(f).Length);
                }

                await CleanupOldBackupsAsync();

                var backupInfo = new BackupInfo
                {
                    BackupId = backupId,
                    Name = name,
                    Description = description,
                    CreatedAt = timestamp,
                    SizeBytes = sizeBytes,
                    IsCompressed = metadata.IsCompressed,
                    Type = type,
                    IncludedItems = includedItems
                };

                BackupCreated?.Invoke(this, new BackupEventArgs { Backup = backupInfo });

                return new BackupResult
                {
                    Success = true,
                    BackupId = backupId,
                    Warnings = warnings
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create backup");
                if (Directory.Exists(backupDir))
                    Directory.Delete(backupDir, true);

                return new BackupResult
                {
                    Success = false,
                    ErrorMessage = ex.Message
                };
            }
        }

        private async Task<(List<string> Items, List<string> Warnings)> BackupRegistryAsync(string backupDir)
        {
            var items = new List<string>();
            var warnings = new List<string>();
            var registryDir = Path.Combine(backupDir, "registry");
            Directory.CreateDirectory(registryDir);

            var registryPaths = new[]
            {
                @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced",
                @"HKEY_CURRENT_USER\Control Panel\Desktop",
                @"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\Power",
                @"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\Session Manager\Power",
                @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\GameDVR",
                @"HKEY_CURRENT_USER\Software\Microsoft\GameBar",
                @"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\GameDVR"
            };

            foreach (var path in registryPaths)
            {
                try
                {
                    var parts = path.Split('\\', 2);
                    var rootKey = parts[0];
                    var subKey = parts.Length > 1 ? parts[1] : "";

                    RegistryKey? baseKey = rootKey switch
                    {
                        "HKEY_CURRENT_USER" => Registry.CurrentUser,
                        "HKEY_LOCAL_MACHINE" => Registry.LocalMachine,
                        _ => null
                    };

                    if (baseKey != null)
                    {
                        using var key = baseKey.OpenSubKey(subKey);
                        if (key != null)
                        {
                            var values = new Dictionary<string, object?>();
                            foreach (var valueName in key.GetValueNames())
                            {
                                values[valueName] = key.GetValue(valueName);
                            }

                            var fileName = subKey.Replace('\\', '_') + ".json";
                            var filePath = Path.Combine(registryDir, fileName);
                            var json = JsonSerializer.Serialize(values, new JsonSerializerOptions { WriteIndented = true });
                            await File.WriteAllTextAsync(filePath, json);
                            items.Add($"registry/{fileName}");
                        }
                    }
                }
                catch (Exception ex)
                {
                    warnings.Add($"Failed to backup registry {path}: {ex.Message}");
                }
            }

            return (items, warnings);
        }

        private async Task<(List<string> Items, List<string> Warnings)> BackupProcessStateAsync(string backupDir)
        {
            var items = new List<string>();
            var warnings = new List<string>();
            var processDir = Path.Combine(backupDir, "processes");
            Directory.CreateDirectory(processDir);

            try
            {
                var processes = Process.GetProcesses();
                var processList = new List<ProcessSnapshot>();

                foreach (var proc in processes)
                {
                    try
                    {
                        processList.Add(new ProcessSnapshot
                        {
                            ProcessId = proc.Id,
                            ProcessName = proc.ProcessName,
                            Priority = proc.BasePriority,
                            StartTime = proc.StartTime,
                            WorkingSet64 = proc.WorkingSet64,
                            HasMainWindow = proc.MainWindowHandle != IntPtr.Zero
                        });
                    }
                    catch { }
                }

                var filePath = Path.Combine(processDir, "process_snapshot.json");
                var json = JsonSerializer.Serialize(processList, new JsonSerializerOptions { WriteIndented = true });
                await File.WriteAllTextAsync(filePath, json);
                items.Add("processes/process_snapshot.json");
            }
            catch (Exception ex)
            {
                warnings.Add($"Failed to backup process state: {ex.Message}");
            }

            return (items, warnings);
        }

        private async Task<(List<string> Items, List<string> Warnings)> BackupPowerSettingsAsync(string backupDir)
        {
            var items = new List<string>();
            var warnings = new List<string>();
            var powerDir = Path.Combine(backupDir, "power");
            Directory.CreateDirectory(powerDir);

            try
            {
                var powerInfo = new PowerSettingsSnapshot
                {
                    ActivePowerPlan = GetActivePowerPlan(),
                    PowerPlanGuid = GetActivePowerPlanGuid()
                };

                var filePath = Path.Combine(powerDir, "power_settings.json");
                var json = JsonSerializer.Serialize(powerInfo, new JsonSerializerOptions { WriteIndented = true });
                await File.WriteAllTextAsync(filePath, json);
                items.Add("power/power_settings.json");
            }
            catch (Exception ex)
            {
                warnings.Add($"Failed to backup power settings: {ex.Message}");
            }

            return (items, warnings);
        }

        private string GetActivePowerPlan()
        {
            try
            {
                using var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_PowerPlan WHERE IsActive = true");
                foreach (ManagementObject obj in searcher.Get())
                {
                    return obj["ElementName"]?.ToString() ?? "Unknown";
                }
            }
            catch { }
            return "Unknown";
        }

        private string GetActivePowerPlanGuid()
        {
            try
            {
                using var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_PowerPlan WHERE IsActive = true");
                foreach (ManagementObject obj in searcher.Get())
                {
                    return obj["InstanceID"]?.ToString() ?? "";
                }
            }
            catch { }
            return "";
        }

        public async Task<RestoreResult> RestoreBackupAsync(string backupId)
        {
            try
            {
                var backupPath = FindBackupPath(backupId);
                if (backupPath == null)
                {
                    return new RestoreResult
                    {
                        Success = false,
                        ErrorMessage = "Backup not found"
                    };
                }

                var extractDir = backupPath;
                var isCompressed = backupPath.EndsWith(".zip");
                string? tempDir = null;

                if (isCompressed)
                {
                    tempDir = Path.Combine(Path.GetTempPath(), "evodyx_restore_" + Guid.NewGuid());
                    Directory.CreateDirectory(tempDir);
                    ZipFile.ExtractToDirectory(backupPath, tempDir);
                    extractDir = tempDir;
                }

                var metadataPath = Path.Combine(extractDir, "metadata.json");
                if (!File.Exists(metadataPath))
                {
                    return new RestoreResult
                    {
                        Success = false,
                        ErrorMessage = "Invalid backup: metadata missing"
                    };
                }

                var metadataJson = await File.ReadAllTextAsync(metadataPath);
                var metadata = JsonSerializer.Deserialize<BackupMetadata>(metadataJson);

                var result = new RestoreResult { Success = true, BackupId = backupId };
                var warnings = new List<string>();

                if (_configManager.Configuration.Backup.IncludeRegistry)
                {
                    var registryResult = await RestoreRegistryAsync(extractDir);
                    result.ItemsRestored += registryResult.Restored;
                    result.ItemsFailed += registryResult.Failed;
                    result.FailedItems.AddRange(registryResult.FailedItems);
                    warnings.AddRange(registryResult.Warnings);
                }

                if (_configManager.Configuration.Backup.IncludeProcessState)
                {
                    var processResult = await RestoreProcessStateAsync(extractDir);
                    result.ItemsRestored += processResult.Restored;
                    result.ItemsFailed += processResult.Failed;
                    result.FailedItems.AddRange(processResult.FailedItems);
                    warnings.AddRange(processResult.Warnings);
                }

                if (_configManager.Configuration.Backup.IncludePowerSettings)
                {
                    var powerResult = await RestorePowerSettingsAsync(extractDir);
                    result.ItemsRestored += powerResult.Restored;
                    result.ItemsFailed += powerResult.Failed;
                    result.FailedItems.AddRange(powerResult.FailedItems);
                    warnings.AddRange(powerResult.Warnings);
                }

                result.Warnings = warnings;

                if (tempDir != null && Directory.Exists(tempDir))
                    Directory.Delete(tempDir, true);

                var backupInfo = new BackupInfo
                {
                    BackupId = backupId,
                    Name = metadata?.Name ?? "",
                    Description = metadata?.Description ?? "",
                    CreatedAt = metadata?.CreatedAt ?? DateTime.Now,
                    Type = metadata?.Type ?? BackupType.Manual
                };

                BackupRestored?.Invoke(this, new BackupEventArgs { Backup = backupInfo });

                _logger.LogInformation("Backup restored: {BackupId}", backupId);

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to restore backup {BackupId}", backupId);
                return new RestoreResult
                {
                    Success = false,
                    ErrorMessage = ex.Message
                };
            }
        }

        public async Task<RestoreResult> RestoreAllAsync()
        {
            var backups = await GetBackupHistoryAsync();
            var result = new RestoreResult { Success = true };

            foreach (var backup in backups.OrderByDescending(b => b.CreatedAt))
            {
                var restoreResult = await RestoreBackupAsync(backup.BackupId);
                if (!restoreResult.Success)
                {
                    result.Success = false;
                    result.ErrorMessage = restoreResult.ErrorMessage;
                    break;
                }
                result.ItemsRestored += restoreResult.ItemsRestored;
                result.ItemsFailed += restoreResult.ItemsFailed;
                result.FailedItems.AddRange(restoreResult.FailedItems);
                result.Warnings.AddRange(restoreResult.Warnings);
            }

            return result;
        }

        public async Task<List<BackupInfo>> GetBackupHistoryAsync()
        {
            var backups = new List<BackupInfo>();

            try
            {
                var directories = Directory.GetDirectories(_backupDirectory);
                var zipFiles = Directory.GetFiles(_backupDirectory, "*.zip");

                foreach (var dir in directories)
                {
                    var metadataPath = Path.Combine(dir, "metadata.json");
                    if (File.Exists(metadataPath))
                    {
                        var json = await File.ReadAllTextAsync(metadataPath);
                        var metadata = JsonSerializer.Deserialize<BackupMetadata>(json);
                        if (metadata != null)
                        {
                            backups.Add(new BackupInfo
                            {
                                BackupId = metadata.BackupId,
                                Name = metadata.Name,
                                Description = metadata.Description,
                                CreatedAt = metadata.CreatedAt,
                                SizeBytes = metadata.SizeBytes,
                                IsCompressed = metadata.IsCompressed,
                                Type = metadata.Type,
                                IncludedItems = metadata.IncludedItems
                            });
                        }
                    }
                }

                foreach (var zip in zipFiles)
                {
                    var tempDir = Path.Combine(Path.GetTempPath(), "evodyx_check_" + Guid.NewGuid());
                    try
                    {
                        ZipFile.ExtractToDirectory(zip, tempDir);
                        var metadataPath = Path.Combine(tempDir, "metadata.json");
                        if (File.Exists(metadataPath))
                        {
                            var json = await File.ReadAllTextAsync(metadataPath);
                            var metadata = JsonSerializer.Deserialize<BackupMetadata>(json);
                            if (metadata != null)
                            {
                                backups.Add(new BackupInfo
                                {
                                    BackupId = metadata.BackupId,
                                    Name = metadata.Name,
                                    Description = metadata.Description,
                                    CreatedAt = metadata.CreatedAt,
                                    SizeBytes = metadata.SizeBytes,
                                    IsCompressed = true,
                                    Type = metadata.Type,
                                    IncludedItems = metadata.IncludedItems
                                });
                            }
                        }
                    }
                    finally
                    {
                        if (Directory.Exists(tempDir))
                            Directory.Delete(tempDir, true);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting backup history");
            }

            return backups.OrderByDescending(b => b.CreatedAt).ToList();
        }

        public async Task<bool> DeleteBackupAsync(string backupId)
        {
            try
            {
                var backupPath = FindBackupPath(backupId);
                if (backupPath == null)
                    return false;

                if (Directory.Exists(backupPath))
                    Directory.Delete(backupPath, true);
                else if (File.Exists(backupPath))
                    File.Delete(backupPath);

                _logger.LogInformation("Backup deleted: {BackupId}", backupId);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to delete backup {BackupId}", backupId);
                return false;
            }
        }

        private string? FindBackupPath(string backupId)
        {
            var dirPath = Path.Combine(_backupDirectory, backupId);
            if (Directory.Exists(dirPath))
                return dirPath;

            var zipPath = Path.Combine(_backupDirectory, backupId + ".zip");
            if (File.Exists(zipPath))
                return zipPath;

            var directories = Directory.GetDirectories(_backupDirectory);
            foreach (var dir in directories)
            {
                var metadataPath = Path.Combine(dir, "metadata.json");
                if (File.Exists(metadataPath))
                {
                    var json = File.ReadAllText(metadataPath);
                    var metadata = JsonSerializer.Deserialize<BackupMetadata>(json);
                    if (metadata?.BackupId == backupId)
                        return dir;
                }
            }

            var zipFiles = Directory.GetFiles(_backupDirectory, "*.zip");
            foreach (var zip in zipFiles)
            {
                var tempDir = Path.Combine(Path.GetTempPath(), "evodyx_find_" + Guid.NewGuid());
                try
                {
                    ZipFile.ExtractToDirectory(zip, tempDir);
                    var metadataPath = Path.Combine(tempDir, "metadata.json");
                    if (File.Exists(metadataPath))
                    {
                        var json = File.ReadAllText(metadataPath);
                        var metadata = JsonSerializer.Deserialize<BackupMetadata>(json);
                        if (metadata?.BackupId == backupId)
                            return zip;
                    }
                }
                finally
                {
                    if (Directory.Exists(tempDir))
                        Directory.Delete(tempDir, true);
                }
            }

            return null;
        }

        private async Task CleanupOldBackupsAsync()
        {
            try
            {
                var maxBackups = _configManager.Configuration.Backup.MaxBackups;
                var backups = await GetBackupHistoryAsync();

                if (backups.Count > maxBackups)
                {
                    var toDelete = backups.Skip(maxBackups);
                    foreach (var backup in toDelete)
                    {
                        await DeleteBackupAsync(backup.BackupId);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to cleanup old backups");
            }
        }

        private async Task<(int Restored, int Failed, List<string> FailedItems, List<string> Warnings)> RestoreRegistryAsync(string extractDir)
        {
            var restored = 0;
            var failed = 0;
            var failedItems = new List<string>();
            var warnings = new List<string>();

            var registryDir = Path.Combine(extractDir, "registry");
            if (!Directory.Exists(registryDir))
                return (0, 0, failedItems, warnings);

            var files = Directory.GetFiles(registryDir, "*.json");
            foreach (var file in files)
            {
                try
                {
                    var json = await File.ReadAllTextAsync(file);
                    var values = JsonSerializer.Deserialize<Dictionary<string, object?>>(json);
                    if (values == null) continue;

                    var fileName = Path.GetFileNameWithoutExtension(file);
                    var subKey = fileName.Replace('_', '\\');

                    var rootKey = subKey.StartsWith("HKEY_LOCAL_MACHINE") ? Registry.LocalMachine : Registry.CurrentUser;
                    var actualSubKey = subKey.Contains('\\') ? subKey.Substring(subKey.IndexOf('\\') + 1) : subKey;

                    using var key = rootKey.CreateSubKey(actualSubKey, true);
                    if (key != null)
                    {
                        foreach (var kvp in values)
                        {
                            if (kvp.Value != null)
                                key.SetValue(kvp.Key, kvp.Value);
                        }
                        restored++;
                    }
                }
                catch (Exception ex)
                {
                    failed++;
                    failedItems.Add($"registry/{Path.GetFileName(file)}");
                    warnings.Add($"Failed to restore {Path.GetFileName(file)}: {ex.Message}");
                }
            }

            return (restored, failed, failedItems, warnings);
        }

        private async Task<(int Restored, int Failed, List<string> FailedItems, List<string> Warnings)> RestoreProcessStateAsync(string extractDir)
        {
            var restored = 0;
            var failed = 0;
            var failedItems = new List<string>();
            var warnings = new List<string>();

            var processDir = Path.Combine(extractDir, "processes");
            var filePath = Path.Combine(processDir, "process_snapshot.json");
            if (!File.Exists(filePath))
                return (0, 0, failedItems, warnings);

            try
            {
                var json = await File.ReadAllTextAsync(filePath);
                var snapshots = JsonSerializer.Deserialize<List<ProcessSnapshot>>(json);
                if (snapshots == null) return (0, 0, failedItems, warnings);

                foreach (var snapshot in snapshots)
                {
                    try
                    {
                        var proc = Process.GetProcessById(snapshot.ProcessId);
                        if (proc.ProcessName.Equals(snapshot.ProcessName, StringComparison.OrdinalIgnoreCase))
                        {
                            proc.PriorityClass = (ProcessPriorityClass)snapshot.Priority;
                            restored++;
                        }
                    }
                    catch { }
                }
            }
            catch (Exception ex)
            {
                failed++;
                failedItems.Add("processes/process_snapshot.json");
                warnings.Add($"Failed to restore process state: {ex.Message}");
            }

            return (restored, failed, failedItems, warnings);
        }

        private async Task<(int Restored, int Failed, List<string> FailedItems, List<string> Warnings)> RestorePowerSettingsAsync(string extractDir)
        {
            var restored = 0;
            var failed = 0;
            var failedItems = new List<string>();
            var warnings = new List<string>();

            var powerDir = Path.Combine(extractDir, "power");
            var filePath = Path.Combine(powerDir, "power_settings.json");
            if (!File.Exists(filePath))
                return (0, 0, failedItems, warnings);

            try
            {
                var json = await File.ReadAllTextAsync(filePath);
                var snapshot = JsonSerializer.Deserialize<PowerSettingsSnapshot>(json);
                if (snapshot != null && !string.IsNullOrEmpty(snapshot.PowerPlanGuid))
                {
                    var psi = new ProcessStartInfo
                    {
                        FileName = "powercfg.exe",
                        Arguments = $"/setactive {snapshot.PowerPlanGuid}",
                        UseShellExecute = false,
                        CreateNoWindow = true
                    };
                    var proc = Process.Start(psi);
                    if (proc != null)
                    {
                        await proc.WaitForExitAsync();
                        if (proc.ExitCode == 0)
                            restored++;
                        else
                        {
                            failed++;
                            failedItems.Add("power/power_settings.json");
                            warnings.Add("Failed to restore power plan");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                failed++;
                failedItems.Add("power/power_settings.json");
                warnings.Add($"Failed to restore power settings: {ex.Message}");
            }

            return (restored, failed, failedItems, warnings);
        }

        private class BackupMetadata
        {
            public string BackupId { get; set; } = "";
            public string Name { get; set; } = "";
            public string Description { get; set; } = "";
            public DateTime CreatedAt { get; set; }
            public BackupType Type { get; set; }
            public List<string> IncludedItems { get; set; } = new();
            public bool IsCompressed { get; set; }
            public long SizeBytes { get; set; }
        }

        private class ProcessSnapshot
        {
            public int ProcessId { get; set; }
            public string ProcessName { get; set; } = "";
            public int Priority { get; set; }
            public DateTime StartTime { get; set; }
            public long WorkingSet64 { get; set; }
            public bool HasMainWindow { get; set; }
        }

        private class PowerSettingsSnapshot
        {
            public string ActivePowerPlan { get; set; } = "";
            public string PowerPlanGuid { get; set; } = "";
        }
    }
}