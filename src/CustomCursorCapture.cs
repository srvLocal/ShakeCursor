using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace ShakeCursor
{
    public sealed class CapturedCursor : IDisposable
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

        public CapturedCursor(Bitmap image, float hotspotRatioX, float hotspotRatioY, float aspectRatio)
        {
            _image = image;
            HotspotRatioX = hotspotRatioX;
            HotspotRatioY = hotspotRatioY;
            AspectRatio = aspectRatio > 0.05f ? aspectRatio : 1.0f;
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

    public static class CustomCursorCapture
    {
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

        public static bool HasCustomUserCursor()
        {
            string path = GetConfiguredArrowCursorPath();
            if (string.IsNullOrEmpty(path))
            {
                return false;
            }

            string fileName = Path.GetFileName(path);
            if (string.Equals(fileName, "aero_arrow.cur", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(fileName, "aero_arrow_l.cur", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(fileName, "aero_arrow_xl.cur", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            return File.Exists(path);
        }

        public static CapturedCursor CaptureActiveCursor()
        {
            try
            {
                NativeMethods.CURSORINFO info = new NativeMethods.CURSORINFO();
                info.cbSize = Marshal.SizeOf(typeof(NativeMethods.CURSORINFO));
                if (!NativeMethods.GetCursorInfo(ref info) || info.hCursor == IntPtr.Zero)
                {
                    return CapturePreviewCursor();
                }

                // When the active cursor is the standard arrow and user configured a .cur file,
                // prefer loading the highest-resolution embedded frame for razor-sharp scaling.
                IntPtr defaultArrow = NativeMethods.LoadCursor(IntPtr.Zero, new IntPtr(NativeMethods.IDC_ARROW));
                if (info.hCursor == defaultArrow)
                {
                    string path = GetConfiguredArrowCursorPath();
                    if (!string.IsNullOrEmpty(path) && File.Exists(path) &&
                        path.EndsWith(".cur", StringComparison.OrdinalIgnoreCase))
                    {
                        CapturedCursor hiRes = TryLoadFromFile(path);
                        if (hiRes != null)
                        {
                            return hiRes;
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
            try
            {
                string path = GetConfiguredArrowCursorPath();
                if (!string.IsNullOrEmpty(path) && File.Exists(path))
                {
                    CapturedCursor fromFile = TryLoadFromFile(path);
                    if (fromFile != null)
                    {
                        return fromFile;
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

        private static CapturedCursor TryLoadFromFile(string path)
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
                        CapturedCursor result = BuildCapturedCursor(hLoaded);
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
                return BuildCapturedCursor(hCopy);
            }
            finally
            {
                NativeMethods.DestroyIcon(hCopy);
            }
        }

        private static CapturedCursor BuildCapturedCursor(IntPtr hIcon)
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
                return new CapturedCursor(argb, ratioX, ratioY, aspect);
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
