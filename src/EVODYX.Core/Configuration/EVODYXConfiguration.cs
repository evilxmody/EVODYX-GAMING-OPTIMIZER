using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace EVODYX.Core.Configuration
{
    public class EVODYXConfiguration
    {
        [JsonProperty("version")]
        public string Version { get; set; } = "1.0.0";

        [JsonProperty("general")]
        public GeneralSettings General { get; set; } = new();

        [JsonProperty("gamingMode")]
        public GamingModeSettings GamingMode { get; set; } = new();

        [JsonProperty("monitoring")]
        public MonitoringSettings Monitoring { get; set; } = new();

        [JsonProperty("profiles")]
        public Dictionary<string, EmulatorProfileSettings> Profiles { get; set; } = new();

        [JsonProperty("processManager")]
        public ProcessManagerSettings ProcessManager { get; set; } = new();

        [JsonProperty("backup")]
        public BackupSettings Backup { get; set; } = new();

        [JsonProperty("optimization")]
        public OptimizationSettings Optimization { get; set; } = new();
    }

    public class GeneralSettings
    {
        [JsonProperty("autoStartWithWindows")]
        public bool AutoStartWithWindows { get; set; } = false;

        [JsonProperty("minimizeToTray")]
        public bool MinimizeToTray { get; set; } = true;

        [JsonProperty("startMinimized")]
        public bool StartMinimized { get; set; } = false;

        [JsonProperty("checkForUpdates")]
        public bool CheckForUpdates { get; set; } = true;

        [JsonProperty("language")]
        public string Language { get; set; } = "en-US";

        [JsonProperty("theme")]
        public string Theme { get; set; } = "Dark";
    }

    public class GamingModeSettings
    {
        [JsonProperty("enabled")]
        public bool Enabled { get; set; } = true;

        [JsonProperty("autoActivateOnEmulatorDetected")]
        public bool AutoActivateOnEmulatorDetected { get; set; } = true;

        [JsonProperty("enableFocusAssist")]
        public bool EnableFocusAssist { get; set; } = true;

        [JsonProperty("suppressNotifications")]
        public bool SuppressNotifications { get; set; } = true;

        [JsonProperty("optimizePowerPlan")]
        public bool OptimizePowerPlan { get; set; } = true;

        [JsonProperty("preferredPowerPlan")]
        public string PreferredPowerPlan { get; set; } = "Ultimate Performance";

        [JsonProperty("suspendBackgroundProcesses")]
        public bool SuspendBackgroundProcesses { get; set; } = true;

        [JsonProperty("restoreOnExit")]
        public bool RestoreOnExit { get; set; } = true;

        [JsonProperty("emulatorDetectionIntervalMs")]
        public int EmulatorDetectionIntervalMs { get; set; } = 5000;
    }

    public class MonitoringSettings
    {
        [JsonProperty("enabled")]
        public bool Enabled { get; set; } = true;

        [JsonProperty("updateIntervalMs")]
        public int UpdateIntervalMs { get; set; } = 1000;

        [JsonProperty("showCpuTemperature")]
        public bool ShowCpuTemperature { get; set; } = true;

        [JsonProperty("showGpuTemperature")]
        public bool ShowGpuTemperature { get; set; } = true;

        [JsonProperty("showGpuUsage")]
        public bool ShowGpuUsage { get; set; } = true;

        [JsonProperty("historyLength")]
        public int HistoryLength { get; set; } = 60;

        [JsonProperty("alertThresholds")]
        public AlertThresholds AlertThresholds { get; set; } = new();
    }

    public class AlertThresholds
    {
        [JsonProperty("cpuUsagePercent")]
        public double CpuUsagePercent { get; set; } = 90;

        [JsonProperty("gpuUsagePercent")]
        public double GpuUsagePercent { get; set; } = 95;

        [JsonProperty("ramUsagePercent")]
        public double RamUsagePercent { get; set; } = 90;

        [JsonProperty("cpuTemperatureCelsius")]
        public double CpuTemperatureCelsius { get; set; } = 85;

        [JsonProperty("gpuTemperatureCelsius")]
        public double GpuTemperatureCelsius { get; set; } = 85;
    }

    public class EmulatorProfileSettings
    {
        [JsonProperty("enabled")]
        public bool Enabled { get; set; } = true;

        [JsonProperty("processNames")]
        public List<string> ProcessNames { get; set; } = new();

        [JsonProperty("customSettings")]
        public Dictionary<string, object> CustomSettings { get; set; } = new();

        [JsonProperty("priority")]
        public int Priority { get; set; } = 0;
    }

    public class ProcessManagerSettings
    {
        [JsonProperty("whitelist")]
        public List<string> Whitelist { get; set; } = new()
        {
            "explorer.exe",
            "dwm.exe",
            "csrss.exe",
            "winlogon.exe",
            "services.exe",
            "lsass.exe",
            "svchost.exe",
            "wininit.exe",
            "fontdrvhost.exe",
            "audiodg.exe",
            "conhost.exe",
            "taskhostw.exe",
            "startmenuexperiencehost.exe",
            "textinputhost.exe",
            "searchindexer.exe",
            "searchprotocolhost.exe",
            "searchfilterhost.exe"
        };

        [JsonProperty("blacklist")]
        public List<string> Blacklist { get; set; } = new()
        {
            "msmpeng.exe",
            "mrt.exe",
            "msascui.exe",
            "windowsdefender.exe",
            "wudfhost.exe",
            "spoolsv.exe",
            "spooler.exe"
        };

        [JsonProperty("protectSystemProcesses")]
        public bool ProtectSystemProcesses { get; set; } = true;

        [JsonProperty("protectSecurityProcesses")]
        public bool ProtectSecurityProcesses { get; set; } = true;

        [JsonProperty("protectGraphicsProcesses")]
        public bool ProtectGraphicsProcesses { get; set; } = true;

        [JsonProperty("protectAudioProcesses")]
        public bool ProtectAudioProcesses { get; set; } = true;

        [JsonProperty("protectNetworkProcesses")]
        public bool ProtectNetworkProcesses { get; set; } = true;

        [JsonProperty("protectInputProcesses")]
        public bool ProtectInputProcesses { get; set; } = true;

        [JsonProperty("protectSelf")]
        public bool ProtectSelf { get; set; } = true;

        [JsonProperty("warnBeforeSuspendingUnsavedApps")]
        public bool WarnBeforeSuspendingUnsavedApps { get; set; } = true;
    }

    public class BackupSettings
    {
        [JsonProperty("autoBackupBeforeChanges")]
        public bool AutoBackupBeforeChanges { get; set; } = true;

        [JsonProperty("maxBackups")]
        public int MaxBackups { get; set; } = 50;

        [JsonProperty("backupDirectory")]
        public string BackupDirectory { get; set; } = "backups";

        [JsonProperty("includeRegistry")]
        public bool IncludeRegistry { get; set; } = true;

        [JsonProperty("includeProcessState")]
        public bool IncludeProcessState { get; set; } = true;

        [JsonProperty("includePowerSettings")]
        public bool IncludePowerSettings { get; set; } = true;

        [JsonProperty("compressBackups")]
        public bool CompressBackups { get; set; } = true;
    }

    public class OptimizationSettings
    {
        [JsonProperty("manageStartupApps")]
        public bool ManageStartupApps { get; set; } = true;

        [JsonProperty("cleanTempFiles")]
        public bool CleanTempFiles { get; set; } = true;

        [JsonProperty("gameModeEnabled")]
        public bool GameModeEnabled { get; set; } = true;

        [JsonProperty("backgroundAppManagement")]
        public bool BackgroundAppManagement { get; set; } = true;

        [JsonProperty("networkOptimization")]
        public bool NetworkOptimization { get; set; } = false;

        [JsonProperty("nvidiaOptimization")]
        public bool NvidiaOptimization { get; set; } = false;
    }
}