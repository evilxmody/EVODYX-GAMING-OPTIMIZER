using System;
using System.Threading.Tasks;
using EVODYX.Core.Models;

namespace EVODYX.Core.Interfaces
{
    public interface IGamingModeService
    {
        GamingModeState CurrentState { get; }
        GamingModeSession? CurrentSession { get; }
        Task<GamingModeResult> ActivateAsync(EmulatorInfo emulator);
        Task<GamingModeResult> DeactivateAsync(string? reason = null);
        Task<bool> IsEmulatorRunningAsync(EmulatorType type);
        event EventHandler<GamingModeStateChangedEventArgs>? StateChanged;
        event EventHandler<GamingModeProgressEventArgs>? ProgressChanged;
    }

    public class GamingModeStateChangedEventArgs : EventArgs
    {
        public GamingModeState PreviousState { get; set; }
        public GamingModeState CurrentState { get; set; }
        public GamingModeSession? Session { get; set; }
    }

    public class GamingModeProgressEventArgs : EventArgs
    {
        public string Step { get; set; } = string.Empty;
        public int ProgressPercent { get; set; }
        public string? Details { get; set; }
    }

    public interface IOptimizationService
    {
        Task<OptimizationResult> ApplyOptimizationAsync(OptimizationType type);
        Task<OptimizationResult> RevertOptimizationAsync(OptimizationType type);
        Task<OptimizationStatus> GetOptimizationStatusAsync(OptimizationType type);
        Task<List<OptimizationStatus>> GetAllOptimizationStatusesAsync();
        event EventHandler<OptimizationChangedEventArgs>? OptimizationChanged;
    }

    public enum OptimizationType
    {
        PowerPlan,
        FocusAssist,
        GameMode,
        StartupApps,
        TempFiles,
        BackgroundApps,
        NetworkOptimization,
        NvidiaSettings
    }

    public class OptimizationResult
    {
        public bool Success { get; set; }
        public OptimizationType Type { get; set; }
        public string? ErrorMessage { get; set; }
        public object? PreviousValue { get; set; }
        public object? NewValue { get; set; }
        public List<string> Warnings { get; set; } = new();
    }

    public class OptimizationStatus
    {
        public OptimizationType Type { get; set; }
        public bool IsApplied { get; set; }
        public string CurrentValue { get; set; } = string.Empty;
        public string DefaultValue { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public bool RequiresAdmin { get; set; }
        public bool RequiresRestart { get; set; }
    }

    public class OptimizationChangedEventArgs : EventArgs
    {
        public OptimizationType Type { get; set; }
        public bool IsApplied { get; set; }
        public object? PreviousValue { get; set; }
        public object? NewValue { get; set; }
    }
}