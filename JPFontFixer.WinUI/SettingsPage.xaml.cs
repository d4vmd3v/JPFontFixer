using JPFontFixer.WinUI.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace JPFontFixer.WinUI
{
    public sealed partial class SettingsPage : Page
    {
        private bool _isInitialized;

        public SettingsPage()
        {
            InitializeComponent();
            SyncControlsFromSettings();
            ApplyLocalizedStrings(AppSettings.Language);
            _isInitialized = true;

            Loaded += (_, _) => AppSettings.LanguageChanged += OnLanguageChanged;
            Unloaded += (_, _) => AppSettings.LanguageChanged -= OnLanguageChanged;
        }

        private void OnLanguageChanged(AppLanguage language)
        {
            ApplyLocalizedStrings(language);
        }

        private void SyncControlsFromSettings()
        {
            LanguageComboBox.SelectedIndex = AppSettings.Language == AppLanguage.Japanese ? 1 : 0;
            ThemeComboBox.SelectedIndex = (int)AppSettings.Theme;
            ExpertModeToggle.IsOn = AppSettings.ExpertMode;
        }

        private void ApplyLocalizedStrings(AppLanguage language)
        {
            var s = LocalizedStrings.Get(language);
            TitleText.Text = s.SettingsTitle;
            LanguageLabelText.Text = s.SettingsLanguageLabel;
            LanguageDescText.Text = s.SettingsLanguageDesc;
            ThemeLabelText.Text = s.SettingsThemeLabel;
            ThemeDescText.Text = s.SettingsThemeDesc;
            ThemeSystemItem.Content = s.ThemeSystem;
            ThemeLightItem.Content = s.ThemeLight;
            ThemeDarkItem.Content = s.ThemeDark;
            ExpertLabelText.Text = s.SettingsExpertLabel;
            ExpertDescText.Text = s.SettingsExpertDesc;
        }

        private void LanguageComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_isInitialized) return;
            AppSettings.Language = LanguageComboBox.SelectedIndex == 1
                ? AppLanguage.Japanese
                : AppLanguage.English;
        }

        private void ThemeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_isInitialized) return;
            AppSettings.Theme = ThemeComboBox.SelectedIndex switch
            {
                1 => AppThemePreference.Light,
                2 => AppThemePreference.Dark,
                _ => AppThemePreference.System
            };
        }

        private void ExpertModeToggle_Toggled(object sender, RoutedEventArgs e)
        {
            if (!_isInitialized) return;
            AppSettings.ExpertMode = ExpertModeToggle.IsOn;
        }
    }
}
