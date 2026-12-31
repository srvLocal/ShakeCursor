using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace ShakeCursor
{
    public sealed class TrayAppContext : ApplicationContext
    {
        private const long ActiveGuardCheckIntervalMs = 200;
        private const long PreviewClickGraceMs = 300;
        private const double DpiSmoothTimeConstantMs = 45.0;

        private readonly string _settingsPath;
        private readonly string _exePath;
        private readonly uint _ownProcessId;

        private ThemePalette _theme;
        private readonly AppSettings _settings;
        private readonly ShakeDetector _detector;
        private readonly DoubleTapDetector _doubleTapDetector;
        private readonly AnimationStateMachine _animation;
        private readonly SystemCursorHider _cursorHider;
        private readonly OverlayWindow _overlay;
        private readonly InputMonitorWindow _inputMonitor;
        private readonly Control _uiInvoker;

        private readonly Icon _activeIcon;
        private readonly Icon _pausedIcon;
        private readonly NotifyIcon _notifyIcon;
        private readonly ContextMenuStrip _trayMenu;
        private readonly ToolStripMenuItem _menuSettings;
        private readonly ToolStripMenuItem _menuTogglePause;
        private readonly ToolStripMenuItem _menuExit;

        private SettingsForm _settingsForm;
        private CapturedCursor _activeCapturedCursor;
        private int _activeBaseCursorPx = 32;
        private long _animStartMs;
        private double _smoothedDpiScale = 1.0;
        private long _lastFrameMs;
        private bool _timerPeriodActive;
        private long _lastGuardCheckMs;
        private long _previewGraceUntilMs;

        private volatile bool _vsyncRunning;
        private int _framePending;
        private Thread _vsyncThread;
        private bool _disposed;

        public SystemCursorHider CursorHider
        {
            get { return _cursorHider; }
        }

        public TrayAppContext()
        {
            _settingsPath = AppSettings.GetDefaultSettingsPath();
            _exePath = Assembly.GetExecutingAssembly().Location;
            _ownProcessId = NativeMethods.GetCurrentProcessId();
            _theme = ThemePalette.CreateCurrent();

            _uiInvoker = new Control();
            IntPtr dummy = _uiInvoker.Handle;
            if (dummy == IntPtr.Zero)
            {
                AppLogger.LogInfo("UI invoker handle could not be pre-created.");
            }

            _settings = AppSettings.Load(_settingsPath);
            Localizer.SetLanguage(_settings.Language);

            if (_settings.AutoStart != AppSettings.IsAutoStartEnabled())
            {
                _settings.AutoStart = AppSettings.IsAutoStartEnabled();
            }

            _detector = new ShakeDetector();
            _doubleTapDetector = new DoubleTapDetector();
            _animation = new AnimationStateMachine();
            _animation.SetHoldDuration(AppSettings.GetHoldDurationMs(_settings.HoldDurationPreset));
            _cursorHider = new SystemCursorHider();
            _overlay = new OverlayWindow();
            _inputMonitor = new InputMonitorWindow();

            _inputMonitor.MouseSampled += OnMouseSampled;
            _inputMonitor.KeyEventReceived += OnKeyEventReceived;
            _inputMonitor.MonitorTeleportRequested += OnMonitorTeleportRequested;
            _inputMonitor.ShowSettingsRequested += ShowSettingsWindow;
            _inputMonitor.SessionEnding += OnSessionEnding;

            _inputMonitor.SetKeyboardMonitoring(_settings.DoubleCtrlLocate);
            _inputMonitor.SetTeleportHotkeys(_settings.MonitorTeleportHotkey);

            _activeIcon = CursorRenderer.CreateTrayIcon(false);
            _pausedIcon = CursorRenderer.CreateTrayIcon(true);

            _trayMenu = new ContextMenuStrip();
            _trayMenu.Renderer = new ThemedMenuRenderer(_theme);
            _trayMenu.ShowImageMargin = false;
            _trayMenu.Font = new Font("Segoe UI", 9.0F, FontStyle.Regular);

            _menuSettings = new ToolStripMenuItem();
            _menuSettings.Font = new Font(_menuSettings.Font, FontStyle.Bold);
            _menuSettings.Padding = new Padding(8, 3, 14, 3);
            _menuSettings.Click += delegate { ShowSettingsWindow(); };

            _menuTogglePause = new ToolStripMenuItem();
            _menuTogglePause.Padding = new Padding(8, 3, 14, 3);
            _menuTogglePause.Click += delegate { TogglePaused(); };

            _menuExit = new ToolStripMenuItem();
            _menuExit.Padding = new Padding(8, 3, 14, 3);
            _menuExit.Click += delegate { ExitApplication(); };

            _trayMenu.Items.Add(_menuSettings);
            _trayMenu.Items.Add(_menuTogglePause);
            _trayMenu.Items.Add(new ToolStripSeparator());
            _trayMenu.Items.Add(_menuExit);

            _notifyIcon = new NotifyIcon();
            _notifyIcon.ContextMenuStrip = _trayMenu;
            _notifyIcon.DoubleClick += delegate { ShowSettingsWindow(); };
            _notifyIcon.MouseClick += OnTrayMouseClick;
            _notifyIcon.Visible = true;

            SystemEvents.PowerModeChanged += OnPowerModeChanged;
            SystemEvents.SessionSwitch += OnSessionSwitch;
            SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
            SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;

            UpdateTrayStatus();
        }

        private void OnTrayMouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Middle)
            {
                TogglePaused();
            }
        }

        private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
        {
            MarshalToUi(delegate
            {
                StopAnimationImmediately();
                _cursorHider.ForceRestore();
            });
        }

        private void OnSessionSwitch(object sender, SessionSwitchEventArgs e)
        {
            MarshalToUi(delegate
            {
                StopAnimationImmediately();
                _cursorHider.ForceRestore();
            });
        }

        private void OnDisplaySettingsChanged(object sender, EventArgs e)
        {
            MarshalToUi(delegate
            {
                StopAnimationImmediately();
                _overlay.ResetCache();
                _cursorHider.ForceRestore();
            });
        }

        private void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
        {
            MarshalToUi(delegate
            {
                if (_disposed)
                {
                    return;
                }

                bool systemIsDark = ThemePalette.IsSystemDarkTheme();
                Color? sysAccent = ThemePalette.TryReadSystemAccentColor();
                bool accentChanged = sysAccent.HasValue && sysAccent.Value.ToArgb() != _theme.RawSystemAccent.ToArgb();

                if (systemIsDark != _theme.IsDark || accentChanged)
                {
                    _theme = ThemePalette.CreateCurrent();
                    _trayMenu.Renderer = new ThemedMenuRenderer(_theme);
                    RecreateSettingsFormIfOpen();
                }
            });
        }

        private void RecreateSettingsFormIfOpen()
        {
            if (_settingsForm == null || _settingsForm.IsDisposed)
            {
                return;
            }

            bool wasVisible = _settingsForm.Visible;
            Point oldLocation = _settingsForm.Location;
            DetachAndDisposeSettingsForm();

            if (wasVisible)
            {
                CreateSettingsForm();
                _settingsForm.StartPosition = FormStartPosition.Manual;
                _settingsForm.Location = oldLocation;
                _settingsForm.Show();
            }
        }

        private void DetachAndDisposeSettingsForm()
        {
            if (_settingsForm == null)
            {
                return;
            }

            _settingsForm.SettingsChanged -= OnSettingsChanged;
            _settingsForm.PreviewRequested -= OnPreviewRequested;
            _settingsForm.TogglePauseRequested -= TogglePaused;
            _settingsForm.LanguageSwitchRequested -= OnLanguageSwitchRequested;

            if (!_settingsForm.IsDisposed)
            {
                _settingsForm.Dispose();
            }
            _settingsForm = null;
        }

        private void MarshalToUi(Action action)
        {
            if (_disposed || action == null)
            {
                return;
            }

            try
            {
                if (_uiInvoker.IsHandleCreated && _uiInvoker.InvokeRequired)
                {
                    _uiInvoker.BeginInvoke(action);
                }
                else
                {
                    action();
                }
            }
            catch
            {
                // Ignore dispatch errors during shutdown
            }
        }

        private void OnKeyEventReceived(int vkey, bool isKeyUp, long nowMs)
        {
            if (_disposed || !_settings.Enabled || !_settings.DoubleCtrlLocate)
            {
                return;
            }

            if (!_doubleTapDetector.FeedKey(vkey, isKeyUp, nowMs))
            {
                return;
            }

            string autoDetectedGame;
            if (GameGuard.ShouldSuppress(_settings, _ownProcessId, true, out autoDetectedGame))
            {
                if (autoDetectedGame != null)
                {
                    RecordAutoExcludedGame(autoDetectedGame);
                }
                return;
            }

            NativeMethods.POINT pt;
            if (NativeMethods.GetCursorPos(out pt))
            {
                double dpiScale = NativeMethods.GetDpiScaleAtPoint(pt.X, pt.Y);
                StartOverlayAnimation(pt.X, pt.Y, dpiScale, nowMs, _settings.MaxScale, 180);
            }
        }

        private void OnMonitorTeleportRequested(int direction)
        {
            if (_disposed || !_settings.Enabled || !_settings.MonitorTeleportHotkey)
            {
                return;
            }

            string autoDetectedGame;
            if (GameGuard.ShouldSuppress(_settings, _ownProcessId, true, out autoDetectedGame))
            {
                if (autoDetectedGame != null)
                {
                    RecordAutoExcludedGame(autoDetectedGame);
                }
                return;
            }

            NativeMethods.POINT pt;
            if (!NativeMethods.GetCursorPos(out pt))
            {
                return;
            }

            List<MonitorBounds> monitors = MonitorNavigator.GetAllMonitors();
            int targetX;
            int targetY;
            if (!MonitorNavigator.TryGetAdjacentMonitorCenter(monitors, pt.X, pt.Y, direction, out targetX, out targetY))
            {
                return;
            }

            NativeMethods.SetCursorPos(targetX, targetY);
            _detector.Reset();

            long nowMs = _inputMonitor.NowMs;
            double dpiScale = NativeMethods.GetDpiScaleAtPoint(targetX, targetY);
            StartOverlayAnimation(targetX, targetY, dpiScale, nowMs, _settings.MaxScale, 200);
        }

        private void OnMouseSampled(int cursorX, int cursorY, long nowMs)
        {
            if (_disposed)
            {
                return;
            }

            if (!_animation.IsActive && _cursorHider.IsHidden)
            {
                _cursorHider.ForceRestore();
                AppLogger.LogInfo("Self-healed unexpectedly hidden cursor while idle.");
            }

            if (!_settings.Enabled)
            {
                if (_animation.IsActive)
                {
                    StopAnimationImmediately();
                }
                _detector.Reset();
                return;
            }

            if (NativeMethods.IsAnyMouseButtonPressed())
            {
                if (_animation.IsActive && nowMs >= _previewGraceUntilMs)
                {
                    _animation.DismissFast(nowMs);
                }
                _detector.Reset();
                return;
            }

            double dpiScale = NativeMethods.GetDpiScaleAtPoint(cursorX, cursorY);
            ShakeResult shake = _detector.Feed(
                cursorX,
                cursorY,
                dpiScale,
                nowMs,
                _settings.Sensitivity,
                _animation.IsActive);

            if (_animation.IsActive)
            {
                if (shake.Triggered || shake.Sustained)
                {
                    double desired = 1.0 + (_settings.MaxScale - 1.0) * shake.Intensity;
                    _animation.BoostTarget(nowMs, desired);
                }
                return;
            }

            if (!shake.Triggered)
            {
                return;
            }

            string autoDetectedGame;
            if (GameGuard.ShouldSuppress(_settings, _ownProcessId, true, out autoDetectedGame))
            {
                if (autoDetectedGame != null)
                {
                    RecordAutoExcludedGame(autoDetectedGame);
                }
                _detector.Reset();
                return;
            }

            double targetScale = 1.0 + (_settings.MaxScale - 1.0) * shake.Intensity;
            StartOverlayAnimation(cursorX, cursorY, dpiScale, nowMs, targetScale, 0);
        }

        private void RecordAutoExcludedGame(string exeName)
        {
            if (_settings.AddAutoExclusion(exeName))
            {
                AppSettings.Save(_settings, _settingsPath);
                if (_settingsForm != null && !_settingsForm.IsDisposed)
                {
                    _settingsForm.RefreshFromExternalChange();
                }

                try
                {
                    _notifyIcon.ShowBalloonTip(
                        3000,
                        "ShakeCursor",
                        Localizer.F("toast.auto_game_added", exeName),
                        ToolTipIcon.Info);
                }
                catch
                {
                    // Ignore notification errors
                }
            }
        }

        private void StartOverlayAnimation(int cursorX, int cursorY, double dpiScale, long nowMs, double targetScale, long clickGraceMs)
        {
            _previewGraceUntilMs = clickGraceMs > 0 ? (nowMs + clickGraceMs) : 0;
            _lastGuardCheckMs = nowMs;
            _lastFrameMs = nowMs;
            _animStartMs = nowMs;
            _smoothedDpiScale = dpiScale > 0.0 ? dpiScale : 1.0;

            DisposeActiveCapturedCursor();
            _activeBaseCursorPx = CustomCursorCapture.GetCursorBaseSize();
            UserCursorMode detectedMode = CustomCursorCapture.DetectUserCursorMode();
            if (detectedMode != UserCursorMode.StandardWhite)
            {
                _activeCapturedCursor = clickGraceMs >= PreviewClickGraceMs
                    ? CustomCursorCapture.CapturePreviewCursor(detectedMode)
                    : CustomCursorCapture.CaptureActiveCursor(detectedMode);
            }

            _animation.Trigger(nowMs, targetScale);

            double initialScale = _animation.Update(nowMs);
            if (initialScale <= 1.001)
            {
                initialScale = 1.05;
            }

            _overlay.RenderFrame(
                cursorX,
                cursorY,
                initialScale,
                _settings.MaxScale,
                _smoothedDpiScale,
                _activeCapturedCursor,
                _activeBaseCursorPx,
                0,
                _settings.ShowLocateRing,
                _animation.PulseProgress,
                _theme.Accent);
            _overlay.ShowNoActivate();
            _cursorHider.Hide();

            StartAnimationLoop();
        }

        private void StartAnimationLoop()
        {
            if (!_timerPeriodActive)
            {
                NativeMethods.timeBeginPeriod(1);
                _timerPeriodActive = true;
            }

            if (_vsyncRunning)
            {
                return;
            }

            _vsyncRunning = true;
            Interlocked.Exchange(ref _framePending, 0);

            _vsyncThread = new Thread(VSyncLoop);
            _vsyncThread.IsBackground = true;
            _vsyncThread.Priority = ThreadPriority.AboveNormal;
            _vsyncThread.Name = "ShakeCursor_VSync";
            _vsyncThread.Start();
        }

        private void StopAnimationLoop()
        {
            _vsyncRunning = false;
            Interlocked.Exchange(ref _framePending, 0);

            if (_timerPeriodActive)
            {
                NativeMethods.timeEndPeriod(1);
                _timerPeriodActive = false;
            }
        }

        private void VSyncLoop()
        {
            while (_vsyncRunning && !_disposed)
            {
                int hr;
                try
                {
                    hr = NativeMethods.DwmFlush();
                }
                catch
                {
                    hr = -1;
                }

                if (hr != 0)
                {
                    Thread.Sleep(7);
                }

                if (!_vsyncRunning || _disposed)
                {
                    break;
                }

                if (Interlocked.CompareExchange(ref _framePending, 1, 0) == 0)
                {
                    try
                    {
                        if (_uiInvoker.IsHandleCreated)
                        {
                            _uiInvoker.BeginInvoke(new Action(OnVSyncFrame));
                        }
                        else
                        {
                            Interlocked.Exchange(ref _framePending, 0);
                        }
                    }
                    catch
                    {
                        Interlocked.Exchange(ref _framePending, 0);
                        break;
                    }
                }
            }
        }

        private void OnVSyncFrame()
        {
            Interlocked.Exchange(ref _framePending, 0);

            if (_disposed || !_animation.IsActive)
            {
                StopAnimationImmediately();
                return;
            }

            long nowMs = _inputMonitor.NowMs;
            bool inGrace = nowMs < _previewGraceUntilMs;

            if (!inGrace && NativeMethods.IsAnyMouseButtonPressed())
            {
                _animation.DismissFast(nowMs);
            }

            if (!inGrace && (nowMs - _lastGuardCheckMs) >= ActiveGuardCheckIntervalMs)
            {
                _lastGuardCheckMs = nowMs;
                bool checkHidden = !_cursorHider.IsHidden;
                string autoDetectedGame = null;
                if (!_settings.Enabled || GameGuard.ShouldSuppress(_settings, _ownProcessId, checkHidden, out autoDetectedGame))
                {
                    if (autoDetectedGame != null)
                    {
                        RecordAutoExcludedGame(autoDetectedGame);
                    }
                    StopAnimationImmediately();
                    return;
                }
            }

            double scale = _animation.Update(nowMs);
            if (!_animation.IsActive)
            {
                StopAnimationImmediately();
                return;
            }

            NativeMethods.POINT pt;
            if (NativeMethods.GetCursorPos(out pt))
            {
                double rawDpiScale = NativeMethods.GetDpiScaleAtPoint(pt.X, pt.Y);
                double dtMs = Math.Max(1.0, Math.Min(50.0, nowMs - _lastFrameMs));
                _lastFrameMs = nowMs;

                double alpha = 1.0 - Math.Exp(-dtMs / DpiSmoothTimeConstantMs);
                _smoothedDpiScale = _smoothedDpiScale + (rawDpiScale - _smoothedDpiScale) * alpha;
                if (Math.Abs(rawDpiScale - _smoothedDpiScale) < 0.005)
                {
                    _smoothedDpiScale = rawDpiScale;
                }

                _overlay.RenderFrame(
                    pt.X,
                    pt.Y,
                    scale,
                    _settings.MaxScale,
                    _smoothedDpiScale,
                    _activeCapturedCursor,
                    _activeBaseCursorPx,
                    nowMs - _animStartMs,
                    _settings.ShowLocateRing,
                    _animation.PulseProgress,
                    _theme.Accent);
            }
        }

        private void StopAnimationImmediately()
        {
            StopAnimationLoop();
            _animation.CancelImmediately();

            _cursorHider.Show();
            _overlay.HideOverlay();
            DisposeActiveCapturedCursor();
            _detector.Reset();
        }

        private void DisposeActiveCapturedCursor()
        {
            if (_activeCapturedCursor != null)
            {
                _activeCapturedCursor.Dispose();
                _activeCapturedCursor = null;
            }
        }

        private void TogglePaused()
        {
            _settings.Enabled = !_settings.Enabled;
            if (!_settings.Enabled && _animation.IsActive)
            {
                StopAnimationImmediately();
            }
            _detector.Reset();
            _doubleTapDetector.Reset();
            AppSettings.Save(_settings, _settingsPath);
            UpdateTrayStatus();

            if (_settingsForm != null && !_settingsForm.IsDisposed)
            {
                _settingsForm.RefreshFromExternalChange();
            }
        }

        private void OnLanguageSwitchRequested(string newLanguageSetting)
        {
            _settings.Language = Localizer.NormalizeLanguageSetting(newLanguageSetting);
            Localizer.SetLanguage(_settings.Language);
            AppSettings.Save(_settings, _settingsPath);
            UpdateTrayStatus();
            RecreateSettingsFormIfOpen();
        }

        private void UpdateTrayStatus()
        {
            _menuSettings.Text = Localizer.T("tray.settings");
            _menuExit.Text = Localizer.T("tray.exit");

            if (_settings.Enabled)
            {
                _notifyIcon.Icon = _activeIcon;
                _notifyIcon.Text = Localizer.T("tray.active_tooltip");
                _menuTogglePause.Text = Localizer.T("tray.pause");
            }
            else
            {
                _notifyIcon.Icon = _pausedIcon;
                _notifyIcon.Text = Localizer.T("tray.paused_tooltip");
                _menuTogglePause.Text = Localizer.T("tray.resume");
            }
        }

        private void CreateSettingsForm()
        {
            _settingsForm = new SettingsForm(_settings, _activeIcon, _ownProcessId, _theme);
            _settingsForm.SettingsChanged += OnSettingsChanged;
            _settingsForm.PreviewRequested += OnPreviewRequested;
            _settingsForm.TogglePauseRequested += TogglePaused;
            _settingsForm.LanguageSwitchRequested += OnLanguageSwitchRequested;
        }

        private void ShowSettingsWindow()
        {
            if (_disposed)
            {
                return;
            }

            if (_settingsForm == null || _settingsForm.IsDisposed)
            {
                CreateSettingsForm();
            }
            else
            {
                _settingsForm.RefreshFromExternalChange();
            }

            if (!_settingsForm.Visible)
            {
                _settingsForm.Show();
            }

            if (_settingsForm.WindowState == FormWindowState.Minimized)
            {
                _settingsForm.WindowState = FormWindowState.Normal;
            }

            _settingsForm.BringToFront();
            _settingsForm.Activate();
        }

        private void OnSettingsChanged(AppSettings updated)
        {
            AppSettings.Save(updated, _settingsPath);
            AppSettings.ApplyAutoStart(updated.AutoStart, _exePath);
            _inputMonitor.SetKeyboardMonitoring(updated.DoubleCtrlLocate);
            _inputMonitor.SetTeleportHotkeys(updated.MonitorTeleportHotkey);
            _animation.SetHoldDuration(AppSettings.GetHoldDurationMs(updated.HoldDurationPreset));
            UpdateTrayStatus();
        }

        private void OnPreviewRequested()
        {
            NativeMethods.POINT pt;
            if (!NativeMethods.GetCursorPos(out pt))
            {
                return;
            }

            double dpiScale = NativeMethods.GetDpiScaleAtPoint(pt.X, pt.Y);
            StartOverlayAnimation(pt.X, pt.Y, dpiScale, _inputMonitor.NowMs, _settings.MaxScale, PreviewClickGraceMs);
        }

        private void OnSessionEnding()
        {
            StopAnimationImmediately();
            _cursorHider.ForceRestore();
        }

        private void ExitApplication()
        {
            StopAnimationImmediately();
            _cursorHider.ForceRestore();
            ExitThread();
        }

        protected override void ExitThreadCore()
        {
            CleanupResources();
            base.ExitThreadCore();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                CleanupResources();
            }
            base.Dispose(disposing);
        }

        private void CleanupResources()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            StopAnimationLoop();

            SystemEvents.PowerModeChanged -= OnPowerModeChanged;
            SystemEvents.SessionSwitch -= OnSessionSwitch;
            SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
            SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;

            try
            {
                _cursorHider.ForceRestore();
            }
            catch
            {
                // Ignore shutdown restore errors
            }

            DisposeActiveCapturedCursor();
            DetachAndDisposeSettingsForm();

            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
            _trayMenu.Dispose();
            _activeIcon.Dispose();
            _pausedIcon.Dispose();

            _inputMonitor.Dispose();
            _overlay.Dispose();
            _cursorHider.Dispose();
            CustomCursorCapture.ClearCache();
            _uiInvoker.Dispose();
        }
    }
}
