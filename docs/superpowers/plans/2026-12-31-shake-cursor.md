# ShakeCursor Implementation Plan

**Goal:** Build **ShakeCursor** (Author: **SystemFix**), a lightweight, game-safe, GitHub-ready Windows 11 desktop utility that smoothly enlarges a crisp vector cursor arrow when shaking the mouse (macOS-style), hiding the 1x system cursor while active via `Magnification.dll`.

**Tech Stack:** C# 5 compiled with Windows 11 built-in `csc.exe` (.NET Framework 4.8), Win32 P/Invoke (`user32`, `gdi32`, `shcore`, `shell32`, `dwmapi`, `kernel32`, `winmm`, `Magnification`), WinForms Settings UI, PowerShell build script, standalone unit test runner.

**Spec:** [2026-12-31-shake-cursor-design.md](../specs/2026-12-31-shake-cursor-design.md)

## Execution Steps

1. Initialize git repository, `.gitignore`, MIT `LICENSE` (`SystemFix`), design doc, plan doc, `src\app.manifest` (`PerMonitorV2`), and `src\AssemblyInfo.cs`.
2. Implement pure core logic and settings (`AppSettings.cs`, `ShakeDetector.cs`, `AnimationStateMachine.cs`, `GameGuard.cs`) plus comprehensive unit tests (`tests\ShakeCursor.Tests.cs`) covering all shake, negative-coordinate, animation, settings, and fullscreen edge cases.
3. Implement Win32 interop (`NativeMethods.cs`), crash-safe cursor hider (`SystemCursorHider.cs`), and anti-aliased vector renderer (`CursorRenderer.cs`).
4. Implement click-through layered overlay (`OverlayWindow.cs`) and passive Raw Input monitor (`InputMonitorWindow.cs`).
5. Implement Russian Settings UI (`SettingsForm.cs`), tray orchestrator (`TrayAppContext.cs`), and single-instance entry point (`Program.cs`).
6. Create `build.ps1` (generates multi-size `dist\app.ico`, builds `dist\ShakeCursor.exe`, optionally runs tests/app) and GitHub-ready `README.md`.
7. Compile, run all unit tests, perform non-interactive smoke test, and commit clean repository.
