using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using EVODYX.Core.Models;
using EVODYX.Profiles;
using Microsoft.Extensions.Logging;

namespace EVODYX.Profiles
{
    public class BlueStacksProfile : IEmulatorProfile
    {
        private readonly ILogger<BlueStacksProfile> _logger;

        public EmulatorType Type => EmulatorType.BlueStacks;
        public string Name => "BlueStacks";
        public string DisplayName => "BlueStacks 5";
        public bool Enabled { get; set; } = true;
        public EmulatorProfileSettings Settings { get; set; } = new();
        public Dictionary<string, object> CustomSettings { get; set; } = new();

        public BlueStacksProfile(ILogger<BlueStacksProfile> logger)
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
                "HD-Player", "BlueStacks", "BstkSvc", "HD-Agent",
                "HD-LogRotator", "HD-Updater", "BlueStacks X"
            };

            Settings.ProcessBlacklist = new List<string>();

            Settings.AdvancedSettings = new Dictionary<string, object>
            {
                { "enableHyperV", true },
                { "enableVirtualization", true },
                { "gpuMode", "auto" },
                { "ramSizeMB", 4096 },
                { "cpuCores", 4 },
                { "resolution", "1920x1080" },
                { "dpi", 240 },
                { "fpsCap", 60 }
            };
        }

        public async Task<bool> ValidateAsync()
        {
            try
            {
                if (Settings.MemoryLimitMB < 0)
                {
                    _logger.LogWarning("BlueStacks: Invalid memory limit");
                    return false;
                }

                if (Settings.CpuPriority < -2 || Settings.CpuPriority > 2)
                {
                    _logger.LogWarning("BlueStacks: Invalid CPU priority");
                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "BlueStacks profile validation failed");
                return false;
            }
        }

        public async Task ApplyAsync(EmulatorInfo emulator)
        {
            _logger.LogInformation("Applying BlueStacks profile for {Emulator}", emulator.DisplayName);

            if (!Enabled)
            {
                _logger.LogInformation("BlueStacks profile is disabled, skipping");
                return;
            }

            await Task.CompletedTask;
        }

        public async Task RestoreAsync()
        {
            _logger.LogInformation("Restoring BlueStacks profile settings");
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