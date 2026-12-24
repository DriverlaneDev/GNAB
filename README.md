<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="Brandkit/png/gnab-lockup-dark.png">
    <img src="Brandkit/png/gnab-lockup-light.png" alt="GNAB" width="360">
  </picture>
</p>

<p align="center">
  A fast, lightweight screenshot tool for Windows that lives in your system tray.
</p>

<p align="center">
  <img src="https://img.shields.io/badge/platform-Windows%2010%2F11-0078D6" alt="Windows 10/11">
  <img src="https://img.shields.io/badge/.NET-10.0-512BD4" alt=".NET 10">
  <img src="https://img.shields.io/badge/license-PolyForm%20Noncommercial-blue" alt="License: PolyForm Noncommercial">
</p>

---

GNAB sits quietly in your system tray and captures the screen the moment you press a hotkey — full screen, a region you drag out, or the active window. Snap it, then save it, copy it, mark it up, or open it in your editor. No accounts, no telemetry, no background uploads — and captures you copy are kept out of Windows' cloud clipboard sync.

## Features

- **Three capture modes** — full screen, drag-to-select region, or the active window
- **Global hotkeys** — capture from anywhere without switching windows; fully customizable
- **Pick what happens after capture** — save to a file, copy to the clipboard, both, open in an editor, open the built-in markup editor, or be asked each time
- **Built-in markup editor** — crop, draw with a pen or pencil, pick any color, undo, then save or copy
- **Copy text with OCR** — on the capture prompt, hit **Copy Text** to pull the words straight out of a screenshot onto your clipboard, using the OCR engine built into Windows (offline, no setup, no API keys)
- **Region selector** with a color-matched crosshair and dimmed overlay
- **Light / Dark / Match Windows** theming
- **Auto-save or prompt** — drop captures straight into a folder, or choose a location each time
- **Multiple formats** — PNG, JPG (with quality control), BMP, GIF, TIFF
- **Start with Windows** (optional)
- **Tiny footprint** — a native tray app, not a browser wrapped in a window

## Screenshots

<p align="center">
  <img src="docs/settings-light.png" alt="GNAB settings — light mode" width="48%">
  <img src="docs/settings-dark.png" alt="GNAB settings — dark mode" width="48%">
</p>

## Download & Install

1. Grab the latest **`GNAB-Setup.exe`** from the [Releases page](../../releases/latest).
2. Run it. It's a per-user install — **no administrator rights needed** — that adds GNAB to your Start Menu (with an optional desktop shortcut), offers to start GNAB automatically when you sign in to Windows, and registers an uninstaller in Add/Remove Programs.
3. GNAB starts in your system tray. Double-click the tray icon to capture a region, or right-click for all options and **Settings**.

To remove it later: **Settings → Apps → Installed apps → GNAB → Uninstall** (or search "Add or remove programs").

> [!NOTE]
> **"Windows protected your PC" warning.** The installer isn't code-signed (signing certificates are expensive for a free tool), so Windows SmartScreen may warn you the first time you run it. Click **More info → Run anyway**. The full source is in this repo if you'd rather build it yourself.
>
> To check your download, run `Get-FileHash GNAB-Setup.exe` in PowerShell and compare the result with the `GNAB-Setup.exe.sha256` file on the release page (published from v1.0.10 on).

## Default Hotkeys

| Action | Shortcut |
| --- | --- |
| Capture full screen | `Ctrl + Shift + F` |
| Capture region | `Ctrl + Shift + R` |
| Capture active window | `Ctrl + Shift + W` |

All three can be changed under **Settings → Hotkeys** — click **Capture**, then press the combination you want.

## Build from Source

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```powershell
git clone https://github.com/DriverlaneDev/GNAB.git
cd GNAB
dotnet build Gnab/Gnab.csproj -c Release
```

To build the installer that ships on the Releases page (requires [Inno Setup 6](https://jrsoftware.org/isdl.php) — `winget install -e --id JRSoftware.InnoSetup`):

```powershell
./build-installer.ps1
# output: installer/Output/GNAB-Setup.exe
```

To produce a standalone single-file executable instead (handy for quick local runs):

```powershell
./publish.ps1
# output: Gnab/bin/Publish/Gnab.exe
```

## Tech

Built with C# and .NET 10 WinForms. Global hotkeys, native dark title bars, and the tray integration use direct Win32 interop; no third-party UI frameworks.

## License

Released under the [PolyForm Noncommercial License 1.0.0](LICENSE.md) — free to use, modify, and share for any noncommercial purpose. You may not sell it or use it commercially.
