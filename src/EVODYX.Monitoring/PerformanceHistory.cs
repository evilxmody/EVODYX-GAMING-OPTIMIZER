using System;
using System.Collections.Generic;
using System.Linq;
using EVODYX.Core.Interfaces;
using EVODYX.Core.Models;

namespace EVODYX.Monitoring
{
    public class PerformanceHistory : IPerformanceHistory
    {
        private readonly List<SystemPerformanceInfo> _history = new();
        private readonly object _lock = new();
        private readonly int _maxSamples = 300;

        public void AddSample(SystemPerformanceInfo sample)
        {
            lock (_lock)
            {
                _history.Add(sample);
                if (_history.Count > _maxSamples)
                {
                    _history.RemoveAt(0);
                }
            }
        }

        public List<SystemPerformanceInfo> GetHistory(int maxSamples = 60)
        {
            lock (_lock)
            {
                return _history.TakeLast(maxSamples).ToList();
            }
        }

        public List<SystemPerformanceInfo> GetHistorySince(DateTime since)
        {
            lock (_lock)
            {
                return _history.Where(s => s.Timestamp >= since).ToList();
            }
        }

        public void Clear()
        {
            lock (_lock)
            {
                _history.Clear();
            }
        }

        public void SetMaxSamples(int maxSamples)
        {
            lock (_lock)
            {
                if (maxSamples > 0)
                {
                    while (_history.Count > maxSamples)
                    {
                        _history.RemoveAt(0);
                    }
                }
            }
        }

        public SystemPerformanceInfo? GetLatest()
        {
            lock (_lock)
            {
                return _history.LastOrDefault();
            }
        }

        public SystemPerformanceInfo? GetPeakCpu()
        {
            lock (_lock)
            {
                return _history.OrderByDescending(s => s.CpuUsagePercent).FirstOrDefault();
            }
        }

        public SystemPerformanceInfo? GetPeakRam()
        {
            lock (_lock)
            {
                return _history.OrderByDescending(s => s.RamUsagePercent).FirstOrDefault();
            }
        }

        public SystemPerformanceInfo? GetPeakGpu()
        {
            lock (_lock)
            {
                return _history.Where(s => s.GpuUsagePercent > 0)
                    .OrderByDescending(s => s.GpuUsagePercent)
                    .FirstOrDefault();
            }
        }

        public double GetAverageCpu()
        {
            lock (_lock)
            {
                if (_history.Count == 0) return 0;
                return _history.Average(s => s.CpuUsagePercent);
            }
        }

        public double GetAverageRam()
        {
            lock (_lock)
            {
                if (_history.Count == 0) return 0;
                return _history.Average(s => s.RamUsagePercent);
            }
        }

        public double? GetAverageGpu()
        {
            lock (_lock)
            {
                var gpuSamples = _history.Where(s => s.GpuUsagePercent > 0).ToList();
                if (gpuSamples.Count == 0) return null;
                return gpuSamples.Average(s => s.GpuUsagePercent);
            }
        }
    }
}