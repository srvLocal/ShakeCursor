<p align="center">
  <img src="assets/banner.svg" alt="ShakeCursor — macOS-style shake mouse pointer to locate for Windows 11" width="100%" />
</p>

<p align="center">
  <a href="https://github.com/srvLocal/ShakeCursor/releases/latest">
    <img src="https://img.shields.io/badge/Release-v1.9.0-2F7CF6?style=flat-square&logo=github" alt="Release v1.9.0" />
  </a>
  <a href="https://github.com/srvLocal/ShakeCursor/actions/workflows/build.yml">
    <img src="https://img.shields.io/badge/Build%20and%20Test-Actions-18181C?style=flat-square&logo=githubactions" alt="Build and Test" />
  </a>
  <img src="https://img.shields.io/badge/Platform-Windows%2010%20%2F%2011%20x64-18181C?style=flat-square&logo=windows11" alt="Windows 10 / 11 x64" />
  <img src="https://img.shields.io/badge/Size-~254%20KB-18181C?style=flat-square" alt="Size ~254 KB" />
  <img src="https://img.shields.io/badge/Tests-60%20passing-22C55E?style=flat-square" alt="60 Tests Passing" />
  <a href="LICENSE">
    <img src="https://img.shields.io/badge/License-MIT-A1A1AA?style=flat-square" alt="MIT License" />
  </a>
</p>

<p align="center">
  <strong>English</strong> · <a href="README.ru.md">Русский</a>
  &nbsp;&nbsp;|&nbsp;&nbsp;
  <a href="https://github.com/srvLocal/ShakeCursor/releases/latest"><strong>⬇ Download v1.9.0</strong></a>
</p>

---

**ShakeCursor** brings macOS's signature *"shake mouse pointer to locate"* feature to **Windows 11** as a tiny, native, zero-dependency utility crafted with a restrained Carbon/Porcelain Fluent interface. Built using Windows' built-in .NET Framework 4.8 compiler (`csc.exe`), it runs at 0% idle CPU and uses zero global hooks.

## Demo

<p align="center">
  <img src="assets/demo.gif" alt="ShakeCursor v1.7 Demo — dynamic shake scaling, Spotlight halo, locate pulse ring, and click highlight ripples" width="640" />
</p>

## Screenshots

<p align="center">
  <table>
    <tr>
      <td align="center" valign="top">
        <img src="assets/settings-dark.png" alt="ShakeCursor v1.8 Settings" width="440" /><br/>
        <sub><b>Settings</b> · Compact 3-tab UI, live preview, Crosshair guides &amp; Spotlight</sub>
      </td>
      <td align="center" valign="top">
        <img src="assets/tray-menu-dark.png" alt="ShakeCursor v1.8 Tray Menu" width="240" /><br/>
        <sub><b>System Tray Menu</b> · Status header, timed pause &amp; click highlight</sub>
      </td>
    </tr>
  </table>
</p>

## Features

- **Dynamic VSync shake scaling:** Gentle shakes grow moderately; vigorous shakes expand up to your configured maximum (`2.0x–7.0x`), smoothly paced to your monitor's refresh rate via `DwmFlush` (60–240 Hz).
- **Automatic custom & animated `.ani` cursor detection:** No manual style picker needed — automatically detects and enlarges:
  - animated `.ani` cursor packs (built-in RIFF `ACON` parser playing native frame durations),
  - custom `.cur` files (highest embedded resolution with exact hotspot alignment),
  - pixel-art cursors (auto-switched to crisp `NearestNeighbor` scaling),
  - Windows 11 Accessibility pointer styles (Black, Inverted, Custom Color),
  - standard white pointer (razor-sharp Windows 11 vector arrow).
- **Multi-monitor Spotlight locate mode:** Optional soft screen dim across **all connected monitors** simultaneously (zero-DIB `LWA_ALPHA` curtains on secondary screens for minimal CPU/RAM overhead) with a bright circular halo centered on the enlarged cursor — especially helpful across multi-monitor setups and `Double Ctrl`.
- **Crosshair guides on locate:** Optional subtle edge-to-edge guide lines extending from the cursor to monitor edges (direct premultiplied DIB rendering with dirty-frame skip optimization and zero ghosting).
- **Click highlight mode (left / right):** Optional presentation/recording mode rendering soft expanding ripples on mouse clicks (distinct double ring for right-click) via passive Raw Input — auto-paused in games.
- **Smart fullscreen browser pause:** Keeps ShakeCursor working over fullscreen YouTube and web videos in Chrome, Edge, Firefox, Yandex Browser, Opera, Brave, Vivaldi, Arc, and more — while still auto-pausing in games, media players, and exclusive D3D fullscreen.
- **1-click style presets:** Quickly switch between **macOS Classic**, **Ultra Visible (multi-monitor)**, and **Presentation & Recording** from the **Profile ▾** menu without touching system or exclusion settings.
- **Locate after wake or display change:** Optional brief pointer highlight after waking from sleep, unlocking your session, or connecting/rearranging monitors.
- **Locate & click ring color presets:** Choose between **Blue**, **White** (with subtle dark backing for light backgrounds), **Green**, **Orange**, and **System** (Windows 11 accent color).
- **Live interactive preview:** Adjusting size, sensitivity, hold duration, ring color, Crosshair, or Spotlight immediately animates the cursor inside the settings preview box.
- **Fine-grained hold duration slider:** Smoothly tune how long the enlarged cursor stays visible from **`0.15s` to `1.50s`** (in `0.05s` steps) with live preview.
- **Customizable global hotkeys (click-to-rebind):** Click any keycap in **General → Hotkeys** to assign your own combo (right-click resets to default; conflicts swap automatically):
  - **Double `Ctrl`** *(optional)* via passive keyboard Raw Input — ignores `Ctrl+C`/`Ctrl+V` and held key repeat.
  - **`Ctrl + Alt + ← / →`** *(rebindable)* jumps to the center of the adjacent monitor (wrapping around) and highlights the pointer.
  - **`Ctrl + Alt + P`** *(rebindable)* toggles pause/resume and **`Ctrl + Alt + S`** *(rebindable)* opens Settings (ideal when the tray icon is hidden).
  - Smoothly interpolates cursor size when crossing 100% / 125% / 150% displays.
- **Compact 3-tab Windows 11 UI & Theme Switcher:** Organized into **General** / **Appearance** / **Games** tabs so the window fits comfortably on 1080p laptops at 125–150% DPI. Includes an in-app **Auto / Dark / Light** theme switcher (Carbon Dark / Porcelain Light), native rounded corners, tray header with live status & **timed pause** (`15m / 30m / 1h`), instant **RU/EN** switcher, and **Profile ▾** menu (export JSON, validated import, reset to defaults).
- **Graphical installer & portable mode:** Zero-admin `ShakeCursor-Setup.exe` with Start Menu shortcut and standard Windows uninstall support, optional **Show tray icon** toggle (reopen via `Ctrl + Alt + S` or relaunching `ShakeCursor.exe`; exit from **Profile ▾**), and portable mode (`portable.txt` next to `ShakeCursor.exe`).

## Why ShakeCursor?

| Feature | ShakeCursor | Windows PowerToys | Windows Built-in Ctrl Circle |
| :--- | :---: | :---: | :---: |
| macOS-style shake-to-locate | **Yes** | No | No |
| Animated `.ani` & custom cursors | **Automatic** | No | No |
| Spotlight & Crosshair guides | **Both built-in** | Separate utilities | No |
| Click highlight ripples (LMB/RMB) | **Built-in** | Separate utility | No |
| Zero global `WH_MOUSE_LL` hooks | **Yes** | Uses hooks | Yes |
| Game auto-detect & browser video exception | **Yes** | Basic exclusion list | No |
| Binary size | **~254 KB** | ~300+ MB suite | Built-in |

> [!NOTE]
> **Game & Anti-Cheat Safety:** ShakeCursor never installs `WH_MOUSE_LL` or `WH_KEYBOARD_LL` hooks. It listens exclusively to passive Raw Input (`RIDEV_INPUTSINK`) and auto-pauses in fullscreen/borderless apps, hidden-cursor states, and detected games (Steam multi-drive libraries, Epic, Riot, Battle.net, GOG, EA, Ubisoft, XboxGames, plus `WTSEnumerateProcesses` fallback for protected titles). Manually removed games are saved to a whitelist so they are never re-added automatically.

## Installation

> [!TIP]
> **Windows SmartScreen:** Because ShakeCursor is an open-source, self-funded utility without a paid code-signing certificate, Windows SmartScreen may show a warning on first launch. Every release is compiled transparently by GitHub Actions — verify **`SHA256SUMS.txt`**, click **More info → Run anyway**, or build from source in seconds.

### Option 1 — Installer (Recommended)
1. Download **`ShakeCursor-Setup.exe`** from [Releases](https://github.com/srvLocal/ShakeCursor/releases/latest) *(or install via `winget` once published using `packaging/winget/`)*.
2. Double-click to install or update (no administrator rights required).
3. Optionally verify integrity against **`SHA256SUMS.txt`**.

### Option 2 — Portable
1. Download **`ShakeCursor.exe`** from [Releases](https://github.com/srvLocal/ShakeCursor/releases/latest).
2. Place an empty `portable.txt` file next to it to store `settings.json` and `shake.log` alongside the executable.

### Option 3 — Build from Source
No .NET SDK, Rust, or Visual Studio required — uses Windows' built-in C# 5 compiler:

```powershell
# Build dist\ShakeCursor.exe and dist\ShakeCursor-Setup.exe
.\build.ps1

# Build and run all 60 unit tests
.\build.ps1 -Test
```

## Controls & Shortcuts

| Action | Result |
| :--- | :--- |
| Shake mouse quickly | Dynamically enlarges the cursor (`2.0x–7.0x`) |
| Click while enlarged | Smooth ease-out shrink back to normal |
| Double-tap `Ctrl` *(optional)* | Enlarges cursor from the keyboard |
| `Ctrl + Alt + ← / →` | Jumps cursor to adjacent monitor & highlights it |
| `Ctrl + Alt + P` | Quick Pause / Resume |
| `Ctrl + Alt + S` | Open Settings (even when tray icon is hidden) |
| Double-click tray icon | Opens Settings (relaunching `.exe` does the same) |
| Middle-click tray icon | Quick Pause / Resume |
| Right-click tray icon | Status header, Settings, Test effect, Pause / Timed Pause (`15m / 30m / 1h`), Click highlight, Autostart, Check updates, Exit |

If the process is ever force-killed mid-animation via Task Manager, simply relaunch `ShakeCursor.exe` (auto-restores the cursor on startup) or press **`Win + Ctrl + Shift + B`**.

## Project Structure

```text
src/         Native C# 5 application source (Raw Input, DIBSection overlay, .ani parser, Fluent UI)
installer/   Graphical Setup & Uninstaller embedding ShakeCursor.exe
tests/       60 unit tests covering shake physics, hotkeys, .ani parsing, settings, and layouts
assets/      Repository banner, demo GIF, and v1.9 UI screenshots
packaging/   Ready-to-submit winget manifests (SystemFix.ShakeCursor)
build.ps1    Zero-dependency build & test script using built-in .NET Framework 4.8 csc.exe
```

## License

[MIT License](LICENSE) — © 2026 **SystemFix**
