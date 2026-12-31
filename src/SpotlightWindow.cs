using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ShakeCursor
{
    public sealed class SpotlightWindow : NativeWindow, IDisposable
    {
        private const int DimR = 8;
        private const int DimG = 10;
        private const int DimB = 16;
        private const int MaxAlpha = 148;

        private static readonly int[] VeilLut = BuildVeilLut();
        private static readonly int DimPixel = VeilLut[255];

        private IntPtr _memDc;
        private IntPtr _hDib;
        private IntPtr _oldBitmap;
        private IntPtr _dibBits;
        private int[] _dimRow;
        private int[] _patchRow;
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

        public static int DimColorBgra
        {
            get { return DimPixel; }
        }

        public IntPtr SurfaceBits
        {
            get { return _dibBits; }
        }

        public int SurfaceWidth
        {
            get { return _monWidth; }
        }

        public int SurfaceHeight
        {
            get { return _monHeight; }
        }

        private static int[] BuildVeilLut()
        {
            int[] lut = new int[256];
            lut[0] = 0;
            for (int i = 1; i < 256; i++)
            {
                int a = (MaxAlpha * i + 127) / 255;
                int pr = (DimR * a + 127) / 255;
                int pg = (DimG * a + 127) / 255;
                int pb = (DimB * a + 127) / 255;
                lut[i] = (a << 24) | (pr << 16) | (pg << 8) | pb;
            }
            return lut;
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
            int outerR = (int)Math.Round((115.0 + Math.Max(0.0, cursorScale - 1.0) * 18.0) * safeDpi);
            if (outerR < 96) outerR = 96;
            if (outerR > 360) outerR = 360;
            int innerR = (int)Math.Round(outerR * 0.52);

            int lx = cursorX - _monLeft;
            int ly = cursorY - _monTop;
            Rectangle fullBounds = new Rectangle(0, 0, _monWidth, _monHeight);
            Rectangle newHoleRect = Rectangle.Intersect(
                fullBounds,
                new Rectangle(lx - outerR - 2, ly - outerR - 2, (outerR + 2) * 2 + 1, (outerR + 2) * 2 + 1));

            // Pass 1: bit-exact restore of previous hole rectangle to DimPixel
            if (_hasPrevHole && !_prevHoleRect.IsEmpty)
            {
                int prevLeft = _prevHoleRect.Left;
                int prevWidth = _prevHoleRect.Width;
                int prevBottom = _prevHoleRect.Bottom;
                for (int y = _prevHoleRect.Top; y < prevBottom; y++)
                {
                    IntPtr rowPtr = new IntPtr(_dibBits.ToInt64() + ((long)y * _monWidth + prevLeft) * 4);
                    Marshal.Copy(_dimRow, 0, rowPtr, prevWidth);
                }
            }

            // Pass 2: direct premultiplied BGRA radial cutout with zero GDI+ edge artifacts
            if (!newHoleRect.IsEmpty)
            {
                int rectLeft = newHoleRect.Left;
                int rectTop = newHoleRect.Top;
                int rectRight = newHoleRect.Right;
                int rectBottom = newHoleRect.Bottom;
                int rectWidth = newHoleRect.Width;

                if (_patchRow == null || _patchRow.Length < rectWidth)
                {
                    _patchRow = new int[rectWidth];
                }

                long innerRSq = (long)innerR * innerR;
                long outerRSq = (long)outerR * outerR;
                double dInner = innerR;
                double dOuter = outerR;

                for (int y = rectTop; y < rectBottom; y++)
                {
                    long dy = y - ly;
                    long dySq = dy * dy;
                    int idx = 0;

                    for (int x = rectLeft; x < rectRight; x++)
                    {
                        long dx = x - lx;
                        long distSq = dx * dx + dySq;
                        if (distSq >= outerRSq)
                        {
                            _patchRow[idx] = DimPixel;
                        }
                        else if (distSq <= innerRSq)
                        {
                            _patchRow[idx] = 0;
                        }
                        else
                        {
                            double factor = AnimationStateMachine.ComputeRadialVeilFactor(Math.Sqrt((double)distSq), dInner, dOuter);
                            int lutIndex = (int)Math.Round(factor * 255.0);
                            if (lutIndex < 0) lutIndex = 0;
                            if (lutIndex > 255) lutIndex = 255;
                            _patchRow[idx] = VeilLut[lutIndex];
                        }
                        idx++;
                    }

                    IntPtr rowPtr = new IntPtr(_dibBits.ToInt64() + ((long)y * _monWidth + rectLeft) * 4);
                    Marshal.Copy(_patchRow, 0, rowPtr, rectWidth);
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
            if (_memDc != IntPtr.Zero && _hDib != IntPtr.Zero && _dibBits != IntPtr.Zero &&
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
                _monLeft = monLeft;
                _monTop = monTop;
                _monWidth = monWidth;
                _monHeight = monHeight;
                _prevHoleRect = Rectangle.Empty;
                _hasPrevHole = false;

                _dimRow = new int[monWidth];
                for (int i = 0; i < monWidth; i++)
                {
                    _dimRow[i] = DimPixel;
                }

                for (int y = 0; y < monHeight; y++)
                {
                    IntPtr rowPtr = new IntPtr(_dibBits.ToInt64() + (long)y * monWidth * 4);
                    Marshal.Copy(_dimRow, 0, rowPtr, monWidth);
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
            _dimRow = null;
            _patchRow = null;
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
