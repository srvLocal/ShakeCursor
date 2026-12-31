using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace ShakeCursor
{
    public enum UserCursorMode
    {
        StandardWhite,
        CustomFile,
        AccessibilityStyled
    }

    public sealed class CursorFrame : IDisposable
    {
        private Bitmap _image;
        private bool _disposed;

        public Bitmap Image
        {
            get { return _image; }
        }

        public float HotspotRatioX { get; private set; }
        public float HotspotRatioY { get; private set; }
        public float AspectRatio { get; private set; }
        public bool IsPixelArt { get; private set; }

        public CursorFrame(Bitmap image, float hotspotRatioX, float hotspotRatioY, float aspectRatio, bool isPixelArt)
        {
            _image = image;
            HotspotRatioX = hotspotRatioX;
            HotspotRatioY = hotspotRatioY;
            AspectRatio = aspectRatio > 0.05f ? aspectRatio : 1.0f;
            IsPixelArt = isPixelArt;
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            if (_image != null)
            {
                _image.Dispose();
                _image = null;
            }
        }
    }

    public sealed class CapturedCursor : IDisposable
    {
        private CursorFrame[] _frames;
        private readonly int[] _stepFrameIndices;
        private readonly int[] _stepDurationsMs;
        private readonly bool _isCacheManaged;
        private bool _disposed;

        public CursorFrame PrimaryFrame
        {
            get { return (_frames != null && _frames.Length > 0) ? _frames[0] : null; }
        }

        public Bitmap Image
        {
            get { CursorFrame f = PrimaryFrame; return f != null ? f.Image : null; }
        }

        public float HotspotRatioX
        {
            get { CursorFrame f = PrimaryFrame; return f != null ? f.HotspotRatioX : 0.0f; }
        }

        public float HotspotRatioY
        {
            get { CursorFrame f = PrimaryFrame; return f != null ? f.HotspotRatioY : 0.0f; }
        }

        public float AspectRatio
        {
            get { CursorFrame f = PrimaryFrame; return f != null ? f.AspectRatio : 1.0f; }
        }

        public bool IsPixelArt
        {
            get { CursorFrame f = PrimaryFrame; return f != null && f.IsPixelArt; }
        }

        public bool IsAnimated
        {
            get { return _frames != null && _frames.Length > 1 && _stepDurationsMs != null && _stepDurationsMs.Length > 1; }
        }

        public CapturedCursor(Bitmap image, float hotspotRatioX, float hotspotRatioY, float aspectRatio, bool isPixelArt)
            : this(new CursorFrame[] { new CursorFrame(image, hotspotRatioX, hotspotRatioY, aspectRatio, isPixelArt) }, null, null, false)
        {
        }

        public CapturedCursor(CursorFrame[] frames, int[] stepFrameIndices, int[] stepDurationsMs, bool isCacheManaged)
        {
            _frames = frames;
            _stepFrameIndices = stepFrameIndices;
            _stepDurationsMs = stepDurationsMs;
            _isCacheManaged = isCacheManaged;
        }

        public CursorFrame GetFrameAt(long elapsedMs)
        {
            if (_frames == null || _frames.Length == 0)
            {
                return null;
            }

            if (!IsAnimated)
            {
                return _frames[0];
            }

            int stepIdx = AniCursorParser.GetStepIndexAtMs(_stepDurationsMs, elapsedMs);
            int frameIdx = (_stepFrameIndices != null && stepIdx >= 0 && stepIdx < _stepFrameIndices.Length)
                ? _stepFrameIndices[stepIdx]
                : (stepIdx % _frames.Length);

            if (frameIdx < 0 || frameIdx >= _frames.Length)
            {
                frameIdx = 0;
            }

            return _frames[frameIdx];
        }

        public void Dispose()
        {
            if (_isCacheManaged)
            {
                return;
            }

            DisposeForce();
        }

        internal void DisposeForce()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            if (_frames != null)
            {
                for (int i = 0; i < _frames.Length; i++)
                {
                    if (_frames[i] != null)
                    {
                        _frames[i].Dispose();
                        _frames[i] = null;
                    }
                }
                _frames = null;
            }
        }
    }

    public static class CustomCursorCapture
    {
        private static readonly object AniCacheLock = new object();
        private static string _cachedAniPath;
        private static long _cachedAniTicks;
        private static CapturedCursor _cachedAniCursor;

        public static void ClearCache()
        {
            lock (AniCacheLock)
            {
                if (_cachedAniCursor != null)
                {
                    _cachedAniCursor.DisposeForce();
                    _cachedAniCursor = null;
                }
                _cachedAniPath = null;
                _cachedAniTicks = 0;
            }
        }

        public static UserCursorMode ClassifyCursorMode(string configuredArrowPath, int accessibilityCursorType)
        {
            if (accessibilityCursorType >= 2)
            {
                return UserCursorMode.AccessibilityStyled;
            }

            if (string.IsNullOrWhiteSpace(configuredArrowPath))
            {
                return UserCursorMode.StandardWhite;
            }

            string normalized = configuredArrowPath.Trim().Trim('"');
            if (normalized.Length == 0)
            {
                return UserCursorMode.StandardWhite;
            }

            string fileName = Path.GetFileName(normalized);
            if (string.Equals(fileName, "aero_arrow.cur", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(fileName, "aero_arrow_l.cur", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(fileName, "aero_arrow_xl.cur", StringComparison.OrdinalIgnoreCase))
            {
                return UserCursorMode.StandardWhite;
            }

            return UserCursorMode.CustomFile;
        }

        public static string GetConfiguredArrowCursorPath()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Control Panel\Cursors", false))
                {
                    if (key == null)
                    {
                        return null;
                    }

                    object raw = key.GetValue("Arrow");
                    if (raw == null)
                    {
                        return null;
                    }

                    string path = raw.ToString().Trim().Trim('"');
                    if (path.Length == 0)
                    {
                        return null;
                    }

                    return Environment.ExpandEnvironmentVariables(path);
                }
            }
            catch
            {
                return null;
            }
        }

        public static int GetAccessibilityCursorType()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Accessibility", false))
                {
                    if (key == null)
                    {
                        return 0;
                    }

                    object raw = key.GetValue("CursorType");
                    if (raw is int)
                    {
                        return (int)raw;
                    }
                    if (raw != null)
                    {
                        int parsed;
                        if (int.TryParse(raw.ToString(), out parsed))
                        {
                            return parsed;
                        }
                    }
                }
            }
            catch
            {
                // Ignore registry read failure
            }

            return 0;
        }

        public static int GetCursorBaseSize()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Control Panel\Cursors", false))
                {
                    if (key != null)
                    {
                        object raw = key.GetValue("CursorBaseSize");
                        if (raw is int)
                        {
                            int size = (int)raw;
                            if (size < 24) return 24;
                            if (size > 128) return 128;
                            return size;
                        }
                    }
                }
            }
            catch
            {
                // Fallback to standard 32px
            }

            return 32;
        }

        public static UserCursorMode DetectUserCursorMode()
        {
            string path = GetConfiguredArrowCursorPath();
            int cursorType = GetAccessibilityCursorType();
            UserCursorMode mode = ClassifyCursorMode(path, cursorType);

            if (mode == UserCursorMode.CustomFile)
            {
                if (string.IsNullOrEmpty(path) || !File.Exists(path))
                {
                    return UserCursorMode.StandardWhite;
                }
            }

            return mode;
        }

        public static bool HasCustomUserCursor()
        {
            return DetectUserCursorMode() != UserCursorMode.StandardWhite;
        }

        public static CapturedCursor CaptureActiveCursor()
        {
            return CaptureActiveCursor(DetectUserCursorMode());
        }

        public static CapturedCursor CaptureActiveCursor(UserCursorMode mode)
        {
            try
            {
                NativeMethods.CURSORINFO info = new NativeMethods.CURSORINFO();
                info.cbSize = Marshal.SizeOf(typeof(NativeMethods.CURSORINFO));
                if (!NativeMethods.GetCursorInfo(ref info) || info.hCursor == IntPtr.Zero)
                {
                    return CapturePreviewCursor(mode);
                }

                if (mode == UserCursorMode.AccessibilityStyled)
                {
                    return CaptureFromHandle(info.hCursor);
                }

                if (mode == UserCursorMode.CustomFile)
                {
                    IntPtr defaultArrow = NativeMethods.LoadCursor(IntPtr.Zero, new IntPtr(NativeMethods.IDC_ARROW));
                    if (info.hCursor == defaultArrow)
                    {
                        string path = GetConfiguredArrowCursorPath();
                        if (!string.IsNullOrEmpty(path) && File.Exists(path))
                        {
                            if (path.EndsWith(".ani", StringComparison.OrdinalIgnoreCase))
                            {
                                CapturedCursor ani = TryLoadAniFromFile(path);
                                if (ani != null)
                                {
                                    return ani;
                                }
                            }
                            else if (path.EndsWith(".cur", StringComparison.OrdinalIgnoreCase))
                            {
                                CapturedCursor hiRes = TryLoadFromFile(path);
                                if (hiRes != null)
                                {
                                    return hiRes;
                                }
                            }
                        }
                    }
                }

                return CaptureFromHandle(info.hCursor);
            }
            catch
            {
                return null;
            }
        }

        public static CapturedCursor CapturePreviewCursor()
        {
            return CapturePreviewCursor(DetectUserCursorMode());
        }

        public static CapturedCursor CapturePreviewCursor(UserCursorMode mode)
        {
            try
            {
                if (mode == UserCursorMode.AccessibilityStyled)
                {
                    IntPtr hStyled = NativeMethods.LoadCursor(IntPtr.Zero, new IntPtr(NativeMethods.IDC_ARROW));
                    if (hStyled != IntPtr.Zero)
                    {
                        return CaptureFromHandle(hStyled);
                    }
                }

                if (mode == UserCursorMode.CustomFile)
                {
                    string path = GetConfiguredArrowCursorPath();
                    if (!string.IsNullOrEmpty(path) && File.Exists(path))
                    {
                        if (path.EndsWith(".ani", StringComparison.OrdinalIgnoreCase))
                        {
                            CapturedCursor ani = TryLoadAniFromFile(path);
                            if (ani != null)
                            {
                                return ani;
                            }
                        }

                        CapturedCursor fromFile = TryLoadFromFile(path);
                        if (fromFile != null)
                        {
                            return fromFile;
                        }
                    }
                }

                IntPtr hArrow = NativeMethods.LoadCursor(IntPtr.Zero, new IntPtr(NativeMethods.IDC_ARROW));
                if (hArrow != IntPtr.Zero)
                {
                    return CaptureFromHandle(hArrow);
                }
            }
            catch
            {
                // Ignore preview capture failures
            }

            return null;
        }

        private static CapturedCursor TryLoadAniFromFile(string path)
        {
            try
            {
                FileInfo fi = new FileInfo(path);
                if (!fi.Exists || fi.Length <= 0 || fi.Length > 8 * 1024 * 1024)
                {
                    return null;
                }

                long ticks = fi.LastWriteTimeUtc.Ticks;
                lock (AniCacheLock)
                {
                    if (_cachedAniCursor != null &&
                        string.Equals(_cachedAniPath, path, StringComparison.OrdinalIgnoreCase) &&
                        _cachedAniTicks == ticks)
                    {
                        return _cachedAniCursor;
                    }
                }

                byte[] bytes = File.ReadAllBytes(path);
                ParsedAniData parsed = AniCursorParser.Parse(bytes);
                if (parsed == null || parsed.IconBlobs.Count == 0)
                {
                    return null;
                }

                List<CursorFrame> frames = new List<CursorFrame>(parsed.IconBlobs.Count);
                for (int i = 0; i < parsed.IconBlobs.Count; i++)
                {
                    string tempCur = Path.Combine(Path.GetTempPath(), "sc_ani_" + Guid.NewGuid().ToString("N") + ".cur");
                    try
                    {
                        File.WriteAllBytes(tempCur, parsed.IconBlobs[i]);
                        CursorFrame frame = LoadSingleFrameFromFile(tempCur);
                        if (frame != null)
                        {
                            frames.Add(frame);
                        }
                    }
                    finally
                    {
                        try
                        {
                            if (File.Exists(tempCur))
                            {
                                File.Delete(tempCur);
                            }
                        }
                        catch
                        {
                            // Ignore temp cleanup races
                        }
                    }
                }

                if (frames.Count == 0)
                {
                    return null;
                }

                // Remap step indices safely if any individual frame failed to decode
                int[] validIndices = parsed.StepFrameIndices;
                for (int i = 0; i < validIndices.Length; i++)
                {
                    if (validIndices[i] < 0 || validIndices[i] >= frames.Count)
                    {
                        validIndices[i] = i % frames.Count;
                    }
                }

                CapturedCursor aniCursor = new CapturedCursor(frames.ToArray(), validIndices, parsed.StepDurationsMs, true);
                lock (AniCacheLock)
                {
                    if (_cachedAniCursor != null)
                    {
                        _cachedAniCursor.DisposeForce();
                    }
                    _cachedAniPath = path;
                    _cachedAniTicks = ticks;
                    _cachedAniCursor = aniCursor;
                }

                return aniCursor;
            }
            catch (Exception ex)
            {
                AppLogger.LogError("TryLoadAniFromFile", ex);
                return null;
            }
        }

        private static CapturedCursor TryLoadFromFile(string path)
        {
            CursorFrame frame = LoadSingleFrameFromFile(path);
            if (frame == null)
            {
                return null;
            }

            return new CapturedCursor(new CursorFrame[] { frame }, null, null, false);
        }

        private static CursorFrame LoadSingleFrameFromFile(string path)
        {
            int[] preferredSizes = new int[] { 128, 64, 0 };
            for (int i = 0; i < preferredSizes.Length; i++)
            {
                int sz = preferredSizes[i];
                IntPtr hLoaded = NativeMethods.LoadImageW(
                    IntPtr.Zero,
                    path,
                    NativeMethods.IMAGE_CURSOR,
                    sz,
                    sz,
                    NativeMethods.LR_LOADFROMFILE);
                if (hLoaded != IntPtr.Zero)
                {
                    try
                    {
                        CursorFrame result = BuildCursorFrame(hLoaded);
                        if (result != null)
                        {
                            return result;
                        }
                    }
                    finally
                    {
                        NativeMethods.DestroyIcon(hLoaded);
                    }
                }
            }

            return null;
        }

        private static CapturedCursor CaptureFromHandle(IntPtr hCursor)
        {
            IntPtr hCopy = NativeMethods.CopyIcon(hCursor);
            if (hCopy == IntPtr.Zero)
            {
                return null;
            }

            try
            {
                CursorFrame frame = BuildCursorFrame(hCopy);
                if (frame == null)
                {
                    return null;
                }

                return new CapturedCursor(new CursorFrame[] { frame }, null, null, false);
            }
            finally
            {
                NativeMethods.DestroyIcon(hCopy);
            }
        }

        public static bool IsPixelArtBitmap(Bitmap bmp)
        {
            if (bmp == null || bmp.Width <= 0 || bmp.Height <= 0 || bmp.Width > 48 || bmp.Height > 48)
            {
                return false;
            }

            HashSet<int> uniqueColors = new HashSet<int>();
            int opaquePixels = 0;
            int fringePixels = 0;

            for (int y = 0; y < bmp.Height; y++)
            {
                for (int x = 0; x < bmp.Width; x++)
                {
                    Color c = bmp.GetPixel(x, y);
                    if (c.A >= 250)
                    {
                        opaquePixels++;
                        int rgb = (c.R << 16) | (c.G << 8) | c.B;
                        uniqueColors.Add(rgb);
                        if (uniqueColors.Count > 24)
                        {
                            return false;
                        }
                    }
                    else if (c.A > 15 && c.A < 245)
                    {
                        fringePixels++;
                    }
                }
            }

            if (opaquePixels < 12 || uniqueColors.Count > 16)
            {
                return false;
            }

            double fringeRatio = fringePixels / (double)Math.Max(1, opaquePixels + fringePixels);
            return fringeRatio < 0.06;
        }

        private static CursorFrame BuildCursorFrame(IntPtr hIcon)
        {
            NativeMethods.ICONINFO iconInfo;
            if (!NativeMethods.GetIconInfo(hIcon, out iconInfo))
            {
                return null;
            }

            int hotX = iconInfo.xHotspot;
            int hotY = iconInfo.yHotspot;

            if (iconInfo.hbmColor != IntPtr.Zero)
            {
                NativeMethods.DeleteObject(iconInfo.hbmColor);
            }
            if (iconInfo.hbmMask != IntPtr.Zero)
            {
                NativeMethods.DeleteObject(iconInfo.hbmMask);
            }

            using (Icon icon = Icon.FromHandle(hIcon))
            {
                Bitmap raw = null;
                try
                {
                    raw = icon.ToBitmap();
                }
                catch
                {
                    raw = null;
                }

                if (raw == null || raw.Width <= 0 || raw.Height <= 0)
                {
                    if (raw != null)
                    {
                        raw.Dispose();
                    }
                    return null;
                }

                Bitmap argb = new Bitmap(raw.Width, raw.Height, PixelFormat.Format32bppArgb);
                using (Graphics g = Graphics.FromImage(argb))
                {
                    g.Clear(Color.Transparent);
                    g.DrawImageUnscaled(raw, 0, 0);
                }
                raw.Dispose();

                float ratioX = ClampRatio(hotX / (float)argb.Width);
                float ratioY = ClampRatio(hotY / (float)argb.Height);
                float aspect = argb.Width / (float)argb.Height;
                bool isPixelArt = IsPixelArtBitmap(argb);
                return new CursorFrame(argb, ratioX, ratioY, aspect, isPixelArt);
            }
        }

        private static float ClampRatio(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
            {
                return 0.0f;
            }
            if (value < 0.0f)
            {
                return 0.0f;
            }
            if (value > 1.0f)
            {
                return 1.0f;
            }
            return value;
        }
    }
}
