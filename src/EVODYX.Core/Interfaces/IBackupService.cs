using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using EVODYX.Core.Models;

namespace EVODYX.Core.Interfaces
{
    public interface IBackupService
    {
        Task<BackupResult> CreateBackupAsync(string name, string description = "");
        Task<RestoreResult> RestoreBackupAsync(string backupId);
        Task<RestoreResult> RestoreAllAsync();
        Task<List<BackupInfo>> GetBackupHistoryAsync();
        Task<bool> DeleteBackupAsync(string backupId);
        Task<BackupResult> CreatePreChangeBackupAsync(string changeDescription);
        event EventHandler<BackupEventArgs>? BackupCreated;
        event EventHandler<BackupEventArgs>? BackupRestored;
    }

    public class BackupInfo
    {
        public string BackupId { get; set; } = Guid.NewGuid().ToString();
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public long SizeBytes { get; set; }
        public bool IsCompressed { get; set; }
        public BackupType Type { get; set; }
        public List<string> IncludedItems { get; set; } = new();
        public string? GamingModeSessionId { get; set; }
    }

    public enum BackupType
    {
        Manual,
        Automatic,
        PreChange,
        GamingModeSession
    }

    public class BackupResult
    {
        public bool Success { get; set; }
        public string? BackupId { get; set; }
        public string? ErrorMessage { get; set; }
        public List<string> Warnings { get; set; } = new();
    }

    public class RestoreResult
    {
        public bool Success { get; set; }
        public string? BackupId { get; set; }
        public string? ErrorMessage { get; set; }
        public int ItemsRestored { get; set; }
        public int ItemsFailed { get; set; }
        public List<string> FailedItems { get; set; } = new();
        public List<string> Warnings { get; set; } = new();
    }

    public class BackupEventArgs : EventArgs
    {
        public BackupInfo Backup { get; set; } = new();
    }

    public interface IRecoveryJournal
    {
        Task<RecoveryEntry?> GetPendingRecoveryAsync();
        Task SaveRecoveryEntryAsync(RecoveryEntry entry);
        Task MarkRecoveryCompleteAsync(string sessionId);
        Task<List<RecoveryEntry>> GetRecoveryHistoryAsync();
    }

    public class RecoveryEntry
    {
        public string SessionId { get; set; } = string.Empty;
        public string BackupId { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public GamingModeState SessionState { get; set; }
        public List<SuspendedProcessRecord> SuspendedProcesses { get; set; } = new();
        public List<SystemSettingRecord> ModifiedSettings { get; set; } = new();
        public bool IsComplete { get; set; }
        public DateTime? CompletedAt { get; set; }
        public string? FailureReason { get; set; }
    }
}