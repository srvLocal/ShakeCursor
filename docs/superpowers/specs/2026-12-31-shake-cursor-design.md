# ShakeCursor — Design Document

**Date:** 2026-12-31  
**Author:** SystemFix  
**Target Platform:** Windows 11 (64-bit, multi-monitor, mixed DPI)  
**Project Scope:** Personal, GitHub-ready desktop utility (`d:\mous`)

---

## 1. Intent & Why

When working across multiple monitors on Windows, it is easy to lose track of the mouse cursor. macOS solves this effortlessly: shaking the mouse rapidly back and forth smoothly enlarges the pointer so you spot it immediately, then smoothly shrinks it back once you stop. Windows does not ship this feature (only `Ctrl` sonar circles and PowerToys' screen-dimming spotlight).

**ShakeCursor** brings that exact macOS shake-to-enlarge feel to Windows 11 as a tiny, invisible-until-needed utility that never interferes with gaming.

---

## 2. Goals, Non-Goals & Anti-Goals

### Goals
- **Instant multi-monitor discovery:** Rapid back-and-forth mouse shaking smoothly enlarges a razor-sharp cursor arrow at the pointer's exact position, then smoothly shrinks it back once motion settles.
- **Smooth macOS-like animation:** High-refresh-rate (up to ~120 FPS) cubic ease-out grow and ease-in-out shrink with subtle drop shadow, matching the active monitor's DPI across mixed-DPI multi-monitor setups.
- **Zero gaming interference:**
  - No global `WH_MOUSE_LL` mouse hook (zero input latency penalty, no injection, anti-cheat safe).
  - Automatic pause in fullscreen/borderless-fullscreen games and whenever the system cursor is hidden (e.g., FPS/3D camera lock).
  - Editable process exclusion list for windowed/borderless games where the cursor remains visible (e.g., MOBAs, RTS).
  - Never triggers while a mouse button is held down (dragging, selecting, drawing).
- **Clean single-cursor look & system safety:**
  - Temporarily hides the 1x hardware cursor during enlargement via `Magnification.dll` (`MagShowSystemCursor`) so there is no double-cursor overlap.
  - Flicker-free transition order: render & show overlay first, then hide system cursor; restore system cursor first, then hide overlay.
  - Unconditional cursor restore on startup (crash recovery from any previously killed process), shutdown, session ending, and unhandled exceptions.
  - Never mutates Windows cursor files or registry (`SetSystemCursor` / `CursorSize`).
- **Zero-friction GitHub-ready repo:** Single lightweight standalone `.exe` (<100 KB), built using Windows 11's built-in C# 5 compiler (`csc.exe`, .NET Framework 4.8) with zero extra SDK installs, ~0% idle CPU, tray icon + clean Russian settings UI + optional Windows autostart.

### Non-Goals
- No installer, auto-updater, telemetry, or multi-user distribution packaging.
- No custom cursor shape mirroring (I-beam, hand, third-party cursor skins) during enlargement — always renders a crisp vector arrow (just like macOS's locate arrow).
- No UAC elevation to draw over Administrator-elevated windows (e.g., Task Manager).
- No permanent accessibility cursor resizing.

### Anti-Goals (Failure Modes to Prevent)
- Triggering during normal fast straight-line travel from one monitor to another.
- Adding mouse lag, micro-stutter, or anti-cheat friction in games.
- Popping up inside fullscreen or excluded games.
- Leaving the system cursor hidden after exit, crash, or shutdown.
- Stealing window focus, blocking mouse clicks, or appearing in the Taskbar / `Alt+Tab`.
- Burning CPU while the mouse is stationary.

---

## 3. Approaches Considered

We evaluated three architectures (after dropping Python and Electron as unnecessarily heavy for a resident background utility):

1. **Transparent click-through overlay with crisp vector arrow + temporary `MagShowSystemCursor` hiding (Selected)**
   - A layered, topmost, click-through, non-activating Win32 window (`UpdateLayeredWindow` + GDI+ anti-aliased vector rendering) smoothly scales a crisp arrow centered on the exact cursor hotspot `(x, y)` at up to ~120 FPS, while `Magnification.dll` hides the 1x system cursor only during the animation.
   - *Trade-offs:* Authentic macOS feel with zero double-cursor artifact, razor-sharp at 2x–7x, zero system cursor file/registry mutation. If force-killed mid-shake via Task Manager, the cursor stays hidden until relaunching ShakeCursor (which restores it on startup) or pressing `Win+Ctrl+Shift+B`. Does not draw over Admin-elevated windows when run unelevated.
2. **Transparent overlay leaving the 1x system cursor visible on top**
   - Avoids `Magnification.dll` completely, but the 1x OS cursor always composites above the enlarged arrow tip (noticeable white-on-black overlap on the macOS style).
3. **Transparent overlay capturing the active system cursor bitmap**
   - Preserves custom cursor packs and shape variants, but standard 32×32 Windows cursors blur noticeably at 4x–6x scale.
4. **Mutating Windows' real system cursor (`SetSystemCursor` / `CursorSize`)**
   - Works over elevated windows at hardware-cursor level, but animation is stepped/choppy, rapid reloads cause UI stutter, and a crash can leave a giant cursor stuck.

**Decision:** Approach 1 was selected by the user for the cleanest macOS-like result.

---

## 4. Architecture & Behavior Specification

### 4.1 Platform, Toolchain & Packaging
- **Language & Compiler:** C# 5 compiled with Windows 11's preinstalled .NET Framework 4.8 compiler (`C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`), `/platform:x64`, `/target:winexe`.
- **Dependencies:** Standard .NET Framework 4.8 assemblies only (`System.dll`, `System.Drawing.dll`, `System.Windows.Forms.dll`, `System.Runtime.Serialization.dll`) plus Win32 P/Invoke (`user32.dll`, `kernel32.dll`, `gdi32.dll`, `shell32.dll`, `shcore.dll`, `dwmapi.dll`, `winmm.dll`, `Magnification.dll`).
- **DPI Awareness:** Embedded Win32 manifest with `PerMonitorV2` (fallback `true/pm`).
- **Single Instance:** Named mutex `Local\ShakeCursor_SingleInstance`. Second launch broadcasts registered message `ShakeCursor_ShowSettings` to open Settings in the existing instance and exits.
- **Metadata:** Author `SystemFix`, MIT License.

### 4.2 Passive Mouse Tracking (Game-Safe)
- Hidden top-level tool window registered for mouse Raw Input (`usUsagePage = 0x01`, `usUsage = 0x02`, `dwFlags = RIDEV_INPUTSINK`) and broadcast message reception.
- Zero idle CPU: when stationary, no `WM_INPUT` arrives and no timer runs.
- Throttles sampling to `>= 8 ms` (~125 Hz) using `Stopwatch`.
- Reads actual pointer coordinates via `GetCursorPos` (supports negative virtual-screen coordinates on monitors left/above primary), normalized by the active monitor's DPI scale factor (`dpi / 96.0`).

### 4.3 Shake Detection Algorithm
- Sliding `400 ms` window of normalized segments (`>= 18` logical px each, ignoring `< 4 px` micro-jitter).
- Direction reversal when consecutive segment unit vectors satisfy `dot(prevU, currU) < -0.35` (angle > ~110°).
- Triggers when within `400 ms`:
  1. `reversals >= 3`
  2. `totalPath >= minPathPx` (Sensitivity `1..10`: `1 -> 850 px`, `5 -> 450 px`, `10 -> 220 px`, piecewise linear)
  3. `totalPath / max(netDisplacement, 1.0) >= 2.2`
- Idle gaps `> 500 ms` reset the anchor cleanly.
- While active, continued movement (`recentPath >= 80 px` within `150 ms` or reversal within `250 ms`) sustains the hold state.

### 4.4 Gaming & Fullscreen Protection
1. **Hidden Cursor Guard (always on):** `GetCursorInfo` checked **only when `!cursorHider.IsHidden`** to avoid self-suppression!
2. **Fullscreen / Borderless-Fullscreen Guard (default ON, toggleable):**
   - `SHQueryUserNotificationState`: `QUNS_BUSY` (2), `QUNS_RUNNING_D3D_FULL_SCREEN` (3), `QUNS_PRESENTATION_MODE` (4).
   - Active window bounds (`DwmGetWindowAttribute(DWMWA_EXTENDED_FRAME_BOUNDS)` fallback `GetWindowRect`) vs monitor rect (`MonitorFromWindow`): covers monitor within `2 px` tolerance AND either monitor has a taskbar (window covers taskbar area) or window lacks `WS_CAPTION`.
   - Desktop/shell classes (`Progman`, `WorkerW`, `Shell_TrayWnd`, `SecondaryTrayWnd`) and ShakeCursor's own PID are ignored.
3. **Process Exclusion List:** Foreground window PID -> `OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION)` -> `QueryFullProcessImageName` -> lowercase basename match. Access denied errors fail safely without crashing.

### 4.5 Overlay, Animation & Cursor Hiding
- Layered topmost click-through non-activating popup (`WS_EX_LAYERED | WS_EX_TRANSPARENT | WS_EX_TOPMOST | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE`).
- State machine:
  - `Idle`: hidden, timer stopped, `timeBeginPeriod(1)` released.
  - `Growing`: `120 ms` cubic ease-out (`1 - (1 - t)^3`).
  - `Holding`: `450 ms` timeout after last rapid movement.
  - `Shrinking`: `220 ms` cubic ease-in-out; fast click dismiss uses `100 ms`.
  - Re-shaking mid-shrink smoothly reverses into `Growing` from current scale.
- Flicker-free ordering:
  - Show: render frame -> `ShowNoActivate()` -> `MagShowSystemCursor(false)`.
  - Hide: `MagShowSystemCursor(true)` -> `HideOverlay()`.
- Startup safety: `MagInitialize()` + `MagShowSystemCursor(true)` on start; graceful fallback if `Magnification.dll` fails.
- Styles: `Windows` (white fill `#FFFFFF`, dark outline `#111111`, drop shadow) and `MacOS` (black fill `#000000`, white outline `#FFFFFF`, outer subtle hairline, drop shadow).

### 4.6 Tray & Settings UI (Russian)
- Tray icon: programmatically drawn vector arrow (normal vs paused badge). Tooltip: `ShakeCursor — Активен` / `ShakeCursor — На паузе`.
- Context menu: **Настройки…** (default bold), **Пауза** / **Возобновить**, separator, **Выход**.
- Settings window (WinForms, DPI-aware, auto-saving on change):
  - `Запускать вместе с Windows`, `Автопауза в полноэкранных приложениях`
  - `Чувствительность` (`1..10`, default `5`), `Макс. размер` (`2.0x..7.0x`, step `0.5`, default `4.0x`)
  - `Стиль курсора`: `Windows (белый)` / `macOS (чёрный)`
  - `Исключения`: ListBox + `+ Из запущенных...`, `Добавить вручную`, `Удалить`
  - Footer: `ShakeCursor v1.0 · SystemFix`, `Проверить эффект`, `Закрыть`.

### 4.7 Persistence & Autostart
- `%APPDATA%\ShakeCursor\settings.json` via `DataContractJsonSerializer` with atomic temp-file replacement.
- Autostart synced with `HKCU\Software\Microsoft\Windows\CurrentVersion\Run\ShakeCursor` (default `false`).
- Corrupt/missing settings fall back cleanly to defaults.
