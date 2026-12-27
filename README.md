[<u>**English**</u>](README.md) | [Japanese/日本語](README-ja.md)

# JP Font Fixer v2.0

> [!WARNING]
> Versions below **v2.0** (the legacy WinForms builds) are **deprecated** and should not be used. Please use **v2.0 or later** from the [Releases page](https://github.com/d4vmd3v/JPFontFixer/releases).

A modern **WinUI 3** Windows utility that installs bundled Japanese fonts and replaces legacy Windows 3.1-era system fonts (`MS Gothic`, `MS UI Gothic`, `MS PGothic`, and optionally `MS Mincho` / `MS PMincho`).

### Why though?
MS Gothic and MS PGothic look... *ugly.*
It's because [they were designed for Windows 3.1](https://learn.microsoft.com/en-gb/typography/font-list/ms-gothic#:~:text=and%20licensed%20as%20the%20default%20system%20font%20for%20Windows%203.1), *not* Windows 11.

**Just look at this example:**

![Before and after comparison](https://i.ibb.co/LDg3QjRG/Screenshot-2026-04-20-131127.png)

Modern Japanese fonts like **Noto Sans JP** and **BIZ UDPGothic** look much sharper and more readable.

---

## Features (v2.0)

- **Modern WinUI 3 UI** with Mica backdrop, custom icon, fixed compact window, and **System / Light / Dark** theme support
- **Bundled Japanese fonts (no separate downloads needed):**
  - **Noto Sans JP** *(Regular & Bold — default)*
  - **BIZ UDPGothic** *(Regular & Bold — clean UI alternative)*
  - **Noto Serif CJK JP** *(Regular & Bold — optional for `MS Mincho` / `MS PMincho`)*
- **Font Preview tab** — compare `MS Gothic` / `MS Mincho` against the bundled fonts live before installing, with editable sample text and size slider
- **Smart Install & Revert:**
  - Automatically detects whether the selected fonts and substitutions are already installed and active
  - Disables **Install & Apply Fonts** when the current selection is already configured
  - Prompts to **remove or keep** other installed bundled fonts when switching families
  - Backs up original `FontSubstitutes` values to `%ProgramData%\JPFontFixer\backup.json`
  - Optional checkbox to uninstall bundled font files when reverting
  - **Restart now / Sign out / Later** prompt after applying or reverting
- **Activity Log** with live output plus **Copy** and **Save** buttons
- **Expert Mode** *(Settings)* — reveals an inline editor to manage custom `HKLM\...\FontSubstitutes` entries
- **Bilingual UI** — English and 日本語 (selectable in **Settings**)

---

## Requirements

- Windows 10 (1809+) or Windows 11 (`x64` or `ARM64`)
- Administrator privileges *(requested automatically via UAC prompt)*
- **No .NET or Windows App Runtime install required** — release builds are self-contained

---

## How to Install & Run

### Option 1 — Download a Release (Recommended)

1. Go to the [Releases page](https://github.com/d4vmd3v/JPFontFixer/releases) and download the zip for your PC:
   - **`JPFontFixer-v2.0-win-x64.zip`** — for most Windows PCs (Intel / AMD)
   - **`JPFontFixer-v2.0-win-arm64.zip`** — for Windows on ARM devices
2. **Extract the entire zip** to a folder (e.g., `C:\Tools\JPFontFixer`).
   > [!TIP]
   > You will see a lot of `.dll` files and an `Assets` folder inside — **that's normal!** Because this is a self-contained build, it includes the .NET 10 and Windows App Runtime files so you don't have to install anything separately. **Leave all the files in the same folder.**
3. Open the extracted folder and double-click **`JPFontFixer.WinUI.exe`**.
   *(Optional: right-click `JPFontFixer.WinUI.exe` → **Send to → Desktop (create shortcut)** for easy access.)*
4. Click **Yes** on the Administrator (UAC) prompt.
5. Choose your preferred sans font (and optionally check **Also substitute MS Mincho / MS PMincho → Noto Serif JP**), click **Install & Apply Fonts**, and restart Windows when prompted.

### Option 2 — Build from Source

Requires the **.NET 10 SDK** on Windows:

```powershell
git clone https://github.com/d4vmd3v/JPFontFixer.git
cd JPFontFixer
dotnet run --project JPFontFixer.WinUI/JPFontFixer.WinUI.csproj -p:Platform=x64
```

To publish a self-contained Release build:

```powershell
dotnet publish JPFontFixer.WinUI/JPFontFixer.WinUI.csproj `
  -c Release -p:Platform=x64 -r win-x64 `
  --self-contained true -p:PublishSingleFile=false -p:PublishReadyToRun=false
```

---

## How It Works

When you click **Install & Apply Fonts**, the app:

1. Copies the selected bundled font files into `C:\Windows\Fonts`
2. Registers them under `HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Fonts`
3. Calls `AddFontResourceW` and broadcasts `WM_FONTCHANGE` to load them immediately
4. Saves a backup of your original `FontSubstitutes` values to `%ProgramData%\JPFontFixer\backup.json`
5. Writes the font overrides under `HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\FontSubstitutes`:
   - `MS Gothic` → selected sans font (`Noto Sans JP` or `BIZ UDPGothic`)
   - `MS UI Gothic` → selected sans font
   - `MS PGothic` → selected sans font
   - *(Optional)* `MS Mincho` / `MS PMincho` → `Noto Serif CJK JP`

### Reverting Changes

Click **Revert Fonts** to restore your backed-up `FontSubstitutes` values (or remove the overrides to return to Windows defaults). Check **Also uninstall bundled font files** if you'd like the font files removed from `C:\Windows\Fonts` as well.

---

## Notes

- Requires Administrator rights for system-wide font and registry changes
- A **restart** is recommended (more thorough than signing out) so every app and Windows service picks up the substitution changes
- Settings (language, theme, font selection, Expert Mode) are stored in `%LocalAppData%\JPFontFixer\settings.json`

---

## License

Copyright (C) 2025-2026 David Maj / [davm.dev](https://davm.dev) — `hi@davm.dev`

Licensed under the **Apache 2.0 License**. See [LICENSE](LICENSE) for details.

Bundled fonts are licensed under the **SIL Open Font License (OFL)**. See [LICENSE-Font](LICENSE-Font) and the license files in `JPFontFixer.WinUI/Assets/Fonts/` (`OFL-BIZUDPGothic.txt`, `OFL-NotoSerifJP.txt`).
