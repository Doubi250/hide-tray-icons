# HideTrayIcons

**English** | [简体中文](README.md)

A lightweight, single-file, zero-dependency Windows utility to hide third-party system tray icons—even for apps that do not offer an option to hide their tray icon—while letting you peek at them anytime with a middle-click or manage them via a high-DPI GUI.

## Features

- **Single Portable Executable**: Compiled with the built-in Windows .NET Framework 4.x `csc.exe` into a ~40 KB `HideTrayIcons.exe` with no external runtime dependencies.
- **Reliable Hiding (Survives Periodic Icon Refreshes)**: Uses Win32 `Shell_NotifyIconW(NIM_MODIFY, NIS_HIDDEN)` on both the main tray and overflow toolbar, keeping the icon registered so apps that periodically update their tray tooltip/icon do not re-register themselves.
- **Middle-Click Peek**: Middle-clicking the tray chevron (`^` / "Show hidden icons") temporarily restores all hidden icons and opens the overflow flyout; ~1 second after closing the flyout (or on another middle-click), they hide again automatically.
- **Ctrl + Middle-Click Settings GUI**: `Ctrl + Middle-Click` the tray chevron (or double-click `HideTrayIcons.exe` again) to open a high-DPI WinForms settings window:
  - Check or uncheck tray apps to hide/restore immediately (`explorer` system tray icons are automatically excluded);
  - Built-in **Start with Windows** toggle (`HKCU\Software\Microsoft\Windows\CurrentVersion\Run`, no UAC required).
- **Live Config Reload**: Rules are stored in `targets.txt` next to the executable, supporting `#` comments and trailing `*` wildcards (e.g., `SomeApp*`), auto-reloaded within ~5 seconds.

## Compatibility

- ✅ **Windows 10** (classic `Shell_TrayWnd` / `NotifyIconOverflowWindow` / `ToolbarWindow32` notification area).
- ✅ **Windows 11 with a classic tray mod** (such as **StartAllBack** or **ExplorerPatcher** with classic taskbar/tray enabled).
- ❌ **Not compatible with native Windows 11 22H2+ XAML tray**: Native Windows 11 replaced `ToolbarWindow32` with `TopLevelWindowForOverflowXamlIsland`, which this tool does not target.

## Quick Start

1. Download `HideTrayIcons.exe` (or `HideTrayIcons-v1.0.0-win-x64.zip`) from [Releases](../../releases).
2. Double-click `HideTrayIcons.exe`:
   - On first run (when `targets.txt` does not exist yet), it creates a starter config and opens the settings window automatically;
   - Check the icons you want to hide, optionally enable **Start with Windows**, and close the window—the daemon keeps running silently in the background.

## Shortcuts

| Action | Behavior |
| --- | --- |
| **Middle-Click `^` chevron** | Temporarily reveal all hidden icons and open the overflow flyout; auto-hides ~1s after closing (or immediately on another middle-click) |
| **Ctrl + Middle-Click `^` chevron** | Open / focus the Settings window |
| **Double-click `HideTrayIcons.exe`** | If already running in background, opens the Settings window |

> Note: The low-level mouse hook only intercepts middle-clicks inside the tray chevron button bounds; middle-clicks anywhere else work normally. If you also run an AutoHotkey script or similar tool that globally remaps `MButton`, exclude taskbar windows (`Shell_TrayWnd`, `Shell_SecondaryTrayWnd`, `NotifyIconOverflowWindow`) from that hotkey so it does not swallow unmodified middle-clicks over the taskbar.

## Configuration (`targets.txt`)

See [targets.example.txt](targets.example.txt):

```txt
# One process name per line (without .exe, case-insensitive)
# Trailing wildcard * is supported
WeChat
SomeApp*
```

## CLI & Helper Script

`HideTrayIcons.exe` supports:

- `--autostart` / `--daemon`: Start background daemon silently (exits silently if already running)
- `--settings`: Signal the running daemon to open the Settings window
- `--reveal`: Signal the running daemon to toggle temporary reveal
- `--once`: Run one hide pass and exit
- `--restore [pattern]`: Restore hidden icons matching the given pattern (or all configured rules)
- `--status`: Print current tray slot summary
- `--stop`: Gracefully stop the running daemon
- `--version` / `-v`: Print version information

You can also use [scripts/manage.ps1](scripts/manage.ps1):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\manage.ps1 -Action status
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\manage.ps1 -Action install
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\manage.ps1 -Action uninstall
```

## Build from Source

Requires only the built-in 64-bit .NET Framework 4.x `csc.exe` on Windows 10/11:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build.ps1
```

## How It Works

1. **Tray Discovery & Hiding**: Locates `ToolbarWindow32` inside `Shell_TrayWnd` and `NotifyIconOverflowWindow`, reads `TBBUTTON` / `TRAYDATA` to resolve each icon's `(hWnd, uID)` and owning process name, and calls `Shell_NotifyIconW(NIM_MODIFY, NIF_STATE | NIS_HIDDEN)`.
2. **Mouse Hook**: Uses Per-Monitor DPI-aware `SetWindowsHookEx(WH_MOUSE_LL)` to detect `WM_MBUTTONDOWN` on the chevron button and dispatch either temporary reveal (`SendInput` click + visibility watch timer) or the WinForms settings dialog.
3. **Autostart**: Manages `HKCU\Software\Microsoft\Windows\CurrentVersion\Run\HideTrayIcons` without requiring administrator privileges.

## License

[MIT](LICENSE) © 2026 Doubi250
