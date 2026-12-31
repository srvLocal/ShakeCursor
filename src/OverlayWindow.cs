using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ShakeCursor
{
    public sealed class OverlayWindow : NativeWindow, IDisposable
    {
        private const double BaseCursorLogicalHeight = 32.0;

        // Persistent top-down 32-bit premultiplied ARGB DIBSection surface
        // Eliminates per-frame GetHbitmap() / CreateCompatibleDC() / DeleteObject() overhead.
        private IntPtr _memDc;
        private IntPtr _hDib;
        private IntPtr _oldBitmap;
        private IntPtr _dibBits;
        private Bitmap _dibBitmap;
        private int _cachedWidth;
        private int _cachedHeight;
        private bool _isVisible;
        private bool _disposed;

        public bool IsOverlayVisible
        {
            get { return _isVisible; }
        }

        public OverlayWindow()
        {
            CreateParams cp = new CreateParams();
            cp.Caption = "ShakeCursorOverlay";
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

        private bool EnsureSurface(int width, int height)
        {
            if (_dibBitmap != null && _memDc != IntPtr.Zero && _hDib != IntPtr.Zero &&
                _cachedWidth == width && _cachedHeight == height)
            {
                return true;
            }

            DisposeCachedBitmap();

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
                bmi.biWidth = width;
                // Negative height creates a top-down DIB matching GDI+ Bitmap coordinates
                bmi.biHeight = -height;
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
                    DisposeCachedBitmap();
                    return false;
                }

                _oldBitmap = NativeMethods.SelectObject(_memDc, _hDib);
                _dibBitmap = new Bitmap(width, height, width * 4, PixelFormat.Format32bppPArgb, _dibBits);
                _cachedWidth = width;
                _cachedHeight = height;
                return true;
            }
            catch
            {
                DisposeCachedBitmap();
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

        public void RenderFrame(
            int cursorX,
            int cursorY,
            double scale,
            double maxScale,
            double dpiScale,
            CapturedCursor captured,
            int baseCursorPx,
            long animElapsedMs,
            bool showLocateRing,
            double pulseProgress,
            Color ringAccentColor)
        {
            if (_disposed || Handle == IntPtr.Zero)
            {
                return;
            }

            double safeDpi = dpiScale > 0.0 ? dpiScale : 1.0;
            double safeScale = Math.Max(1.0, scale);
            double safeMaxScale = Math.Max(safeScale, maxScale);
            double safeBasePx = baseCursorPx >= 24 && baseCursorPx <= 128 ? baseCursorPx : BaseCursorLogicalHeight;

            double baseHeight = safeBasePx * safeDpi;
            double actualHeight = baseHeight * safeScale;
            double maxHeight = baseHeight * safeMaxScale;

            CursorFrame activeFrame = captured != null ? captured.GetFrameAt(animElapsedMs) : null;
            bool useCaptured = activeFrame != null && activeFrame.Image != null;

            int shadowMargin = (int)Math.Ceiling(maxHeight * 0.22) + 18;
            bool drawRing = showLocateRing && pulseProgress < 1.0;
            float ringMaxRadius = (float)(60.0 * safeDpi);
            int ringMargin = drawRing ? ((int)Math.Ceiling(ringMaxRadius) + 14) : 0;

            int padLeft;
            int padTop;
            int padRight;
            int padBottom;
            int requiredWidth;
            int requiredHeight;

            if (useCaptured)
            {
                double maxW = maxHeight * activeFrame.AspectRatio;
                int leftExtent = (int)Math.Ceiling(maxW * activeFrame.HotspotRatioX);
                int rightExtent = (int)Math.Ceiling(maxW * (1.0 - activeFrame.HotspotRatioX));
                int topExtent = (int)Math.Ceiling(maxHeight * activeFrame.HotspotRatioY);
                int bottomExtent = (int)Math.Ceiling(maxHeight * (1.0 - activeFrame.HotspotRatioY));

                padLeft = Math.Max(leftExtent + shadowMargin, ringMargin);
                padTop = Math.Max(topExtent + shadowMargin, ringMargin);
                padRight = Math.Max(rightExtent + shadowMargin, ringMargin);
                padBottom = Math.Max(bottomExtent + shadowMargin, ringMargin);
                requiredWidth = padLeft + padRight;
                requiredHeight = padTop + padBottom;
            }
            else
            {
                padLeft = Math.Max(shadowMargin, ringMargin);
                padTop = Math.Max(shadowMargin, ringMargin);
                padRight = Math.Max((int)Math.Ceiling(maxHeight * CursorRenderer.ArrowWidthRatio) + shadowMargin, ringMargin);
                padBottom = Math.Max((int)Math.Ceiling(maxHeight) + shadowMargin, ringMargin);
                requiredWidth = padLeft + padRight;
                requiredHeight = padTop + padBottom;
            }

            int targetWidth = Math.Max(64, ((requiredWidth + 63) / 64) * 64);
            int targetHeight = Math.Max(64, ((requiredHeight + 63) / 64) * 64);

            int allocWidth = _cachedWidth;
            int allocHeight = _cachedHeight;
            if (_dibBitmap == null || _cachedWidth < requiredWidth || _cachedHeight < requiredHeight ||
                _cachedWidth > targetWidth + 128 || _cachedHeight > targetHeight + 128)
            {
                allocWidth = targetWidth;
                allocHeight = targetHeight;
            }

            if (!EnsureSurface(allocWidth, allocHeight))
            {
                return;
            }

            using (Graphics g = Graphics.FromImage(_dibBitmap))
            {
                g.Clear(Color.Transparent);
                if (drawRing)
                {
                    CursorRenderer.DrawLocateRing(g, padLeft, padTop, ringMaxRadius, pulseProgress, ringAccentColor);
                }

                if (useCaptured)
                {
                    CursorRenderer.DrawCapturedCursor(g, padLeft, padTop, (float)actualHeight, activeFrame);
                }
                else
                {
                    CursorRenderer.DrawArrow(g, padLeft, padTop, (float)actualHeight, "Windows");
                }
            }

            IntPtr screenDc = IntPtr.Zero;
            try
            {
                screenDc = NativeMethods.GetDC(IntPtr.Zero);
                if (screenDc == IntPtr.Zero)
                {
                    return;
                }

                NativeMethods.POINT dstPoint = new NativeMethods.POINT(cursorX - padLeft, cursorY - padTop);
                NativeMethods.SIZE size = new NativeMethods.SIZE(_cachedWidth, _cachedHeight);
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

        public void ShowNoActivate()
        {
            if (_disposed || Handle == IntPtr.Zero)
            {
                return;
            }

            NativeMethods.SetWindowPos(
                Handle,
                NativeMethods.HWND_TOPMOST,
                0, 0, 0, 0,
                NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_SHOWWINDOW);
            _isVisible = true;
        }

        public void HideOverlay()
        {
            if (_disposed || Handle == IntPtr.Zero)
            {
                return;
            }

            NativeMethods.ShowWindow(Handle, NativeMethods.SW_HIDE);
            _isVisible = false;
        }

        public void ResetCache()
        {
            DisposeCachedBitmap();
        }

        private void DisposeCachedBitmap()
        {
            // Dispose managed Bitmap wrapper BEFORE releasing the underlying DIB section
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
            _cachedWidth = 0;
            _cachedHeight = 0;
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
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

            DisposeCachedBitmap();
        }
    }
}
