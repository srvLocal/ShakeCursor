using System;
using System.Drawing;
using System.IO;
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

        private readonly string _settingsPath;
        private readonly string _exePath;
        private readonly uint _ownProcessId;

        private ThemePalette _theme;
        private readonly AppSettings _settings;
        private readonly ShakeDetector _detector;
        private readonly AnimationStateMachine _animation;
        private readonly SystemCursorHider _cursorHider;
        private readonly OverlayWindow _overlay;
        private readonly InputMonitorWindow _inputMonitor;
        private readonly Control _uiInvoker;

        private readonly Icon _activeIcon;
        private readonly Icon _pausedIcon;
        private readonly NotifyIcon _notifyIcon;
        private readonly ContextMenuStrip _trayMenu;
        private readonly ToolStripMenuItem _menuTogglePause;

        private SettingsForm _settingsForm;
        private CapturedCursor _activeCapturedCursor;
        private int _activeBaseCursorPx = 32;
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
            // Force handle creation on the UI thread for safe BeginInvoke marshalling
            IntPtr dummy = _uiInvoker.Handle;
            if (dummy == IntPtr.Zero)
            {
                AppLogger.LogInfo("UI invoker handle could not be pre-created.");
            }

            _settings = AppSettings.Load(_settingsPath);

            if (_settings.AutoStart != AppSettings.IsAutoStartEnabled())
            {
                _settings.AutoStart = AppSettings.IsAutoStartEnabled();
            }

            _detector = new ShakeDetector();
            _animation = new AnimationStateMachine();
            _cursorHider = new SystemCursorHider();
            _overlay = new OverlayWindow();
            _inputMonitor = new InputMonitorWindow();

            _inputMonitor.MouseSampled += OnMouseSampled;
            _inputMonitor.ShowSettingsRequested += ShowSettingsWindow;
            _inputMonitor.SessionEnding += OnSessionEnding;

            _activeIcon = CursorRenderer.CreateTrayIcon(false);
            _pausedIcon = CursorRenderer.CreateTrayIcon(true);

            _trayMenu = new ContextMenuStrip();
            _trayMenu.Renderer = new ThemedMenuRenderer(_theme);
            _trayMenu.ShowImageMargin = false;
            _trayMenu.Font = new Font("Segoe UI", 9.0F, FontStyle.Regular);

            ToolStripMenuItem menuSettings = new ToolStripMenuItem("Настройки…");
            menuSettings.Font = new Font(menuSettings.Font, FontStyle.Bold);
            menuSettings.Padding = new Padding(8, 3, 14, 3);
            menuSettings.Click += delegate { ShowSettingsWindow(); };

            _menuTogglePause = new ToolStripMenuItem();
            _menuTogglePause.Padding = new Padding(8, 3, 14, 3);
            _menuTogglePause.Click += delegate { TogglePaused(); };

            ToolStripMenuItem menuExit = new ToolStripMenuItem("Выход");
            menuExit.Padding = new Padding(8, 3, 14, 3);
            menuExit.Click += delegate { ExitApplication(); };

            _trayMenu.Items.Add(menuSettings);
            _trayMenu.Items.Add(_menuTogglePause);
            _trayMenu.Items.Add(new ToolStripSeparator());
            _trayMenu.Items.Add(menuExit);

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
                if (systemIsDark != _theme.IsDark)
                {
                    _theme = ThemePalette.CreateCurrent();
                    _trayMenu.Renderer = new ThemedMenuRenderer(_theme);

                    if (_settingsForm != null && !_settingsForm.IsDisposed)
                    {
                        bool wasVisible = _settingsForm.Visible;
                        Point oldLocation = _settingsForm.Location;
                        _settingsForm.SettingsChanged -= OnSettingsChanged;
                        _settingsForm.PreviewRequested -= OnPreviewRequested;
                        _settingsForm.TogglePauseRequested -= TogglePaused;
                        _settingsForm.Dispose();
                        _settingsForm = null;

                        if (wasVisible)
                        {
                            CreateSettingsForm();
                            _settingsForm.StartPosition = FormStartPosition.Manual;
                            _settingsForm.Location = oldLocation;
                            _settingsForm.Show();
                        }
                    }
                }
            });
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

        private void OnMouseSampled(int cursorX, int cursorY, long nowMs)
        {
            if (_disposed)
            {
                return;
            }

            // Self-healing safety net: never allow the system cursor to remain hidden when idle.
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
                if (shake.Triggered)
                {
                    _animation.Trigger(nowMs, _settings.MaxScale);
                }
                else if (shake.Sustained)
                {
                    _animation.Sustain(nowMs);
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

            StartOverlayAnimation(cursorX, cursorY, dpiScale, nowMs, false);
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
            }
        }

        private void StartOverlayAnimation(int cursorX, int cursorY, double dpiScale, long nowMs, bool isPreview)
        {
            _previewGraceUntilMs = isPreview ? (nowMs + PreviewClickGraceMs) : 0;
            _lastGuardCheckMs = nowMs;

            // IMPORTANT: Capture the live cursor image BEFORE calling MagShowSystemCursor(false)!
            DisposeActiveCapturedCursor();
            _activeBaseCursorPx = CustomCursorCapture.GetCursorBaseSize();
            UserCursorMode detectedMode = CustomCursorCapture.DetectUserCursorMode();
            if (detectedMode != UserCursorMode.StandardWhite)
            {
                _activeCapturedCursor = isPreview
                    ? CustomCursorCapture.CapturePreviewCursor(detectedMode)
                    : CustomCursorCapture.CaptureActiveCursor(detectedMode);
            }

            _animation.Trigger(nowMs, _settings.MaxScale);

            double initialScale = _animation.Update(nowMs);
            if (initialScale <= 1.001)
            {
                initialScale = 1.05;
            }

            // Flicker-free ordering: render & show overlay BEFORE hiding system cursor.
            _overlay.RenderFrame(cursorX, cursorY, initialScale, _settings.MaxScale, dpiScale, _activeCapturedCursor, _activeBaseCursorPx);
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
            bool inPreviewGrace = nowMs < _previewGraceUntilMs;

            if (!inPreviewGrace && NativeMethods.IsAnyMouseButtonPressed())
            {
                _animation.DismissFast(nowMs);
            }

            if (!inPreviewGrace && (nowMs - _lastGuardCheckMs) >= ActiveGuardCheckIntervalMs)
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
                double dpiScale = NativeMethods.GetDpiScaleAtPoint(pt.X, pt.Y);
                _overlay.RenderFrame(pt.X, pt.Y, scale, _settings.MaxScale, dpiScale, _activeCapturedCursor, _activeBaseCursorPx);
            }
        }

        private void StopAnimationImmediately()
        {
            StopAnimationLoop();
            _animation.CancelImmediately();

            // Flicker-free ordering: restore real system cursor BEFORE hiding overlay.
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
            AppSettings.Save(_settings, _settingsPath);
            UpdateTrayStatus();

            if (_settingsForm != null && !_settingsForm.IsDisposed)
            {
                _settingsForm.RefreshFromExternalChange();
            }
        }

        private void UpdateTrayStatus()
        {
            if (_settings.Enabled)
            {
                _notifyIcon.Icon = _activeIcon;
                _notifyIcon.Text = "ShakeCursor — Активен";
                _menuTogglePause.Text = "Пауза";
            }
            else
            {
                _notifyIcon.Icon = _pausedIcon;
                _notifyIcon.Text = "ShakeCursor — На паузе";
                _menuTogglePause.Text = "Возобновить";
            }
        }

        private void CreateSettingsForm()
        {
            _settingsForm = new SettingsForm(_settings, _activeIcon, _ownProcessId, _theme);
            _settingsForm.SettingsChanged += OnSettingsChanged;
            _settingsForm.PreviewRequested += OnPreviewRequested;
            _settingsForm.TogglePauseRequested += TogglePaused;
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
            StartOverlayAnimation(pt.X, pt.Y, dpiScale, _inputMonitor.NowMs, true);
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

            if (_settingsForm != null)
            {
                if (!_settingsForm.IsDisposed)
                {
                    _settingsForm.Dispose();
                }
                _settingsForm = null;
            }

            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
            _trayMenu.Dispose();
            _activeIcon.Dispose();
            _pausedIcon.Dispose();

            _inputMonitor.Dispose();
            _overlay.Dispose();
            _cursorHider.Dispose();
            _uiInvoker.Dispose();
        }
    }
}
