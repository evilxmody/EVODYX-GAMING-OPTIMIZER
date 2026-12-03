using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using EVODYX.App.ViewModels;
using EVODYX.Core.Interfaces;
using EVODYX.Core.Models;

namespace EVODYX.App.Views
{
    public partial class OptimizationView : UserControl
    {
        public OptimizationView()
        {
            InitializeComponent();

            var boolToVis = new BooleanToVisibilityConverter();
            var inverseBoolToVis = new InverseBooleanToVisibilityConverter();
            Resources["BoolToVis"] = boolToVis;
            Resources["InverseBoolToVis"] = inverseBoolToVis;

            Loaded += OptimizationView_Loaded;
        }

        private async void OptimizationView_Loaded(object sender, RoutedEventArgs e)
        {
            if (DataContext is MainViewModel vm)
            {
                var statuses = await vm.OptimizationService.GetAllOptimizationStatusesAsync();
                var items = new ObservableCollection<OptimizationItem>();

                foreach (var status in statuses)
                {
                    items.Add(new OptimizationItem
                    {
                        Type = status.Type,
                        Name = GetOptimizationName(status.Type),
                        Description = status.Description,
                        IsApplied = status.IsApplied,
                        Status = status.IsApplied ? "APPLIED" : "DEFAULT",
                        StatusColor = status.IsApplied ? new SolidColorBrush(Colors.LimeGreen) : new SolidColorBrush(Colors.Gray),
                        RequiresAdmin = status.RequiresAdmin ? "Yes" : "No",
                        AdminColor = status.RequiresAdmin ? new SolidColorBrush(Colors.Orange) : new SolidColorBrush(Colors.Gray),
                        RequiresRestart = status.RequiresRestart ? "Yes" : "No",
                        RestartColor = status.RequiresRestart ? new SolidColorBrush(Colors.Orange) : new SolidColorBrush(Colors.Gray),
                        IconColor = GetOptimizationColor(status.Type),
                        IconPath = GetOptimizationIcon(status.Type),
                        Warning = GetOptimizationWarning(status.Type),
                        HasWarning = !string.IsNullOrEmpty(GetOptimizationWarning(status.Type))
                    });
                }

                OptimizationsList.ItemsSource = items;
            }
        }

        private async void BtnApply_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is OptimizationType type && DataContext is MainViewModel vm)
            {
                btn.IsEnabled = false;
                btn.Content = "Applying...";

                var result = await vm.OptimizationService.ApplyOptimizationAsync(type);

                if (result.Success)
                {
                    vm.StatusMessage = $"{GetOptimizationName(type)} applied";
                    await RefreshList(vm);
                }
                else
                {
                    vm.StatusMessage = $"Failed: {result.ErrorMessage}";
                    btn.IsEnabled = true;
                    btn.Content = "APPLY";
                }
            }
        }

        private async void BtnRevert_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is OptimizationType type && DataContext is MainViewModel vm)
            {
                btn.IsEnabled = false;
                btn.Content = "Reverting...";

                var result = await vm.OptimizationService.RevertOptimizationAsync(type);

                if (result.Success)
                {
                    vm.StatusMessage = $"{GetOptimizationName(type)} reverted";
                    await RefreshList(vm);
                }
                else
                {
                    vm.StatusMessage = $"Failed: {result.ErrorMessage}";
                    btn.IsEnabled = true;
                    btn.Content = "REVERT";
                }
            }
        }

        private async Task RefreshList(MainViewModel vm)
        {
            var statuses = await vm.OptimizationService.GetAllOptimizationStatusesAsync();
            var items = new ObservableCollection<OptimizationItem>();

            foreach (var status in statuses)
            {
                items.Add(new OptimizationItem
                {
                    Type = status.Type,
                    Name = GetOptimizationName(status.Type),
                    Description = status.Description,
                    IsApplied = status.IsApplied,
                    Status = status.IsApplied ? "APPLIED" : "DEFAULT",
                    StatusColor = status.IsApplied ? new SolidColorBrush(Colors.LimeGreen) : new SolidColorBrush(Colors.Gray),
                    RequiresAdmin = status.RequiresAdmin ? "Yes" : "No",
                    AdminColor = status.RequiresAdmin ? new SolidColorBrush(Colors.Orange) : new SolidColorBrush(Colors.Gray),
                    RequiresRestart = status.RequiresRestart ? "Yes" : "No",
                    RestartColor = status.RequiresRestart ? new SolidColorBrush(Colors.Orange) : new SolidColorBrush(Colors.Gray),
                    IconColor = GetOptimizationColor(status.Type),
                    IconPath = GetOptimizationIcon(status.Type),
                    Warning = GetOptimizationWarning(status.Type),
                    HasWarning = !string.IsNullOrEmpty(GetOptimizationWarning(status.Type))
                });
            }

            await Dispatcher.InvokeAsync(() =>
            {
                OptimizationsList.ItemsSource = items;
            });
        }

        private string GetOptimizationName(OptimizationType type)
        {
            return type switch
            {
                OptimizationType.PowerPlan => "Power Plan Optimization",
                OptimizationType.FocusAssist => "Focus Assist / Do Not Disturb",
                OptimizationType.GameMode => "Windows Game Mode",
                OptimizationType.StartupApps => "Startup Application Management",
                OptimizationType.TempFiles => "Temporary File Cleanup",
                OptimizationType.BackgroundApps => "Background App Restrictions",
                OptimizationType.NetworkOptimization => "Network TCP Optimization",
                OptimizationType.NvidiaSettings => "NVIDIA Control Panel Guidance",
                _ => type.ToString()
            };
        }

        private SolidColorBrush GetOptimizationColor(OptimizationType type)
        {
            return type switch
            {
                OptimizationType.PowerPlan => new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF9900")),
                OptimizationType.FocusAssist => new SolidColorBrush(Colors.Purple),
                OptimizationType.GameMode => new SolidColorBrush((Color)ColorConverter.ConvertFromString("#00AAFF")),
                OptimizationType.StartupApps => new SolidColorBrush((Color)ColorConverter.ConvertFromString("#00FF88")),
                OptimizationType.TempFiles => new SolidColorBrush(Colors.Blue),
                OptimizationType.BackgroundApps => new SolidColorBrush(Colors.Cyan),
                OptimizationType.NetworkOptimization => new SolidColorBrush(Colors.Magenta),
                OptimizationType.NvidiaSettings => new SolidColorBrush((Color)ColorConverter.ConvertFromString("#76B900")),
                _ => new SolidColorBrush(Colors.Gray)
            };
        }

        private string GetOptimizationIcon(OptimizationType type)
        {
            return type switch
            {
                OptimizationType.PowerPlan => "M13 2L3 14h9l-1 8 10-12h-9l1-8z",
                OptimizationType.FocusAssist => "M12 22s8-4 8-10V5l-8-3-8 3v7c0 6 8 10 8 10z",
                OptimizationType.GameMode => "M12 2L2 7l10 5 10-5-10-5zM2 17l10 5 10-5M2 12l10 5 10-5",
                OptimizationType.StartupApps => "M9 3v2m6-2v2M9 19v2m6-2v2M5 9H3m2 6H3m18-6h-2m2 6h-2M7 19h10a2 2 0 002-2V7a2 2 0 00-2-2H7a2 2 0 00-2 2v10a2 2 0 002 2z",
                OptimizationType.TempFiles => "M3 16h6m-6 0l3-3 3 3M14 7v11a2 2 0 01-2 2H5a2 2 0 01-2-2V7a2 2 0 012-2h2l2-2h6l2 2h2a2 2 0 012 2z",
                OptimizationType.BackgroundApps => "M4 4h16v16H4z",
                OptimizationType.NetworkOptimization => "M4 4h16v16H4z",
                OptimizationType.NvidiaSettings => "M13 2L3 14h9l-1 8 10-12h-9l1-8z",
                _ => "M13 2L3 14h9l-1 8 10-12h-9l1-8z"
            };
        }

        private string GetOptimizationWarning(OptimizationType type)
        {
            return type switch
            {
                OptimizationType.NetworkOptimization => "May require network restart to take effect",
                OptimizationType.NvidiaSettings => "Requires manual configuration in NVIDIA Control Panel",
                OptimizationType.PowerPlan => "May increase power consumption and heat",
                _ => ""
            };
        }
    }

    public class OptimizationItem
    {
        public OptimizationType Type { get; set; }
        public string Name { get; set; } = "";
        public string Description { get; set; } = "";
        public bool IsApplied { get; set; }
        public string Status { get; set; } = "";
        public SolidColorBrush StatusColor { get; set; } = new(Colors.Gray);
        public string RequiresAdmin { get; set; } = "";
        public SolidColorBrush AdminColor { get; set; } = new(Colors.Gray);
        public string RequiresRestart { get; set; } = "";
        public SolidColorBrush RestartColor { get; set; } = new(Colors.Gray);
        public SolidColorBrush IconColor { get; set; } = new(Colors.Gray);
        public string IconPath { get; set; } = "";
        public string Warning { get; set; } = "";
        public bool HasWarning { get; set; }
    }

    public class InverseBooleanToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            if (value is bool b)
                return b ? Visibility.Collapsed : Visibility.Visible;
            return Visibility.Visible;
        }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}