using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace ShakeCursor
{
    public static class GameGuard
    {
        private static readonly HashSet<string> ShellWindowClasses = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Progman",
            "WorkerW",
            "Shell_TrayWnd",
            "Shell_SecondaryTrayWnd"
        };

        private static readonly HashSet<string> ElevatedShellProcesses = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "startmenuexperiencehost.exe",
            "searchhost.exe",
            "searchapp.exe",
            "shellexperiencehost.exe"
        };

        private static readonly HashSet<string> KnownBrowserProcesses = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "chrome.exe",
            "msedge.exe",
            "firefox.exe",
            "browser.exe",
            "opera.exe",
            "opera_gx.exe",
            "brave.exe",
            "vivaldi.exe",
            "arc.exe",
            "zen.exe",
            "librewolf.exe",
            "waterfox.exe",
            "floorp.exe",
            "thorium.exe",
            "maxthon.exe",
            "whale.exe",
            "chromium.exe",
            "iexplore.exe"
        };

        public static bool IsKnownBrowserProcess(string processName)
        {
            string normalized = AppSettings.NormalizeProcessName(processName);
            return normalized.Length > 0 && KnownBrowserProcesses.Contains(normalized);
        }

        public static bool ShouldSuppressForFullscreen(
            bool pauseInFullscreen,
            bool allowFullscreenBrowsers,
            string foregroundProcessName,
            int notificationState,
            bool ignoreBusyNotificationState,
            bool isForegroundWindowFullscreen)
        {
            if (!pauseInFullscreen)
            {
                return false;
            }

            bool allowedBrowser = allowFullscreenBrowsers && IsKnownBrowserProcess(foregroundProcessName);
            if (IsNotificationStateFullscreenValue(notificationState, ignoreBusyNotificationState || allowedBrowser))
            {
                return true;
            }

            if (!allowedBrowser && isForegroundWindowFullscreen)
            {
                return true;
            }

            return false;
        }

        public static bool IsElevatedShellProcess(string processName)
        {
            string normalized = AppSettings.NormalizeProcessName(processName);
            return normalized.Length > 0 && ElevatedShellProcesses.Contains(normalized);
        }

        public static bool IsPointOverElevatedShell(int screenX, int screenY)
        {
            try
            {
                IntPtr hwnd = NativeMethods.WindowFromPoint(new NativeMethods.POINT(screenX, screenY));
                if (hwnd == IntPtr.Zero)
                {
                    return false;
                }

                IntPtr root = NativeMethods.GetAncestor(hwnd, NativeMethods.GA_ROOT);
                if (root != IntPtr.Zero)
                {
                    hwnd = root;
                }

                uint pid = 0;
                NativeMethods.GetWindowThreadProcessId(hwnd, out pid);
                if (pid == 0)
                {
                    return false;
                }

                string name = TryGetProcessExecutableName(pid) ?? NativeMethods.TryGetProcessNameViaWts(pid);
                return IsElevatedShellProcess(name);
            }
            catch
            {
                return false;
            }
        }

        public static bool IsNotificationStateFullscreenValue(int state, bool ignoreBusy)
        {
            if (state == NativeMethods.QUNS_RUNNING_D3D_FULL_SCREEN ||
                state == NativeMethods.QUNS_PRESENTATION_MODE)
            {
                return true;
            }

            return !ignoreBusy && state == NativeMethods.QUNS_BUSY;
        }

        public static bool IsFullscreenRect(
            int winLeft, int winTop, int winRight, int winBottom,
            int monLeft, int monTop, int monRight, int monBottom,
            int workLeft, int workTop, int workRight, int workBottom,
            bool hasCaption)
        {
            const int tolerance = 2;
            bool coversMonitor =
                winLeft <= monLeft + tolerance &&
                winTop <= monTop + tolerance &&
                winRight >= monRight - tolerance &&
                winBottom >= monBottom - tolerance;

            if (!coversMonitor)
            {
                return false;
            }

            bool monitorHasTaskbar =
                workLeft != monLeft ||
                workTop != monTop ||
                workRight != monRight ||
                workBottom != monBottom;

            return monitorHasTaskbar || !hasCaption;
        }

        public static bool IsProcessExcluded(string processName, IList<string> exclusions)
        {
            if (exclusions == null || exclusions.Count == 0)
            {
                return false;
            }

            string normalized = AppSettings.NormalizeProcessName(processName);
            if (normalized.Length == 0)
            {
                return false;
            }

            for (int i = 0; i < exclusions.Count; i++)
            {
                string entry = AppSettings.NormalizeProcessName(exclusions[i]);
                if (string.Equals(normalized, entry, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        public static bool IsSystemCursorHidden()
        {
            NativeMethods.CURSORINFO info = new NativeMethods.CURSORINFO();
            info.cbSize = Marshal.SizeOf(typeof(NativeMethods.CURSORINFO));
            if (!NativeMethods.GetCursorInfo(ref info))
            {
                return false;
            }

            return (info.flags & NativeMethods.CURSOR_SHOWING) == 0;
        }

        public static bool ShouldSuppress(AppSettings settings, uint ownProcessId, bool checkHiddenCursor)
        {
            string autoDetectedGameExe;
            return ShouldSuppress(settings, ownProcessId, checkHiddenCursor, false, out autoDetectedGameExe);
        }

        public static bool ShouldSuppress(AppSettings settings, uint ownProcessId, bool checkHiddenCursor, out string autoDetectedGameExe)
        {
            return ShouldSuppress(settings, ownProcessId, checkHiddenCursor, false, out autoDetectedGameExe);
        }

        public static bool ShouldSuppress(AppSettings settings, uint ownProcessId, bool checkHiddenCursor, bool ignoreBusyNotificationState, out string autoDetectedGameExe)
        {
            autoDetectedGameExe = null;

            if (checkHiddenCursor && IsSystemCursorHidden())
            {
                return true;
            }

            if (settings == null)
            {
                return false;
            }

            NativeMethods.POINT cursorPt;
            if (NativeMethods.GetCursorPos(out cursorPt) && IsPointOverElevatedShell(cursorPt.X, cursorPt.Y))
            {
                return true;
            }

            IntPtr hwnd = NativeMethods.GetForegroundWindow();
            if (hwnd == IntPtr.Zero)
            {
                return false;
            }

            uint pid = 0;
            NativeMethods.GetWindowThreadProcessId(hwnd, out pid);
            if (pid != 0 && pid == ownProcessId)
            {
                return false;
            }

            string exePath = null;
            string wtsName = null;
            bool needProcessName =
                (settings.ExcludedProcesses != null && settings.ExcludedProcesses.Count > 0) ||
                settings.AutoDetectGames ||
                (settings.PauseInFullscreen && settings.AllowFullscreenBrowsers);

            if (pid != 0 && needProcessName)
            {
                exePath = TryGetProcessExecutableName(pid);
                if (exePath == null)
                {
                    // Fallback for kernel anti-cheat protected processes where OpenProcess returns ERROR_ACCESS_DENIED.
                    wtsName = NativeMethods.TryGetProcessNameViaWts(pid);
                }
            }

            string candidateName = exePath ?? wtsName;

            if (candidateName != null && settings.ExcludedProcesses != null && settings.ExcludedProcesses.Count > 0)
            {
                if (IsProcessExcluded(candidateName, settings.ExcludedProcesses))
                {
                    return true;
                }
            }

            if (settings.AutoDetectGames && candidateName != null)
            {
                if (!IsProcessExcluded(candidateName, settings.AutoExcludedWhitelist))
                {
                    if (exePath != null)
                    {
                        List<string> steamRoots = GameDetector.GetSteamLibraryRootsCached();
                        if (GameDetector.IsGameExecutablePath(exePath, steamRoots))
                        {
                            autoDetectedGameExe = AppSettings.NormalizeProcessName(exePath);
                            return true;
                        }
                    }
                    else if (GameDetector.IsKnownProtectedGameExecutable(wtsName))
                    {
                        autoDetectedGameExe = AppSettings.NormalizeProcessName(wtsName);
                        return true;
                    }
                }
            }

            if (settings.PauseInFullscreen)
            {
                int notificationState = QueryUserNotificationStateSafe();
                bool allowedBrowser = settings.AllowFullscreenBrowsers && IsKnownBrowserProcess(candidateName);
                bool isFullscreenWin = false;
                if (!allowedBrowser && !IsNotificationStateFullscreenValue(notificationState, ignoreBusyNotificationState))
                {
                    isFullscreenWin = IsForegroundWindowFullscreen(hwnd);
                }

                if (ShouldSuppressForFullscreen(
                    settings.PauseInFullscreen,
                    settings.AllowFullscreenBrowsers,
                    candidateName,
                    notificationState,
                    ignoreBusyNotificationState,
                    isFullscreenWin))
                {
                    return true;
                }
            }

            return false;
        }

        private static int QueryUserNotificationStateSafe()
        {
            try
            {
                int state = 5;
                int hr = NativeMethods.SHQueryUserNotificationState(out state);
                if (hr == 0)
                {
                    return state;
                }
            }
            catch
            {
                // Ignore shell query failures
            }

            return 5;
        }

        private static bool IsForegroundWindowFullscreen(IntPtr hwnd)
        {
            StringBuilder className = new StringBuilder(128);
            int classLen = NativeMethods.GetClassName(hwnd, className, className.Capacity);
            if (classLen > 0 && ShellWindowClasses.Contains(className.ToString()))
            {
                return false;
            }

            NativeMethods.RECT winRect;
            int dwmHr = -1;
            try
            {
                dwmHr = NativeMethods.DwmGetWindowAttribute(
                    hwnd,
                    NativeMethods.DWMWA_EXTENDED_FRAME_BOUNDS,
                    out winRect,
                    Marshal.SizeOf(typeof(NativeMethods.RECT)));
            }
            catch
            {
                winRect = new NativeMethods.RECT();
            }

            if (dwmHr != 0)
            {
                if (!NativeMethods.GetWindowRect(hwnd, out winRect))
                {
                    return false;
                }
            }

            IntPtr monitor = NativeMethods.MonitorFromWindow(hwnd, NativeMethods.MONITOR_DEFAULTTONEAREST);
            if (monitor == IntPtr.Zero)
            {
                return false;
            }

            NativeMethods.MONITORINFO monitorInfo = new NativeMethods.MONITORINFO();
            monitorInfo.cbSize = Marshal.SizeOf(typeof(NativeMethods.MONITORINFO));
            if (!NativeMethods.GetMonitorInfo(monitor, ref monitorInfo))
            {
                return false;
            }

            long style = NativeMethods.GetWindowLongPtrCompat(hwnd, NativeMethods.GWL_STYLE);
            bool hasCaption = (style & NativeMethods.WS_CAPTION) == NativeMethods.WS_CAPTION;

            return IsFullscreenRect(
                winRect.Left, winRect.Top, winRect.Right, winRect.Bottom,
                monitorInfo.rcMonitor.Left, monitorInfo.rcMonitor.Top, monitorInfo.rcMonitor.Right, monitorInfo.rcMonitor.Bottom,
                monitorInfo.rcWork.Left, monitorInfo.rcWork.Top, monitorInfo.rcWork.Right, monitorInfo.rcWork.Bottom,
                hasCaption);
        }

        private static string TryGetProcessExecutableName(uint processId)
        {
            IntPtr hProcess = IntPtr.Zero;
            try
            {
                hProcess = NativeMethods.OpenProcess(NativeMethods.PROCESS_QUERY_LIMITED_INFORMATION, false, processId);
                if (hProcess == IntPtr.Zero)
                {
                    return null;
                }

                StringBuilder buffer = new StringBuilder(1024);
                int size = buffer.Capacity;
                if (NativeMethods.QueryFullProcessImageName(hProcess, 0, buffer, ref size) && size > 0)
                {
                    return buffer.ToString(0, size);
                }

                return null;
            }
            catch
            {
                return null;
            }
            finally
            {
                if (hProcess != IntPtr.Zero)
                {
                    NativeMethods.CloseHandle(hProcess);
                }
            }
        }
    }
}
