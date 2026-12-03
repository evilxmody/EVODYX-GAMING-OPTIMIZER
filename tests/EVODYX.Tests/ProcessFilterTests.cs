using System;
using EVODYX.Core.Configuration;
using EVODYX.ProcessManager;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;

namespace EVODYX.Tests
{
    public class ProcessFilterTests
    {
        private readonly ProcessFilter _filter;
        private readonly Mock<ILogger<ProcessFilter>> _loggerMock;
        private readonly ProcessManagerSettings _settings;

        public ProcessFilterTests()
        {
            _loggerMock = new Mock<ILogger<ProcessFilter>>();
            _settings = new ProcessManagerSettings
            {
                ProtectSystemProcesses = true,
                ProtectSecurityProcesses = true,
                ProtectGraphicsProcesses = true,
                ProtectAudioProcesses = true,
                ProtectNetworkProcesses = true,
                ProtectInputProcesses = true,
                ProtectSelf = true,
                WarnBeforeSuspendingUnsavedApps = true
            };

            var options = Options.Create(new EVODYXConfiguration { ProcessManager = _settings });
            _filter = new ProcessFilter(_loggerMock.Object, options);
        }

        [Fact]
        public void IsWhitelisted_ReturnsTrue_ForWhitelistedProcess()
        {
            Assert.True(_filter.IsWhitelisted("explorer.exe"));
            Assert.True(_filter.IsWhitelisted("dwm.exe"));
            Assert.True(_filter.IsWhitelisted("EXPLORER.EXE")); // Case insensitive
        }

        [Fact]
        public void IsWhitelisted_ReturnsFalse_ForNonWhitelistedProcess()
        {
            Assert.False(_filter.IsWhitelisted("notepad.exe"));
            Assert.False(_filter.IsWhitelisted("chrome.exe"));
        }

        [Fact]
        public void IsBlacklisted_ReturnsTrue_ForBlacklistedProcess()
        {
            Assert.True(_filter.IsBlacklisted("msmpeng.exe"));
            Assert.True(_filter.IsBlacklisted("windowsdefender.exe"));
        }

        [Fact]
        public void IsSystemCritical_ReturnsTrue_ForCriticalProcesses()
        {
            Assert.True(_filter.IsSystemCritical(4, "System"));
            Assert.True(_filter.IsSystemCritical(100, "csrss.exe"));
            Assert.True(_filter.IsSystemCritical(101, "winlogon.exe"));
            Assert.True(_filter.IsSystemCritical(102, "services.exe"));
            Assert.True(_filter.IsSystemCritical(103, "lsass.exe"));
        }

        [Fact]
        public void IsSystemCritical_ReturnsFalse_ForNormalProcesses()
        {
            Assert.False(_filter.IsSystemCritical(1000, "notepad.exe"));
            Assert.False(_filter.IsSystemCritical(1001, "chrome.exe"));
        }

        [Fact]
        public void IsSecurityProcess_ReturnsTrue_ForSecurityProcesses()
        {
            Assert.True(_filter.IsSecurityProcess(100, "msmpeng.exe"));
            Assert.True(_filter.IsSecurityProcess(101, "windowsdefender.exe"));
            Assert.True(_filter.IsSecurityProcess(102, "avp.exe"));
        }

        [Fact]
        public void IsGraphicsProcess_ReturnsTrue_ForGraphicsProcesses()
        {
            Assert.True(_filter.IsGraphicsProcess(100, "nvcontainer.exe"));
            Assert.True(_filter.IsGraphicsProcess(101, "radeonsettings.exe"));
            Assert.True(_filter.IsGraphicsProcess(102, "igfxem.exe"));
        }

        [Fact]
        public void IsAudioProcess_ReturnsTrue_ForAudioProcesses()
        {
            Assert.True(_filter.IsAudioProcess(100, "audiodg.exe"));
            Assert.True(_filter.IsAudioProcess(101, "rthdvcpl.exe"));
        }

        [Fact]
        public void IsNetworkProcess_ReturnsTrue_ForNetworkProcesses()
        {
            Assert.True(_filter.IsNetworkProcess(100, "dhcpclient.exe"));
            Assert.True(_filter.IsNetworkProcess(101, "dnscache.exe"));
        }

        [Fact]
        public void IsInputProcess_ReturnsTrue_ForInputProcesses()
        {
            Assert.True(_filter.IsInputProcess(100, "tabtip.exe"));
        }

        [Fact]
        public void IsEmulatorProcess_ReturnsTrue_ForEmulatorProcesses()
        {
            Assert.True(_filter.IsEmulatorProcess("HD-Player"));
            Assert.True(_filter.IsEmulatorProcess("BlueStacks"));
            Assert.True(_filter.IsEmulatorProcess("MSIAppPlayer"));
            Assert.True(_filter.IsEmulatorProcess("AppPlayer"));
            Assert.True(_filter.IsEmulatorProcess("GameLoop"));
            Assert.True(_filter.IsEmulatorProcess("TxGameAssistant"));
        }

        [Fact]
        public void CanSafelySuspend_ReturnsFalse_ForWhitelisted()
        {
            var result = _filter.CanSafelySuspend(1000, "explorer.exe", _settings);
            Assert.False(result);
        }

        [Fact]
        public void CanSafelySuspend_ReturnsFalse_ForBlacklisted()
        {
            var result = _filter.CanSafelySuspend(1000, "msmpeng.exe", _settings);
            Assert.False(result);
        }

        [Fact]
        public void CanSafelySuspend_ReturnsFalse_ForSystemCritical()
        {
            var result = _filter.CanSafelySuspend(1000, "csrss.exe", _settings);
            Assert.False(result);
        }

        [Fact]
        public void CanSafelySuspend_ReturnsFalse_ForSecurityProcess()
        {
            var result = _filter.CanSafelySuspend(1000, "msmpeng.exe", _settings);
            Assert.False(result);
        }

        [Fact]
        public void CanSafelySuspend_ReturnsFalse_ForEmulatorProcess()
        {
            var result = _filter.CanSafelySuspend(1000, "HD-Player", _settings);
            Assert.False(result);
        }

        [Fact]
        public void CanSafelySuspend_ReturnsTrue_ForNormalUserProcess()
        {
            var result = _filter.CanSafelySuspend(1000, "notepad.exe", _settings);
            Assert.True(result);
        }

        [Fact]
        public void CanSafelySuspend_ReturnsTrue_ForBrowserProcess()
        {
            var result = _filter.CanSafelySuspend(1000, "chrome.exe", _settings);
            Assert.True(result);
        }
    }
}