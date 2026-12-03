using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using EVODYX.Core.Models;

namespace EVODYX.Core.Interfaces
{
    public interface IEmulatorDetector
    {
        EmulatorType SupportedType { get; }
        Task<EmulatorDetectionResult> DetectAsync();
        Task<bool> IsRunningAsync();
        Task<EmulatorInfo?> GetEmulatorInfoAsync();
        event EventHandler<EmulatorStateChangedEventArgs>? StateChanged;
    }

    public class EmulatorStateChangedEventArgs : EventArgs
    {
        public EmulatorType EmulatorType { get; set; }
        public EmulatorState PreviousState { get; set; }
        public EmulatorState CurrentState { get; set; }
        public EmulatorInfo? EmulatorInfo { get; set; }
    }

    public interface IEmulatorDetectorFactory
    {
        IEmulatorDetector CreateDetector(EmulatorType type);
        IEnumerable<IEmulatorDetector> GetAllDetectors();
        Task<EmulatorInfo?> DetectAnyAsync();
        void StartAllMonitoring(int intervalMs = 5000);
        void StopAllMonitoring();
    }
}