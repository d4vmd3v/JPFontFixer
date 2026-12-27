using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace JPFontFixer.WinUI.Services;

public sealed record FontSpec(string FileName, string RegistryName, string FamilyName);

public sealed record SubstitutionEntry(string Source, string Target);

public sealed record FontSystemStatus(
    bool SansFontsInstalled,
    bool SerifFontsInstalled,
    bool SansSubstitutionsActive,
    bool SerifSubstitutionsActive,
    bool BundledFontsAvailable)
{
    public bool AnyBundledInstalled => FontManager.IsAnyBundledFontInstalled();
    public bool AnyTargetSubstitutionActive => SansSubstitutionsActive || SerifSubstitutionsActive;
    public bool FullyConfigured(bool includeSerif) =>
        SansFontsInstalled && SansSubstitutionsActive &&
        (!includeSerif || (SerifFontsInstalled && SerifSubstitutionsActive));
}

public sealed record OperationResult(bool Success, string? ErrorMessage = null);

public static class FontManager
{
    public const string NotoSansJpFamily = "Noto Sans JP";
    public const string BizUdpGothicFamily = "BIZ UDPGothic";
    public const string NotoSerifJpFamily = "Noto Serif CJK JP";
    public const string NotoSerifPreviewUri = "ms-appx:///Assets/Fonts/NotoSerifJP-Regular.otf#Noto Serif CJK JP";

    private const string FontsRegistrySubKey = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Fonts";
    private const string FontSubstitutesSubKey = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\FontSubstitutes";

    private const int WmFontChange = 0x001D;
    private const uint SmtoAbortIfHung = 0x0002;
    private static readonly IntPtr HwndBroadcast = new(0xffff);

    public static readonly FontSpec[] AllBundledFonts =
    [
        new("NotoSansJP-Regular.ttf", "Noto Sans JP (TrueType)", NotoSansJpFamily),
        new("NotoSansJP-Bold.ttf", "Noto Sans JP Bold (TrueType)", NotoSansJpFamily),
        new("BIZUDPGothic-Regular.ttf", "BIZ UDPGothic (TrueType)", BizUdpGothicFamily),
        new("BIZUDPGothic-Bold.ttf", "BIZ UDPGothic Bold (TrueType)", BizUdpGothicFamily),
        new("NotoSerifJP-Regular.otf", "Noto Serif CJK JP (OpenType)", NotoSerifJpFamily),
        new("NotoSerifJP-Bold.otf", "Noto Serif CJK JP Bold (OpenType)", NotoSerifJpFamily)
    ];

    public static readonly string[] SansTargetSubstitutes =
    [
        "MS Gothic",
        "MS UI Gothic",
        "MS PGothic"
    ];

    public static readonly string[] SerifTargetSubstitutes =
    [
        "MS Mincho",
        "MS PMincho"
    ];

    public static readonly string[] AllManagedSubstitutes =
    [
        .. SansTargetSubstitutes,
        .. SerifTargetSubstitutes
    ];

    private static string BundledFontsDirectory =>
        Path.Combine(AppContext.BaseDirectory, "Assets", "Fonts");

    private static string WindowsFontsDirectory =>
        Environment.GetFolderPath(Environment.SpecialFolder.Fonts);

    private static string BackupFilePath =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "JPFontFixer", "backup.json");

    [DllImport("gdi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern int AddFontResourceW(string lpFileName);

    [DllImport("gdi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RemoveFontResourceW(string lpFileName);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SendMessageTimeoutW(
        IntPtr hWnd,
        uint msg,
        IntPtr wParam,
        IntPtr lParam,
        uint fuFlags,
        uint uTimeout,
        out IntPtr lpdwResult);

    public static bool IsAdministrator()
    {
        using var identity = WindowsIdentity.GetCurrent();
        var principal = new WindowsPrincipal(identity);
        return principal.IsInRole(WindowsBuiltInRole.Administrator);
    }

    public static FontSpec[] GetFontsForFamily(string familyName) =>
        AllBundledFonts
            .Where(f => string.Equals(f.FamilyName, familyName, StringComparison.OrdinalIgnoreCase))
            .ToArray();

    public static bool IsAnyBundledFontInstalled() =>
        AllBundledFonts.Any(IsFontInstalled);

    public static List<string> GetInstalledOtherFamilies(string sansFamily, bool includeSerif)
    {
        var desired = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { sansFamily };
        if (includeSerif)
        {
            desired.Add(NotoSerifJpFamily);
        }

        return AllBundledFonts
            .Select(f => f.FamilyName)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Where(family => !desired.Contains(family) && GetFontsForFamily(family).Any(IsFontInstalled))
            .ToList();
    }

    public static Task<OperationResult> UninstallFamiliesAsync(
        IEnumerable<string> families,
        Action<string> log,
        CancellationToken cancellationToken = default)
    {
        return Task.Run(() =>
        {
            try
            {
                var targetFonts = families
                    .SelectMany(GetFontsForFamily)
                    .Distinct()
                    .ToList();

                if (targetFonts.Count == 0)
                {
                    return new OperationResult(true);
                }

                log("Removing unused bundled fonts...");
                using var fontsKey = Registry.LocalMachine.OpenSubKey(FontsRegistrySubKey, writable: true);

                foreach (var font in targetFonts)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    string destPath = Path.Combine(WindowsFontsDirectory, font.FileName);

                    if (fontsKey?.GetValue(font.RegistryName) is not null)
                    {
                        fontsKey.DeleteValue(font.RegistryName, throwOnMissingValue: false);
                        log($"  Removed registry entry: {font.RegistryName}");
                    }

                    if (File.Exists(destPath))
                    {
                        if (RemoveFontResourceW(destPath))
                        {
                            log($"  Unloaded {font.FileName} from current session.");
                        }

                        try
                        {
                            File.Delete(destPath);
                            log($"  Deleted {font.FileName} from Windows Fonts folder.");
                        }
                        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                        {
                            log($"  Note: Could not delete {font.FileName} right now (it may be in use). Restart Windows to finish removing it.");
                        }
                    }
                }

                BroadcastFontChange(log);
                return new OperationResult(true);
            }
            catch (Exception ex)
            {
                log($"ERROR: {ex.Message}");
                return new OperationResult(false, ex.Message);
            }
        }, cancellationToken);
    }

    public static FontSystemStatus GetSystemStatus(string sansFamily, bool includeSerif)
    {
        var sansFonts = GetFontsForFamily(sansFamily);
        var serifFonts = GetFontsForFamily(NotoSerifJpFamily);

        bool sansInstalled = sansFonts.Length > 0 && sansFonts.All(IsFontInstalled);
        bool serifInstalled = serifFonts.Length > 0 && serifFonts.All(IsFontInstalled);

        bool bundledAvailable = sansFonts.All(f => File.Exists(Path.Combine(BundledFontsDirectory, f.FileName))) &&
                                (!includeSerif || serifFonts.All(f => File.Exists(Path.Combine(BundledFontsDirectory, f.FileName))));

        bool sansActive = false;
        bool serifActive = false;
        using (var key = Registry.LocalMachine.OpenSubKey(FontSubstitutesSubKey, writable: false))
        {
            if (key is not null)
            {
                sansActive = SansTargetSubstitutes.All(name =>
                    string.Equals(key.GetValue(name) as string, sansFamily, StringComparison.OrdinalIgnoreCase));
                serifActive = SerifTargetSubstitutes.All(name =>
                    string.Equals(key.GetValue(name) as string, NotoSerifJpFamily, StringComparison.OrdinalIgnoreCase));
            }
        }

        return new FontSystemStatus(sansInstalled, serifInstalled, sansActive, serifActive, bundledAvailable);
    }

    private static bool IsFontInstalled(FontSpec spec)
    {
        string destPath = Path.Combine(WindowsFontsDirectory, spec.FileName);
        if (!File.Exists(destPath))
        {
            return false;
        }

        using var key = Registry.LocalMachine.OpenSubKey(FontsRegistrySubKey, writable: false);
        var value = key?.GetValue(spec.RegistryName) as string;
        return !string.IsNullOrWhiteSpace(value);
    }

    public static List<SubstitutionEntry> GetAllSubstitutions()
    {
        var list = new List<SubstitutionEntry>();
        using var key = Registry.LocalMachine.OpenSubKey(FontSubstitutesSubKey, writable: false);
        if (key is null) return list;

        foreach (var name in key.GetValueNames().OrderBy(n => n, StringComparer.OrdinalIgnoreCase))
        {
            if (key.GetValue(name) is string val)
            {
                list.Add(new SubstitutionEntry(name, val));
            }
        }
        return list;
    }

    public static OperationResult SetCustomSubstitution(string source, string target, Action<string> log)
    {
        try
        {
            source = source.Trim();
            target = target.Trim();
            if (string.IsNullOrEmpty(source) || string.IsNullOrEmpty(target))
            {
                return new OperationResult(false, "Source and target font names are required.");
            }

            using var key = Registry.LocalMachine.CreateSubKey(FontSubstitutesSubKey, writable: true);
            key.SetValue(source, target, RegistryValueKind.String);
            log($"[Expert] Set {source} -> {target}");
            BroadcastFontChange(log);
            return new OperationResult(true);
        }
        catch (Exception ex)
        {
            log($"ERROR: {ex.Message}");
            return new OperationResult(false, ex.Message);
        }
    }

    public static OperationResult RemoveCustomSubstitution(string source, Action<string> log)
    {
        try
        {
            using var key = Registry.LocalMachine.CreateSubKey(FontSubstitutesSubKey, writable: true);
            key.DeleteValue(source, throwOnMissingValue: false);
            log($"[Expert] Removed {source}");
            BroadcastFontChange(log);
            return new OperationResult(true);
        }
        catch (Exception ex)
        {
            log($"ERROR: {ex.Message}");
            return new OperationResult(false, ex.Message);
        }
    }

    public static Task<OperationResult> InstallAsync(
        string sansFamily,
        bool includeSerif,
        Action<string> log,
        CancellationToken cancellationToken = default)
    {
        return Task.Run(() =>
        {
            try
            {
                var fontsToInstall = new List<FontSpec>(GetFontsForFamily(sansFamily));
                if (includeSerif)
                {
                    fontsToInstall.AddRange(GetFontsForFamily(NotoSerifJpFamily));
                }

                log("Checking bundled font files...");
                foreach (var font in fontsToInstall)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    string sourcePath = Path.Combine(BundledFontsDirectory, font.FileName);
                    if (!File.Exists(sourcePath))
                    {
                        return new OperationResult(false, $"Bundled font not found: {sourcePath}");
                    }
                }

                using (var fontsKey = Registry.LocalMachine.CreateSubKey(FontsRegistrySubKey, writable: true))
                {
                    foreach (var font in fontsToInstall)
                    {
                        cancellationToken.ThrowIfCancellationRequested();

                        string sourcePath = Path.Combine(BundledFontsDirectory, font.FileName);
                        string destPath = Path.Combine(WindowsFontsDirectory, font.FileName);

                        if (!File.Exists(destPath))
                        {
                            log($"Copying {font.FileName} to {WindowsFontsDirectory}...");
                            File.Copy(sourcePath, destPath, overwrite: false);
                        }
                        else
                        {
                            log($"{font.FileName} already exists in Windows Fonts folder.");
                        }

                        var existingRegValue = fontsKey.GetValue(font.RegistryName) as string;
                        if (!string.Equals(existingRegValue, font.FileName, StringComparison.OrdinalIgnoreCase))
                        {
                            log($"Registering '{font.RegistryName}' -> '{font.FileName}'...");
                            fontsKey.SetValue(font.RegistryName, font.FileName, RegistryValueKind.String);
                        }
                        else
                        {
                            log($"Registry entry already present: {font.RegistryName}");
                        }

                        int added = AddFontResourceW(destPath);
                        if (added > 0)
                        {
                            log($"Loaded {font.FileName} into current Windows session.");
                        }
                    }
                }

                SaveBackupIfMissing(log);

                log("Applying font substitutions...");
                using (var subsKey = Registry.LocalMachine.CreateSubKey(FontSubstitutesSubKey, writable: true))
                {
                    foreach (var subName in SansTargetSubstitutes)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        subsKey.SetValue(subName, sansFamily, RegistryValueKind.String);
                        log($"  {subName} -> {sansFamily}");
                    }

                    if (includeSerif)
                    {
                        foreach (var subName in SerifTargetSubstitutes)
                        {
                            cancellationToken.ThrowIfCancellationRequested();
                            subsKey.SetValue(subName, NotoSerifJpFamily, RegistryValueKind.String);
                            log($"  {subName} -> {NotoSerifJpFamily}");
                        }
                    }
                }

                BroadcastFontChange(log);
                log("Done. Restart Windows for all apps to apply font substitutions.");
                return new OperationResult(true);
            }
            catch (Exception ex)
            {
                log($"ERROR: {ex.Message}");
                return new OperationResult(false, ex.Message);
            }
        }, cancellationToken);
    }

    public static Task<OperationResult> RevertAsync(
        bool uninstallFonts,
        Action<string> log,
        CancellationToken cancellationToken = default)
    {
        return Task.Run(() =>
        {
            try
            {
                log("Reverting font substitutions...");
                Dictionary<string, string?>? backup = LoadBackup();

                using (var subsKey = Registry.LocalMachine.CreateSubKey(FontSubstitutesSubKey, writable: true))
                {
                    foreach (var subName in AllManagedSubstitutes)
                    {
                        cancellationToken.ThrowIfCancellationRequested();

                        if (backup is not null && backup.TryGetValue(subName, out var originalValue) && originalValue is not null)
                        {
                            subsKey.SetValue(subName, originalValue, RegistryValueKind.String);
                            log($"  Restored {subName} -> {originalValue}");
                        }
                        else if (subsKey.GetValue(subName) is not null)
                        {
                            subsKey.DeleteValue(subName, throwOnMissingValue: false);
                            log($"  Removed {subName}");
                        }
                    }
                }

                if (backup is not null && File.Exists(BackupFilePath))
                {
                    File.Delete(BackupFilePath);
                    log("Cleared saved backup.");
                }

                if (uninstallFonts)
                {
                    log("Uninstalling bundled font files...");
                    using var fontsKey = Registry.LocalMachine.OpenSubKey(FontsRegistrySubKey, writable: true);

                    foreach (var font in AllBundledFonts)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        string destPath = Path.Combine(WindowsFontsDirectory, font.FileName);

                        if (fontsKey?.GetValue(font.RegistryName) is not null)
                        {
                            fontsKey.DeleteValue(font.RegistryName, throwOnMissingValue: false);
                            log($"  Removed registry entry: {font.RegistryName}");
                        }

                        if (File.Exists(destPath))
                        {
                            if (RemoveFontResourceW(destPath))
                            {
                                log($"  Unloaded {font.FileName} from current session.");
                            }

                            try
                            {
                                File.Delete(destPath);
                                log($"  Deleted {font.FileName} from Windows Fonts folder.");
                            }
                            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                            {
                                log($"  Note: Could not delete {font.FileName} right now (it may be in use). Restart Windows to finish removing it.");
                            }
                        }
                    }
                }

                BroadcastFontChange(log);
                log("Reverted. Restart Windows for all apps to reflect the change.");
                return new OperationResult(true);
            }
            catch (Exception ex)
            {
                log($"ERROR: {ex.Message}");
                return new OperationResult(false, ex.Message);
            }
        }, cancellationToken);
    }

    private static void SaveBackupIfMissing(Action<string> log)
    {
        if (File.Exists(BackupFilePath))
        {
            return;
        }

        var managedFamilies = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            NotoSansJpFamily,
            BizUdpGothicFamily,
            NotoSerifJpFamily
        };

        var existing = new Dictionary<string, string?>();
        using (var subsKey = Registry.LocalMachine.OpenSubKey(FontSubstitutesSubKey, writable: false))
        {
            foreach (var subName in AllManagedSubstitutes)
            {
                var value = subsKey?.GetValue(subName) as string;
                existing[subName] = value is not null && !managedFamilies.Contains(value) ? value : null;
            }
        }

        string? dir = Path.GetDirectoryName(BackupFilePath);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        using var stream = File.Create(BackupFilePath);
        using var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true });
        writer.WriteStartObject();
        foreach (var kvp in existing)
        {
            if (kvp.Value is null) writer.WriteNull(kvp.Key);
            else writer.WriteString(kvp.Key, kvp.Value);
        }
        writer.WriteEndObject();
        writer.Flush();

        log($"Saved original FontSubstitutes backup to {BackupFilePath}");
    }

    private static Dictionary<string, string?>? LoadBackup()
    {
        if (!File.Exists(BackupFilePath)) return null;

        try
        {
            using var stream = File.OpenRead(BackupFilePath);
            using var doc = JsonDocument.Parse(stream);
            var dict = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
            foreach (var prop in doc.RootElement.EnumerateObject())
            {
                dict[prop.Name] = prop.Value.ValueKind == JsonValueKind.String
                    ? prop.Value.GetString()
                    : null;
            }
            return dict;
        }
        catch
        {
            return null;
        }
    }

    private static void BroadcastFontChange(Action<string> log)
    {
        var result = SendMessageTimeoutW(
            HwndBroadcast,
            WmFontChange,
            IntPtr.Zero,
            IntPtr.Zero,
            SmtoAbortIfHung,
            2000,
            out _);

        if (result != IntPtr.Zero)
        {
            log("Broadcast WM_FONTCHANGE to Windows.");
        }
    }
}
