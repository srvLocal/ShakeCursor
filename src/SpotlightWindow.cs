using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ShakeCursor
{
    public sealed class SpotlightWindow : NativeWindow, IDisposable
    {
        private static readonly Color DimColor = Color.FromArgb(148, 8, 10, 16);

        private IntPtr _memDc;
        private IntPtr _hDib;
        private IntPtr _oldBitmap;
        private IntPtr _dibBits;
        private Bitmap _dibBitmap;
        private int _monLeft;
        private int _monTop;
        private int _monWidth;
        private int _monHeight;
        private Rectangle _prevHoleRect;
        private bool _hasPrevHole;
        private bool _isVisible;
        private bool _disposed;

        public bool IsSpotlightVisible
        {
            get { return _isVisible; }
        }

        public SpotlightWindow()
        {
            CreateParams cp = new CreateParams();
            cp.Caption = "ShakeCursorSpotlight";
            cp.Style = NativeMethods.WS_POPUP;
            cp.ExStyle =
                NativeMethods.WS_EX_LAYERED |
                NativeMethods.WS_EX_TRANSPARENT |
                NativeMethods.WS_EX_TOPMOST |
                NativeMethods.WS_EX_TOOLWINDOW |
                NativeMethods.WS_EX_NOACTIVATE;
            cp.X = 0;
            cp.Y = 0;
            cp.Width = 64;
            cp.Height = 64;
            cp.Parent = IntPtr.Zero;

            CreateHandle(cp);
            NativeMethods.ShowWindow(Handle, NativeMethods.SW_HIDE);
        }

        public bool RenderFrame(int cursorX, int cursorY, double dpiScale, double opacity, double cursorScale)
        {
            if (_disposed || Handle == IntPtr.Zero || opacity <= 0.01)
            {
                HideSpotlight();
                return false;
            }

            NativeMethods.POINT pt = new NativeMethods.POINT(cursorX, cursorY);
            IntPtr hMon = NativeMethods.MonitorFromPoint(pt, NativeMethods.MONITOR_DEFAULTTONEAREST);
            if (hMon == IntPtr.Zero)
            {
                return false;
            }

            NativeMethods.MONITORINFO mi = new NativeMethods.MONITORINFO();
            mi.cbSize = Marshal.SizeOf(typeof(NativeMethods.MONITORINFO));
            if (!NativeMethods.GetMonitorInfo(hMon, ref mi))
            {
                return false;
            }

            int monLeft = mi.rcMonitor.Left;
            int monTop = mi.rcMonitor.Top;
            int monWidth = mi.rcMonitor.Right - mi.rcMonitor.Left;
            int monHeight = mi.rcMonitor.Bottom - mi.rcMonitor.Top;
            if (monWidth <= 0 || monHeight <= 0)
            {
                return false;
            }

            bool surfaceRecreated = false;
            if (!EnsureSurface(monLeft, monTop, monWidth, monHeight, out surfaceRecreated))
            {
                return false;
            }

            double safeDpi = dpiScale > 0.0 ? dpiScale : 1.0;
            int radius = (int)Math.Round((115.0 + Math.Max(0.0, cursorScale - 1.0) * 18.0) * safeDpi);
            if (radius < 96) radius = 96;
            if (radius > 360) radius = 360;

            int lx = cursorX - _monLeft;
            int ly = cursorY - _monTop;
            Rectangle fullBounds = new Rectangle(0, 0, _monWidth, _monHeight);
            Rectangle newHoleRect = Rectangle.Intersect(
                fullBounds,
                new Rectangle(lx - radius - 2, ly - radius - 2, (radius + 2) * 2, (radius + 2) * 2));

            using (Graphics g = Graphics.FromImage(_dibBitmap))
            {
                g.CompositingMode = CompositingMode.SourceCopy;
                g.SmoothingMode = SmoothingMode.AntiAlias;

                if (_hasPrevHole && !_prevHoleRect.IsEmpty)
                {
                    using (SolidBrush refill = new SolidBrush(DimColor))
                    {
                        g.FillRectangle(refill, _prevHoleRect);
                    }
                }

                if (!newHoleRect.IsEmpty)
                {
                    using (GraphicsPath path = new GraphicsPath())
                    {
                        path.AddEllipse(lx - radius, ly - radius, radius * 2, radius * 2);
                        using (PathGradientBrush pgb = new PathGradientBrush(path))
                        {
                            pgb.CenterPoint = new PointF(lx, ly);
                            ColorBlend blend = new ColorBlend();
                            blend.Colors = new Color[]
                            {
                                DimColor,
                                Color.FromArgb(95, DimColor.R, DimColor.G, DimColor.B),
                                Color.FromArgb(0, 0, 0, 0),
                                Color.FromArgb(0, 0, 0, 0)
                            };
                            blend.Positions = new float[] { 0.0f, 0.18f, 0.48f, 1.0f };
                            pgb.InterpolationColors = blend;
                            g.FillPath(pgb, path);
                        }
                    }
                }
            }

            _prevHoleRect = newHoleRect;
            _hasPrevHole = !newHoleRect.IsEmpty;

            double clampedOpacity = opacity;
            if (clampedOpacity < 0.0) clampedOpacity = 0.0;
            if (clampedOpacity > 1.0) clampedOpacity = 1.0;
            byte constAlpha = (byte)Math.Round(255.0 * clampedOpacity);

            bool zOrderChanged = false;
            IntPtr screenDc = IntPtr.Zero;
            try
            {
                screenDc = NativeMethods.GetDC(IntPtr.Zero);
                if (screenDc == IntPtr.Zero)
                {
                    return false;
                }

                NativeMethods.POINT dstPoint = new NativeMethods.POINT(_monLeft, _monTop);
                NativeMethods.SIZE size = new NativeMethods.SIZE(_monWidth, _monHeight);
                NativeMethods.POINT srcPoint = new NativeMethods.POINT(0, 0);

                NativeMethods.BLENDFUNCTION blendFunc = new NativeMethods.BLENDFUNCTION();
                blendFunc.BlendOp = NativeMethods.AC_SRC_OVER;
                blendFunc.BlendFlags = 0;
                blendFunc.SourceConstantAlpha = constAlpha;
                blendFunc.AlphaFormat = NativeMethods.AC_SRC_ALPHA;

                NativeMethods.UpdateLayeredWindow(
                    Handle,
                    screenDc,
                    ref dstPoint,
                    ref size,
                    _memDc,
                    ref srcPoint,
                    0,
                    ref blendFunc,
                    NativeMethods.ULW_ALPHA);

                if (!_isVisible || surfaceRecreated)
                {
                    NativeMethods.SetWindowPos(
                        Handle,
                        NativeMethods.HWND_TOPMOST,
                        0,
                        0,
                        0,
                        0,
                        NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_SHOWWINDOW);
                    _isVisible = true;
                    zOrderChanged = true;
                }
            }
            finally
            {
                if (screenDc != IntPtr.Zero)
                {
                    NativeMethods.ReleaseDC(IntPtr.Zero, screenDc);
                }
            }

            return zOrderChanged;
        }

        public void HideSpotlight()
        {
            if (!_isVisible && Handle == IntPtr.Zero)
            {
                return;
            }

            _isVisible = false;
            if (!_disposed && Handle != IntPtr.Zero)
            {
                try
                {
                    NativeMethods.ShowWindow(Handle, NativeMethods.SW_HIDE);
                }
                catch
                {
                    // Ignore hide failures on shutdown
                }
            }
        }

        public void ResetCache()
        {
            HideSpotlight();
            DisposeSurface();
        }

        private bool EnsureSurface(int monLeft, int monTop, int monWidth, int monHeight, out bool recreated)
        {
            recreated = false;
            if (_dibBitmap != null && _memDc != IntPtr.Zero && _hDib != IntPtr.Zero &&
                _monLeft == monLeft && _monTop == monTop &&
                _monWidth == monWidth && _monHeight == monHeight)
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
                bmi.biWidth = monWidth;
                bmi.biHeight = -monHeight;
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
                _dibBitmap = new Bitmap(monWidth, monHeight, monWidth * 4, PixelFormat.Format32bppPArgb, _dibBits);
                _monLeft = monLeft;
                _monTop = monTop;
                _monWidth = monWidth;
                _monHeight = monHeight;
                _prevHoleRect = Rectangle.Empty;
                _hasPrevHole = false;

                using (Graphics g = Graphics.FromImage(_dibBitmap))
                {
                    g.CompositingMode = CompositingMode.SourceCopy;
                    using (SolidBrush bg = new SolidBrush(DimColor))
                    {
                        g.FillRectangle(bg, 0, 0, _monWidth, _monHeight);
                    }
                }

                recreated = true;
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
            _monLeft = 0;
            _monTop = 0;
            _monWidth = 0;
            _monHeight = 0;
            _prevHoleRect = Rectangle.Empty;
            _hasPrevHole = false;
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _isVisible = false;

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
