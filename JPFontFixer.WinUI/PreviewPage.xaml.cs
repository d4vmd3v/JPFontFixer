using JPFontFixer.WinUI.Services;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using System;

namespace JPFontFixer.WinUI
{
    public sealed partial class PreviewPage : Page
    {
        public PreviewPage()
        {
            InitializeComponent();
            ApplyLocalizedStrings(AppSettings.Language);
            UpdateSamples();

            Loaded += (_, _) =>
            {
                AppSettings.LanguageChanged += OnLanguageChanged;
                AppSettings.SettingsChanged += OnSettingsChanged;
                ApplyLocalizedStrings(AppSettings.Language);
                UpdateSamples();
            };

            Unloaded += (_, _) =>
            {
                AppSettings.LanguageChanged -= OnLanguageChanged;
                AppSettings.SettingsChanged -= OnSettingsChanged;
            };
        }

        private void OnLanguageChanged(AppLanguage language)
        {
            ApplyLocalizedStrings(language);
        }

        private void OnSettingsChanged()
        {
            ApplyLocalizedStrings(AppSettings.Language);
            UpdateSamples();
        }

        private void ApplyLocalizedStrings(AppLanguage language)
        {
            var s = LocalizedStrings.Get(language);
            TitleText.Text = s.PreviewTitle;
            SubtitleText.Text = s.PreviewSubtitle;
            SampleInput.Header = s.PreviewSampleLabel;
            BeforeLabelText.Text = s.PreviewBeforeLabel;
            AfterLabelText.Text = $"{s.PreviewAfterLabel} {AppSettings.SansFontFamily}";
            SerifBeforeLabelText.Text = s.PreviewSerifBeforeLabel;
            SerifAfterLabelText.Text = s.PreviewSerifAfterLabel;
            SizeLabelText.Text = $"{s.PreviewSizeLabel}: {(int)SizeSlider.Value}px";
        }

        private void UpdateSamples()
        {
            string text = SampleInput.Text;
            double size = SizeSlider.Value;

            BeforeSampleText.Text = text;
            AfterSampleText.Text = text;
            SerifBeforeSampleText.Text = text;
            SerifAfterSampleText.Text = text;

            BeforeSampleText.FontSize = size;
            AfterSampleText.FontSize = size;
            SerifBeforeSampleText.FontSize = size;
            SerifAfterSampleText.FontSize = size;

            // Load bundled font directly from app assets so the preview works
            // even before the user installs fonts into Windows!
            AfterSampleText.FontFamily = BuildBundledFontFamily(AppSettings.SansFontFamily);
            SerifAfterSampleText.FontFamily = BuildBundledFontFamily(FontManager.NotoSerifJpFamily);
        }

        private static FontFamily BuildBundledFontFamily(string familyName)
        {
            if (string.Equals(familyName, FontManager.BizUdpGothicFamily, StringComparison.OrdinalIgnoreCase))
            {
                return new FontFamily("ms-appx:///Assets/Fonts/BIZUDPGothic-Regular.ttf#BIZ UDPGothic");
            }
            if (string.Equals(familyName, FontManager.NotoSerifJpFamily, StringComparison.OrdinalIgnoreCase))
            {
                return new FontFamily(FontManager.NotoSerifPreviewUri);
            }
            return new FontFamily("ms-appx:///Assets/Fonts/NotoSansJP-Regular.ttf#Noto Sans JP");
        }

        private void SampleInput_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (BeforeSampleText is null) return;
            UpdateSamples();
        }

        private void SizeSlider_ValueChanged(object sender, RangeBaseValueChangedEventArgs e)
        {
            if (BeforeSampleText is null) return;
            SizeLabelText.Text = $"{LocalizedStrings.Get(AppSettings.Language).PreviewSizeLabel}: {(int)e.NewValue}px";
            UpdateSamples();
        }
    }
}
