using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using EVODYX.App.ViewModels;
using EVODYX.Core.Interfaces;
using EVODYX.Core.Models;

namespace EVODYX.App.Views
{
    public partial class BackupRestoreView : UserControl
    {
        private readonly ObservableCollection<BackupItemViewModel> _backups = new();
        private readonly HashSet<string> _selectedBackups = new();

        public BackupRestoreView()
        {
            InitializeComponent();
            BackupList.ItemsSource = _backups;
        }

        private async void BtnCreateBackup_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is not MainViewModel vm) return;

            var nameDialog = new BackupNameDialog();
            if (nameDialog.ShowDialog() == true)
            {
                vm.IsBusy = true;
                vm.StatusMessage = "Creating backup...";

                var result = await vm.BackupService.CreateBackupAsync(nameDialog.BackupName, nameDialog.BackupDescription);

                if (result.Success)
                {
                    vm.StatusMessage = "Backup created successfully";
                    await RefreshBackupsAsync(vm);
                }
                else
                {
                    vm.StatusMessage = $"Backup failed: {result.ErrorMessage}";
                }

                vm.IsBusy = false;
            }
        }

        private async void BtnRefreshBackups_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is MainViewModel vm)
            {
                await RefreshBackupsAsync(vm);
            }
        }

        private async Task RefreshBackupsAsync(MainViewModel vm)
        {
            var backups = await vm.BackupService.GetBackupHistoryAsync();

            await Dispatcher.InvokeAsync(() =>
            {
                _backups.Clear();
                foreach (var backup in backups)
                {
                    _backups.Add(new BackupItemViewModel
                    {
                        BackupId = backup.BackupId,
                        Name = backup.Name,
                        Description = backup.Description,
                        Type = backup.Type,
                        TypeDisplay = backup.Type.ToString(),
                        TypeColor = GetTypeColor(backup.Type),
                        CreatedAt = backup.CreatedAt,
                        CreatedFormatted = backup.CreatedAt.ToString("yyyy-MM-dd HH:mm"),
                        SizeBytes = backup.SizeBytes,
                        SizeFormatted = FormatBytes(backup.SizeBytes),
                        IsCompressed = backup.IsCompressed,
                        CompressedDisplay = backup.IsCompressed ? "Yes" : "No",
                        CompressedColor = backup.IsCompressed ? new SolidColorBrush(Colors.LimeGreen) : new SolidColorBrush(Colors.Gray)
                    });
                }
                UpdateButtonStates();
            });
        }

        private SolidColorBrush GetTypeColor(BackupType type)
        {
            return type switch
            {
                BackupType.Manual => new SolidColorBrush((Color)ColorConverter.ConvertFromString("#00FF88")),
                BackupType.Automatic => new SolidColorBrush((Color)ColorConverter.ConvertFromString("#00AAFF")),
                BackupType.PreChange => new SolidColorBrush(Colors.Orange),
                BackupType.GamingModeSession => new SolidColorBrush(Colors.Purple),
                _ => new SolidColorBrush(Colors.Gray)
            };
        }

        private void SelectCheckBox_Checked(object sender, RoutedEventArgs e)
        {
            if (sender is CheckBox cb && cb.Tag is string id)
            {
                _selectedBackups.Add(id);
                UpdateButtonStates();
            }
        }

        private void SelectCheckBox_Unchecked(object sender, RoutedEventArgs e)
        {
            if (sender is CheckBox cb && cb.Tag is string id)
            {
                _selectedBackups.Remove(id);
                UpdateButtonStates();
            }
        }

        private void UpdateButtonStates()
        {
            var hasSelection = _selectedBackups.Count > 0;
            var hasBackups = _backups.Count > 0;

            BtnRestoreSelected.IsEnabled = hasSelection;
            BtnRestoreAll.IsEnabled = hasBackups;
        }

        private async void BtnRestore_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string backupId && DataContext is MainViewModel vm)
            {
                var result = MessageBox.Show($"Restore backup '{backupId}'? This will revert system changes.", "Confirm Restore",
                    MessageBoxButton.YesNo, MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    vm.IsBusy = true;
                    vm.StatusMessage = "Restoring backup...";

                    var restoreResult = await vm.BackupService.RestoreBackupAsync(backupId);

                    if (restoreResult.Success)
                    {
                        vm.StatusMessage = $"Backup restored: {restoreResult.ItemsRestored} items restored";
                    }
                    else
                    {
                        vm.StatusMessage = $"Restore failed: {restoreResult.ErrorMessage}";
                    }

                    vm.IsBusy = false;
                    await RefreshBackupsAsync(vm);
                }
            }
        }

        private async void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string backupId && DataContext is MainViewModel vm)
            {
                var result = MessageBox.Show($"Delete backup '{backupId}'? This cannot be undone.", "Confirm Delete",
                    MessageBoxButton.YesNo, MessageBoxImage.Warning);

                if (result == MessageBoxResult.Yes)
                {
                    var deleted = await vm.BackupService.DeleteBackupAsync(backupId);
                    if (deleted)
                    {
                        vm.StatusMessage = "Backup deleted";
                        await RefreshBackupsAsync(vm);
                    }
                    else
                    {
                        vm.StatusMessage = "Failed to delete backup";
                    }
                }
            }
        }

        private async void BtnRestoreSelected_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is not MainViewModel vm) return;

            var result = MessageBox.Show($"Restore {_selectedBackups.Count} selected backups?", "Confirm Restore",
                MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                vm.IsBusy = true;
                vm.StatusMessage = "Restoring backups...";

                foreach (var id in _selectedBackups)
                {
                    await vm.BackupService.RestoreBackupAsync(id);
                }

                vm.StatusMessage = "Selected backups restored";
                vm.IsBusy = false;
                _selectedBackups.Clear();
                await RefreshBackupsAsync(vm);
            }
        }

        private async void BtnRestoreAll_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is not MainViewModel vm) return;

            var result = MessageBox.Show("Restore ALL backups? This will apply multiple restorations in sequence.", "Confirm Restore All",
                MessageBoxButton.YesNo, MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                vm.IsBusy = true;
                vm.StatusMessage = "Restoring all backups...";

                var restoreResult = await vm.BackupService.RestoreAllAsync();

                if (restoreResult.Success)
                {
                    vm.StatusMessage = $"All backups restored: {restoreResult.ItemsRestored} items restored";
                }
                else
                {
                    vm.StatusMessage = $"Restore failed: {restoreResult.ErrorMessage}";
                }

                vm.IsBusy = false;
                await RefreshBackupsAsync(vm);
            }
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

    public class BackupItemViewModel
    {
        public string BackupId { get; set; } = "";
        public string Name { get; set; } = "";
        public string Description { get; set; } = "";
        public BackupType Type { get; set; }
        public string TypeDisplay { get; set; } = "";
        public SolidColorBrush TypeColor { get; set; } = new(Colors.Gray);
        public DateTime CreatedAt { get; set; }
        public string CreatedFormatted { get; set; } = "";
        public long SizeBytes { get; set; }
        public string SizeFormatted { get; set; } = "";
        public bool IsCompressed { get; set; }
        public string CompressedDisplay { get; set; } = "";
        public SolidColorBrush CompressedColor { get; set; } = new(Colors.Gray);
    }

    public class BackupNameDialog : Window
    {
        public string BackupName { get; private set; } = "";
        public string BackupDescription { get; private set; } = "";

        public BackupNameDialog()
        {
            Title = "Create Backup";
            Width = 400;
            Height = 250;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#141414"));
            Foreground = Brushes.White;
            WindowStyle = WindowStyle.ToolWindow;
            ResizeMode = ResizeMode.NoResize;

            var grid = new Grid { Margin = new Thickness(24) };
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var title = new TextBlock { Text = "CREATE NEW BACKUP", FontSize = 18, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#00FF88")) };
            Grid.SetRow(title, 0);
            grid.Children.Add(title);

            var nameLabel = new TextBlock { Text = "Backup Name:", Margin = new Thickness(0, 16, 0, 4) };
            Grid.SetRow(nameLabel, 1);
            grid.Children.Add(nameLabel);

            var nameBox = new TextBox { Name = "NameBox", Padding = new Thickness(12, 8, 12, 8), Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1E1E1E")), BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#2A2A2A")), BorderThickness = new Thickness(1), CaretBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#00FF88")) };
            Grid.SetRow(nameBox, 2);
            grid.Children.Add(nameBox);

            var descLabel = new TextBlock { Text = "Description (optional):", Margin = new Thickness(0, 12, 0, 4) };
            Grid.SetRow(descLabel, 3);
            grid.Children.Add(descLabel);

            var descBox = new TextBox { Name = "DescBox", Padding = new Thickness(12, 8, 12, 8), Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1E1E1E")), BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#2A2A2A")), BorderThickness = new Thickness(1), CaretBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#00FF88")) };
            Grid.SetRow(descBox, 4);
            grid.Children.Add(descBox);

            var btnPanel = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 16, 0, 0) };
            var cancelBtn = new Button { Content = "Cancel", Padding = new Thickness(16, 8, 16, 8), Margin = new Thickness(0, 0, 8, 0), Background = Brushes.Transparent, BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#2A2A2A")), BorderThickness = new Thickness(1) };
            cancelBtn.Click += (s, e) => { DialogResult = false; Close(); };
            var okBtn = new Button { Content = "Create", Padding = new Thickness(16, 8, 16, 8), Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#00FF88")), Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0A0A0A")), FontWeight = FontWeights.SemiBold };
            okBtn.Click += (s, e) =>
            {
                BackupName = nameBox.Text;
                BackupDescription = descBox.Text;
                if (string.IsNullOrWhiteSpace(BackupName))
                {
                    BackupName = $"Backup_{DateTime.Now:yyyyMMdd_HHmmss}";
                }
                DialogResult = true;
                Close();
            };
            btnPanel.Children.Add(cancelBtn);
            btnPanel.Children.Add(okBtn);
            Grid.SetRow(btnPanel, 5);
            grid.Children.Add(btnPanel);

            Content = grid;
        }
    }
}