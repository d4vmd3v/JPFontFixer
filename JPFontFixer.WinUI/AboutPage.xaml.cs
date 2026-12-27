using JPFontFixer.WinUI.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System;
using Windows.System;

namespace JPFontFixer.WinUI
{
    public sealed partial class AboutPage : Page
    {
        private static readonly Uri RepoUri = new("https://github.com/d4vmd3v/JPFontFixer");

        public AboutPage()
        {
            InitializeComponent();
            ApplyLocalizedStrings(AppSettings.Language);

            Loaded += (_, _) => AppSettings.LanguageChanged += OnLanguageChanged;
            Unloaded += (_, _) => AppSettings.LanguageChanged -= OnLanguageChanged;
        }

        private void OnLanguageChanged(AppLanguage language)
        {
            ApplyLocalizedStrings(language);
        }

        private void ApplyLocalizedStrings(AppLanguage language)
        {
            var s = LocalizedStrings.Get(language);
            HeadingText.Text = s.AboutHeading;
            VersionText.Text = s.AboutVersion;
            DescriptionText.Text = s.AboutDescription;
            AuthorLabelText.Text = s.AboutAuthorLabel;
            WebsiteLabelText.Text = s.AboutWebsiteLabel;
            EmailLabelText.Text = s.AboutEmailLabel;
            GitHubButtonText.Text = s.AboutGitHubButton;
            CopyrightText.Text = s.AboutCopyright;
        }

        private async void GitHubButton_Click(object sender, RoutedEventArgs e)
        {
            await Launcher.LaunchUriAsync(RepoUri);
        }
    }
}
