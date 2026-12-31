using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using Microsoft.Win32;

namespace ShakeCursor
{
    public sealed class ThemePalette
    {
        public bool IsDark { get; private set; }
        public Color WindowBg { get; private set; }
        public Color CardBg { get; private set; }
        public Color CardBorder { get; private set; }
        public Color SurfaceSubtle { get; private set; }
        public Color SurfaceHover { get; private set; }
        public Color SurfacePressed { get; private set; }
        public Color PreviewBg { get; private set; }
        public Color PreviewGridDot { get; private set; }
        public Color TextPrimary { get; private set; }
        public Color TextSecondary { get; private set; }
        public Color TextMuted { get; private set; }
        public Color Accent { get; private set; }
        public Color AccentHover { get; private set; }
        public Color AccentPressed { get; private set; }
        public Color AccentSoft { get; private set; }
        public Color DangerSoft { get; private set; }
        public Color DangerText { get; private set; }
        public Color Success { get; private set; }
        public Color SuccessSoft { get; private set; }
        public Color Warning { get; private set; }
        public Color WarningSoft { get; private set; }
        public Color ToggleOffBg { get; private set; }
        public Color ToggleOffBorder { get; private set; }
        public Color ToggleKnob { get; private set; }
        public Color Divider { get; private set; }
        public Color MenuBg { get; private set; }
        public Color MenuBorder { get; private set; }
        public Color MenuHover { get; private set; }

        public static bool IsSystemDarkTheme()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", false))
                {
                    if (key == null)
                    {
                        return true;
                    }

                    object val = key.GetValue("AppsUseLightTheme");
                    if (val is int)
                    {
                        return ((int)val) == 0;
                    }
                }
            }
            catch
            {
                // Default to dark theme on read failure
            }

            return true;
        }

        public static ThemePalette CreateCurrent()
        {
            return IsSystemDarkTheme() ? CreateDark() : CreateLight();
        }

        public static ThemePalette CreateDark()
        {
            ThemePalette p = new ThemePalette();
            p.IsDark = true;
            p.WindowBg = Color.FromArgb(24, 24, 28);
            p.CardBg = Color.FromArgb(34, 34, 40);
            p.CardBorder = Color.FromArgb(50, 50, 59);
            p.SurfaceSubtle = Color.FromArgb(44, 44, 52);
            p.SurfaceHover = Color.FromArgb(54, 54, 64);
            p.SurfacePressed = Color.FromArgb(64, 64, 76);
            p.PreviewBg = Color.FromArgb(28, 28, 34);
            p.PreviewGridDot = Color.FromArgb(44, 44, 54);
            p.TextPrimary = Color.FromArgb(243, 243, 246);
            p.TextSecondary = Color.FromArgb(164, 166, 178);
            p.TextMuted = Color.FromArgb(118, 120, 134);
            p.Accent = Color.FromArgb(59, 130, 246);
            p.AccentHover = Color.FromArgb(82, 148, 250);
            p.AccentPressed = Color.FromArgb(37, 99, 235);
            p.AccentSoft = Color.FromArgb(34, 56, 94);
            p.DangerSoft = Color.FromArgb(68, 34, 38);
            p.DangerText = Color.FromArgb(248, 113, 113);
            p.Success = Color.FromArgb(52, 211, 153);
            p.SuccessSoft = Color.FromArgb(24, 58, 48);
            p.Warning = Color.FromArgb(251, 191, 36);
            p.WarningSoft = Color.FromArgb(64, 50, 22);
            p.ToggleOffBg = Color.FromArgb(46, 46, 54);
            p.ToggleOffBorder = Color.FromArgb(92, 94, 108);
            p.ToggleKnob = Color.FromArgb(245, 245, 248);
            p.Divider = Color.FromArgb(46, 46, 54);
            p.MenuBg = Color.FromArgb(36, 36, 42);
            p.MenuBorder = Color.FromArgb(58, 58, 68);
            p.MenuHover = Color.FromArgb(52, 54, 66);
            return p;
        }

        public static ThemePalette CreateLight()
        {
            ThemePalette p = new ThemePalette();
            p.IsDark = false;
            p.WindowBg = Color.FromArgb(243, 244, 248);
            p.CardBg = Color.FromArgb(255, 255, 255);
            p.CardBorder = Color.FromArgb(224, 226, 234);
            p.SurfaceSubtle = Color.FromArgb(244, 245, 249);
            p.SurfaceHover = Color.FromArgb(234, 236, 244);
            p.SurfacePressed = Color.FromArgb(222, 226, 236);
            p.PreviewBg = Color.FromArgb(240, 242, 248);
            p.PreviewGridDot = Color.FromArgb(216, 220, 232);
            p.TextPrimary = Color.FromArgb(24, 24, 30);
            p.TextSecondary = Color.FromArgb(96, 100, 114);
            p.TextMuted = Color.FromArgb(136, 140, 154);
            p.Accent = Color.FromArgb(37, 99, 235);
            p.AccentHover = Color.FromArgb(59, 130, 246);
            p.AccentPressed = Color.FromArgb(29, 78, 216);
            p.AccentSoft = Color.FromArgb(226, 236, 254);
            p.DangerSoft = Color.FromArgb(254, 232, 232);
            p.DangerText = Color.FromArgb(210, 48, 48);
            p.Success = Color.FromArgb(16, 160, 108);
            p.SuccessSoft = Color.FromArgb(224, 248, 238);
            p.Warning = Color.FromArgb(217, 132, 8);
            p.WarningSoft = Color.FromArgb(254, 242, 216);
            p.ToggleOffBg = Color.FromArgb(228, 230, 238);
            p.ToggleOffBorder = Color.FromArgb(162, 166, 180);
            p.ToggleKnob = Color.FromArgb(255, 255, 255);
            p.Divider = Color.FromArgb(234, 236, 242);
            p.MenuBg = Color.FromArgb(252, 252, 254);
            p.MenuBorder = Color.FromArgb(218, 220, 230);
            p.MenuHover = Color.FromArgb(234, 238, 248);
            return p;
        }

        public static void ApplyWindowChrome(IntPtr hwnd, bool isDark)
        {
            Color border = isDark ? Color.FromArgb(58, 58, 68) : Color.FromArgb(210, 214, 224);
            ApplyWindowChrome(hwnd, isDark, border);
        }

        public static void ApplyWindowChrome(IntPtr hwnd, bool isDark, Color borderColor)
        {
            if (hwnd == IntPtr.Zero)
            {
                return;
            }

            try
            {
                int darkValue = isDark ? 1 : 0;
                NativeMethods.DwmSetWindowAttribute(hwnd, NativeMethods.DWMWA_USE_IMMUTABLE_DARK_MODE, ref darkValue, sizeof(int));
            }
            catch
            {
                // Older Windows builds ignore this attribute
            }

            try
            {
                int roundValue = NativeMethods.DWMWCP_ROUND;
                NativeMethods.DwmSetWindowAttribute(hwnd, NativeMethods.DWMWA_WINDOW_CORNER_PREFERENCE, ref roundValue, sizeof(int));
            }
            catch
            {
                // Older Windows builds ignore this attribute
            }

            try
            {
                // Win32 COLORREF is 0x00BBGGRR
                int colorRef = borderColor.R | (borderColor.G << 8) | (borderColor.B << 16);
                NativeMethods.DwmSetWindowAttribute(hwnd, NativeMethods.DWMWA_BORDER_COLOR, ref colorRef, sizeof(int));
            }
            catch
            {
                // Older Windows builds ignore this attribute
            }
        }

        public static GraphicsPath CreateRoundedRectPath(float x, float y, float width, float height, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            if (width <= 0.0f || height <= 0.0f)
            {
                return path;
            }

            float maxR = Math.Min(width, height) / 2.0f;
            float r = Math.Max(0.0f, Math.Min(radius, maxR));
            if (r <= 0.01f)
            {
                path.AddRectangle(new RectangleF(x, y, width, height));
                return path;
            }

            float d = r * 2.0f;
            path.AddArc(x, y, d, d, 180, 90);
            path.AddArc(x + width - d, y, d, d, 270, 90);
            path.AddArc(x + width - d, y + height - d, d, d, 0, 90);
            path.AddArc(x, y + height - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
