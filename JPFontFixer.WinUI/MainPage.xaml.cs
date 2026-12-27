using JPFontFixer.WinUI.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage;
using Windows.Storage.Pickers;
using WinRT.Interop;

namespace JPFontFixer.WinUI
{
    public sealed partial class MainPage : Page
    {
        private bool _isInitialized;
        private bool _isAdmin;
        private bool _isBusy;
        private string? _lastStatusOverride;
        private FontSystemStatus? _lastStatus;

        public MainPage()
        {
            InitializeComponent();
            AppSettings.EnsureLoaded();

            SansFontComboBox.SelectedIndex =
                string.Equals(AppSettings.SansFontFamily, FontManager.BizUdpGothicFamily, StringComparison.OrdinalIgnoreCase)
                    ? 1
                    : 0;
            IncludeSerifCheckBox.IsChecked = AppSettings.IncludeSerif;

            _isInitialized = true;
            _isAdmin = FontManager.IsAdministrator();

            AppSettings.LanguageChanged += OnLanguageChanged;
            AppSettings.SettingsChanged += OnSettingsChanged;

            ApplyLocalizedStrings();
            UpdateExpertVisibility();
            RefreshSystemStatus();
            UpdateLogButtons();
        }

        private LocalizedStrings Strings => LocalizedStrings.Get(AppSettings.Language);

        private void OnLanguageChanged(AppLanguage _)
        {
            ApplyLocalizedStrings();
        }

        private void OnSettingsChanged()
        {
            UpdateExpertVisibility();
        }

        private void ApplyLocalizedStrings()
        {
            var s = Strings;
            SubtitleText.Text = s.Subtitle;
            SansFontLabelText.Text = s.SansFontLabel;
            IncludeSerifCheckBox.Content = s.IncludeSerifCheckbox;
            InstallButton.Content = s.InstallButton;
            RevertButton.Content = s.RevertButton;
            UninstallFontsCheckBox.Content = s.UninstallFontsCheckbox;
            LogLabelText.Text = s.LogLabel;
            LogBox.PlaceholderText = s.LogPlaceholder;
            CopyLogText.Text = s.CopyLogButton;
            SaveLogText.Text = s.SaveLogButton;
            FontsStatusLabelText.Text = s.FontsStatusLabel;
            SubstitutionsStatusLabelText.Text = s.SubstitutionsStatusLabel;

            AdminWarningBar.Title = s.AdminWarningTitle;
            AdminWarningBar.Message = s.AdminWarningMessage;

            ExpertTitleText.Text = s.ExpertTitle;
            ExpertWarningBar.Message = s.ExpertWarning;
            ExpertSourceBox.PlaceholderText = s.ExpertSourcePlaceholder;
            ExpertTargetBox.PlaceholderText = s.ExpertTargetPlaceholder;
            ExpertAddButton.Content = s.ExpertAddButton;

            RefreshSystemStatus(preserveOverride: _lastStatusOverride is not null);
            if (ExpertSection.Visibility == Visibility.Visible)
            {
                RefreshExpertList();
            }
        }

        private void UpdateExpertVisibility()
        {
            bool show = AppSettings.ExpertMode;
            ExpertSection.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
            if (show)
            {
                RefreshExpertList();
            }
        }

        private void RefreshExpertList()
        {
            ExpertListPanel.Children.Clear();
            var entries = FontManager.GetAllSubstitutions();
            if (entries.Count == 0)
            {
                ExpertListPanel.Children.Add(new TextBlock
                {
                    Text = Strings.ExpertEmptyText,
                    Style = (Style)Application.Current.Resources["CaptionTextBlockStyle"],
                    Opacity = 0.7
                });
                return;
            }

            foreach (var entry in entries)
            {
                var row = new Grid { ColumnSpacing = 8 };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var label = new TextBlock
                {
                    Text = $"{entry.Source}  →  {entry.Target}",
                    VerticalAlignment = VerticalAlignment.Center,
                    FontFamily = new FontFamily("Consolas"),
                    FontSize = 12,
                    TextTrimming = TextTrimming.CharacterEllipsis
                };
                Grid.SetColumn(label, 0);

                var removeBtn = new Button
                {
                    Content = Strings.ExpertRemoveButton,
                    Padding = new Thickness(8, 2, 8, 2),
                    FontSize = 11,
                    IsEnabled = _isAdmin && !_isBusy,
                    Tag = entry.Source
                };
                removeBtn.Click += ExpertRemoveButton_Click;
                Grid.SetColumn(removeBtn, 1);

                row.Children.Add(label);
                row.Children.Add(removeBtn);
                ExpertListPanel.Children.Add(row);
            }
        }

        private void UpdateActionStates()
        {
            AdminWarningBar.IsOpen = !_isAdmin;

            bool canAct = _isAdmin && !_isBusy;
            var status = _lastStatus;
            bool anyInstalled = status?.AnyBundledInstalled == true;
            bool anySubActive = status?.AnyTargetSubstitutionActive == true;
            bool uninstallChecked = UninstallFontsCheckBox.IsChecked == true;

            bool includeSerif = AppSettings.IncludeSerif;
            bool alreadyConfigured = status?.FullyConfigured(includeSerif) == true;

            SansFontComboBox.IsEnabled = !_isBusy;
            IncludeSerifCheckBox.IsEnabled = !_isBusy;
            InstallButton.IsEnabled = canAct && (status?.BundledFontsAvailable ?? true) && !alreadyConfigured;
            UninstallFontsCheckBox.IsEnabled = canAct && anyInstalled;
            RevertButton.IsEnabled = canAct && (anySubActive || (uninstallChecked && anyInstalled));
            ExpertAddButton.IsEnabled = canAct;
        }

        private void UpdateLogButtons()
        {
            bool hasLog = !string.IsNullOrEmpty(LogBox.Text);
            CopyLogButton.IsEnabled = hasLog;
            SaveLogButton.IsEnabled = hasLog;
        }

        private void SetBusy(bool busy)
        {
            _isBusy = busy;
            BusyRing.IsActive = busy;
            BusyRing.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;
            UpdateActionStates();
        }

        private void SetStatus(string text)
        {
            StatusText.Text = Strings.StatusPrefix + text;
        }

        private void RefreshSystemStatus(bool preserveOverride = false)
        {
            var s = Strings;
            string sans = AppSettings.SansFontFamily;
            bool includeSerif = AppSettings.IncludeSerif;

            var status = FontManager.GetSystemStatus(sans, includeSerif);
            _lastStatus = status;

            bool selectedFontsInstalled = status.SansFontsInstalled && (!includeSerif || status.SerifFontsInstalled);
            bool selectedSubsActive = status.SansSubstitutionsActive && (!includeSerif || status.SerifSubstitutionsActive);

            FontsStatusValueText.Text = selectedFontsInstalled ? s.StateInstalled : s.StateNotInstalled;
            SubstitutionsStatusValueText.Text = selectedSubsActive ? s.StateActive : s.StateDefault;

            if (!status.AnyBundledInstalled && UninstallFontsCheckBox.IsChecked == true)
            {
                UninstallFontsCheckBox.IsChecked = false;
            }

            if (preserveOverride && _lastStatusOverride is not null)
            {
                SetStatus(_lastStatusOverride);
                UpdateActionStates();
                return;
            }

            if (!status.BundledFontsAvailable)
            {
                SetStatus(s.StatusMissingBundledFonts);
            }
            else if (status.FullyConfigured(includeSerif))
            {
                SetStatus(s.StatusConfigured);
            }
            else if (selectedFontsInstalled)
            {
                SetStatus(s.StatusFontsOnly);
            }
            else if (selectedSubsActive)
            {
                SetStatus(s.StatusSubstitutionsOnly);
            }
            else
            {
                SetStatus(s.StatusIdle);
            }

            UpdateActionStates();
        }

        private void AppendLog(string message)
        {
            void Append()
            {
                string line = $"[{DateTime.Now:T}] {message}{Environment.NewLine}";
                LogBox.Text += line;
                LogBox.SelectionStart = LogBox.Text.Length;

                var scrollViewer = FindChildScrollViewer(LogBox);
                scrollViewer?.ChangeView(null, scrollViewer.ScrollableHeight, null, disableAnimation: true);
            }

            if (DispatcherQueue.HasThreadAccess)
            {
                Append();
            }
            else
            {
                DispatcherQueue.TryEnqueue(Append);
            }
        }

        private static ScrollViewer? FindChildScrollViewer(DependencyObject root)
        {
            int count = VisualTreeHelper.GetChildrenCount(root);
            for (int i = 0; i < count; i++)
            {
                var child = VisualTreeHelper.GetChild(root, i);
                if (child is ScrollViewer sv) return sv;

                var nested = FindChildScrollViewer(child);
                if (nested is not null) return nested;
            }
            return null;
        }

        private async void InstallButton_Click(object sender, RoutedEventArgs e)
        {
            if (!_isAdmin || _isBusy) return;

            string sans = AppSettings.SansFontFamily;
            bool includeSerif = AppSettings.IncludeSerif;

            bool removeOtherFonts = false;
            var otherFamilies = FontManager.GetInstalledOtherFamilies(sans, includeSerif);
            if (otherFamilies.Count > 0)
            {
                var s = Strings;
                var cleanupDialog = new ContentDialog
                {
                    XamlRoot = XamlRoot,
                    Title = s.CleanupDialogTitle,
                    Content = string.Format(s.CleanupDialogContentFormat, string.Join(", ", otherFamilies)),
                    PrimaryButtonText = s.CleanupRemoveButton,
                    SecondaryButtonText = s.CleanupKeepButton,
                    CloseButtonText = s.CleanupCancelButton,
                    DefaultButton = ContentDialogButton.Secondary
                };

                var choice = await cleanupDialog.ShowAsync();
                if (choice == ContentDialogResult.None)
                {
                    return;
                }

                removeOtherFonts = choice == ContentDialogResult.Primary;
            }

            _lastStatusOverride = Strings.StatusRunning;
            SetBusy(true);
            SetStatus(Strings.StatusRunning);
            AppendLog($"Starting installation ({sans}{(includeSerif ? " + Noto Serif CJK JP" : "")})...");

            var result = await FontManager.InstallAsync(sans, includeSerif, AppendLog);

            if (result.Success && removeOtherFonts)
            {
                var cleanupResult = await FontManager.UninstallFamiliesAsync(otherFamilies, AppendLog);
                if (!cleanupResult.Success)
                {
                    result = cleanupResult;
                }
            }

            _lastStatusOverride = result.Success ? Strings.StatusCompleted : Strings.StatusError;
            SetBusy(false);
            RefreshSystemStatus(preserveOverride: true);
            if (ExpertSection.Visibility == Visibility.Visible) RefreshExpertList();

            if (result.Success)
            {
                await PromptRestartAsync();
            }
        }

        private async void RevertButton_Click(object sender, RoutedEventArgs e)
        {
            if (!_isAdmin || _isBusy) return;

            bool uninstallFonts = UninstallFontsCheckBox.IsChecked == true;

            _lastStatusOverride = Strings.StatusRunning;
            SetBusy(true);
            SetStatus(Strings.StatusRunning);
            AppendLog(uninstallFonts
                ? "Starting revert (including bundled font uninstall)..."
                : "Starting revert...");

            var result = await FontManager.RevertAsync(uninstallFonts, AppendLog);

            _lastStatusOverride = result.Success ? Strings.StatusCompleted : Strings.StatusError;
            SetBusy(false);
            RefreshSystemStatus(preserveOverride: true);
            if (ExpertSection.Visibility == Visibility.Visible) RefreshExpertList();

            if (result.Success)
            {
                await PromptRestartAsync();
            }
        }

        private void ExpertAddButton_Click(object sender, RoutedEventArgs e)
        {
            if (!_isAdmin || _isBusy) return;

            var result = FontManager.SetCustomSubstitution(ExpertSourceBox.Text, ExpertTargetBox.Text, AppendLog);
            if (result.Success)
            {
                ExpertSourceBox.Text = string.Empty;
                ExpertTargetBox.Text = string.Empty;
                RefreshExpertList();
                RefreshSystemStatus();
            }
        }

        private void ExpertRemoveButton_Click(object sender, RoutedEventArgs e)
        {
            if (!_isAdmin || _isBusy) return;
            if (sender is Button btn && btn.Tag is string source)
            {
                FontManager.RemoveCustomSubstitution(source, AppendLog);
                RefreshExpertList();
                RefreshSystemStatus();
            }
        }

        private void CopyLogButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(LogBox.Text)) return;
            var package = new DataPackage();
            package.SetText(LogBox.Text);
            Clipboard.SetContent(package);
        }

        private async void SaveLogButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(LogBox.Text) || MainWindow.Instance is null) return;

            var picker = new FileSavePicker
            {
                SuggestedStartLocation = PickerLocationId.Desktop,
                SuggestedFileName = $"JPFontFixer-log-{DateTime.Now:yyyyMMdd-HHmmss}"
            };
            picker.FileTypeChoices.Add("Text file", new List<string> { ".txt" });

            IntPtr hwnd = WindowNative.GetWindowHandle(MainWindow.Instance);
            InitializeWithWindow.Initialize(picker, hwnd);

            StorageFile? file = await picker.PickSaveFileAsync();
            if (file is not null)
            {
                await File.WriteAllTextAsync(file.Path, LogBox.Text);
                AppendLog($"Saved log to {file.Path}");
            }
        }

        private async Task PromptRestartAsync()
        {
            var s = Strings;
            var dialog = new ContentDialog
            {
                XamlRoot = XamlRoot,
                Title = s.RestartDialogTitle,
                Content = s.RestartDialogContent,
                PrimaryButtonText = s.RestartNowButton,
                SecondaryButtonText = s.SignOutButton,
                CloseButtonText = s.LaterButton,
                DefaultButton = ContentDialogButton.Primary
            };

            var choice = await dialog.ShowAsync();
            if (choice == ContentDialogResult.Primary)
            {
                AppendLog("Restarting Windows...");
                RunShutdown("/r /t 0");
            }
            else if (choice == ContentDialogResult.Secondary)
            {
                AppendLog("Signing out...");
                RunShutdown("/l");
            }
        }

        private void RunShutdown(string arguments)
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.System),
                        "shutdown.exe"),
                    Arguments = arguments,
                    UseShellExecute = false,
                    CreateNoWindow = true
                });
            }
            catch (Exception ex)
            {
                AppendLog($"ERROR: Could not initiate power action: {ex.Message}");
            }
        }

        private void SansFontComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_isInitialized) return;
            AppSettings.SansFontFamily = SansFontComboBox.SelectedIndex == 1
                ? FontManager.BizUdpGothicFamily
                : FontManager.NotoSansJpFamily;
            _lastStatusOverride = null;
            RefreshSystemStatus();
        }

        private void IncludeSerifCheckBox_Changed(object sender, RoutedEventArgs e)
        {
            if (!_isInitialized) return;
            AppSettings.IncludeSerif = IncludeSerifCheckBox.IsChecked == true;
            _lastStatusOverride = null;
            RefreshSystemStatus();
        }

        private void UninstallFontsCheckBox_Changed(object sender, RoutedEventArgs e)
        {
            if (!_isInitialized) return;
            UpdateActionStates();
        }

        private void LogBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!_isInitialized) return;
            UpdateLogButtons();
        }
    }
}
