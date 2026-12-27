using JPFontFixer.WinUI.Services;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System;
using System.IO;
using System.Runtime.InteropServices;
using Windows.Graphics;
using WinRT.Interop;

namespace JPFontFixer.WinUI
{
    public sealed partial class MainWindow : Window
    {
        public static MainWindow? Instance { get; private set; }

        [DllImport("user32.dll")]
        private static extern uint GetDpiForWindow(IntPtr hwnd);

        public MainWindow()
        {
            InitializeComponent();
            Instance = this;

            ExtendsContentIntoTitleBar = true;
            SetTitleBar(AppTitleBar);

            string iconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "AppIcon.ico");
            if (File.Exists(iconPath))
            {
                AppWindow.SetIcon(iconPath);
            }

            IntPtr hwnd = WindowNative.GetWindowHandle(this);
            double scale = GetDpiForWindow(hwnd) / 96.0;
            if (scale <= 0)
            {
                scale = 1.0;
            }

            int width = (int)Math.Round(580 * scale);
            int height = (int)Math.Round(680 * scale);
            AppWindow.Resize(new SizeInt32(width, height));

            if (AppWindow.Presenter is OverlappedPresenter presenter)
            {
                presenter.IsResizable = false;
                presenter.IsMaximizable = false;
            }

            var displayArea = DisplayArea.GetFromWindowId(AppWindow.Id, DisplayAreaFallback.Primary);
            var workArea = displayArea.WorkArea;
            AppWindow.Move(new PointInt32(
                workArea.X + (workArea.Width - width) / 2,
                workArea.Y + (workArea.Height - height) / 2));

            AppSettings.EnsureLoaded();
            ApplyTheme(AppSettings.Theme);
            ApplyNavStrings(AppSettings.Language);

            AppSettings.LanguageChanged += ApplyNavStrings;
            AppSettings.ThemeChanged += ApplyTheme;

            NavView.SelectedItem = NavItemFontFixer;
        }

        private void ApplyTheme(AppThemePreference preference)
        {
            RootGrid.RequestedTheme = AppSettings.ToElementTheme(preference);
        }

        private void ApplyNavStrings(AppLanguage language)
        {
            var s = LocalizedStrings.Get(language);
            UpdateTitle(s.WindowTitle);
            NavItemFontFixer.Content = s.NavFontFixer;
            NavItemPreview.Content = s.NavPreview;
            NavItemSettings.Content = s.NavSettings;
            NavItemAbout.Content = s.NavAbout;
        }

        public void UpdateTitle(string title)
        {
            Title = title;
            AppTitleBar.Title = title;
        }

        private void NavView_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
        {
            if (args.SelectedItemContainer is NavigationViewItem item)
            {
                Type? target = item.Tag?.ToString() switch
                {
                    "FontFixer" => typeof(MainPage),
                    "Preview" => typeof(PreviewPage),
                    "Settings" => typeof(SettingsPage),
                    "About" => typeof(AboutPage),
                    _ => null
                };

                if (target is not null && RootFrame.CurrentSourcePageType != target)
                {
                    RootFrame.Navigate(target);
                }
            }
        }
    }
}
