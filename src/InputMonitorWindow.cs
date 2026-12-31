using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ShakeCursor
{
    public sealed class InputMonitorWindow : NativeWindow, IDisposable
    {
        public const string ShowSettingsMessageName = "ShakeCursor_ShowSettings";
        private const long MinSampleIntervalMs = 8;
        private const int HotkeyJumpLeftId = 1;
        private const int HotkeyJumpRightId = 2;
        private const int HotkeyTogglePauseId = 3;
        private const int HotkeyOpenSettingsId = 4;

        private readonly uint _showSettingsMessage;
        private readonly Stopwatch _clock;
        private long _lastSampleMs;
        private bool _mouseRegistered;
        private bool _keyboardRegistered;
        private bool _clickMonitoringEnabled;
        private bool _hotkeysRegistered;
        private bool _quickHotkeysRegistered;
        private bool _disposed;

        private IntPtr _rawBuffer;
        private int _rawBufferSize;

        public event Action<int, int, long> MouseSampled;
        public event Action<int, int, bool, long> MouseClickDetected;
        public event Action<int, bool, long> KeyEventReceived;
        public event Action<int> MonitorTeleportRequested;
        public event Action TogglePauseHotkeyRequested;
        public event Action ShowSettingsRequested;
        public event Action SessionEnding;

        public long NowMs
        {
            get { return _clock.ElapsedMilliseconds; }
        }

        public InputMonitorWindow()
        {
            _clock = Stopwatch.StartNew();
            _lastSampleMs = -100;
            _showSettingsMessage = NativeMethods.RegisterWindowMessage(ShowSettingsMessageName);

            _rawBufferSize = 128;
            _rawBuffer = Marshal.AllocHGlobal(_rawBufferSize);

            CreateParams cp = new CreateParams();
            cp.Caption = "ShakeCursorInputMonitor";
            cp.Style = NativeMethods.WS_POPUP;
            cp.ExStyle = NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_NOACTIVATE;
            cp.X = 0;
            cp.Y = 0;
            cp.Width = 0;
            cp.Height = 0;
            cp.Parent = IntPtr.Zero;

            CreateHandle(cp);
            RegisterMouseRawInput();
        }

        private void RegisterMouseRawInput()
        {
            NativeMethods.RAWINPUTDEVICE[] rid = new NativeMethods.RAWINPUTDEVICE[1];
            rid[0].usUsagePage = NativeMethods.HID_USAGE_PAGE_GENERIC;
            rid[0].usUsage = NativeMethods.HID_USAGE_GENERIC_MOUSE;
            rid[0].dwFlags = NativeMethods.RIDEV_INPUTSINK;
            rid[0].hwndTarget = Handle;

            _mouseRegistered = NativeMethods.RegisterRawInputDevices(
                rid,
                (uint)rid.Length,
                (uint)Marshal.SizeOf(typeof(NativeMethods.RAWINPUTDEVICE)));
        }

        public void SetClickMonitoring(bool enabled)
        {
            _clickMonitoringEnabled = enabled;
        }

        public void SetKeyboardMonitoring(bool enabled)
        {
            if (_disposed || Handle == IntPtr.Zero)
            {
                return;
            }

            if (enabled == _keyboardRegistered)
            {
                return;
            }

            try
            {
                NativeMethods.RAWINPUTDEVICE[] rid = new NativeMethods.RAWINPUTDEVICE[1];
                rid[0].usUsagePage = NativeMethods.HID_USAGE_PAGE_GENERIC;
                rid[0].usUsage = NativeMethods.HID_USAGE_GENERIC_KEYBOARD;
                rid[0].dwFlags = enabled ? NativeMethods.RIDEV_INPUTSINK : NativeMethods.RIDEV_REMOVE;
                rid[0].hwndTarget = enabled ? Handle : IntPtr.Zero;

                bool ok = NativeMethods.RegisterRawInputDevices(
                    rid,
                    (uint)rid.Length,
                    (uint)Marshal.SizeOf(typeof(NativeMethods.RAWINPUTDEVICE)));
                _keyboardRegistered = enabled ? ok : false;
            }
            catch (Exception ex)
            {
                AppLogger.LogError("SetKeyboardMonitoring", ex);
                _keyboardRegistered = false;
            }
        }

        public void SetTeleportHotkeys(bool enabled)
        {
            if (_disposed || Handle == IntPtr.Zero)
            {
                return;
            }

            if (enabled == _hotkeysRegistered)
            {
                return;
            }

            if (enabled)
            {
                uint mods = NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT | NativeMethods.MOD_NOREPEAT;
                bool okLeft = NativeMethods.RegisterHotKey(Handle, HotkeyJumpLeftId, mods, NativeMethods.VK_LEFT);
                bool okRight = NativeMethods.RegisterHotKey(Handle, HotkeyJumpRightId, mods, NativeMethods.VK_RIGHT);
                _hotkeysRegistered = okLeft || okRight;
            }
            else
            {
                UnregisterTeleportHotkeys();
            }
        }

        private void UnregisterTeleportHotkeys()
        {
            if (!_hotkeysRegistered)
            {
                return;
            }

            _hotkeysRegistered = false;
            try
            {
                if (Handle != IntPtr.Zero)
                {
                    NativeMethods.UnregisterHotKey(Handle, HotkeyJumpLeftId);
                    NativeMethods.UnregisterHotKey(Handle, HotkeyJumpRightId);
                }
            }
            catch
            {
                // Ignore unregister failures on shutdown
            }
        }

        public void SetQuickHotkeys(bool enabled)
        {
            if (_disposed || Handle == IntPtr.Zero)
            {
                return;
            }

            if (enabled == _quickHotkeysRegistered)
            {
                return;
            }

            if (enabled)
            {
                uint mods = NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT | NativeMethods.MOD_NOREPEAT;
                bool okPause = NativeMethods.RegisterHotKey(Handle, HotkeyTogglePauseId, mods, NativeMethods.VK_P);
                bool okSettings = NativeMethods.RegisterHotKey(Handle, HotkeyOpenSettingsId, mods, NativeMethods.VK_S);
                _quickHotkeysRegistered = okPause || okSettings;
            }
            else
            {
                UnregisterQuickHotkeys();
            }
        }

        private void UnregisterQuickHotkeys()
        {
            if (!_quickHotkeysRegistered)
            {
                return;
            }

            _quickHotkeysRegistered = false;
            try
            {
                if (Handle != IntPtr.Zero)
                {
                    NativeMethods.UnregisterHotKey(Handle, HotkeyTogglePauseId);
                    NativeMethods.UnregisterHotKey(Handle, HotkeyOpenSettingsId);
                }
            }
            catch
            {
                // Ignore unregister failures on shutdown
            }
        }

        private void UnregisterMouseRawInput()
        {
            if (!_mouseRegistered)
            {
                return;
            }

            _mouseRegistered = false;
            try
            {
                NativeMethods.RAWINPUTDEVICE[] rid = new NativeMethods.RAWINPUTDEVICE[1];
                rid[0].usUsagePage = NativeMethods.HID_USAGE_PAGE_GENERIC;
                rid[0].usUsage = NativeMethods.HID_USAGE_GENERIC_MOUSE;
                rid[0].dwFlags = NativeMethods.RIDEV_REMOVE;
                rid[0].hwndTarget = IntPtr.Zero;

                NativeMethods.RegisterRawInputDevices(
                    rid,
                    (uint)rid.Length,
                    (uint)Marshal.SizeOf(typeof(NativeMethods.RAWINPUTDEVICE)));
            }
            catch
            {
                // Ignore unregister errors on shutdown
            }
        }

        private bool ProcessRawInput(IntPtr lParam, long nowMs)
        {
            uint headerSize = (uint)Marshal.SizeOf(typeof(NativeMethods.RAWINPUTHEADER));
            uint size = (uint)_rawBufferSize;

            uint res = NativeMethods.GetRawInputData(lParam, NativeMethods.RID_INPUT, _rawBuffer, ref size, headerSize);
            if (res == uint.MaxValue)
            {
                return false;
            }

            NativeMethods.RAWINPUTHEADER header = (NativeMethods.RAWINPUTHEADER)Marshal.PtrToStructure(
                _rawBuffer,
                typeof(NativeMethods.RAWINPUTHEADER));

            if (header.dwType == NativeMethods.RIM_TYPEKEYBOARD)
            {
                if (_keyboardRegistered)
                {
                    NativeMethods.RAWINPUT_KEYBOARD kbd = (NativeMethods.RAWINPUT_KEYBOARD)Marshal.PtrToStructure(
                        _rawBuffer,
                        typeof(NativeMethods.RAWINPUT_KEYBOARD));

                    bool isKeyUp = (kbd.keyboard.Flags & NativeMethods.RI_KEY_BREAK) != 0;
                    Action<int, bool, long> handler = KeyEventReceived;
                    if (handler != null)
                    {
                        handler(kbd.keyboard.VKey, isKeyUp, nowMs);
                    }
                }
                return true;
            }

            if (header.dwType == NativeMethods.RIM_TYPEMOUSE && _clickMonitoringEnabled)
            {
                NativeMethods.RAWINPUT_MOUSE mouse = (NativeMethods.RAWINPUT_MOUSE)Marshal.PtrToStructure(
                    _rawBuffer,
                    typeof(NativeMethods.RAWINPUT_MOUSE));

                ushort flags = mouse.mouse.usButtonFlags;
                bool leftDown = (flags & NativeMethods.RI_MOUSE_LEFT_BUTTON_DOWN) != 0;
                bool rightDown = (flags & NativeMethods.RI_MOUSE_RIGHT_BUTTON_DOWN) != 0;
                if (leftDown || rightDown)
                {
                    NativeMethods.POINT pt;
                    if (NativeMethods.GetCursorPos(out pt))
                    {
                        Action<int, int, bool, long> clickHandler = MouseClickDetected;
                        if (clickHandler != null)
                        {
                            clickHandler(pt.X, pt.Y, rightDown && !leftDown, nowMs);
                        }
                    }
                }
            }

            return false;
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == NativeMethods.WM_INPUT)
            {
                long nowMs = _clock.ElapsedMilliseconds;
                bool handledAsKeyboard = (_keyboardRegistered || _clickMonitoringEnabled) && ProcessRawInput(m.LParam, nowMs);

                if (!handledAsKeyboard && (nowMs - _lastSampleMs) >= MinSampleIntervalMs)
                {
                    _lastSampleMs = nowMs;
                    NativeMethods.POINT pt;
                    if (NativeMethods.GetCursorPos(out pt))
                    {
                        Action<int, int, long> handler = MouseSampled;
                        if (handler != null)
                        {
                            handler(pt.X, pt.Y, nowMs);
                        }
                    }
                }
            }
            else if (m.Msg == NativeMethods.WM_HOTKEY)
            {
                int id = m.WParam.ToInt32();
                if (id == HotkeyJumpLeftId || id == HotkeyJumpRightId)
                {
                    Action<int> handler = MonitorTeleportRequested;
                    if (handler != null)
                    {
                        handler(id == HotkeyJumpLeftId ? -1 : 1);
                    }
                }
                else if (id == HotkeyTogglePauseId)
                {
                    Action pauseHandler = TogglePauseHotkeyRequested;
                    if (pauseHandler != null)
                    {
                        pauseHandler();
                    }
                }
                else if (id == HotkeyOpenSettingsId)
                {
                    Action settingsHandler = ShowSettingsRequested;
                    if (settingsHandler != null)
                    {
                        settingsHandler();
                    }
                }
            }
            else if (_showSettingsMessage != 0 && (uint)m.Msg == _showSettingsMessage)
            {
                Action handler = ShowSettingsRequested;
                if (handler != null)
                {
                    handler();
                }
            }
            else if (m.Msg == NativeMethods.WM_ENDSESSION || m.Msg == NativeMethods.WM_QUERYENDSESSION)
            {
                Action handler = SessionEnding;
                if (handler != null)
                {
                    handler();
                }
            }

            base.WndProc(ref m);
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            UnregisterQuickHotkeys();
            UnregisterTeleportHotkeys();
            SetKeyboardMonitoring(false);
            UnregisterMouseRawInput();

            if (Handle != IntPtr.Zero)
            {
                DestroyHandle();
            }

            if (_rawBuffer != IntPtr.Zero)
            {
                Marshal.FreeHGlobal(_rawBuffer);
                _rawBuffer = IntPtr.Zero;
                _rawBufferSize = 0;
            }
        }
    }
}
