using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using EVODYX.Core.Models;
using EVODYX.Profiles;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace EVODYX.Tests
{
    public class EmulatorProfileTests
    {
        [Fact]
        public void BlueStacksProfile_Defaults_AreValid()
        {
            var logger = new Mock<ILogger<BlueStacksProfile>>().Object;
            var profile = new BlueStacksProfile(logger);

            Assert.Equal(EmulatorType.BlueStacks, profile.Type);
            Assert.Equal("BlueStacks", profile.Name);
            Assert.Equal("BlueStacks 5", profile.DisplayName);
            Assert.True(profile.Enabled);
            Assert.NotNull(profile.Settings);
            Assert.NotNull(profile.CustomSettings);

            Assert.True(profile.Settings.EnableGamingMode);
            Assert.True(profile.Settings.EnableFocusAssist);
            Assert.True(profile.Settings.OptimizePowerPlan);
            Assert.Equal("Ultimate Performance", profile.Settings.PreferredPowerPlan);
            Assert.True(profile.Settings.SuspendBackgroundProcesses);

            Assert.Contains("HD-Player", profile.Settings.ProcessWhitelist);
            Assert.Contains("BlueStacks", profile.Settings.ProcessWhitelist);
        }

        [Fact]
        public void MSIAppPlayerProfile_Defaults_AreValid()
        {
            var logger = new Mock<ILogger<MSIAppPlayerProfile>>().Object;
            var profile = new MSIAppPlayerProfile(logger);

            Assert.Equal(EmulatorType.MSIAppPlayer, profile.Type);
            Assert.Equal("MSIAppPlayer", profile.Name);
            Assert.Equal("MSI App Player", profile.DisplayName);
            Assert.True(profile.Enabled);

            Assert.Contains("MSIAppPlayer", profile.Settings.ProcessWhitelist);
            Assert.Contains("AppPlayer", profile.Settings.ProcessWhitelist);
            Assert.Contains("Nox", profile.Settings.ProcessWhitelist);
        }

        [Fact]
        public void GameLoopProfile_Defaults_AreValid()
        {
            var logger = new Mock<ILogger<GameLoopProfile>>().Object;
            var profile = new GameLoopProfile(logger);

            Assert.Equal(EmulatorType.GameLoop, profile.Type);
            Assert.Equal("GameLoop", profile.Name);
            Assert.Equal("GameLoop", profile.DisplayName);
            Assert.True(profile.Enabled);

            Assert.Contains("GameLoop", profile.Settings.ProcessWhitelist);
            Assert.Contains("TxGameAssistant", profile.Settings.ProcessWhitelist);
        }

        [Fact]
        public async Task BlueStacksProfile_ValidateAsync_ReturnsTrue_ForValidSettings()
        {
            var logger = new Mock<ILogger<BlueStacksProfile>>().Object;
            var profile = new BlueStacksProfile(logger);

            var result = await profile.ValidateAsync();

            Assert.True(result);
        }

        [Fact]
        public async Task BlueStacksProfile_ValidateAsync_ReturnsFalse_ForInvalidMemory()
        {
            var logger = new Mock<ILogger<BlueStacksProfile>>().Object;
            var profile = new BlueStacksProfile(logger);
            profile.Settings.MemoryLimitMB = -1;

            var result = await profile.ValidateAsync();

            Assert.False(result);
        }

        [Fact]
        public async Task BlueStacksProfile_ValidateAsync_ReturnsFalse_ForInvalidCpuPriority()
        {
            var logger = new Mock<ILogger<BlueStacksProfile>>().Object;
            var profile = new BlueStacksProfile(logger);
            profile.Settings.CpuPriority = 5; // Invalid, max is 2

            var result = await profile.ValidateAsync();

            Assert.False(result);
        }

        [Fact]
        public void CustomSettings_WorkCorrectly()
        {
            var logger = new Mock<ILogger<BlueStacksProfile>>().Object;
            var profile = new BlueStacksProfile(logger);

            profile.SetCustomSetting("testKey", "testValue");
            var value = profile.GetCustomSetting<string>("testKey");

            Assert.Equal("testValue", value);
        }

        [Fact]
        public void CustomSettings_ReturnsDefault_ForMissingKey()
        {
            var logger = new Mock<ILogger<BlueStacksProfile>>().Object;
            var profile = new BlueStacksProfile(logger);

            var value = profile.GetCustomSetting<string>("missingKey", "defaultValue");

            Assert.Equal("defaultValue", value);
        }
    }

    public class EmulatorInfoTests
    {
        [Fact]
        public void EmulatorInfo_CanBeCreated_WithAllFields()
        {
            var info = new EmulatorInfo
            {
                Type = EmulatorType.BlueStacks,
                Name = "BlueStacks",
                DisplayName = "BlueStacks 5",
                ExecutablePath = @"C:\Program Files\BlueStacks\HD-Player.exe",
                InstallPath = @"C:\Program Files\BlueStacks",
                Version = "5.10.0",
                State = EmulatorState.Running,
                StartedAt = DateTime.Now,
                TotalMemoryBytes = 2_000_000_000,
                CpuUsagePercent = 25.5
            };

            Assert.Equal(EmulatorType.BlueStacks, info.Type);
            Assert.Equal("BlueStacks 5", info.DisplayName);
            Assert.Equal(EmulatorState.Running, info.State);
        }

        [Fact]
        public void ProcessInfo_CanBeCreated()
        {
            var proc = new ProcessInfo
            {
                ProcessId = 1234,
                ProcessName = "HD-Player",
                MainModulePath = @"C:\Program Files\BlueStacks\HD-Player.exe",
                MemoryBytes = 500_000_000,
                CpuUsagePercent = 15.2,
                StartTime = DateTime.Now.AddHours(-1),
                Priority = ProcessPriorityClass.Normal,
                IsEmulatorProcess = true,
                HasMainWindow = true,
                WindowTitle = "BlueStacks 5"
            };

            Assert.Equal(1234, proc.ProcessId);
            Assert.True(proc.IsEmulatorProcess);
            Assert.True(proc.HasMainWindow);
        }
    }
}