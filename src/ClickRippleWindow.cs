using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ShakeCursor
{
    public sealed class ClickRippleWindow : NativeWindow, IDisposable
    {
        private const double RippleDurationMs = 360.0;

        private readonly Timer _timer;
        private readonly Stopwatch _clock;

        private IntPtr _memDc;
        private IntPtr _hDib;
        private IntPtr _oldBitmap;
        private IntPtr _dibBits;
        private Bitmap _dibBitmap;
        private int _surfaceSize;

        private int _anchorX;
        private int _anchorY;
        private float _maxRadius = 38.0f;
        private Color _rippleColor;
        private bool _isRightClick;
        private long _startMs;
        private bool _active;
        private bool _disposed;

        public ClickRippleWindow()
        {
            _clock = Stopwatch.StartNew();
            _timer = new Timer();
            _timer.Interval = 16;
            _timer.Tick += OnTick;

            CreateParams cp = new CreateParams();
            cp.Caption = "ShakeCursorClickRipple";
            cp.Style = NativeMethods.WS_POPUP;
            cp.ExStyle =
                NativeMethods.WS_EX_LAYERED |
                NativeMethods.WS_EX_TRANSPARENT |
                NativeMethods.WS_EX_TOPMOST |
                NativeMethods.WS_EX_TOOLWINDOW |
                NativeMethods.WS_EX_NOACTIVATE;
            cp.X = 0;
            cp.Y = 0;
            cp.Width = 96;
            cp.Height = 96;
            cp.Parent = IntPtr.Zero;

            CreateHandle(cp);
            NativeMethods.ShowWindow(Handle, NativeMethods.SW_HIDE);
        }

        public void Trigger(int screenX, int screenY, double dpiScale, Color color, bool isRightClick)
        {
            if (_disposed || Handle == IntPtr.Zero)
            {
                return;
            }

            double safeDpi = dpiScale > 0.0 ? dpiScale : 1.0;
            int requiredSize = Math.Max(96, (int)Math.Ceiling(112.0 * safeDpi));
            int alignedSize = ((requiredSize + 15) / 16) * 16;

            if (!EnsureSurface(alignedSize))
            {
                return;
            }

            _anchorX = screenX;
            _anchorY = screenY;
            _maxRadius = (float)(38.0 * safeDpi);
            _rippleColor = color;
            _isRightClick = isRightClick;
            _startMs = _clock.ElapsedMilliseconds;
            _active = true;

            RenderFrame(0.0);
            NativeMethods.SetWindowPos(
                Handle,
                NativeMethods.HWND_TOPMOST,
                0, 0, 0, 0,
                NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_SHOWWINDOW);

            if (!_timer.Enabled)
            {
                _timer.Start();
            }
        }

        public void Cancel()
        {
            _active = false;
            _timer.Stop();
            if (!_disposed && Handle != IntPtr.Zero)
            {
                NativeMethods.ShowWindow(Handle, NativeMethods.SW_HIDE);
            }
        }

        private void OnTick(object sender, EventArgs e)
        {
            if (!_active || _disposed)
            {
                Cancel();
                return;
            }

            double elapsed = Math.Max(0.0, _clock.ElapsedMilliseconds - _startMs);
            double progress = elapsed / RippleDurationMs;
            if (progress >= 1.0)
            {
                Cancel();
                return;
            }

            RenderFrame(progress);
        }

        private bool EnsureSurface(int size)
        {
            if (_dibBitmap != null && _memDc != IntPtr.Zero && _hDib != IntPtr.Zero && _surfaceSize == size)
            {
                return true;
            }

            DisposeSurface();

            IntPtr screenDc = IntPtr.Zero;
            try
            {
                screenDc = NativeMethods.GetDC(IntPtr.Zero);
                if (screenDc == IntPtr.Zero)
                {
                    return false;
                }

                _memDc = NativeMethods.CreateCompatibleDC(screenDc);
                if (_memDc == IntPtr.Zero)
                {
                    return false;
                }

                NativeMethods.BITMAPINFOHEADER bmi = new NativeMethods.BITMAPINFOHEADER();
                bmi.biSize = (uint)Marshal.SizeOf(typeof(NativeMethods.BITMAPINFOHEADER));
                bmi.biWidth = size;
                bmi.biHeight = -size;
                bmi.biPlanes = 1;
                bmi.biBitCount = 32;
                bmi.biCompression = NativeMethods.BI_RGB;

                _hDib = NativeMethods.CreateDIBSection(
                    _memDc,
                    ref bmi,
                    NativeMethods.DIB_RGB_COLORS,
                    out _dibBits,
                    IntPtr.Zero,
                    0);

                if (_hDib == IntPtr.Zero || _dibBits == IntPtr.Zero)
                {
                    DisposeSurface();
                    return false;
                }

                _oldBitmap = NativeMethods.SelectObject(_memDc, _hDib);
                _dibBitmap = new Bitmap(size, size, size * 4, PixelFormat.Format32bppPArgb, _dibBits);
                _surfaceSize = size;
                return true;
            }
            catch
            {
                DisposeSurface();
                return false;
            }
            finally
            {
                if (screenDc != IntPtr.Zero)
                {
                    NativeMethods.ReleaseDC(IntPtr.Zero, screenDc);
                }
            }
        }

        private void RenderFrame(double progress)
        {
            if (_dibBitmap == null || _disposed || Handle == IntPtr.Zero)
            {
                return;
            }

            float half = _surfaceSize / 2.0f;
            using (Graphics g = Graphics.FromImage(_dibBitmap))
            {
                g.Clear(Color.Transparent);
                CursorRenderer.DrawClickRipple(g, half, half, _maxRadius, progress, _rippleColor, _isRightClick);
            }

            IntPtr screenDc = IntPtr.Zero;
            try
            {
                screenDc = NativeMethods.GetDC(IntPtr.Zero);
                if (screenDc == IntPtr.Zero)
                {
                    return;
                }

                NativeMethods.POINT dstPoint = new NativeMethods.POINT(_anchorX - (_surfaceSize / 2), _anchorY - (_surfaceSize / 2));
                NativeMethods.SIZE size = new NativeMethods.SIZE(_surfaceSize, _surfaceSize);
                NativeMethods.POINT srcPoint = new NativeMethods.POINT(0, 0);

                NativeMethods.BLENDFUNCTION blend = new NativeMethods.BLENDFUNCTION();
                blend.BlendOp = NativeMethods.AC_SRC_OVER;
                blend.BlendFlags = 0;
                blend.SourceConstantAlpha = 255;
                blend.AlphaFormat = NativeMethods.AC_SRC_ALPHA;

                NativeMethods.UpdateLayeredWindow(
                    Handle,
                    screenDc,
                    ref dstPoint,
                    ref size,
                    _memDc,
                    ref srcPoint,
                    0,
                    ref blend,
                    NativeMethods.ULW_ALPHA);
            }
            finally
            {
                if (screenDc != IntPtr.Zero)
                {
                    NativeMethods.ReleaseDC(IntPtr.Zero, screenDc);
                }
            }
        }

        private void DisposeSurface()
        {
            if (_dibBitmap != null)
            {
                _dibBitmap.Dispose();
                _dibBitmap = null;
            }

            if (_oldBitmap != IntPtr.Zero && _memDc != IntPtr.Zero)
            {
                NativeMethods.SelectObject(_memDc, _oldBitmap);
                _oldBitmap = IntPtr.Zero;
            }

            if (_hDib != IntPtr.Zero)
            {
                NativeMethods.DeleteObject(_hDib);
                _hDib = IntPtr.Zero;
            }

            if (_memDc != IntPtr.Zero)
            {
                NativeMethods.DeleteDC(_memDc);
                _memDc = IntPtr.Zero;
            }

            _dibBits = IntPtr.Zero;
            _surfaceSize = 0;
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _active = false;
            _timer.Stop();
            _timer.Dispose();

            if (Handle != IntPtr.Zero)
            {
                try
                {
                    NativeMethods.ShowWindow(Handle, NativeMethods.SW_HIDE);
                }
                catch
                {
                    // Ignore
                }
                DestroyHandle();
            }

            DisposeSurface();
        }
    }
}
