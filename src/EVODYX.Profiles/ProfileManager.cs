using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using EVODYX.Core.Interfaces;
using EVODYX.Core.Models;
using EVODYXConfigManager = EVODYX.Core.Configuration.IConfigurationManager;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EVODYX.Profiles
{
    public class ProfileManager : IProfileManager
    {
        private readonly ILogger<ProfileManager> _logger;
        private readonly EVODYXConfigManager _configManager;
        private readonly Dictionary<EmulatorType, IEmulatorProfile> _profiles = new();
        private readonly string _profilesDirectory;

        public event EventHandler<ProfileChangedEventArgs>? ProfileChanged;

        public ProfileManager(
            ILogger<ProfileManager> logger,
            EVODYXConfigManager configManager,
            BlueStacksProfile blueStacksProfile,
            MSIAppPlayerProfile msiAppPlayerProfile,
            GameLoopProfile gameLoopProfile)
        {
            _logger = logger;
            _configManager = configManager;

            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            _profilesDirectory = Path.Combine(baseDir, "profiles");
            Directory.CreateDirectory(_profilesDirectory);

            _profiles[EmulatorType.BlueStacks] = blueStacksProfile;
            _profiles[EmulatorType.MSIAppPlayer] = msiAppPlayerProfile;
            _profiles[EmulatorType.GameLoop] = gameLoopProfile;

            LoadAllProfilesAsync().Wait();
        }

        public IEmulatorProfile GetProfile(EmulatorType type)
        {
            return _profiles.TryGetValue(type, out var profile) ? profile : null!;
        }

        public IEnumerable<IEmulatorProfile> GetAllProfiles()
        {
            return _profiles.Values;
        }

        public async Task SaveProfileAsync(IEmulatorProfile profile)
        {
            try
            {
                var fileName = $"{profile.Type}.json";
                var filePath = Path.Combine(_profilesDirectory, fileName);

                var profileData = new ProfileData
                {
                    Type = profile.Type,
                    Name = profile.Name,
                    DisplayName = profile.DisplayName,
                    Enabled = profile.Enabled,
                    Settings = profile.Settings,
                    CustomSettings = profile.CustomSettings
                };

                var json = JsonSerializer.Serialize(profileData, new JsonSerializerOptions { WriteIndented = true });
                await File.WriteAllTextAsync(filePath, json);

                var config = _configManager.Configuration;
                if (!config.Profiles.ContainsKey(profile.Type.ToString()))
                {
                    config.Profiles[profile.Type.ToString()] = new EVODYX.Core.Configuration.EmulatorProfileSettings();
                }
                config.Profiles[profile.Type.ToString()].Enabled = profile.Enabled;
                config.Profiles[profile.Type.ToString()].CustomSettings = profile.CustomSettings;

                await _configManager.SaveAsync();

                ProfileChanged?.Invoke(this, new ProfileChangedEventArgs
                {
                    EmulatorType = profile.Type,
                    ChangeType = ProfileChangeType.ProfileSaved
                });

                _logger.LogInformation("Profile saved: {Type}", profile.Type);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to save profile {Type}", profile.Type);
            }
        }

        public async Task LoadProfileAsync(EmulatorType type)
        {
            try
            {
                var fileName = $"{type}.json";
                var filePath = Path.Combine(_profilesDirectory, fileName);

                if (!File.Exists(filePath))
                {
                    _logger.LogInformation("No saved profile for {Type}, using defaults", type);
                    return;
                }

                var json = await File.ReadAllTextAsync(filePath);
                var profileData = JsonSerializer.Deserialize<ProfileData>(json);

                if (profileData != null && _profiles.TryGetValue(type, out var profile))
                {
                    profile.Enabled = profileData.Enabled;
                    profile.Settings = profileData.Settings;
                    profile.CustomSettings = profileData.CustomSettings;

                    ProfileChanged?.Invoke(this, new ProfileChangedEventArgs
                    {
                        EmulatorType = type,
                        ChangeType = ProfileChangeType.ProfileLoaded
                    });

                    _logger.LogInformation("Profile loaded: {Type}", type);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load profile {Type}", type);
            }
        }

        public async Task ResetProfileAsync(EmulatorType type)
        {
            try
            {
                if (_profiles.TryGetValue(type, out var profile))
                {
                    profile.Enabled = true;
                    profile.Settings = new EmulatorProfileSettings();
                    profile.CustomSettings = new Dictionary<string, object>();

                    var fileName = $"{type}.json";
                    var filePath = Path.Combine(_profilesDirectory, fileName);
                    if (File.Exists(filePath))
                    {
                        File.Delete(filePath);
                    }

                    await SaveProfileAsync(profile);

                    ProfileChanged?.Invoke(this, new ProfileChangedEventArgs
                    {
                        EmulatorType = type,
                        ChangeType = ProfileChangeType.ProfileReset
                    });

                    _logger.LogInformation("Profile reset: {Type}", type);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to reset profile {Type}", type);
            }
        }

        private async Task LoadAllProfilesAsync()
        {
            foreach (var type in Enum.GetValues<EmulatorType>())
            {
                if (type != EmulatorType.Unknown)
                {
                    await LoadProfileAsync(type);
                }
            }
        }

        private class ProfileData
        {
            public EmulatorType Type { get; set; }
            public string Name { get; set; } = "";
            public string DisplayName { get; set; } = "";
            public bool Enabled { get; set; }
            public EmulatorProfileSettings Settings { get; set; } = new();
            public Dictionary<string, object> CustomSettings { get; set; } = new();
        }
    }
}