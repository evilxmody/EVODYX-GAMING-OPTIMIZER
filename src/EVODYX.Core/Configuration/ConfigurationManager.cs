using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using EVODYX.Core.Configuration;

namespace EVODYX.Core.Configuration
{
    public interface IConfigurationManager
    {
        EVODYXConfiguration Configuration { get; }
        Task LoadAsync();
        Task SaveAsync();
        Task ResetToDefaultsAsync();
        event EventHandler<ConfigurationChangedEventArgs> ConfigurationChanged;
    }

    public class ConfigurationChangedEventArgs : EventArgs
    {
        public string SectionName { get; set; } = string.Empty;
        public object? OldValue { get; set; }
        public object? NewValue { get; set; }
    }

    public class ConfigurationManager : IConfigurationManager
    {
        private readonly ILogger<ConfigurationManager> _logger;
        private readonly string _configFilePath;
        private EVODYXConfiguration _configuration = new();
        private readonly object _lock = new();
        private FileSystemWatcher? _fileWatcher;

        public EVODYXConfiguration Configuration => _configuration;

        public event EventHandler<ConfigurationChangedEventArgs>? ConfigurationChanged;

        public ConfigurationManager(ILogger<ConfigurationManager> logger, string? configDirectory = null)
        {
            _logger = logger;
            var directory = configDirectory ?? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config");
            Directory.CreateDirectory(directory);
            _configFilePath = Path.Combine(directory, "evodyx-config.json");
        }

        public async Task LoadAsync()
        {
            try
            {
                if (File.Exists(_configFilePath))
                {
                    var json = await File.ReadAllTextAsync(_configFilePath);
                    var loadedConfig = JsonConvert.DeserializeObject<EVODYXConfiguration>(json);
                    if (loadedConfig != null)
                    {
                        lock (_lock)
                        {
                            _configuration = loadedConfig;
                        }
                        _logger.LogInformation("Configuration loaded from {Path}", _configFilePath);
                    }
                }
                else
                {
                    _logger.LogInformation("No configuration file found, using defaults");
                    await SaveAsync();
                }

                SetupFileWatcher();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load configuration");
                throw;
            }
        }

        public async Task SaveAsync()
        {
            try
            {
                lock (_lock)
                {
                    var json = JsonConvert.SerializeObject(_configuration, Formatting.Indented);
                    var tempPath = _configFilePath + ".tmp";
                    File.WriteAllText(tempPath, json);
                    File.Move(tempPath, _configFilePath, true);
                }
                _logger.LogDebug("Configuration saved to {Path}", _configFilePath);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to save configuration");
                throw;
            }
        }

        public async Task ResetToDefaultsAsync()
        {
            var oldConfig = _configuration;
            lock (_lock)
            {
                _configuration = new EVODYXConfiguration();
            }
            await SaveAsync();
            OnConfigurationChanged("All", oldConfig, _configuration);
        }

        public void UpdateSection<T>(string sectionName, T newValue) where T : class
        {
            var oldValue = GetSectionValue(sectionName);
            SetSectionValue(sectionName, newValue);
            OnConfigurationChanged(sectionName, oldValue, newValue);
        }

        private object? GetSectionValue(string sectionName)
        {
            return sectionName switch
            {
                "General" => _configuration.General,
                "GamingMode" => _configuration.GamingMode,
                "Monitoring" => _configuration.Monitoring,
                "ProcessManager" => _configuration.ProcessManager,
                "Backup" => _configuration.Backup,
                "Optimization" => _configuration.Optimization,
                _ => null
            };
        }

        private void SetSectionValue(string sectionName, object value)
        {
            switch (sectionName)
            {
                case "General":
                    _configuration.General = (GeneralSettings)value;
                    break;
                case "GamingMode":
                    _configuration.GamingMode = (GamingModeSettings)value;
                    break;
                case "Monitoring":
                    _configuration.Monitoring = (MonitoringSettings)value;
                    break;
                case "ProcessManager":
                    _configuration.ProcessManager = (ProcessManagerSettings)value;
                    break;
                case "Backup":
                    _configuration.Backup = (BackupSettings)value;
                    break;
                case "Optimization":
                    _configuration.Optimization = (OptimizationSettings)value;
                    break;
            }
        }

        private void OnConfigurationChanged(string sectionName, object? oldValue, object? newValue)
        {
            ConfigurationChanged?.Invoke(this, new ConfigurationChangedEventArgs
            {
                SectionName = sectionName,
                OldValue = oldValue,
                NewValue = newValue
            });
        }

        private void SetupFileWatcher()
        {
            try
            {
                var directory = Path.GetDirectoryName(_configFilePath);
                var fileName = Path.GetFileName(_configFilePath);

                _fileWatcher = new FileSystemWatcher(directory!, fileName)
                {
                    NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size,
                    EnableRaisingEvents = true
                };

                _fileWatcher.Changed += async (sender, e) =>
                {
                    await Task.Delay(500);
                    await LoadAsync();
                };
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to setup file watcher for configuration");
            }
        }

        public void Dispose()
        {
            _fileWatcher?.Dispose();
        }
    }
}