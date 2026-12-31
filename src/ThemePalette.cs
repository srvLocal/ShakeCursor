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
        public Color AccentText { get; private set; }
        public Color CardTopSheen { get; private set; }
        public Color IconTileBg { get; private set; }
        public Color RawSystemAccent { get; private set; }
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

        public static Color? TryReadSystemAccentColor()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\DWM", false))
                {
                    if (key == null)
                    {
                        return null;
                    }

                    object raw = key.GetValue("AccentColor");
                    if (raw is int)
                    {
                        uint abgr = unchecked((uint)(int)raw);
                        int r = (int)(abgr & 0xFF);
                        int g = (int)((abgr >> 8) & 0xFF);
                        int b = (int)((abgr >> 16) & 0xFF);
                        return Color.FromArgb(255, r, g, b);
                    }
                }
            }
            catch
            {
                // Ignore registry read failure
            }

            return null;
        }

        public static void DeriveAccentColors(
            Color baseColor,
            bool isDark,
            out Color accent,
            out Color hover,
            out Color pressed,
            out Color soft)
        {
            double h;
            double s;
            double l;
            RgbToHsl(baseColor, out h, out s, out l);

            // Fall back to crisp Fluent blue if system accent is grayscale
            if (s < 0.12)
            {
                if (isDark)
                {
                    accent = Color.FromArgb(59, 130, 246);
                    hover = Color.FromArgb(82, 148, 250);
                    pressed = Color.FromArgb(37, 99, 235);
                    soft = Color.FromArgb(34, 56, 94);
                }
                else
                {
                    accent = Color.FromArgb(37, 99, 235);
                    hover = Color.FromArgb(59, 130, 246);
                    pressed = Color.FromArgb(29, 78, 216);
                    soft = Color.FromArgb(226, 236, 254);
                }
                return;
            }

            if (isDark)
            {
                double clampedL = ClampDouble(l, 0.54, 0.68);
                double clampedS = ClampDouble(s, 0.55, 0.90);
                accent = HslToRgb(h, clampedS, clampedL);
                hover = HslToRgb(h, clampedS, Math.Min(0.76, clampedL + 0.07));
                pressed = HslToRgb(h, clampedS, Math.Max(0.42, clampedL - 0.08));
                soft = BlendColor(Color.FromArgb(34, 34, 40), accent, 0.24);
            }
            else
            {
                double clampedL = ClampDouble(l, 0.38, 0.52);
                double clampedS = ClampDouble(s, 0.55, 0.90);
                accent = HslToRgb(h, clampedS, clampedL);
                hover = HslToRgb(h, clampedS, Math.Min(0.60, clampedL + 0.06));
                pressed = HslToRgb(h, clampedS, Math.Max(0.30, clampedL - 0.07));
                soft = BlendColor(Color.FromArgb(255, 255, 255), accent, 0.14);
            }
        }

        private static double ClampDouble(double v, double min, double max)
        {
            if (v < min) return min;
            if (v > max) return max;
            return v;
        }

        private static Color BlendColor(Color bg, Color fg, double alpha)
        {
            int r = (int)Math.Round(bg.R + (fg.R - bg.R) * alpha);
            int g = (int)Math.Round(bg.G + (fg.G - bg.G) * alpha);
            int b = (int)Math.Round(bg.B + (fg.B - bg.B) * alpha);
            return Color.FromArgb(255, r, g, b);
        }

        private static void RgbToHsl(Color c, out double h, out double s, out double l)
        {
            double r = c.R / 255.0;
            double g = c.G / 255.0;
            double b = c.B / 255.0;
            double max = Math.Max(r, Math.Max(g, b));
            double min = Math.Min(r, Math.Min(g, b));
            double delta = max - min;
            l = (max + min) / 2.0;

            if (delta < 0.0001)
            {
                h = 0.0;
                s = 0.0;
                return;
            }

            s = l > 0.5 ? delta / (2.0 - max - min) : delta / (max + min);

            if (max == r)
            {
                h = ((g - b) / delta + (g < b ? 6.0 : 0.0)) / 6.0;
            }
            else if (max == g)
            {
                h = ((b - r) / delta + 2.0) / 6.0;
            }
            else
            {
                h = ((r - g) / delta + 4.0) / 6.0;
            }
        }

        private static Color HslToRgb(double h, double s, double l)
        {
            if (s <= 0.0001)
            {
                int gray = (int)Math.Round(l * 255.0);
                return Color.FromArgb(255, gray, gray, gray);
            }

            double q = l < 0.5 ? l * (1.0 + s) : l + s - l * s;
            double p = 2.0 * l - q;
            int r = (int)Math.Round(HueToChannel(p, q, h + 1.0 / 3.0) * 255.0);
            int g = (int)Math.Round(HueToChannel(p, q, h) * 255.0);
            int b = (int)Math.Round(HueToChannel(p, q, h - 1.0 / 3.0) * 255.0);
            return Color.FromArgb(255, r, g, b);
        }

        private static double HueToChannel(double p, double q, double t)
        {
            if (t < 0.0) t += 1.0;
            if (t > 1.0) t -= 1.0;
            if (t < 1.0 / 6.0) return p + (q - p) * 6.0 * t;
            if (t < 1.0 / 2.0) return q;
            if (t < 2.0 / 3.0) return p + (q - p) * (2.0 / 3.0 - t) * 6.0;
            return p;
        }

        public static Color GetContrastTextColor(Color background)
        {
            double luminance = 0.299 * background.R + 0.587 * background.G + 0.114 * background.B;
            return luminance > 168.0 ? Color.FromArgb(14, 18, 24) : Color.White;
        }

        public static ThemePalette CreateDark()
        {
            ThemePalette p = new ThemePalette();
            p.IsDark = true;
            p.WindowBg = Color.FromArgb(19, 19, 23);
            p.CardBg = Color.FromArgb(28, 28, 34);
            p.CardBorder = Color.FromArgb(45, 45, 54);
            p.SurfaceSubtle = Color.FromArgb(37, 37, 46);
            p.SurfaceHover = Color.FromArgb(46, 46, 57);
            p.SurfacePressed = Color.FromArgb(56, 56, 69);
            p.PreviewBg = Color.FromArgb(23, 23, 28);
            p.PreviewGridDot = Color.FromArgb(42, 42, 52);
            p.TextPrimary = Color.FromArgb(244, 244, 248);
            p.TextSecondary = Color.FromArgb(162, 165, 179);
            p.TextMuted = Color.FromArgb(116, 119, 134);
            p.CardTopSheen = Color.FromArgb(22, 255, 255, 255);
            p.IconTileBg = Color.FromArgb(36, 36, 46);

            Color? sysAccent = TryReadSystemAccentColor();
            Color rawAccent = sysAccent.HasValue ? sysAccent.Value : Color.FromArgb(59, 130, 246);
            p.RawSystemAccent = rawAccent;
            Color acc;
            Color accHover;
            Color accPressed;
            Color accSoft;
            DeriveAccentColors(rawAccent, true, out acc, out accHover, out accPressed, out accSoft);
            p.Accent = acc;
            p.AccentHover = accHover;
            p.AccentPressed = accPressed;
            p.AccentSoft = accSoft;
            p.AccentText = GetContrastTextColor(acc);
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
            p.WindowBg = Color.FromArgb(242, 244, 248);
            p.CardBg = Color.FromArgb(255, 255, 255);
            p.CardBorder = Color.FromArgb(221, 225, 236);
            p.SurfaceSubtle = Color.FromArgb(243, 245, 250);
            p.SurfaceHover = Color.FromArgb(232, 236, 245);
            p.SurfacePressed = Color.FromArgb(220, 225, 238);
            p.PreviewBg = Color.FromArgb(239, 242, 249);
            p.PreviewGridDot = Color.FromArgb(212, 217, 230);
            p.TextPrimary = Color.FromArgb(20, 22, 28);
            p.TextSecondary = Color.FromArgb(92, 97, 112);
            p.TextMuted = Color.FromArgb(132, 137, 152);
            p.CardTopSheen = Color.FromArgb(255, 255, 255, 255);
            p.IconTileBg = Color.FromArgb(240, 243, 250);
            Color? sysAccent = TryReadSystemAccentColor();
            Color rawAccent = sysAccent.HasValue ? sysAccent.Value : Color.FromArgb(37, 99, 235);
            p.RawSystemAccent = rawAccent;
            Color acc;
            Color accHover;
            Color accPressed;
            Color accSoft;
            DeriveAccentColors(rawAccent, false, out acc, out accHover, out accPressed, out accSoft);
            p.Accent = acc;
            p.AccentHover = accHover;
            p.AccentPressed = accPressed;
            p.AccentSoft = accSoft;
            p.AccentText = GetContrastTextColor(acc);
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
