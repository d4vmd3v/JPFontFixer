using Microsoft.UI.Xaml;
using System;
using System.IO;
using System.Text.Json;

namespace JPFontFixer.WinUI.Services;

public enum AppThemePreference
{
    System = 0,
    Light = 1,
    Dark = 2
}

public static class AppSettings
{
    private static readonly string SettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "JPFontFixer",
        "settings.json");

    private static AppThemePreference _theme = AppThemePreference.System;
    private static AppLanguage _language = AppLanguage.English;
    private static bool _expertMode;
    private static string _sansFontFamily = FontManager.NotoSansJpFamily;
    private static bool _includeSerif;
    private static bool _loaded;

    public static event Action<AppLanguage>? LanguageChanged;
    public static event Action<AppThemePreference>? ThemeChanged;
    public static event Action? SettingsChanged;

    public static AppThemePreference Theme
    {
        get { EnsureLoaded(); return _theme; }
        set
        {
            EnsureLoaded();
            if (_theme == value) return;
            _theme = value;
            Save();
            ThemeChanged?.Invoke(value);
            SettingsChanged?.Invoke();
        }
    }

    public static AppLanguage Language
    {
        get { EnsureLoaded(); return _language; }
        set
        {
            EnsureLoaded();
            if (_language == value) return;
            _language = value;
            Save();
            LanguageChanged?.Invoke(value);
            SettingsChanged?.Invoke();
        }
    }

    public static bool ExpertMode
    {
        get { EnsureLoaded(); return _expertMode; }
        set
        {
            EnsureLoaded();
            if (_expertMode == value) return;
            _expertMode = value;
            Save();
            SettingsChanged?.Invoke();
        }
    }

    public static string SansFontFamily
    {
        get { EnsureLoaded(); return _sansFontFamily; }
        set
        {
            EnsureLoaded();
            if (string.Equals(_sansFontFamily, value, StringComparison.OrdinalIgnoreCase)) return;
            _sansFontFamily = value;
            Save();
            SettingsChanged?.Invoke();
        }
    }

    public static bool IncludeSerif
    {
        get { EnsureLoaded(); return _includeSerif; }
        set
        {
            EnsureLoaded();
            if (_includeSerif == value) return;
            _includeSerif = value;
            Save();
            SettingsChanged?.Invoke();
        }
    }

    public static ElementTheme ToElementTheme(AppThemePreference preference) => preference switch
    {
        AppThemePreference.Light => ElementTheme.Light,
        AppThemePreference.Dark => ElementTheme.Dark,
        _ => ElementTheme.Default
    };

    public static void EnsureLoaded()
    {
        if (_loaded) return;
        _loaded = true;

        try
        {
            if (!File.Exists(SettingsPath)) return;

            using var stream = File.OpenRead(SettingsPath);
            using var doc = JsonDocument.Parse(stream);
            var root = doc.RootElement;

            if (root.TryGetProperty("theme", out var themeEl) &&
                Enum.TryParse<AppThemePreference>(themeEl.GetString(), ignoreCase: true, out var theme))
            {
                _theme = theme;
            }

            if (root.TryGetProperty("language", out var langEl) &&
                Enum.TryParse<AppLanguage>(langEl.GetString(), ignoreCase: true, out var lang))
            {
                _language = lang;
            }

            if (root.TryGetProperty("expertMode", out var expertEl) &&
                (expertEl.ValueKind == JsonValueKind.True || expertEl.ValueKind == JsonValueKind.False))
            {
                _expertMode = expertEl.GetBoolean();
            }

            if (root.TryGetProperty("sansFontFamily", out var sansEl) &&
                sansEl.ValueKind == JsonValueKind.String)
            {
                var sans = sansEl.GetString();
                if (!string.IsNullOrWhiteSpace(sans))
                {
                    _sansFontFamily = sans;
                }
            }

            if (root.TryGetProperty("includeSerif", out var serifEl) &&
                (serifEl.ValueKind == JsonValueKind.True || serifEl.ValueKind == JsonValueKind.False))
            {
                _includeSerif = serifEl.GetBoolean();
            }
        }
        catch
        {
            // Keep defaults if settings file is unreadable.
        }
    }

    private static void Save()
    {
        try
        {
            string? dir = Path.GetDirectoryName(SettingsPath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            using var stream = File.Create(SettingsPath);
            using var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true });
            writer.WriteStartObject();
            writer.WriteString("theme", _theme.ToString());
            writer.WriteString("language", _language.ToString());
            writer.WriteBoolean("expertMode", _expertMode);
            writer.WriteString("sansFontFamily", _sansFontFamily);
            writer.WriteBoolean("includeSerif", _includeSerif);
            writer.WriteEndObject();
            writer.Flush();
        }
        catch
        {
            // Ignore write errors so UI interaction stays responsive.
        }
    }
}
