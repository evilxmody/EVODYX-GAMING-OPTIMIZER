using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using Path = System.Windows.Shapes.Path;
using EVODYX.App.ViewModels;
using EVODYX.App.Views;
using Microsoft.Extensions.DependencyInjection;

namespace EVODYX.App
{
    public partial class MainWindow : Window
    {
        private readonly MainViewModel _viewModel;
        private bool _isMaximized = false;

        public MainWindow(MainViewModel viewModel)
        {
            InitializeComponent();
            _viewModel = viewModel;
            DataContext = _viewModel;

            Loaded += MainWindow_Loaded;
            StateChanged += MainWindow_StateChanged;
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            BuildNavigation();
            _viewModel.NavigateTo("Dashboard");
        }

        private void MainWindow_StateChanged(object sender, EventArgs e)
        {
            _isMaximized = WindowState == WindowState.Maximized;
            UpdateMaximizeIcon();
        }

        private void UpdateMaximizeIcon()
        {
            if (MaximizeIcon != null)
            {
                MaximizeIcon.Data = _isMaximized
                    ? Geometry.Parse("M 2 2 L 8 2 L 8 8 L 2 8 Z M 10 10 L 14 10 L 14 14 L 10 14 Z")
                    : Geometry.Parse("M 2 2 L 14 2 L 14 14 L 2 14 Z");
            }
        }

        private void BuildNavigation()
        {
            var navItems = new[]
            {
                new { Key = "Dashboard", Title = "Dashboard", Icon = "M3 9l9-7 9 7v11a2 2 0 01-2 2H5a2 2 0 01-2-2z", ViewType = typeof(DashboardView) },
                new { Key = "GamingMode", Title = "Gaming Mode", Icon = "M12 2L2 7l10 5 10-5-10-5zM2 17l10 5 10-5M2 12l10 5 10-5", ViewType = typeof(GamingModeView) },
                new { Key = "EmulatorProfiles", Title = "Emulator Profiles", Icon = "M21 16V8a2 2 0 00-1-1.73l-7-4a2 2 0 00-2 0l-7 4A2 2 0 003 8v8a2 2 0 001 1.73l7 4a2 2 0 002 0l7-4A2 2 0 0021 16z", ViewType = typeof(EmulatorProfilesView) },
                new { Key = "ProcessManager", Title = "Process Manager", Icon = "M9 3v2m6-2v2M9 19v2m6-2v2M5 9H3m2 6H3m18-6h-2m2 6h-2M7 19h10a2 2 0 002-2V7a2 2 0 00-2-2H7a2 2 0 00-2 2v10a2 2 0 002 2z", ViewType = typeof(ProcessManagerView) },
                new { Key = "PerformanceMonitor", Title = "Performance Monitor", Icon = "M9 19v-6a2 2 0 00-2-2H5a2 2 0 00-2 2v6a2 2 0 002 2h2a2 2 0 002-2zm0 0V9a2 2 0 012-2h2a2 2 0 012 2v10m-6 0a2 2 0 002 2h2a2 2 0 002-2m0 0V5a2 2 0 012-2h2a2 2 0 012 2v14a2 2 0 01-2 2h-2a2 2 0 01-2-2z", ViewType = typeof(PerformanceMonitorView) },
                new { Key = "Optimization", Title = "Optimization", Icon = "M13.586 3.586a2 2 0 112.828 2.828l-.793.793-2.828-2.828.793-.793zM11.379 5.793L3 14.172V17h2.828l8.38-8.379-2.83-2.828z", ViewType = typeof(OptimizationView) },
                new { Key = "BackupRestore", Title = "Backup & Restore", Icon = "M8 7h12m0 0l-4-4m4 4l-4 4m0 6H4m0 0l4 4m-4-4l4-4", ViewType = typeof(BackupRestoreView) },
                new { Key = "Settings", Title = "Settings", Icon = "M10.325 4.317c.426-1.756 2.924-1.756 3.35 0a1.724 1.724 0 002.573 1.066c1.543-.94 3.31.826 2.37 2.37a1.724 1.724 0 001.065 2.572c1.756.426 1.756 2.924 0 3.35a1.724 1.724 0 00-1.066 2.573c.94 1.543-.826 3.31-2.37 2.37a1.724 1.724 0 00-2.572 1.065c-.426 1.756-2.924 1.756-3.35 0a1.724 1.724 0 00-2.573-1.066c-1.543.94-3.31-.826-2.37-2.37a1.724 1.724 0 00-1.065-2.572c-1.756-.426-1.756-2.924 0-3.35a1.724 1.724 0 001.066-2.573c-.94-1.543.826-3.31 2.37-2.37.996.608 2.296.07 2.572-1.065z", ViewType = typeof(SettingsView) }
            };

            foreach (var item in navItems)
            {
                var btn = CreateNavButton(item.Key, item.Title, item.Icon);
                btn.Click += (s, e) => NavigateTo(item.Key, item.ViewType);
                NavStackPanel.Children.Add(btn);
            }
        }

        private Button CreateNavButton(string key, string title, string iconPath)
        {
            var btn = new Button
            {
                Style = (Style)FindResource("EVODYX_GhostButton"),
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Left,
                Padding = new Thickness(16, 12, 16, 12),
                Margin = new Thickness(4, 2, 4, 2),
                Tag = key,
                Content = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Children =
                    {
                        new Path
                        {
                            Width = 20, Height = 20,
                            Fill = (System.Windows.Media.Brush)FindResource("EVODYX_TextSecondaryBrush"),
                            Data = Geometry.Parse(iconPath),
                            Stretch = Stretch.Uniform,
                            Margin = new Thickness(0, 0, 12, 0)
                        },
                        new TextBlock
                        {
                            Text = title,
                            Style = (Style)FindResource("EVODYX_BodyText"),
                            FontSize = 13,
                            VerticalAlignment = VerticalAlignment.Center
                        }
                    }
                }
            };

            return btn;
        }

        private void NavigateTo(string key, Type viewType)
        {
            _viewModel.NavigateTo(key);

            foreach (Button btn in NavStackPanel.Children)
            {
                var isActive = btn.Tag?.ToString() == key;
                btn.Background = isActive ? (System.Windows.Media.Brush)FindResource("EVODYX_Charcoal") : System.Windows.Media.Brushes.Transparent;
                btn.BorderBrush = isActive ? (System.Windows.Media.Brush)FindResource("EVODYX_PrimaryBrush") : System.Windows.Media.Brushes.Transparent;
                btn.BorderThickness = isActive ? new Thickness(3, 0, 0, 0) : new Thickness(0);

                if (btn.Content is StackPanel sp && sp.Children[0] is Path path)
                {
                    path.Fill = isActive ? (System.Windows.Media.Brush)FindResource("EVODYX_PrimaryBrush") : (System.Windows.Media.Brush)FindResource("EVODYX_TextSecondaryBrush");
                }
                if (btn.Content is StackPanel sp2 && sp2.Children[1] is TextBlock tb)
                {
                    tb.Foreground = isActive ? (System.Windows.Media.Brush)FindResource("EVODYX_PrimaryBrush") : (System.Windows.Media.Brush)FindResource("EVODYX_TextPrimaryBrush");
                    tb.FontWeight = isActive ? FontWeights.SemiBold : FontWeights.Normal;
                }
            }

            UpdatePageHeader(key);
            LoadView(viewType);
        }

        private void UpdatePageHeader(string key)
        {
            var headers = new Dictionary<string, (string Title, string Subtitle)>
            {
                { "Dashboard", ("DASHBOARD", "System overview and quick actions") },
                { "GamingMode", ("GAMING MODE", "Activate and monitor gaming optimization") },
                { "EmulatorProfiles", ("EMULATOR PROFILES", "Configure per-emulator optimization settings") },
                { "ProcessManager", ("PROCESS MANAGER", "Manage background process suspension and priority") },
                { "PerformanceMonitor", ("PERFORMANCE MONITOR", "Real-time CPU, GPU, RAM and temperature tracking") },
                { "Optimization", ("OPTIMIZATION", "System-wide performance optimizations") },
                { "BackupRestore", ("BACKUP & RESTORE", "Create and manage system state backups") },
                { "Settings", ("SETTINGS", "Application configuration and preferences") }
            };

            if (headers.TryGetValue(key, out var header))
            {
                PageTitle.Text = header.Title;
                PageSubtitle.Text = header.Subtitle;
            }
        }

        private void LoadView(Type viewType)
        {
            var view = (UserControl)App.Services.GetRequiredService(viewType);
            view.DataContext = _viewModel;
            PageContent.Content = view;

            var fadeIn = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(200));
            PageContent.BeginAnimation(UIElement.OpacityProperty, fadeIn);
        }

        private void BtnMinimize_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void BtnMaximize_Click(object sender, RoutedEventArgs e)
        {
            WindowState = _isMaximized ? WindowState.Normal : WindowState.Maximized;
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            _viewModel.Shutdown();
            Close();
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            if (e.GetPosition(this).Y <= 40)
                DragMove();
        }
    }
}