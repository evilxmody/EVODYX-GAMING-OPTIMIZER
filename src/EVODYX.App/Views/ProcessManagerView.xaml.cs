using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using EVODYX.App.ViewModels;
using EVODYX.Core.Models;
using EVODYX.Core.Interfaces;

namespace EVODYX.App.Views
{
    public partial class ProcessManagerView : UserControl
    {
        private readonly ObservableCollection<ProcessViewModel> _processes = new();
        private readonly HashSet<int> _selectedProcesses = new();
        private string _searchText = "";

        public ProcessManagerView()
        {
            InitializeComponent();

            var boolToVis = new BooleanToVisibilityConverter();
            Resources["BoolToVis"] = boolToVis;

            ProcessList.ItemsSource = _processes;

            Loaded += ProcessManagerView_Loaded;
        }

        private async void ProcessManagerView_Loaded(object sender, RoutedEventArgs e)
        {
            await RefreshProcessesAsync();
        }

        private async void BtnRefresh_Click(object sender, RoutedEventArgs e)
        {
            await RefreshProcessesAsync();
        }

        private async Task RefreshProcessesAsync()
        {
            if (DataContext is not MainViewModel vm) return;

            BtnRefresh.IsEnabled = false;
            BtnRefresh.Content = "Refreshing...";

            try
            {
                var processes = await vm.ProcessManager.GetRunningProcessesAsync();

                await System.Windows.Application.Current.Dispatcher.InvokeAsync(() =>
                {
                    _processes.Clear();

                    foreach (var proc in processes)
                    {
                        if (!string.IsNullOrEmpty(_searchText) &&
                            !proc.ProcessName.Contains(_searchText, StringComparison.OrdinalIgnoreCase))
                            continue;

                        var isSuspended = vm.ProcessManager.GetSuspendedProcesses().Any(p => p.ProcessId == proc.ProcessId);
                        var canSuspend = false;
                        try
                        {
                            canSuspend = await vm.ProcessManager.CanSafelySuspendAsync(proc.ProcessId);
                        }
                        catch { }

                        var isSystemCritical = proc.ProcessId <= 4 || IsKnownSystemProcess(proc.ProcessName);

                        _processes.Add(new ProcessViewModel
                        {
                            ProcessId = proc.ProcessId,
                            ProcessName = proc.ProcessName,
                            MemoryBytes = proc.MemoryBytes,
                            MemoryFormatted = FormatBytes(proc.MemoryBytes),
                            CpuUsagePercent = proc.CpuUsagePercent,
                            CpuFormatted = $"{proc.CpuUsagePercent:F1}%",
                            CpuColor = proc.CpuUsagePercent > 50 ? new SolidColorBrush(Colors.Orange) : new SolidColorBrush(Colors.White),
                            IsEmulatorProcess = proc.IsEmulatorProcess,
                            IsSystemCritical = isSystemCritical,
                            StatusText = isSuspended ? "SUSPENDED" : (canSuspend ? "RUNNING" : "PROTECTED"),
                            StatusColor = isSuspended ? new SolidColorBrush(Colors.LimeGreen) :
                                            canSuspend ? new SolidColorBrush(Colors.Gray) : new SolidColorBrush(Colors.Orange)
                        });
                    }

                    UpdateButtonStates();
                });
            }
            catch (Exception ex)
            {
                vm.StatusMessage = $"Error refreshing processes: {ex.Message}";
            }
            finally
            {
                BtnRefresh.IsEnabled = true;
                BtnRefresh.Content = "Refresh";
            }
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            _searchText = SearchBox.Text;
            _ = RefreshProcessesAsync();
        }

        private void SelectCheckBox_Checked(object sender, RoutedEventArgs e)
        {
            if (sender is CheckBox cb && cb.Tag is int pid)
            {
                _selectedProcesses.Add(pid);
                UpdateButtonStates();
            }
        }

        private void SelectCheckBox_Unchecked(object sender, RoutedEventArgs e)
        {
            if (sender is CheckBox cb && cb.Tag is int pid)
            {
                _selectedProcesses.Remove(pid);
                UpdateButtonStates();
            }
        }

        private void UpdateButtonStates()
        {
            var hasSelection = _selectedProcesses.Count > 0;
            BtnSuspendSelected.IsEnabled = hasSelection;
            BtnResumeSelected.IsEnabled = hasSelection;
        }

        private async void BtnSuspendSelected_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is not MainViewModel vm) return;

            var pids = _selectedProcesses.ToList();
            var suspended = 0;

            foreach (var pid in pids)
            {
                var result = await vm.ProcessManager.SuspendProcessAsync(pid);
                if (result.Success) suspended++;
            }

            vm.StatusMessage = $"Suspended {suspended} of {pids.Count} processes";
            _selectedProcesses.Clear();
            await RefreshProcessesAsync();
        }

        private async void BtnResumeSelected_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is not MainViewModel vm) return;

            var pids = _selectedProcesses.ToList();
            var resumed = 0;

            foreach (var pid in pids)
            {
                var result = await vm.ProcessManager.ResumeProcessAsync(pid);
                if (result.Success) resumed++;
            }

            vm.StatusMessage = $"Resumed {resumed} of {pids.Count} processes";
            _selectedProcesses.Clear();
            await RefreshProcessesAsync();
        }

        private bool IsKnownSystemProcess(string name)
        {
            var systemProcesses = new[]
            {
                "system", "smss", "csrss", "wininit", "winlogon", "services", "lsass",
                "svchost", "dwm", "explorer", "taskhost", "startmenuexperiencehost",
                "textinputhost", "searchindexer", "audiodg", "conhost", "fontdrvhost"
            };
            return systemProcesses.Any(p => name.Equals(p, StringComparison.OrdinalIgnoreCase));
        }

        private string FormatBytes(long bytes)
        {
            string[] suffixes = { "B", "KB", "MB", "GB" };
            int i = 0;
            double value = bytes;
            while (value >= 1024 && i < suffixes.Length - 1)
            {
                value /= 1024;
                i++;
            }
            return $"{value:F1} {suffixes[i]}";
        }
    }

    public class ProcessViewModel
    {
        public int ProcessId { get; set; }
        public string ProcessName { get; set; } = "";
        public long MemoryBytes { get; set; }
        public string MemoryFormatted { get; set; } = "";
        public double CpuUsagePercent { get; set; }
        public string CpuFormatted { get; set; } = "";
        public SolidColorBrush CpuColor { get; set; } = new(Colors.White);
        public bool IsEmulatorProcess { get; set; }
        public bool IsSystemCritical { get; set; }
        public string StatusText { get; set; } = "";
        public SolidColorBrush StatusColor { get; set; } = new(Colors.Gray);
    }
}