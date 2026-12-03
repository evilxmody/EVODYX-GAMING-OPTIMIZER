using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using EVODYX.Core.Models;
using EVODYX.Profiles;
using Microsoft.Extensions.Logging;

namespace EVODYX.Profiles
{
    public class GameLoopProfile : IEmulatorProfile
    {
        private readonly ILogger<GameLoopProfile> _logger;

        public EmulatorType Type => EmulatorType.GameLoop;
        public string Name => "GameLoop";
        public string DisplayName => "GameLoop";
        public bool Enabled { get; set; } = true;
        public EmulatorProfileSettings Settings { get; set; } = new();
        public Dictionary<string, object> CustomSettings { get; set; } = new();

        public GameLoopProfile(ILogger<GameLoopProfile> logger)
        {
            _logger = logger;
            InitializeDefaults();
        }

        private void InitializeDefaults()
        {
            Settings.EnableGamingMode = true;
            Settings.EnableFocusAssist = true;
            Settings.OptimizePowerPlan = true;
            Settings.PreferredPowerPlan = "Ultimate Performance";
            Settings.SuspendBackgroundProcesses = true;
            Settings.CpuPriority = 0;
            Settings.MemoryLimitMB = 0;

            Settings.ProcessWhitelist = new List<string>
            {
                "GameLoop", "TxGameAssistant", "AndroidEmulator",
                "aow_exe", "GameLoopVM", "GameLoopService"
            };

            Settings.ProcessBlacklist = new List<string>();

            Settings.AdvancedSettings = new Dictionary<string, object>
            {
                { "enableVirtualization", true },
                { "gpuMode", "auto" },
                { "ramSizeMB", 4096 },
                { "cpuCores", 4 },
                { "resolution", "1920x1080" },
                { "dpi", 240 },
                { "fpsCap", 60 },
                { "rootAccess", false },
                { "engineMode", "performance" }
            };
        }

        public async Task<bool> ValidateAsync()
        {
            try
            {
                if (Settings.MemoryLimitMB < 0)
                {
                    _logger.LogWarning("GameLoop: Invalid memory limit");
                    return false;
                }

                if (Settings.CpuPriority < -2 || Settings.CpuPriority > 2)
                {
                    _logger.LogWarning("GameLoop: Invalid CPU priority");
                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "GameLoop profile validation failed");
                return false;
            }
        }

        public async Task ApplyAsync(EmulatorInfo emulator)
        {
            _logger.LogInformation("Applying GameLoop profile for {Emulator}", emulator.DisplayName);

            if (!Enabled)
            {
                _logger.LogInformation("GameLoop profile is disabled, skipping");
                return;
            }

            await Task.CompletedTask;
        }

        public async Task RestoreAsync()
        {
            _logger.LogInformation("Restoring GameLoop profile settings");
            await Task.CompletedTask;
        }

        public void SetCustomSetting(string key, object value)
        {
            CustomSettings[key] = value;
        }

        public T? GetCustomSetting<T>(string key, T? defaultValue = default)
        {
            if (CustomSettings.TryGetValue(key, out var value) && value is T typedValue)
            {
                return typedValue;
            }
            return defaultValue;
        }
    }
}