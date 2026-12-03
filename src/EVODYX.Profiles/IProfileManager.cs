using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using EVODYX.Core.Models;

namespace EVODYX.Profiles
{
    public interface IProfileManager
    {
        IEmulatorProfile GetProfile(EmulatorType type);
        IEnumerable<IEmulatorProfile> GetAllProfiles();
        Task SaveProfileAsync(IEmulatorProfile profile);
        Task LoadProfileAsync(EmulatorType type);
        Task ResetProfileAsync(EmulatorType type);
        event EventHandler<ProfileChangedEventArgs>? ProfileChanged;
    }

    public class ProfileChangedEventArgs : EventArgs
    {
        public EmulatorType EmulatorType { get; set; }
        public ProfileChangeType ChangeType { get; set; }
    }

    public enum ProfileChangeType
    {
        SettingChanged,
        EnabledChanged,
        ProfileSaved,
        ProfileLoaded,
        ProfileReset
    }

    public interface IEmulatorProfile
    {
        EmulatorType Type { get; }
        string Name { get; }
        string DisplayName { get; }
        bool Enabled { get; set; }
        EmulatorProfileSettings Settings { get; set; }
        Dictionary<string, object> CustomSettings { get; set; }
        Task<bool> ValidateAsync();
        Task ApplyAsync(EmulatorInfo emulator);
        Task RestoreAsync();
    }

    public class EmulatorProfileSettings
    {
        public bool EnableGamingMode { get; set; } = true;
        public bool EnableFocusAssist { get; set; } = true;
        public bool OptimizePowerPlan { get; set; } = true;
        public string PreferredPowerPlan { get; set; } = "Ultimate Performance";
        public bool SuspendBackgroundProcesses { get; set; } = true;
        public List<string> ProcessWhitelist { get; set; } = new();
        public List<string> ProcessBlacklist { get; set; } = new();
        public int CpuPriority { get; set; } = 0;
        public long MemoryLimitMB { get; set; } = 0;
        public Dictionary<string, object> AdvancedSettings { get; set; } = new();
    }
}