using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using EVODYX.Core.Interfaces;
using EVODYX.Core.Models;
using Microsoft.Extensions.Logging;
using EVODYX.Services.Detectors;

namespace EVODYX.Services
{
    public class EmulatorDetectorFactory : IEmulatorDetectorFactory
    {
        private readonly ILogger<EmulatorDetectorFactory> _logger;
        private readonly BlueStacksDetector _blueStacksDetector;
        private readonly MSIAppPlayerDetector _msiAppPlayerDetector;
        private readonly GameLoopDetector _gameLoopDetector;
        private readonly List<IEmulatorDetector> _detectors;

        public EmulatorDetectorFactory(
            ILogger<EmulatorDetectorFactory> logger,
            BlueStacksDetector blueStacksDetector,
            MSIAppPlayerDetector msiAppPlayerDetector,
            GameLoopDetector gameLoopDetector)
        {
            _logger = logger;
            _blueStacksDetector = blueStacksDetector;
            _msiAppPlayerDetector = msiAppPlayerDetector;
            _gameLoopDetector = gameLoopDetector;

            _detectors = new List<IEmulatorDetector>
            {
                _blueStacksDetector,
                _msiAppPlayerDetector,
                _gameLoopDetector
            };
        }

        public IEmulatorDetector CreateDetector(EmulatorType type)
        {
            return type switch
            {
                EmulatorType.BlueStacks => _blueStacksDetector,
                EmulatorType.MSIAppPlayer => _msiAppPlayerDetector,
                EmulatorType.GameLoop => _gameLoopDetector,
                _ => throw new ArgumentException($"Unsupported emulator type: {type}")
            };
        }

        public IEnumerable<IEmulatorDetector> GetAllDetectors()
        {
            return _detectors;
        }

        public async Task<EmulatorInfo?> DetectAnyAsync()
        {
            foreach (var detector in _detectors)
            {
                try
                {
                    var result = await detector.DetectAsync();
                    if (result.Success && result.Emulator != null)
                    {
                        return result.Emulator;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error detecting with {DetectorType}", detector.GetType().Name);
                }
            }
            return null;
        }

        public void StartAllMonitoring(int intervalMs = 5000)
        {
            foreach (var detector in _detectors)
            {
                if (detector is BlueStacksDetector bs)
                    bs.StartMonitoring(intervalMs);
                else if (detector is MSIAppPlayerDetector msi)
                    msi.StartMonitoring(intervalMs);
                else if (detector is GameLoopDetector gl)
                    gl.StartMonitoring(intervalMs);
            }
        }

        public void StopAllMonitoring()
        {
            foreach (var detector in _detectors)
            {
                if (detector is BlueStacksDetector bs)
                    bs.StopMonitoring();
                else if (detector is MSIAppPlayerDetector msi)
                    msi.StopMonitoring();
                else if (detector is GameLoopDetector gl)
                    gl.StopMonitoring();
            }
        }
    }
}