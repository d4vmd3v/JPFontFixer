using Microsoft.UI.Xaml;
using System;
using System.IO;
using System.Runtime.InteropServices;

namespace JPFontFixer.WinUI
{
    public partial class App : Application
    {
        private Window? _window;

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int MessageBoxW(IntPtr hWnd, string text, string caption, uint type);

        public App()
        {
            InitializeComponent();

            UnhandledException += (_, e) =>
            {
                LogCrash("UnhandledException", e.Exception, e.Message);
            };

            AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            {
                LogCrash("AppDomain.UnhandledException", e.ExceptionObject as Exception, e.ExceptionObject?.ToString());
            };
        }

        protected override void OnLaunched(LaunchActivatedEventArgs args)
        {
            try
            {
                _window = new MainWindow();
                _window.Activate();
            }
            catch (Exception ex)
            {
                LogCrash("OnLaunched", ex, ex.Message);
                throw;
            }
        }

        private static void LogCrash(string source, Exception? ex, string? fallbackMessage)
        {
            try
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "JPFontFixer");
                Directory.CreateDirectory(dir);
                string logPath = Path.Combine(dir, "crash.log");

                string details =
                    $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {source}{Environment.NewLine}" +
                    $"{ex?.ToString() ?? fallbackMessage ?? "(no details)"}{Environment.NewLine}{Environment.NewLine}";
                File.AppendAllText(logPath, details);

                string summary = ex is not null
                    ? $"{ex.GetType().Name}: {ex.Message}\n\nDetails written to:\n{logPath}"
                    : $"{fallbackMessage}\n\nDetails written to:\n{logPath}";
                MessageBoxW(IntPtr.Zero, summary, "JP Font Fixer - Startup Error", 0x10);
            }
            catch
            {
                // Avoid secondary exceptions during crash reporting.
            }
        }
    }
}
