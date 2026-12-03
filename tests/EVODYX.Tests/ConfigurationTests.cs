using System.IO;
using System.Threading.Tasks;
using EVODYX.Core.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace EVODYX.Tests
{
    public class ConfigurationTests
    {
        [Fact]
        public void EVODYXConfiguration_Defaults_AreValid()
        {
            var config = new EVODYXConfiguration();

            Assert.Equal("1.0.0", config.Version);
            Assert.NotNull(config.General);
            Assert.NotNull(config.GamingMode);
            Assert.NotNull(config.Monitoring);
            Assert.NotNull(config.ProcessManager);
            Assert.NotNull(config.Backup);
            Assert.NotNull(config.Optimization);
            Assert.NotNull(config.Profiles);
        }

        [Fact]
        public void GeneralSettings_Defaults_AreReasonable()
        {
            var settings = new GeneralSettings();

            Assert.False(settings.AutoStartWithWindows);
            Assert.True(settings.MinimizeToTray);
            Assert.False(settings.StartMinimized);
            Assert.True(settings.CheckForUpdates);
            Assert.Equal("en-US", settings.Language);
            Assert.Equal("Dark", settings.Theme);
        }

        [Fact]
        public void GamingModeSettings_Defaults_AreReasonable()
        {
            var settings = new GamingModeSettings();

            Assert.True(settings.Enabled);
            Assert.True(settings.AutoActivateOnEmulatorDetected);
            Assert.True(settings.EnableFocusAssist);
            Assert.True(settings.SuppressNotifications);
            Assert.True(settings.OptimizePowerPlan);
            Assert.Equal("Ultimate Performance", settings.PreferredPowerPlan);
            Assert.True(settings.SuspendBackgroundProcesses);
            Assert.True(settings.RestoreOnExit);
            Assert.Equal(5000, settings.EmulatorDetectionIntervalMs);
        }

        [Fact]
        public void ProcessManagerSettings_Whitelist_ContainsCriticalProcesses()
        {
            var settings = new ProcessManagerSettings();

            Assert.Contains("explorer.exe", settings.Whitelist);
            Assert.Contains("dwm.exe", settings.Whitelist);
            Assert.Contains("csrss.exe", settings.Whitelist);
            Assert.Contains("winlogon.exe", settings.Whitelist);
            Assert.Contains("services.exe", settings.Whitelist);
            Assert.Contains("lsass.exe", settings.Whitelist);
        }

        [Fact]
        public void ProcessManagerSettings_Blacklist_ContainsSecurityProcesses()
        {
            var settings = new ProcessManagerSettings();

            Assert.Contains("msmpeng.exe", settings.Blacklist);
            Assert.Contains("windowsdefender.exe", settings.Blacklist);
        }

        [Fact]
        public void BackupSettings_Defaults_AreReasonable()
        {
            var settings = new BackupSettings();

            Assert.True(settings.AutoBackupBeforeChanges);
            Assert.Equal(50, settings.MaxBackups);
            Assert.Equal("backups", settings.BackupDirectory);
            Assert.True(settings.IncludeRegistry);
            Assert.True(settings.IncludeProcessState);
            Assert.True(settings.IncludePowerSettings);
            Assert.True(settings.CompressBackups);
        }
    }

    public class ConfigurationManagerTests
    {
        private readonly Mock<ILogger<ConfigurationManager>> _loggerMock;
        private readonly string _testConfigDir;

        public ConfigurationManagerTests()
        {
            _loggerMock = new Mock<ILogger<ConfigurationManager>>();
            _testConfigDir = Path.Combine(Path.GetTempPath(), "evodyx_test_config", Guid.NewGuid().ToString());
            Directory.CreateDirectory(_testConfigDir);
        }

        [Fact]
        public async Task LoadAsync_CreatesDefaultConfig_WhenNoneExists()
        {
            var manager = new ConfigurationManager(_loggerMock.Object, _testConfigDir);

            await manager.LoadAsync();

            var config = manager.Configuration;
            Assert.NotNull(config);
            Assert.Equal("1.0.0", config.Version);
        }

        [Fact]
        public async Task SaveAsync_PersistsConfiguration()
        {
            var manager = new ConfigurationManager(_loggerMock.Object, _testConfigDir);
            await manager.LoadAsync();

            manager.Configuration.General.AutoStartWithWindows = true;
            await manager.SaveAsync();

            // Reload and verify
            var manager2 = new ConfigurationManager(_loggerMock.Object, _testConfigDir);
            await manager2.LoadAsync();

            Assert.True(manager2.Configuration.General.AutoStartWithWindows);
        }

        [Fact]
        public async Task ResetToDefaultsAsync_ResetsAllSettings()
        {
            var manager = new ConfigurationManager(_loggerMock.Object, _testConfigDir);
            await manager.LoadAsync();

            manager.Configuration.General.AutoStartWithWindows = true;
            manager.Configuration.GamingMode.Enabled = false;
            await manager.SaveAsync();

            await manager.ResetToDefaultsAsync();

            Assert.False(manager.Configuration.General.AutoStartWithWindows);
            Assert.True(manager.Configuration.GamingMode.Enabled);
        }
    }
}