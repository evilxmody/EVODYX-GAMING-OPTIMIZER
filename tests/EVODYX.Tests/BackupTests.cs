using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using EVODYX.Backup;
using EVODYX.Core.Configuration;
using EVODYX.Core.Interfaces;
using EVODYX.Core.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;

namespace EVODYX.Tests
{
    public class RecoveryJournalTests
    {
        private readonly RecoveryJournal _journal;
        private readonly Mock<ILogger<RecoveryJournal>> _loggerMock;
        private readonly string _testRecoveryDir;

        public RecoveryJournalTests()
        {
            _loggerMock = new Mock<ILogger<RecoveryJournal>>();
            _testRecoveryDir = Path.Combine(Path.GetTempPath(), "evodyx_test_recovery", Guid.NewGuid().ToString());
            Directory.CreateDirectory(_testRecoveryDir);

            // We need to test with a custom directory, so we'll use reflection or create a testable version
            // For now, test the core logic
        }

        [Fact]
        public void RecoveryEntry_CanBeCreated_WithAllFields()
        {
            var entry = new RecoveryEntry
            {
                SessionId = "test-session-123",
                BackupId = "backup-456",
                CreatedAt = DateTime.Now,
                SessionState = GamingModeState.Active,
                IsComplete = false
            };

            entry.SuspendedProcesses.Add(new SuspendedProcessRecord
            {
                ProcessId = 1234,
                ProcessName = "notepad.exe",
                SuspendedAt = DateTime.Now,
                OriginalPriority = ProcessPriorityClass.Normal
            });

            entry.ModifiedSettings.Add(new SystemSettingRecord
            {
                SettingName = "PowerPlan",
                SettingPath = "power_plan",
                OriginalValue = "Balanced",
                NewValue = "Ultimate Performance",
                ModifiedAt = DateTime.Now
            });

            Assert.Equal("test-session-123", entry.SessionId);
            Assert.Single(entry.SuspendedProcesses);
            Assert.Single(entry.ModifiedSettings);
            Assert.False(entry.IsComplete);
        }
    }

    public class SystemPerformanceInfoTests
    {
        [Fact]
        public void RamUsagePercent_CalculatesCorrectly()
        {
            var info = new SystemPerformanceInfo
            {
                TotalRamBytes = 16_000_000_000, // 16 GB
                AvailableRamBytes = 8_000_000_000, // 8 GB
                CpuUsagePercent = 50,
                GpuUsagePercent = 30
            };

            Assert.Equal(8_000_000_000, info.UsedRamBytes);
            Assert.Equal(50.0, info.RamUsagePercent);
        }

        [Fact]
        public void RamUsagePercent_HandlesZeroTotal()
        {
            var info = new SystemPerformanceInfo
            {
                TotalRamBytes = 0,
                AvailableRamBytes = 0
            };

            Assert.Equal(0, info.RamUsagePercent);
        }
    }

    public class GamingModeSessionTests
    {
        [Fact]
        public void Duration_CalculatesCorrectly()
        {
            var session = new GamingModeSession
            {
                StartedAt = DateTime.Now.AddMinutes(-30),
                EndedAt = DateTime.Now
            };

            Assert.True(session.Duration.TotalMinutes >= 29 && session.Duration.TotalMinutes <= 31);
        }

        [Fact]
        public void Duration_WorksForActiveSession()
        {
            var session = new GamingModeSession
            {
                StartedAt = DateTime.Now.AddMinutes(-10)
                // EndedAt is null for active session
            };

            Assert.True(session.Duration.TotalMinutes >= 9 && session.Duration.TotalMinutes <= 11);
        }
    }
}