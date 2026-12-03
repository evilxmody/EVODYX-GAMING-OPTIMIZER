using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using EVODYX.App.ViewModels;
using EVODYX.Profiles;
using EVODYX.Core.Models;
using Microsoft.Extensions.DependencyInjection;

namespace EVODYX.App.Views
{
    public partial class EmulatorProfilesView : UserControl
    {
        private EmulatorType _currentProfileType = EmulatorType.BlueStacks;

        public EmulatorProfilesView()
        {
            InitializeComponent();
        }

        private void ProfileSelector_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ProfileSelector.SelectedItem is ComboBoxItem item)
            {
                var tag = item.Tag?.ToString();
                _currentProfileType = tag switch
                {
                    "BlueStacks" => EmulatorType.BlueStacks,
                    "MSIAppPlayer" => EmulatorType.MSIAppPlayer,
                    "GameLoop" => EmulatorType.GameLoop,
                    _ => EmulatorType.BlueStacks
                };

                UpdatePanelVisibility();
            }
        }

        private void UpdatePanelVisibility()
        {
            BlueStacksPanel.Visibility = _currentProfileType == EmulatorType.BlueStacks ? Visibility.Visible : Visibility.Collapsed;
            MSIPanel.Visibility = _currentProfileType == EmulatorType.MSIAppPlayer ? Visibility.Visible : Visibility.Collapsed;
            GameLoopPanel.Visibility = _currentProfileType == EmulatorType.GameLoop ? Visibility.Visible : Visibility.Collapsed;
        }

        private void BtnSaveProfile_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is MainViewModel mainVm)
            {
                var profileManager = mainVm.GetProfileManager();
                if (profileManager != null)
                {
                    var profile = profileManager.GetProfile(_currentProfileType);
                    if (profile != null)
                    {
                        ApplyUIToProfile(profile);
                        _ = profileManager.SaveProfileAsync(profile);
                        mainVm.StatusMessage = $"{profile.DisplayName} profile saved";
                    }
                }
            }
        }

        private void BtnResetProfile_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is MainViewModel mainVm)
            {
                var profileManager = mainVm.GetProfileManager();
                if (profileManager != null)
                {
                    _ = profileManager.ResetProfileAsync(_currentProfileType);
                    LoadProfileSettings();
                    mainVm.StatusMessage = $"{_currentProfileType} profile reset to defaults";
                }
            }
        }

        private void LoadProfileSettings()
        {
            // Would load from profile manager
        }

        private void ApplyUIToProfile(IEmulatorProfile profile)
        {
            profile.Settings.EnableGamingMode = GetToggleValue(GetToggleForProfile("EnableGamingMode"));
            profile.Settings.EnableFocusAssist = GetToggleValue(GetToggleForProfile("EnableFocusAssist"));
            profile.Settings.OptimizePowerPlan = GetToggleValue(GetToggleForProfile("OptimizePowerPlan"));
            profile.Settings.SuspendBackgroundProcesses = GetToggleValue(GetToggleForProfile("SuspendBackground"));

            var powerPlanCombo = GetComboForProfile("PowerPlan");
            if (powerPlanCombo != null && powerPlanCombo.SelectedItem is ComboBoxItem ppi)
            {
                profile.Settings.PreferredPowerPlan = ppi.Content?.ToString() ?? "Ultimate Performance";
            }
        }

        private ToggleButton? GetToggleForProfile(string suffix)
        {
            return _currentProfileType switch
            {
                EmulatorType.BlueStacks => FindName($"BS_{suffix}") as ToggleButton,
                EmulatorType.MSIAppPlayer => FindName($"MSI_{suffix}") as ToggleButton,
                EmulatorType.GameLoop => FindName($"GL_{suffix}") as ToggleButton,
                _ => null
            };
        }

        private ComboBox? GetComboForProfile(string suffix)
        {
            return _currentProfileType switch
            {
                EmulatorType.BlueStacks => FindName($"BS_{suffix}") as ComboBox,
                EmulatorType.MSIAppPlayer => FindName($"MSI_{suffix}") as ComboBox,
                EmulatorType.GameLoop => FindName($"GL_{suffix}") as ComboBox,
                _ => null
            };
        }

        private bool GetToggleValue(ToggleButton? toggle)
        {
            return toggle?.IsChecked == true;
        }
    }
}