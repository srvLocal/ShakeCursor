using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace ShakeCursor
{
    public sealed class OverlayWindow : NativeWindow, IDisposable
    {
        private const double BaseCursorLogicalHeight = 32.0;

        private Bitmap _cachedBitmap;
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

        public void RenderFrame(int cursorX, int cursorY, double scale, double maxScale, double dpiScale, string style)
        {
            if (_disposed || Handle == IntPtr.Zero)
            {
                return;
            }

            double safeDpi = dpiScale > 0.0 ? dpiScale : 1.0;
            double safeScale = Math.Max(1.0, scale);
            double safeMaxScale = Math.Max(safeScale, maxScale);

            double baseHeight = BaseCursorLogicalHeight * safeDpi;
            double actualHeight = baseHeight * safeScale;
            double maxHeight = baseHeight * safeMaxScale;

            int pad = (int)Math.Ceiling(maxHeight * 0.22) + 18;
            int requiredWidth = (int)Math.Ceiling(maxHeight * CursorRenderer.ArrowWidthRatio) + pad * 2;
            int requiredHeight = (int)Math.Ceiling(maxHeight) + pad * 2;

            // Round up to multiples of 64px to avoid frequent bitmap reallocation
            int targetWidth = ((requiredWidth + 63) / 64) * 64;
            int targetHeight = ((requiredHeight + 63) / 64) * 64;

            if (_cachedBitmap == null || _cachedWidth < requiredWidth || _cachedHeight < requiredHeight ||
                _cachedWidth > targetWidth + 128 || _cachedHeight > targetHeight + 128)
            {
                DisposeCachedBitmap();
                _cachedWidth = Math.Max(64, targetWidth);
                _cachedHeight = Math.Max(64, targetHeight);
                _cachedBitmap = new Bitmap(_cachedWidth, _cachedHeight, PixelFormat.Format32bppPArgb);
            }

            using (Graphics g = Graphics.FromImage(_cachedBitmap))
            {
                g.Clear(Color.Transparent);
                CursorRenderer.DrawArrow(g, pad, pad, (float)actualHeight, style);
            }

            IntPtr screenDc = IntPtr.Zero;
            IntPtr memDc = IntPtr.Zero;
            IntPtr hBitmap = IntPtr.Zero;
            IntPtr oldBitmap = IntPtr.Zero;

            try
            {
                screenDc = NativeMethods.GetDC(IntPtr.Zero);
                if (screenDc == IntPtr.Zero)
                {
                    return;
                }

                memDc = NativeMethods.CreateCompatibleDC(screenDc);
                if (memDc == IntPtr.Zero)
                {
                    return;
                }

                hBitmap = _cachedBitmap.GetHbitmap(Color.FromArgb(0));
                oldBitmap = NativeMethods.SelectObject(memDc, hBitmap);

                NativeMethods.POINT dstPoint = new NativeMethods.POINT(cursorX - pad, cursorY - pad);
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
                    memDc,
                    ref srcPoint,
                    0,
                    ref blend,
                    NativeMethods.ULW_ALPHA);
            }
            finally
            {
                if (oldBitmap != IntPtr.Zero && memDc != IntPtr.Zero)
                {
                    NativeMethods.SelectObject(memDc, oldBitmap);
                }
                if (hBitmap != IntPtr.Zero)
                {
                    NativeMethods.DeleteObject(hBitmap);
                }
                if (memDc != IntPtr.Zero)
                {
                    NativeMethods.DeleteDC(memDc);
                }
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

        private void DisposeCachedBitmap()
        {
            if (_cachedBitmap != null)
            {
                _cachedBitmap.Dispose();
                _cachedBitmap = null;
            }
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
