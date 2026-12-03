using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using EVODYX.Core.Interfaces;
using EVODYX.Core.Models;
using Microsoft.Extensions.Logging;

namespace EVODYX.Backup
{
    public class RecoveryJournal : IRecoveryJournal
    {
        private readonly ILogger<RecoveryJournal> _logger;
        private readonly string _journalDirectory;
        private readonly object _lock = new();

        public RecoveryJournal(ILogger<RecoveryJournal> logger)
        {
            _logger = logger;
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            _journalDirectory = Path.Combine(baseDir, "recovery");
            Directory.CreateDirectory(_journalDirectory);
        }

        public async Task<RecoveryEntry?> GetPendingRecoveryAsync()
        {
            try
            {
                var files = Directory.GetFiles(_journalDirectory, "recovery_*.json")
                    .OrderByDescending(f => File.GetCreationTime(f))
                    .ToList();

                foreach (var file in files)
                {
                    try
                    {
                        var json = await File.ReadAllTextAsync(file);
                        var entry = JsonSerializer.Deserialize<RecoveryEntry>(json);
                        if (entry != null && !entry.IsComplete)
                        {
                            _logger.LogInformation("Found pending recovery: {SessionId}", entry.SessionId);
                            return entry;
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Failed to read recovery file {File}", file);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error reading recovery journal");
            }
            return null;
        }

        public async Task SaveRecoveryEntryAsync(RecoveryEntry entry)
        {
            try
            {
                lock (_lock)
                {
                    var fileName = $"recovery_{entry.SessionId}.json";
                    var filePath = Path.Combine(_journalDirectory, fileName);
                    var json = JsonSerializer.Serialize(entry, new JsonSerializerOptions { WriteIndented = true });
                    File.WriteAllText(filePath, json);
                }
                _logger.LogDebug("Saved recovery entry: {SessionId}", entry.SessionId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to save recovery entry");
            }
        }

        public async Task MarkRecoveryCompleteAsync(string sessionId)
        {
            try
            {
                var files = Directory.GetFiles(_journalDirectory, $"recovery_{sessionId}.json");
                foreach (var file in files)
                {
                    var json = await File.ReadAllTextAsync(file);
                    var entry = JsonSerializer.Deserialize<RecoveryEntry>(json);
                    if (entry != null)
                    {
                        entry.IsComplete = true;
                        entry.CompletedAt = DateTime.Now;
                        var updatedJson = JsonSerializer.Serialize(entry, new JsonSerializerOptions { WriteIndented = true });
                        await File.WriteAllTextAsync(file, updatedJson);
                    }
                }
                _logger.LogInformation("Marked recovery complete: {SessionId}", sessionId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to mark recovery complete");
            }
        }

        public async Task<List<RecoveryEntry>> GetRecoveryHistoryAsync()
        {
            var history = new List<RecoveryEntry>();

            try
            {
                var files = Directory.GetFiles(_journalDirectory, "recovery_*.json")
                    .OrderByDescending(f => File.GetCreationTime(f))
                    .ToList();

                foreach (var file in files)
                {
                    try
                    {
                        var json = await File.ReadAllTextAsync(file);
                        var entry = JsonSerializer.Deserialize<RecoveryEntry>(json);
                        if (entry != null)
                        {
                            history.Add(entry);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Failed to read recovery file {File}", file);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error reading recovery history");
            }

            return history;
        }

        public async Task CleanupOldEntriesAsync(int maxAgeDays = 30)
        {
            try
            {
                var cutoff = DateTime.Now.AddDays(-maxAgeDays);
                var files = Directory.GetFiles(_journalDirectory, "recovery_*.json");

                foreach (var file in files)
                {
                    var creationTime = File.GetCreationTime(file);
                    if (creationTime < cutoff)
                    {
                        File.Delete(file);
                        _logger.LogDebug("Cleaned up old recovery entry: {File}", file);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to cleanup old recovery entries");
            }
        }
    }
}