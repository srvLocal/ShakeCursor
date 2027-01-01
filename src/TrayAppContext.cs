using System;
using System.Collections.Generic;
using System.Diagnostics;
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
        private readonly SpotlightWindow _spotlight;
        private readonly OverlayWindow _overlay;
        private readonly ClickRippleWindow _clickRipple;
        private readonly InputMonitorWindow _inputMonitor;
        private readonly Control _uiInvoker;

        private readonly Icon _activeIcon;
        private readonly Icon _pausedIcon;
        private readonly NotifyIcon _notifyIcon;
        private readonly ContextMenuStrip _trayMenu;
        private ThemedMenuRenderer _menuRenderer;
        private readonly TrayMenuHeaderControl _menuHeaderControl;
        private readonly ToolStripControlHost _menuHeaderHost;
        private readonly ToolStripMenuItem _menuUpdateAvailable;
        private readonly ToolStripMenuItem _menuSettings;
        private readonly ToolStripMenuItem _menuPreview;
        private readonly ToolStripMenuItem _menuTogglePause;
        private readonly ToolStripMenuItem _menuPauseTimed;
        private readonly ToolStripMenuItem _menuPause15m;
        private readonly ToolStripMenuItem _menuPause30m;
        private readonly ToolStripMenuItem _menuPause1h;
        private readonly ToolStripMenuItem _menuClickHighlight;
        private readonly ToolStripMenuItem _menuAutoStart;
        private readonly ToolStripMenuItem _menuCheckUpdates;
        private readonly ToolStripMenuItem _menuExit;

        private readonly System.Windows.Forms.Timer _pauseResumeTimer;
        private readonly System.Windows.Forms.Timer _startupUpdateTimer;
        private readonly System.Windows.Forms.Timer _wakeLocateTimer;
        private DateTime? _timedPauseUntilUtc;
        private string _availableUpdateVersion;
        private string _availableUpdateUrl;
        private bool _checkingUpdates;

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

            _uiInvoker = new Control();
            IntPtr dummy = _uiInvoker.Handle;
            if (dummy == IntPtr.Zero)
            {
                AppLogger.LogInfo("UI invoker handle could not be pre-created.");
            }

            _settings = AppSettings.Load(_settingsPath);
            Localizer.SetLanguage(_settings.Language);
            _theme = ThemePalette.Create(_settings.ThemeMode);

            if (_settings.AutoStart != AppSettings.IsAutoStartEnabled())
            {
                _settings.AutoStart = AppSettings.IsAutoStartEnabled();
            }

            _detector = new ShakeDetector();
            _doubleTapDetector = new DoubleTapDetector();
            _animation = new AnimationStateMachine();
            _animation.SetHoldDuration(_settings.GetEffectiveHoldDurationMs());
            _cursorHider = new SystemCursorHider();
            _spotlight = new SpotlightWindow();
            _overlay = new OverlayWindow();
            _clickRipple = new ClickRippleWindow();
            _inputMonitor = new InputMonitorWindow();

            _inputMonitor.MouseSampled += OnMouseSampled;
            _inputMonitor.MouseClickDetected += OnMouseClickDetected;
            _inputMonitor.KeyEventReceived += OnKeyEventReceived;
            _inputMonitor.MonitorTeleportRequested += OnMonitorTeleportRequested;
            _inputMonitor.TogglePauseHotkeyRequested += TogglePaused;
            _inputMonitor.ShowSettingsRequested += ShowSettingsWindow;
            _inputMonitor.SessionEnding += OnSessionEnding;

            _inputMonitor.SetKeyboardMonitoring(_settings.DoubleCtrlLocate);
            _inputMonitor.SetClickMonitoring(_settings.ClickHighlight);
            _inputMonitor.SetTeleportHotkeys(_settings.MonitorTeleportHotkey, _settings.HotkeyTeleportLeft, _settings.HotkeyTeleportRight);
            _inputMonitor.SetQuickHotkeys(_settings.QuickHotkeys, _settings.HotkeyPause, _settings.HotkeySettings);

            _activeIcon = CursorRenderer.CreateTrayIcon(false);
            _pausedIcon = CursorRenderer.CreateTrayIcon(true);

            _trayMenu = new ContextMenuStrip();
            _menuRenderer = new ThemedMenuRenderer(_theme);
            _trayMenu.Renderer = _menuRenderer;
            _trayMenu.ShowImageMargin = false;
            _trayMenu.ShowCheckMargin = false;
            _trayMenu.Padding = new Padding(0, 5, 0, 5);
            _trayMenu.MinimumSize = new Size(232, 0);
            _trayMenu.Font = new Font("Segoe UI", 9.0F, FontStyle.Regular);

            _menuHeaderControl = new TrayMenuHeaderControl(_theme);
            _menuHeaderHost = new ToolStripControlHost(_menuHeaderControl);
            _menuHeaderHost.AutoSize = false;
            _menuHeaderHost.Margin = Padding.Empty;
            _menuHeaderHost.Padding = Padding.Empty;
            _menuHeaderHost.Size = new Size(232, 46);

            Padding itemPad = new Padding(16, 6, 14, 6);

            _menuUpdateAvailable = new ToolStripMenuItem();
            _menuUpdateAvailable.Tag = TrayMenuIconKind.Update;
            _menuUpdateAvailable.Font = new Font(_trayMenu.Font, FontStyle.Bold);
            _menuUpdateAvailable.Padding = itemPad;
            _menuUpdateAvailable.Visible = false;
            _menuUpdateAvailable.Click += delegate { OpenPendingUpdateUrl(); };

            _menuSettings = new ToolStripMenuItem();
            _menuSettings.Tag = TrayMenuIconKind.Settings;
            _menuSettings.Font = new Font(_trayMenu.Font, FontStyle.Bold);
            _menuSettings.Padding = itemPad;
            _menuSettings.Click += delegate { ShowSettingsWindow(); };

            _menuPreview = new ToolStripMenuItem();
            _menuPreview.Tag = TrayMenuIconKind.Preview;
            _menuPreview.Padding = itemPad;
            _menuPreview.Click += delegate
            {
                if (!_disposed && _uiInvoker.IsHandleCreated)
                {
                    _uiInvoker.BeginInvoke(new Action(OnPreviewRequested));
                }
                else
                {
                    OnPreviewRequested();
                }
            };

            _menuTogglePause = new ToolStripMenuItem();
            _menuTogglePause.Tag = TrayMenuIconKind.Pause;
            _menuTogglePause.Padding = itemPad;
            _menuTogglePause.Click += delegate { TogglePaused(); };

            _menuPauseTimed = new ToolStripMenuItem();
            _menuPauseTimed.Tag = TrayMenuIconKind.Clock;
            _menuPauseTimed.Padding = itemPad;

            _menuPause15m = new ToolStripMenuItem();
            _menuPause15m.Tag = TrayMenuIconKind.Clock;
            _menuPause15m.Padding = itemPad;
            _menuPause15m.Click += delegate { StartTimedPause(15); };

            _menuPause30m = new ToolStripMenuItem();
            _menuPause30m.Tag = TrayMenuIconKind.Clock;
            _menuPause30m.Padding = itemPad;
            _menuPause30m.Click += delegate { StartTimedPause(30); };

            _menuPause1h = new ToolStripMenuItem();
            _menuPause1h.Tag = TrayMenuIconKind.Clock;
            _menuPause1h.Padding = itemPad;
            _menuPause1h.Click += delegate { StartTimedPause(60); };

            _menuPauseTimed.DropDownItems.Add(_menuPause15m);
            _menuPauseTimed.DropDownItems.Add(_menuPause30m);
            _menuPauseTimed.DropDownItems.Add(_menuPause1h);

            ToolStripDropDownMenu pauseDropDown = _menuPauseTimed.DropDown as ToolStripDropDownMenu;
            if (pauseDropDown != null)
            {
                pauseDropDown.ShowImageMargin = false;
                pauseDropDown.ShowCheckMargin = false;
                pauseDropDown.Padding = new Padding(0, 5, 0, 5);
                pauseDropDown.MinimumSize = new Size(156, 0);
                pauseDropDown.Font = _trayMenu.Font;
                pauseDropDown.Opening += delegate
                {
                    if (_menuRenderer != null)
                    {
                        _menuRenderer.NativeRoundedCorners = ThemePalette.ApplyMenuChrome(pauseDropDown.Handle, _theme.IsDark, _theme.MenuBorder);
                    }
                };
            }

            _menuClickHighlight = new ToolStripMenuItem();
            _menuClickHighlight.Tag = TrayMenuIconKind.ClickRipple;
            _menuClickHighlight.CheckOnClick = false;
            _menuClickHighlight.Padding = itemPad;
            _menuClickHighlight.Click += delegate { ToggleClickHighlightFromTray(); };

            _menuAutoStart = new ToolStripMenuItem();
            _menuAutoStart.Tag = TrayMenuIconKind.Autostart;
            _menuAutoStart.CheckOnClick = false;
            _menuAutoStart.Padding = itemPad;
            _menuAutoStart.Click += delegate { ToggleAutoStartFromTray(); };

            _menuCheckUpdates = new ToolStripMenuItem();
            _menuCheckUpdates.Tag = TrayMenuIconKind.Refresh;
            _menuCheckUpdates.Padding = itemPad;
            _menuCheckUpdates.Click += delegate { CheckForUpdatesFromTray(); };

            _menuExit = new ToolStripMenuItem();
            _menuExit.Tag = TrayMenuIconKind.Exit;
            _menuExit.Padding = itemPad;
            _menuExit.Click += delegate { ExitApplication(); };

            ToolStripSeparator sep1 = new ToolStripSeparator();
            sep1.Margin = new Padding(0, 4, 0, 4);
            ToolStripSeparator sep2 = new ToolStripSeparator();
            sep2.Margin = new Padding(0, 4, 0, 4);
            ToolStripSeparator sep3 = new ToolStripSeparator();
            sep3.Margin = new Padding(0, 4, 0, 4);

            _trayMenu.Items.Add(_menuHeaderHost);
            _trayMenu.Items.Add(sep1);
            _trayMenu.Items.Add(_menuUpdateAvailable);
            _trayMenu.Items.Add(_menuSettings);
            _trayMenu.Items.Add(_menuPreview);
            _trayMenu.Items.Add(_menuTogglePause);
            _trayMenu.Items.Add(_menuPauseTimed);
            _trayMenu.Items.Add(sep2);
            _trayMenu.Items.Add(_menuClickHighlight);
            _trayMenu.Items.Add(_menuAutoStart);
            _trayMenu.Items.Add(_menuCheckUpdates);
            _trayMenu.Items.Add(sep3);
            _trayMenu.Items.Add(_menuExit);

            _trayMenu.Opening += delegate
            {
                UpdateTrayStatus();
                _menuRenderer.NativeRoundedCorners = ThemePalette.ApplyMenuChrome(_trayMenu.Handle, _theme.IsDark, _theme.MenuBorder);
            };
            _trayMenu.Opened += delegate
            {
                int w = Math.Max(232, _trayMenu.ClientSize.Width);
                _menuHeaderControl.Width = w;
                _menuHeaderHost.Width = w;
            };

            _pauseResumeTimer = new System.Windows.Forms.Timer();
            _pauseResumeTimer.Interval = 15000;
            _pauseResumeTimer.Tick += OnPauseResumeTick;

            _startupUpdateTimer = new System.Windows.Forms.Timer();
            _startupUpdateTimer.Interval = 4000;
            _startupUpdateTimer.Tick += OnStartupUpdateTick;
            _startupUpdateTimer.Start();

            _wakeLocateTimer = new System.Windows.Forms.Timer();
            _wakeLocateTimer.Interval = 600;
            _wakeLocateTimer.Tick += OnWakeLocateTick;

            _notifyIcon = new NotifyIcon();
            _notifyIcon.ContextMenuStrip = _trayMenu;
            _notifyIcon.DoubleClick += delegate { ShowSettingsWindow(); };
            _notifyIcon.MouseClick += OnTrayMouseClick;
            _notifyIcon.Visible = _settings.ShowTrayIcon;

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
                _clickRipple.Cancel();
                _cursorHider.ForceRestore();
                if (e.Mode == PowerModes.Resume)
                {
                    ScheduleWakeLocate();
                }
            });
        }

        private void OnSessionSwitch(object sender, SessionSwitchEventArgs e)
        {
            MarshalToUi(delegate
            {
                StopAnimationImmediately();
                _clickRipple.Cancel();
                _cursorHider.ForceRestore();
                if (e.Reason == SessionSwitchReason.SessionUnlock)
                {
                    ScheduleWakeLocate();
                }
            });
        }

        private void OnDisplaySettingsChanged(object sender, EventArgs e)
        {
            MarshalToUi(delegate
            {
                StopAnimationImmediately();
                _spotlight.ResetCache();
                _overlay.ResetCache();
                _cursorHider.ForceRestore();
                ScheduleWakeLocate();
            });
        }

        private void ScheduleWakeLocate()
        {
            if (_disposed || !_settings.Enabled || !_settings.LocateOnWake)
            {
                return;
            }

            _wakeLocateTimer.Stop();
            _wakeLocateTimer.Start();
        }

        private void OnWakeLocateTick(object sender, EventArgs e)
        {
            _wakeLocateTimer.Stop();
            if (_disposed || !_settings.Enabled || !_settings.LocateOnWake || _animation.IsActive)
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
                StartOverlayAnimation(pt.X, pt.Y, dpiScale, _inputMonitor.NowMs, _settings.MaxScale, 250);
            }
        }

        private void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
        {
            MarshalToUi(delegate
            {
                if (_disposed)
                {
                    return;
                }

                ThemePalette next = ThemePalette.Create(_settings.ThemeMode);
                if (next.IsDark != _theme.IsDark)
                {
                    ApplyThemePalette(next);
                }
            });
        }

        private void ApplyThemePalette(ThemePalette next)
        {
            _theme = next;
            _menuRenderer = new ThemedMenuRenderer(_theme);
            _trayMenu.Renderer = _menuRenderer;
            _menuHeaderControl.UpdateTheme(_theme);
            RecreateSettingsFormIfOpen();
        }

        private void OnThemeSwitchRequested(string newThemeMode)
        {
            _settings.ThemeMode = ThemePalette.NormalizeThemeMode(newThemeMode);
            AppSettings.Save(_settings, _settingsPath);

            ThemePalette next = ThemePalette.Create(_settings.ThemeMode);
            if (next.IsDark != _theme.IsDark)
            {
                ApplyThemePalette(next);
            }
            else if (_settingsForm != null && !_settingsForm.IsDisposed)
            {
                _settingsForm.RefreshFromExternalChange();
            }
        }

        private void RecreateSettingsFormIfOpen()
        {
            if (_settingsForm == null || _settingsForm.IsDisposed)
            {
                return;
            }

            bool wasVisible = _settingsForm.Visible;
            Point oldLocation = _settingsForm.Location;
            string activeTab = _settingsForm.ActiveTabKey;
            DetachAndDisposeSettingsForm();

            if (wasVisible)
            {
                CreateSettingsForm(activeTab);
                _settingsForm.StartPosition = FormStartPosition.Manual;
                _settingsForm.Location = oldLocation;
                _settingsForm.Show();
                if (!string.IsNullOrEmpty(_availableUpdateVersion))
                {
                    _settingsForm.ShowUpdateBanner(_availableUpdateVersion, _availableUpdateUrl);
                }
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
            _settingsForm.ThemeSwitchRequested -= OnThemeSwitchRequested;
            _settingsForm.ResetRequested -= OnResetRequested;
            _settingsForm.StylePresetRequested -= OnStylePresetRequested;
            _settingsForm.HotkeyRecordingChanged -= OnHotkeyRecordingChanged;
            _settingsForm.ImportRequested -= OnImportRequested;
            _settingsForm.ExitRequested -= ExitApplication;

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

        private void OnMouseClickDetected(int x, int y, bool isRightClick, long nowMs)
        {
            if (_disposed || !_settings.Enabled || !_settings.ClickHighlight)
            {
                return;
            }

            string autoDetectedGame;
            bool checkHidden = !_cursorHider.IsHidden;
            if (GameGuard.ShouldSuppress(_settings, _ownProcessId, checkHidden, _spotlight.IsSpotlightVisible, out autoDetectedGame))
            {
                if (autoDetectedGame != null)
                {
                    RecordAutoExcludedGame(autoDetectedGame);
                }
                return;
            }

            Color color = isRightClick
                ? ThemePalette.ResolveRightClickColor(_settings.RingColorPreset)
                : ThemePalette.ResolveRingColor(_settings.RingColorPreset, _theme);
            double dpiScale = NativeMethods.GetDpiScaleAtPoint(x, y);
            _clickRipple.Trigger(x, y, dpiScale, color, isRightClick);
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

                if (_notifyIcon.Visible)
                {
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

            Color ringColor = ThemePalette.ResolveRingColor(_settings.RingColorPreset, _theme);
            if (_settings.SpotlightOnLocate || _settings.CrosshairOnLocate)
            {
                _spotlight.RenderFrame(
                    cursorX,
                    cursorY,
                    _smoothedDpiScale,
                    AnimationStateMachine.ComputeSpotlightOpacity(initialScale, _settings.MaxScale),
                    initialScale,
                    _settings.SpotlightOnLocate,
                    _settings.CrosshairOnLocate,
                    ringColor);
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
                ringColor);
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
                if (!_settings.Enabled || GameGuard.ShouldSuppress(_settings, _ownProcessId, checkHidden, _spotlight.IsSpotlightVisible, out autoDetectedGame))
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

                bool raiseOverlay = false;
                Color ringColor = ThemePalette.ResolveRingColor(_settings.RingColorPreset, _theme);
                if (_settings.SpotlightOnLocate || _settings.CrosshairOnLocate)
                {
                    raiseOverlay = _spotlight.RenderFrame(
                        pt.X,
                        pt.Y,
                        _smoothedDpiScale,
                        AnimationStateMachine.ComputeSpotlightOpacity(scale, _settings.MaxScale),
                        scale,
                        _settings.SpotlightOnLocate,
                        _settings.CrosshairOnLocate,
                        ringColor);
                }
                else if (_spotlight.IsSpotlightVisible)
                {
                    _spotlight.HideSpotlight();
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
                    ringColor);

                if (raiseOverlay)
                {
                    _overlay.ShowNoActivate();
                }
            }
        }

        private void StopAnimationImmediately()
        {
            StopAnimationLoop();
            _animation.CancelImmediately();

            _cursorHider.Show();
            _spotlight.HideSpotlight();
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
            _timedPauseUntilUtc = null;
            _pauseResumeTimer.Stop();

            _settings.Enabled = !_settings.Enabled;
            if (!_settings.Enabled)
            {
                _clickRipple.Cancel();
                if (_animation.IsActive)
                {
                    StopAnimationImmediately();
                }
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

        private void StartTimedPause(int minutes)
        {
            _timedPauseUntilUtc = DateTime.UtcNow.AddMinutes(minutes);
            _settings.Enabled = false;
            _clickRipple.Cancel();
            if (_animation.IsActive)
            {
                StopAnimationImmediately();
            }
            _detector.Reset();
            _doubleTapDetector.Reset();
            AppSettings.Save(_settings, _settingsPath);
            if (!_pauseResumeTimer.Enabled)
            {
                _pauseResumeTimer.Start();
            }
            UpdateTrayStatus();

            if (_settingsForm != null && !_settingsForm.IsDisposed)
            {
                _settingsForm.RefreshFromExternalChange();
            }
        }

        private void OnPauseResumeTick(object sender, EventArgs e)
        {
            if (!_timedPauseUntilUtc.HasValue || _settings.Enabled)
            {
                _timedPauseUntilUtc = null;
                _pauseResumeTimer.Stop();
                return;
            }

            if (DateTime.UtcNow >= _timedPauseUntilUtc.Value)
            {
                _timedPauseUntilUtc = null;
                _pauseResumeTimer.Stop();
                _settings.Enabled = true;
                _detector.Reset();
                _doubleTapDetector.Reset();
                AppSettings.Save(_settings, _settingsPath);
                UpdateTrayStatus();

                if (_settingsForm != null && !_settingsForm.IsDisposed)
                {
                    _settingsForm.RefreshFromExternalChange();
                }
            }
            else
            {
                UpdateTrayStatus();
            }
        }

        private int GetTimedPauseRemainingMinutes()
        {
            if (_settings.Enabled || !_timedPauseUntilUtc.HasValue)
            {
                return 0;
            }

            TimeSpan remaining = _timedPauseUntilUtc.Value - DateTime.UtcNow;
            if (remaining.TotalSeconds <= 0.0)
            {
                return 0;
            }

            return Math.Max(1, (int)Math.Ceiling(remaining.TotalMinutes));
        }

        private void ToggleClickHighlightFromTray()
        {
            _settings.ClickHighlight = !_settings.ClickHighlight;
            _inputMonitor.SetClickMonitoring(_settings.ClickHighlight);
            if (!_settings.ClickHighlight)
            {
                _clickRipple.Cancel();
            }
            AppSettings.Save(_settings, _settingsPath);
            UpdateTrayStatus();

            if (_settingsForm != null && !_settingsForm.IsDisposed)
            {
                _settingsForm.RefreshFromExternalChange();
            }
        }

        private void ToggleAutoStartFromTray()
        {
            _settings.AutoStart = !_settings.AutoStart;
            AppSettings.ApplyAutoStart(_settings.AutoStart, _exePath);
            AppSettings.Save(_settings, _settingsPath);
            UpdateTrayStatus();

            if (_settingsForm != null && !_settingsForm.IsDisposed)
            {
                _settingsForm.RefreshFromExternalChange();
            }
        }

        private void OpenPendingUpdateUrl()
        {
            if (string.IsNullOrEmpty(_availableUpdateUrl))
            {
                return;
            }

            try
            {
                Process.Start(_availableUpdateUrl);
            }
            catch (Exception ex)
            {
                AppLogger.LogError("OpenPendingUpdateUrl", ex);
            }
        }

        private void OnStartupUpdateTick(object sender, EventArgs e)
        {
            _startupUpdateTimer.Stop();
            string currentVersion = AppVersion.Full;
            bool preferPortable = AppSettings.IsCurrentProcessPortable();
            UpdateChecker.CheckAsync(currentVersion, preferPortable, delegate(UpdateCheckResult res)
            {
                if (_disposed || !res.Success || !res.UpdateAvailable)
                {
                    return;
                }

                MarshalToUi(delegate
                {
                    if (_disposed)
                    {
                        return;
                    }
                    _availableUpdateVersion = res.LatestVersion;
                    _availableUpdateUrl = res.DirectDownloadUrl ?? res.ReleaseUrl;
                    UpdateTrayStatus();
                    if (_settingsForm != null && !_settingsForm.IsDisposed && _settingsForm.Visible)
                    {
                        _settingsForm.ShowUpdateBanner(_availableUpdateVersion, _availableUpdateUrl);
                    }
                });
            });
        }

        private void CheckForUpdatesFromTray()
        {
            if (_checkingUpdates)
            {
                return;
            }

            _checkingUpdates = true;
            string currentVersion = AppVersion.Full;
            bool preferPortable = AppSettings.IsCurrentProcessPortable();
            UpdateChecker.CheckAsync(currentVersion, preferPortable, delegate(UpdateCheckResult res)
            {
                MarshalToUi(delegate
                {
                    _checkingUpdates = false;
                    if (_disposed)
                    {
                        return;
                    }

                    if (!res.Success)
                    {
                        MessageBox.Show(Localizer.T("update.unavailable"), "ShakeCursor", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    else if (res.UpdateAvailable)
                    {
                        _availableUpdateVersion = res.LatestVersion;
                        _availableUpdateUrl = res.DirectDownloadUrl ?? res.ReleaseUrl;
                        UpdateTrayStatus();

                        if (_settingsForm != null && !_settingsForm.IsDisposed && _settingsForm.Visible)
                        {
                            _settingsForm.ShowUpdateBanner(_availableUpdateVersion, _availableUpdateUrl);
                        }

                        DialogResult dr = MessageBox.Show(
                            Localizer.F("update.available", _availableUpdateVersion),
                            "ShakeCursor",
                            MessageBoxButtons.YesNo,
                            MessageBoxIcon.Information);
                        if (dr == DialogResult.Yes)
                        {
                            OpenPendingUpdateUrl();
                        }
                    }
                    else
                    {
                        MessageBox.Show(Localizer.F("update.latest", AppVersion.Display), "ShakeCursor", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                });
            });
        }

        private static string ClampTooltip(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }
            return text.Length > 63 ? text.Substring(0, 63) : text;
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
            _menuPreview.Text = Localizer.T("tray.preview");
            _menuPauseTimed.Text = Localizer.T("tray.pause_for");
            _menuPause15m.Text = Localizer.T("tray.pause_15m");
            _menuPause30m.Text = Localizer.T("tray.pause_30m");
            _menuPause1h.Text = Localizer.T("tray.pause_1h");
            _menuClickHighlight.Text = Localizer.T("tray.click_highlight");
            _menuClickHighlight.Checked = _settings.ClickHighlight;
            _menuAutoStart.Text = Localizer.T("tray.autostart");
            _menuAutoStart.Checked = _settings.AutoStart;
            _menuCheckUpdates.Text = Localizer.T("tray.check_updates");
            _menuExit.Text = Localizer.T("tray.exit");
            _notifyIcon.Visible = _settings.ShowTrayIcon;

            bool hasUpdate = !string.IsNullOrEmpty(_availableUpdateVersion);
            _menuUpdateAvailable.Visible = hasUpdate;
            if (hasUpdate)
            {
                _menuUpdateAvailable.Text = Localizer.F("tray.update_available", _availableUpdateVersion);
            }

            if (_settings.Enabled)
            {
                _notifyIcon.Icon = _activeIcon;
                _notifyIcon.Text = ClampTooltip(Localizer.T("tray.active_tooltip"));
                _menuTogglePause.Text = Localizer.T("tray.pause");
                _menuTogglePause.Tag = TrayMenuIconKind.Pause;
                _menuHeaderControl.SetStatus(true, Localizer.T("status.active"));
            }
            else
            {
                int remMin = GetTimedPauseRemainingMinutes();
                _notifyIcon.Icon = _pausedIcon;
                _menuTogglePause.Text = Localizer.T("tray.resume");
                _menuTogglePause.Tag = TrayMenuIconKind.Play;

                if (remMin > 0)
                {
                    _notifyIcon.Text = ClampTooltip(Localizer.F("tray.timed_pause_tooltip", remMin));
                    _menuHeaderControl.SetStatus(false, Localizer.F("tray.status_timed_pause", remMin));
                }
                else
                {
                    _notifyIcon.Text = ClampTooltip(Localizer.T("tray.paused_tooltip"));
                    _menuHeaderControl.SetStatus(false, Localizer.T("status.paused"));
                }
            }
        }

        private void CreateSettingsForm()
        {
            CreateSettingsForm("General");
        }

        private void CreateSettingsForm(string initialTabKey)
        {
            _settingsForm = new SettingsForm(_settings, _activeIcon, _ownProcessId, _theme, initialTabKey);
            _settingsForm.SettingsChanged += OnSettingsChanged;
            _settingsForm.PreviewRequested += OnPreviewRequested;
            _settingsForm.TogglePauseRequested += TogglePaused;
            _settingsForm.LanguageSwitchRequested += OnLanguageSwitchRequested;
            _settingsForm.ThemeSwitchRequested += OnThemeSwitchRequested;
            _settingsForm.ResetRequested += OnResetRequested;
            _settingsForm.StylePresetRequested += OnStylePresetRequested;
            _settingsForm.HotkeyRecordingChanged += OnHotkeyRecordingChanged;
            _settingsForm.ImportRequested += OnImportRequested;
            _settingsForm.ExitRequested += ExitApplication;
        }

        private void OnResetRequested()
        {
            string prevLang = Localizer.ActiveLanguage;
            bool prevDark = _theme.IsDark;
            _timedPauseUntilUtc = null;
            _pauseResumeTimer.Stop();
            _settings.ResetToDefaults();
            ApplyFullSettingsState(prevLang, prevDark);
        }

        private void OnStylePresetRequested(string presetKey)
        {
            string prevLang = Localizer.ActiveLanguage;
            bool prevDark = _theme.IsDark;
            _settings.ApplyStylePreset(presetKey);
            ApplyFullSettingsState(prevLang, prevDark);
        }

        private void OnHotkeyRecordingChanged(bool isRecording)
        {
            if (_disposed)
            {
                return;
            }
            if (isRecording)
            {
                _inputMonitor.SetTeleportHotkeys(false);
                _inputMonitor.SetQuickHotkeys(false);
            }
            else
            {
                _inputMonitor.SetTeleportHotkeys(_settings.MonitorTeleportHotkey, _settings.HotkeyTeleportLeft, _settings.HotkeyTeleportRight);
                _inputMonitor.SetQuickHotkeys(_settings.QuickHotkeys, _settings.HotkeyPause, _settings.HotkeySettings);
            }
        }

        private void OnImportRequested(AppSettings imported)
        {
            if (imported == null)
            {
                return;
            }

            string prevLang = Localizer.ActiveLanguage;
            bool prevDark = _theme.IsDark;
            _timedPauseUntilUtc = null;
            _pauseResumeTimer.Stop();

            _settings.Enabled = imported.Enabled;
            _settings.AutoStart = imported.AutoStart;
            _settings.PauseInFullscreen = imported.PauseInFullscreen;
            _settings.AutoDetectGames = imported.AutoDetectGames;
            _settings.Sensitivity = imported.Sensitivity;
            _settings.MaxScale = imported.MaxScale;
            _settings.CursorStyle = imported.CursorStyle;
            _settings.Language = imported.Language;
            _settings.DoubleCtrlLocate = imported.DoubleCtrlLocate;
            _settings.MonitorTeleportHotkey = imported.MonitorTeleportHotkey;
            _settings.ShowLocateRing = imported.ShowLocateRing;
            _settings.HoldDurationPreset = imported.HoldDurationPreset;
            _settings.HoldDurationMs = imported.HoldDurationMs;
            _settings.ClickHighlight = imported.ClickHighlight;
            _settings.RingColorPreset = imported.RingColorPreset;
            _settings.ShowTrayIcon = imported.ShowTrayIcon;
            _settings.ThemeMode = imported.ThemeMode;
            _settings.SpotlightOnLocate = imported.SpotlightOnLocate;
            _settings.QuickHotkeys = imported.QuickHotkeys;
            _settings.AllowFullscreenBrowsers = imported.AllowFullscreenBrowsers;
            _settings.CrosshairOnLocate = imported.CrosshairOnLocate;
            _settings.LocateOnWake = imported.LocateOnWake;
            _settings.HotkeyPause = imported.HotkeyPause;
            _settings.HotkeySettings = imported.HotkeySettings;
            _settings.HotkeyTeleportLeft = imported.HotkeyTeleportLeft;
            _settings.HotkeyTeleportRight = imported.HotkeyTeleportRight;
            _settings.ExcludedProcesses = new List<string>(imported.ExcludedProcesses ?? new List<string>());
            _settings.AutoExcludedWhitelist = new List<string>(imported.AutoExcludedWhitelist ?? new List<string>());
            _settings.AutoAddedProcesses = new List<string>(imported.AutoAddedProcesses ?? new List<string>());
            _settings.Normalize();

            ApplyFullSettingsState(prevLang, prevDark);
        }

        private void ApplyFullSettingsState(string prevResolvedLanguage, bool prevIsDark)
        {
            Localizer.SetLanguage(_settings.Language);
            AppSettings.Save(_settings, _settingsPath);
            AppSettings.ApplyAutoStart(_settings.AutoStart, _exePath);
            _inputMonitor.SetKeyboardMonitoring(_settings.DoubleCtrlLocate);
            _inputMonitor.SetClickMonitoring(_settings.ClickHighlight);
            _inputMonitor.SetTeleportHotkeys(_settings.MonitorTeleportHotkey, _settings.HotkeyTeleportLeft, _settings.HotkeyTeleportRight);
            _inputMonitor.SetQuickHotkeys(_settings.QuickHotkeys, _settings.HotkeyPause, _settings.HotkeySettings);
            _animation.SetHoldDuration(_settings.GetEffectiveHoldDurationMs());

            if (!_settings.Enabled || !_settings.ClickHighlight)
            {
                _clickRipple.Cancel();
            }
            if (!_settings.SpotlightOnLocate && !_settings.CrosshairOnLocate && _spotlight.IsSpotlightVisible)
            {
                _spotlight.HideSpotlight();
            }
            if (!_settings.Enabled && _animation.IsActive)
            {
                StopAnimationImmediately();
            }

            ThemePalette nextTheme = ThemePalette.Create(_settings.ThemeMode);
            bool themeChanged = nextTheme.IsDark != prevIsDark;
            if (themeChanged)
            {
                _theme = nextTheme;
                _menuRenderer = new ThemedMenuRenderer(_theme);
                _trayMenu.Renderer = _menuRenderer;
                _menuHeaderControl.UpdateTheme(_theme);
            }

            UpdateTrayStatus();

            if (themeChanged || !string.Equals(prevResolvedLanguage, Localizer.ActiveLanguage, StringComparison.OrdinalIgnoreCase))
            {
                RecreateSettingsFormIfOpen();
            }
            else if (_settingsForm != null && !_settingsForm.IsDisposed)
            {
                _settingsForm.RefreshFromExternalChange();
            }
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

            if (!string.IsNullOrEmpty(_availableUpdateVersion))
            {
                _settingsForm.ShowUpdateBanner(_availableUpdateVersion, _availableUpdateUrl);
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
            _inputMonitor.SetClickMonitoring(updated.ClickHighlight);
            if (!updated.ClickHighlight)
            {
                _clickRipple.Cancel();
            }
            _inputMonitor.SetTeleportHotkeys(updated.MonitorTeleportHotkey, updated.HotkeyTeleportLeft, updated.HotkeyTeleportRight);
            _inputMonitor.SetQuickHotkeys(updated.QuickHotkeys, updated.HotkeyPause, updated.HotkeySettings);
            if (!updated.SpotlightOnLocate && !updated.CrosshairOnLocate && _spotlight.IsSpotlightVisible)
            {
                _spotlight.HideSpotlight();
            }
            _animation.SetHoldDuration(updated.GetEffectiveHoldDurationMs());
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
            _pauseResumeTimer.Stop();
            _pauseResumeTimer.Dispose();
            _startupUpdateTimer.Stop();
            _startupUpdateTimer.Dispose();
            _wakeLocateTimer.Stop();
            _wakeLocateTimer.Dispose();
            _trayMenu.Dispose();
            _activeIcon.Dispose();
            _pausedIcon.Dispose();

            _inputMonitor.Dispose();
            _clickRipple.Dispose();
            _spotlight.Dispose();
            _overlay.Dispose();
            _cursorHider.Dispose();
            CustomCursorCapture.ClearCache();
            _uiInvoker.Dispose();
        }
    }
}
