# ShakeCursor

**macOS-style "shake mouse pointer to locate" for Windows 11** — lightweight (~180 KB), zero external dependencies, game-safe, animated `.ani` custom cursor support, VSync-smooth, and built with Windows 11's native C# compiler.

[Русская версия (README.ru.md)](README.ru.md) · **Author:** SystemFix · **License:** MIT · **Version:** 1.6

---

## Features

- **Dynamic macOS-like shake scaling:** Gentle shakes grow moderately; vigorous shakes expand up to your configured maximum (`2.0x–7.0x`), smoothly paced to your display's refresh rate via `DwmFlush` VSync (60–240 Hz).
- **True animated `.ani` & custom cursor auto-detection:** No manual style picker needed. ShakeCursor automatically detects and enlarges:
  - animated `.ani` cursor packs (native jiffy frame playback via built-in RIFF `ACON` parser),
  - custom `.cur` files (loads highest embedded resolution with exact hotspot alignment),
  - pixel-art cursors (automatically switched to crisp `NearestNeighbor` scaling),
  - Windows 11 Accessibility pointer styles (Black, Inverted, Custom Color),
  - standard white pointer (rendered as a razor-sharp Windows 11 vector arrow).
- **Optional locate pulse ring:** Soft expanding ring with 5 color presets (**Sapphire**, **White**, **Emerald**, **Amber**, **System**).
- **Click highlight mode (left / right):** Optional presentation/recording mode rendering soft expanding ripples on mouse clicks (distinct double ring for right-click) via passive Raw Input — zero global hooks, auto-paused in games.
- **Hold duration presets:** `Fast (0.25s)` · `Mac (0.45s)` · `Long (0.80s)`.
- **Settings profile menu:** Export your settings to JSON, import with validation, or reset to defaults from the footer **Profile ▾** menu.
- **Multi-monitor hotkeys (zero global hooks):**
  - **Double `Ctrl`** *(optional)* via passive keyboard Raw Input — ignores `Ctrl+C`/`Ctrl+V` and held key repeat.
  - **`Ctrl + Alt + ← / →`** — jumps cursor to the center of the adjacent monitor (wrapping around) and highlights it.
  - **Smooth mixed-DPI scaling** when moving an enlarged cursor across 100% / 125% / 150% displays.
- **Game-safe & auto-exclusions:**
  - Zero `WH_MOUSE_LL` / `WH_KEYBOARD_LL` hooks (anti-cheat friendly, zero input latency).
  - Auto-pauses in fullscreen/borderless apps and when the system cursor is hidden.
  - Automatically detects games from Steam (multi-drive `libraryfolders.vdf`), Epic Games, Riot, Battle.net, GOG, EA, Ubisoft, XboxGames, and `*\Games\*`, plus `WTSEnumerateProcesses` fallback for kernel anti-cheat protected titles.
  - Shows a subtle tray notification when a game is auto-added; manual removals go to a whitelist so they aren't re-added.
- **Native Windows 11 Fluent UI:** Curated Carbon Dark / Porcelain Light theme with Sapphire accents (auto-syncs with Windows Light/Dark mode), **live interactive cursor preview** reacting in real time to size, sensitivity, hold duration, and ring changes, animated toggle switches, hover-`×` exclusions list with `auto` badges, auto **EN/RU** language detection + instant switcher.
- **Safe Windows updates & graphical installer (`ShakeCursor-Setup.exe`):** When Settings opens, ShakeCursor checks GitHub Releases metadata and shows a sleek in-app update banner (`Download` opens your browser directly to `ShakeCursor-Setup.exe` or portable `ShakeCursor.exe`). Double-click the setup app to install or update cleanly with Start Menu shortcut and standard **Windows Installed Apps** uninstall — no admin rights needed.
- **Portable mode:** Drop an empty `portable.txt` next to `ShakeCursor.exe` to store `settings.json` and `shake.log` alongside the app.

## Build, Test & Install

```powershell
# Build dist\ShakeCursor.exe and dist\ShakeCursor-Setup.exe
.\build.ps1

# Build and run all 44 unit tests
.\build.ps1 -Test
```

Or simply double-click **`dist\ShakeCursor-Setup.exe`** for the graphical Windows 11 installer/updater.

## Usage

- **Double-click** tray icon (or relaunch `ShakeCursor.exe`) to open Settings.
- **Middle-click** tray icon to quickly Pause / Resume.
- **`Ctrl + Alt + ← / →`** to jump between monitors with highlight.
- **Right-click** tray icon: **Status header**, **Settings…**, **Test effect**, **Pause / Pause for (15m / 30m / 1h)**, **Click highlight**, **Launch at startup**, **Check for updates**, **Exit**.
- If forcibly killed mid-shake via Task Manager, simply relaunch `ShakeCursor.exe` (auto-restores on startup) or press **`Win + Ctrl + Shift + B`**.

## License

[MIT License](LICENSE) — © 2026 SystemFix
