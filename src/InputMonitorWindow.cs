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

        private readonly uint _showSettingsMessage;
        private readonly Stopwatch _clock;
        private long _lastSampleMs;
        private bool _registered;
        private bool _disposed;

        public event Action<int, int, long> MouseSampled;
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

            // Hidden top-level tool window receives both RIDEV_INPUTSINK WM_INPUT
            // and HWND_BROADCAST custom messages (single-instance activation).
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

            _registered = NativeMethods.RegisterRawInputDevices(
                rid,
                (uint)rid.Length,
                (uint)Marshal.SizeOf(typeof(NativeMethods.RAWINPUTDEVICE)));
        }

        private void UnregisterMouseRawInput()
        {
            if (!_registered)
            {
                return;
            }

            _registered = false;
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

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == NativeMethods.WM_INPUT)
            {
                long nowMs = _clock.ElapsedMilliseconds;
                if ((nowMs - _lastSampleMs) >= MinSampleIntervalMs)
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
            UnregisterMouseRawInput();
            if (Handle != IntPtr.Zero)
            {
                DestroyHandle();
            }
        }
    }
}
