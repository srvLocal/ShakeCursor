using System;
using System.Collections.Generic;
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

        // Zero-DIB solid layered curtain for secondary monitors during Spotlight mode
        private sealed class MonitorDimCurtain : NativeWindow, IDisposable
        {
            private const int WM_ERASEBKGND = 0x0014;
            private readonly IntPtr _brush;
            private int _left;
            private int _top;
            private int _width;
            private int _height;
            private byte _alpha;
            private bool _visible;
            private bool _disposed;

            public MonitorDimCurtain()
            {
                uint colorRef = (uint)(DimR | (DimG << 8) | (DimB << 16));
                _brush = NativeMethods.CreateSolidBrush(colorRef);

                CreateParams cp = new CreateParams();
                cp.Caption = "ShakeCursorSpotlightCurtain";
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

            protected override void WndProc(ref Message m)
            {
                if (m.Msg == WM_ERASEBKGND && _brush != IntPtr.Zero && m.WParam != IntPtr.Zero)
                {
                    NativeMethods.RECT rc;
                    if (NativeMethods.GetClientRect(Handle, out rc))
                    {
                        NativeMethods.FillRect(m.WParam, ref rc, _brush);
                        m.Result = new IntPtr(1);
                        return;
                    }
                }
                base.WndProc(ref m);
            }

            public void ShowAt(int left, int top, int width, int height, byte alpha)
            {
                if (_disposed || Handle == IntPtr.Zero || width <= 0 || height <= 0 || alpha == 0)
                {
                    HideCurtain();
                    return;
                }

                bool boundsChanged = (!_visible || _left != left || _top != top || _width != width || _height != height);
                if (!_visible || _alpha != alpha)
                {
                    NativeMethods.SetLayeredWindowAttributes(Handle, 0, alpha, NativeMethods.LWA_ALPHA);
                    _alpha = alpha;
                }

                if (boundsChanged)
                {
                    NativeMethods.SetWindowPos(
                        Handle,
                        NativeMethods.HWND_TOPMOST,
                        left,
                        top,
                        width,
                        height,
                        NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_SHOWWINDOW);
                    _left = left;
                    _top = top;
                    _width = width;
                    _height = height;
                    _visible = true;
                }
            }

            public void HideCurtain()
            {
                if (!_visible)
                {
                    return;
                }
                _visible = false;
                if (!_disposed && Handle != IntPtr.Zero)
                {
                    try
                    {
                        NativeMethods.ShowWindow(Handle, NativeMethods.SW_HIDE);
                    }
                    catch
                    {
                        // Ignore shutdown hide errors
                    }
                }
            }

            public void Dispose()
            {
                if (_disposed)
                {
                    return;
                }
                _disposed = true;
                _visible = false;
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
                if (_brush != IntPtr.Zero)
                {
                    NativeMethods.DeleteObject(_brush);
                }
            }
        }

        private List<MonitorBounds> _cachedMonitors;
        private readonly List<MonitorDimCurtain> _secondaryCurtains = new List<MonitorDimCurtain>();

        private static readonly int[] Profile1 = new int[] { 58, 190, 58 };
        private static readonly int[] Profile2 = new int[] { 44, 155, 200, 155, 44 };

        private IntPtr _memDc;
        private IntPtr _hDib;
        private IntPtr _oldBitmap;
        private IntPtr _dibBits;
        private int[] _baseRow;
        private int[] _patchRow;
        private int[] _hLineRow;
        private readonly int[] _vStrip = new int[5];
        private int _monLeft;
        private int _monTop;
        private int _monWidth;
        private int _monHeight;
        private bool _surfaceIsDimmed;
        private Rectangle _prevHoleRect;
        private bool _hasPrevHole;
        private bool _hasPrevCrosshair;
        private int _prevCrossTop;
        private int _prevCrossBottom;
        private int _prevCrossLeft;
        private int _prevCrossRight;
        private bool _isVisible;
        private bool _disposed;

        // Dirty-frame skip cache (eliminates redundant pixel writes during stationary Hold)
        private bool _hasLastFrame;
        private int _lastLx;
        private int _lastLy;
        private int _lastOuterR;
        private int _lastGapR;
        private int _lastHalfBand;
        private bool _lastSpotlight;
        private bool _lastCrosshair;
        private int _lastCrosshairArgb;
        private byte _lastConstAlpha;

        public bool IsSpotlightVisible
        {
            get { return _isVisible; }
        }

        public static int DimColorBgra
        {
            get { return DimPixel; }
        }

        public static int BaseColorBgra(bool showSpotlight)
        {
            return showSpotlight ? DimPixel : 0;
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
            return RenderFrame(cursorX, cursorY, dpiScale, opacity, cursorScale, true, false, Color.Empty);
        }

        public bool RenderFrame(
            int cursorX,
            int cursorY,
            double dpiScale,
            double opacity,
            double cursorScale,
            bool showSpotlight,
            bool showCrosshair,
            Color crosshairColor)
        {
            if (_disposed || Handle == IntPtr.Zero || (!showSpotlight && !showCrosshair) || opacity <= 0.01)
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
            if (!EnsureSurface(monLeft, monTop, monWidth, monHeight, showSpotlight, out surfaceRecreated))
            {
                return false;
            }

            double safeDpi = dpiScale > 0.0 ? dpiScale : 1.0;
            int outerR = (int)Math.Round((115.0 + Math.Max(0.0, cursorScale - 1.0) * 18.0) * safeDpi);
            if (outerR < 96) outerR = 96;
            if (outerR > 360) outerR = 360;
            int innerR = (int)Math.Round(outerR * 0.52);

            int gapR = (int)Math.Round((28.0 + Math.Max(0.0, cursorScale - 1.0) * 14.0) * safeDpi);
            if (gapR < 26) gapR = 26;
            if (gapR > 150) gapR = 150;
            int fadeLen = (int)Math.Round(24.0 * safeDpi);
            if (fadeLen < 14) fadeLen = 14;
            int halfBand = safeDpi >= 1.4 ? 2 : 1;

            int lx = cursorX - _monLeft;
            int ly = cursorY - _monTop;
            int crosshairArgb = showCrosshair ? crosshairColor.ToArgb() : 0;

            double clampedOpacity = opacity;
            if (clampedOpacity < 0.0) clampedOpacity = 0.0;
            if (clampedOpacity > 1.0) clampedOpacity = 1.0;
            byte constAlpha = (byte)Math.Round(255.0 * clampedOpacity);

            // Fast path: nothing moved or changed since last uploaded frame
            bool sameGeometry =
                !surfaceRecreated &&
                _hasLastFrame &&
                _lastLx == lx &&
                _lastLy == ly &&
                _lastOuterR == outerR &&
                _lastGapR == gapR &&
                _lastHalfBand == halfBand &&
                _lastSpotlight == showSpotlight &&
                _lastCrosshair == showCrosshair &&
                _lastCrosshairArgb == crosshairArgb;

            if (sameGeometry && _isVisible && constAlpha == _lastConstAlpha)
            {
                return false;
            }

            if (!sameGeometry)
            {
                if (_surfaceIsDimmed != showSpotlight)
                {
                    FillSurfaceWithBase(showSpotlight);
                }

                int basePixel = BaseColorBgra(showSpotlight);
                Rectangle fullBounds = new Rectangle(0, 0, _monWidth, _monHeight);
                Rectangle newHoleRect = showSpotlight
                    ? Rectangle.Intersect(
                        fullBounds,
                        new Rectangle(lx - outerR - 2, ly - outerR - 2, (outerR + 2) * 2 + 1, (outerR + 2) * 2 + 1))
                    : Rectangle.Empty;

                // Pass 1: bit-exact restore of previous crosshair bands and spotlight hole
                if (_hasPrevCrosshair)
                {
                    int hStart = Math.Max(0, _prevCrossTop);
                    int hEnd = Math.Min(_monHeight, _prevCrossBottom);
                    for (int y = hStart; y < hEnd; y++)
                    {
                        IntPtr rowPtr = new IntPtr(_dibBits.ToInt64() + (long)y * _monWidth * 4);
                        Marshal.Copy(_baseRow, 0, rowPtr, _monWidth);
                    }

                    int vStart = Math.Max(0, _prevCrossLeft);
                    int vEnd = Math.Min(_monWidth, _prevCrossRight);
                    int vWidth = vEnd - vStart;
                    if (vWidth > 0)
                    {
                        for (int y = 0; y < _monHeight; y++)
                        {
                            IntPtr rowPtr = new IntPtr(_dibBits.ToInt64() + ((long)y * _monWidth + vStart) * 4);
                            Marshal.Copy(_baseRow, 0, rowPtr, vWidth);
                        }
                    }

                    _hasPrevCrosshair = false;
                }

                if (_hasPrevHole && !_prevHoleRect.IsEmpty)
                {
                    int prevLeft = Math.Max(0, _prevHoleRect.Left);
                    int prevRight = Math.Min(_monWidth, _prevHoleRect.Right);
                    int prevWidth = prevRight - prevLeft;
                    int prevTop = Math.Max(0, _prevHoleRect.Top);
                    int prevBottom = Math.Min(_monHeight, _prevHoleRect.Bottom);
                    if (prevWidth > 0)
                    {
                        for (int y = prevTop; y < prevBottom; y++)
                        {
                            IntPtr rowPtr = new IntPtr(_dibBits.ToInt64() + ((long)y * _monWidth + prevLeft) * 4);
                            Marshal.Copy(_baseRow, 0, rowPtr, prevWidth);
                        }
                    }

                    _hasPrevHole = false;
                    _prevHoleRect = Rectangle.Empty;
                }

                long innerRSq = (long)innerR * innerR;
                long outerRSq = (long)outerR * outerR;
                double dInner = innerR;
                double dOuter = outerR;

                // Pass 2a: direct premultiplied BGRA radial cutout with zero GDI+ edge artifacts
                if (showSpotlight && !newHoleRect.IsEmpty)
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

                    _prevHoleRect = newHoleRect;
                    _hasPrevHole = true;
                }

                // Pass 2b: subtle edge-to-edge crosshair guide lines composited over the current background
                if (showCrosshair)
                {
                    DrawCrosshairBands(
                        lx,
                        ly,
                        gapR,
                        fadeLen,
                        halfBand,
                        showSpotlight,
                        basePixel,
                        innerRSq,
                        outerRSq,
                        dInner,
                        dOuter,
                        crosshairColor);
                }

                _lastLx = lx;
                _lastLy = ly;
                _lastOuterR = outerR;
                _lastGapR = gapR;
                _lastHalfBand = halfBand;
                _lastSpotlight = showSpotlight;
                _lastCrosshair = showCrosshair;
                _lastCrosshairArgb = crosshairArgb;
                _hasLastFrame = true;
            }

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

                _lastConstAlpha = constAlpha;

                UpdateSecondaryCurtains(showSpotlight, constAlpha, _monLeft, _monTop, _monWidth, _monHeight);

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

        private void DrawCrosshairBands(
            int lx,
            int ly,
            int gapR,
            int fadeLen,
            int halfBand,
            bool showSpotlight,
            int basePixel,
            long innerRSq,
            long outerRSq,
            double dInner,
            double dOuter,
            Color crosshairColor)
        {
            if (_hLineRow == null || _hLineRow.Length < _monWidth)
            {
                _hLineRow = new int[_monWidth];
            }

            int[] profile = halfBand == 2 ? Profile2 : Profile1;
            int lineR = crosshairColor.R;
            int lineG = crosshairColor.G;
            int lineB = crosshairColor.B;
            bool isBrightWhite = lineR > 215 && lineG > 215 && lineB > 215;

            int hTop = Math.Max(0, ly - halfBand);
            int hBottom = Math.Min(_monHeight, ly + halfBand + 1);
            int vLeft = Math.Max(0, lx - halfBand);
            int vRight = Math.Min(_monWidth, lx + halfBand + 1);
            int vWidth = vRight - vLeft;

            // Horizontal band
            for (int y = hTop; y < hBottom; y++)
            {
                int offset = y - ly;
                int pIdx = offset + halfBand;
                int baseAlpha = profile[pIdx];
                bool useDarkEdge = isBrightWhite && Math.Abs(offset) == halfBand;
                int cr = useDarkEdge ? 18 : lineR;
                int cg = useDarkEdge ? 18 : lineG;
                int cb = useDarkEdge ? 24 : lineB;
                int effBaseAlpha = useDarkEdge ? 85 : baseAlpha;

                long dy = offset;
                long dySq = dy * dy;

                for (int x = 0; x < _monWidth; x++)
                {
                    long dx = x - lx;
                    int bgPixel = basePixel;
                    if (showSpotlight)
                    {
                        long distSq = dx * dx + dySq;
                        if (distSq <= innerRSq)
                        {
                            bgPixel = 0;
                        }
                        else if (distSq < outerRSq)
                        {
                            double factor = AnimationStateMachine.ComputeRadialVeilFactor(Math.Sqrt((double)distSq), dInner, dOuter);
                            int lutIndex = (int)Math.Round(factor * 255.0);
                            if (lutIndex < 0) lutIndex = 0;
                            if (lutIndex > 255) lutIndex = 255;
                            bgPixel = VeilLut[lutIndex];
                        }
                    }

                    long absDx = dx < 0 ? -dx : dx;
                    if (absDx > gapR)
                    {
                        double tip = AnimationStateMachine.ComputeCrosshairTipFactor((double)absDx, gapR, fadeLen);
                        int a = (int)Math.Round(effBaseAlpha * tip);
                        if (a > 0)
                        {
                            int src = AnimationStateMachine.MakePremulBgra(a, cr, cg, cb);
                            _hLineRow[x] = AnimationStateMachine.CompositePremulBgra(src, bgPixel);
                        }
                        else
                        {
                            _hLineRow[x] = bgPixel;
                        }
                    }
                    else
                    {
                        _hLineRow[x] = bgPixel;
                    }
                }

                IntPtr rowPtr = new IntPtr(_dibBits.ToInt64() + (long)y * _monWidth * 4);
                Marshal.Copy(_hLineRow, 0, rowPtr, _monWidth);
            }

            // Vertical band (strictly disjoint from horizontal band since gapR >= 26 > halfBand)
            if (vWidth > 0)
            {
                for (int y = 0; y < _monHeight; y++)
                {
                    long dy = y - ly;
                    long absDy = dy < 0 ? -dy : dy;
                    if (absDy <= gapR)
                    {
                        continue;
                    }

                    double tip = AnimationStateMachine.ComputeCrosshairTipFactor((double)absDy, gapR, fadeLen);
                    long dySq = dy * dy;

                    for (int x = vLeft; x < vRight; x++)
                    {
                        int offset = x - lx;
                        int pIdx = offset + halfBand;
                        int baseAlpha = profile[pIdx];
                        bool useDarkEdge = isBrightWhite && Math.Abs(offset) == halfBand;
                        int cr = useDarkEdge ? 18 : lineR;
                        int cg = useDarkEdge ? 18 : lineG;
                        int cb = useDarkEdge ? 24 : lineB;
                        int effBaseAlpha = useDarkEdge ? 85 : baseAlpha;

                        long dx = offset;
                        int bgPixel = basePixel;
                        if (showSpotlight)
                        {
                            long distSq = dx * dx + dySq;
                            if (distSq <= innerRSq)
                            {
                                bgPixel = 0;
                            }
                            else if (distSq < outerRSq)
                            {
                                double factor = AnimationStateMachine.ComputeRadialVeilFactor(Math.Sqrt((double)distSq), dInner, dOuter);
                                int lutIndex = (int)Math.Round(factor * 255.0);
                                if (lutIndex < 0) lutIndex = 0;
                                if (lutIndex > 255) lutIndex = 255;
                                bgPixel = VeilLut[lutIndex];
                            }
                        }

                        int a = (int)Math.Round(effBaseAlpha * tip);
                        if (a > 0)
                        {
                            int src = AnimationStateMachine.MakePremulBgra(a, cr, cg, cb);
                            _vStrip[x - vLeft] = AnimationStateMachine.CompositePremulBgra(src, bgPixel);
                        }
                        else
                        {
                            _vStrip[x - vLeft] = bgPixel;
                        }
                    }

                    IntPtr rowPtr = new IntPtr(_dibBits.ToInt64() + ((long)y * _monWidth + vLeft) * 4);
                    Marshal.Copy(_vStrip, 0, rowPtr, vWidth);
                }
            }

            _prevCrossTop = hTop;
            _prevCrossBottom = hBottom;
            _prevCrossLeft = vLeft;
            _prevCrossRight = vRight;
            _hasPrevCrosshair = (hBottom > hTop) || (vWidth > 0);
        }

        private void FillSurfaceWithBase(bool showSpotlight)
        {
            if (_dibBits == IntPtr.Zero || _baseRow == null || _monWidth <= 0 || _monHeight <= 0)
            {
                return;
            }

            int basePixel = BaseColorBgra(showSpotlight);
            for (int i = 0; i < _monWidth; i++)
            {
                _baseRow[i] = basePixel;
            }

            for (int y = 0; y < _monHeight; y++)
            {
                IntPtr rowPtr = new IntPtr(_dibBits.ToInt64() + (long)y * _monWidth * 4);
                Marshal.Copy(_baseRow, 0, rowPtr, _monWidth);
            }

            _surfaceIsDimmed = showSpotlight;
            _prevHoleRect = Rectangle.Empty;
            _hasPrevHole = false;
            _hasPrevCrosshair = false;
            _hasLastFrame = false;
            _cachedMonitors = null;
            DisposeSecondaryCurtains();
        }

        private void UpdateSecondaryCurtains(bool showSpotlight, byte constAlpha, int activeLeft, int activeTop, int activeWidth, int activeHeight)
        {
            if (!showSpotlight || constAlpha == 0)
            {
                HideSecondaryCurtains();
                return;
            }

            if (_cachedMonitors == null)
            {
                _cachedMonitors = MonitorNavigator.GetAllMonitors();
            }

            if (_cachedMonitors == null || _cachedMonitors.Count <= 1)
            {
                HideSecondaryCurtains();
                return;
            }

            byte curtainAlpha = AnimationStateMachine.ComputeSecondaryCurtainAlpha(constAlpha, MaxAlpha);
            int used = 0;
            for (int i = 0; i < _cachedMonitors.Count; i++)
            {
                MonitorBounds m = _cachedMonitors[i];
                int mw = m.Right - m.Left;
                int mh = m.Bottom - m.Top;
                if (m.Left == activeLeft && m.Top == activeTop && mw == activeWidth && mh == activeHeight)
                {
                    continue;
                }

                while (_secondaryCurtains.Count <= used)
                {
                    _secondaryCurtains.Add(new MonitorDimCurtain());
                }

                _secondaryCurtains[used].ShowAt(m.Left, m.Top, mw, mh, curtainAlpha);
                used++;
            }

            for (int i = used; i < _secondaryCurtains.Count; i++)
            {
                _secondaryCurtains[i].HideCurtain();
            }
        }

        private void HideSecondaryCurtains()
        {
            for (int i = 0; i < _secondaryCurtains.Count; i++)
            {
                _secondaryCurtains[i].HideCurtain();
            }
        }

        private void DisposeSecondaryCurtains()
        {
            for (int i = 0; i < _secondaryCurtains.Count; i++)
            {
                _secondaryCurtains[i].Dispose();
            }
            _secondaryCurtains.Clear();
        }

        public void HideSpotlight()
        {
            HideSecondaryCurtains();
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
            _cachedMonitors = null;
            DisposeSurface();
        }

        private bool EnsureSurface(int monLeft, int monTop, int monWidth, int monHeight, bool showSpotlight, out bool recreated)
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
                _baseRow = new int[monWidth];
                FillSurfaceWithBase(showSpotlight);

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
            _baseRow = null;
            _patchRow = null;
            _hLineRow = null;
            _monLeft = 0;
            _monTop = 0;
            _monWidth = 0;
            _monHeight = 0;
            _surfaceIsDimmed = false;
            _prevHoleRect = Rectangle.Empty;
            _hasPrevHole = false;
            _hasPrevCrosshair = false;
            _hasLastFrame = false;
            _cachedMonitors = null;
            DisposeSecondaryCurtains();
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
