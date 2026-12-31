using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace ShakeCursor
{
    public sealed class TrayAppContext : ApplicationContext
    {
        private const int AnimationIntervalMs = 8;
        private const long ActiveGuardCheckIntervalMs = 200;
        private const long PreviewClickGraceMs = 300;

        private readonly string _settingsPath;
        private readonly string _exePath;
        private readonly uint _ownProcessId;

        private readonly ThemePalette _theme;
        private readonly AppSettings _settings;
        private readonly ShakeDetector _detector;
        private readonly AnimationStateMachine _animation;
        private readonly SystemCursorHider _cursorHider;
        private readonly OverlayWindow _overlay;
        private readonly InputMonitorWindow _inputMonitor;
        private readonly Timer _animTimer;

        private readonly Icon _activeIcon;
        private readonly Icon _pausedIcon;
        private readonly NotifyIcon _notifyIcon;
        private readonly ToolStripMenuItem _menuTogglePause;

        private SettingsForm _settingsForm;
        private CapturedCursor _activeCapturedCursor;
        private int _activeBaseCursorPx = 32;
        private bool _timerPeriodActive;
        private long _lastGuardCheckMs;
        private long _previewGraceUntilMs;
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

            _animTimer = new Timer();
            _animTimer.Interval = AnimationIntervalMs;
            _animTimer.Tick += OnAnimationTick;

            _activeIcon = CursorRenderer.CreateTrayIcon(false);
            _pausedIcon = CursorRenderer.CreateTrayIcon(true);

            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Renderer = new ThemedMenuRenderer(_theme);
            menu.ShowImageMargin = false;
            menu.Font = new Font("Segoe UI", 9.0F, FontStyle.Regular);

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

            menu.Items.Add(menuSettings);
            menu.Items.Add(_menuTogglePause);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(menuExit);

            _notifyIcon = new NotifyIcon();
            _notifyIcon.ContextMenuStrip = menu;
            _notifyIcon.DoubleClick += delegate { ShowSettingsWindow(); };
            _notifyIcon.Visible = true;

            UpdateTrayStatus();
        }

        private void OnMouseSampled(int cursorX, int cursorY, long nowMs)
        {
            if (_disposed)
            {
                return;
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
            if (string.Equals(_settings.CursorStyle, "Auto", StringComparison.OrdinalIgnoreCase))
            {
                UserCursorMode detectedMode = CustomCursorCapture.DetectUserCursorMode();
                if (detectedMode != UserCursorMode.StandardWhite)
                {
                    _activeCapturedCursor = isPreview
                        ? CustomCursorCapture.CapturePreviewCursor(detectedMode)
                        : CustomCursorCapture.CaptureActiveCursor(detectedMode);
                }
            }

            _animation.Trigger(nowMs, _settings.MaxScale);

            double initialScale = _animation.Update(nowMs);
            if (initialScale <= 1.001)
            {
                initialScale = 1.05;
            }

            // Flicker-free ordering: render & show overlay BEFORE hiding system cursor.
            _overlay.RenderFrame(cursorX, cursorY, initialScale, _settings.MaxScale, dpiScale, _settings.CursorStyle, _activeCapturedCursor, _activeBaseCursorPx);
            _overlay.ShowNoActivate();
            _cursorHider.Hide();

            StartTimer();
        }

        private void OnAnimationTick(object sender, EventArgs e)
        {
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
                _overlay.RenderFrame(pt.X, pt.Y, scale, _settings.MaxScale, dpiScale, _settings.CursorStyle, _activeCapturedCursor, _activeBaseCursorPx);
            }
        }

        private void StopAnimationImmediately()
        {
            StopTimer();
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

        private void StartTimer()
        {
            if (!_timerPeriodActive)
            {
                NativeMethods.timeBeginPeriod(1);
                _timerPeriodActive = true;
            }

            if (!_animTimer.Enabled)
            {
                _animTimer.Start();
            }
        }

        private void StopTimer()
        {
            if (_animTimer.Enabled)
            {
                _animTimer.Stop();
            }

            if (_timerPeriodActive)
            {
                NativeMethods.timeEndPeriod(1);
                _timerPeriodActive = false;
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

        private void ShowSettingsWindow()
        {
            if (_disposed)
            {
                return;
            }

            if (_settingsForm == null || _settingsForm.IsDisposed)
            {
                _settingsForm = new SettingsForm(_settings, _activeIcon, _ownProcessId, _theme);
                _settingsForm.SettingsChanged += OnSettingsChanged;
                _settingsForm.PreviewRequested += OnPreviewRequested;
                _settingsForm.TogglePauseRequested += TogglePaused;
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
            StopTimer();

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
            _activeIcon.Dispose();
            _pausedIcon.Dispose();

            _animTimer.Dispose();
            _inputMonitor.Dispose();
            _overlay.Dispose();
            _cursorHider.Dispose();
        }
    }
}
