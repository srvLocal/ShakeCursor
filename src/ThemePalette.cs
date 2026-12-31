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

        public static string NormalizeThemeMode(string raw)
        {
            if (string.Equals(raw, "Dark", StringComparison.OrdinalIgnoreCase))
            {
                return "Dark";
            }
            if (string.Equals(raw, "Light", StringComparison.OrdinalIgnoreCase))
            {
                return "Light";
            }
            return "Auto";
        }

        public static ThemePalette Create(string themeMode)
        {
            string normalized = NormalizeThemeMode(themeMode);
            if (normalized == "Dark")
            {
                return CreateDark();
            }
            if (normalized == "Light")
            {
                return CreateLight();
            }
            return CreateCurrent();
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

        public static Color ResolveRingColor(string preset, ThemePalette theme)
        {
            Color fallback = theme != null ? theme.Accent : Color.FromArgb(47, 124, 246);
            if (string.Equals(preset, "White", StringComparison.OrdinalIgnoreCase))
            {
                return Color.FromArgb(245, 245, 250);
            }
            if (string.Equals(preset, "Emerald", StringComparison.OrdinalIgnoreCase))
            {
                return Color.FromArgb(34, 197, 94);
            }
            if (string.Equals(preset, "Amber", StringComparison.OrdinalIgnoreCase))
            {
                return Color.FromArgb(245, 158, 11);
            }
            if (string.Equals(preset, "System", StringComparison.OrdinalIgnoreCase))
            {
                Color? sys = TryReadSystemAccentColor();
                if (sys.HasValue)
                {
                    Color acc;
                    Color hov;
                    Color pre;
                    Color soft;
                    DeriveAccentColors(sys.Value, theme != null ? theme.IsDark : true, out acc, out hov, out pre, out soft);
                    return acc;
                }
                return fallback;
            }
            return fallback;
        }

        public static Color ResolveRightClickColor(string ringPreset)
        {
            if (string.Equals(ringPreset, "Amber", StringComparison.OrdinalIgnoreCase))
            {
                return Color.FromArgb(168, 85, 247);
            }
            return Color.FromArgb(245, 158, 11);
        }

        public static ThemePalette CreateDark()
        {
            ThemePalette p = new ThemePalette();
            p.IsDark = true;
            p.WindowBg = Color.FromArgb(17, 17, 20);
            p.CardBg = Color.FromArgb(24, 24, 28);
            p.CardBorder = Color.FromArgb(39, 39, 46);
            p.SurfaceSubtle = Color.FromArgb(33, 33, 39);
            p.SurfaceHover = Color.FromArgb(42, 42, 50);
            p.SurfacePressed = Color.FromArgb(50, 50, 60);
            p.PreviewBg = Color.FromArgb(19, 19, 23);
            p.PreviewGridDot = Color.FromArgb(40, 40, 50);
            p.TextPrimary = Color.FromArgb(244, 244, 246);
            p.TextSecondary = Color.FromArgb(161, 161, 170);
            p.TextMuted = Color.FromArgb(113, 113, 122);
            p.CardTopSheen = Color.FromArgb(18, 255, 255, 255);
            p.IconTileBg = Color.FromArgb(32, 32, 39);

            p.Accent = Color.FromArgb(47, 124, 246);
            p.AccentHover = Color.FromArgb(71, 141, 248);
            p.AccentPressed = Color.FromArgb(34, 104, 220);
            p.AccentSoft = Color.FromArgb(27, 40, 64);
            p.AccentText = Color.White;
            p.RawSystemAccent = p.Accent;

            p.DangerSoft = Color.FromArgb(56, 29, 34);
            p.DangerText = Color.FromArgb(248, 113, 113);
            p.Success = Color.FromArgb(34, 197, 94);
            p.SuccessSoft = Color.FromArgb(22, 42, 31);
            p.Warning = Color.FromArgb(245, 158, 11);
            p.WarningSoft = Color.FromArgb(48, 38, 20);
            p.ToggleOffBg = Color.FromArgb(40, 40, 48);
            p.ToggleOffBorder = Color.FromArgb(63, 63, 74);
            p.ToggleKnob = Color.FromArgb(245, 245, 248);
            p.Divider = Color.FromArgb(36, 36, 44);
            p.MenuBg = Color.FromArgb(28, 28, 33);
            p.MenuBorder = Color.FromArgb(46, 46, 54);
            p.MenuHover = Color.FromArgb(42, 42, 50);
            return p;
        }

        public static ThemePalette CreateLight()
        {
            ThemePalette p = new ThemePalette();
            p.IsDark = false;
            p.WindowBg = Color.FromArgb(245, 245, 247);
            p.CardBg = Color.FromArgb(255, 255, 255);
            p.CardBorder = Color.FromArgb(228, 228, 233);
            p.SurfaceSubtle = Color.FromArgb(240, 240, 244);
            p.SurfaceHover = Color.FromArgb(230, 230, 236);
            p.SurfacePressed = Color.FromArgb(220, 220, 228);
            p.PreviewBg = Color.FromArgb(242, 242, 246);
            p.PreviewGridDot = Color.FromArgb(212, 212, 220);
            p.TextPrimary = Color.FromArgb(24, 24, 27);
            p.TextSecondary = Color.FromArgb(82, 82, 91);
            p.TextMuted = Color.FromArgb(138, 138, 150);
            p.CardTopSheen = Color.FromArgb(255, 255, 255, 255);
            p.IconTileBg = Color.FromArgb(243, 243, 247);

            p.Accent = Color.FromArgb(37, 99, 235);
            p.AccentHover = Color.FromArgb(59, 130, 246);
            p.AccentPressed = Color.FromArgb(29, 78, 216);
            p.AccentSoft = Color.FromArgb(239, 246, 255);
            p.AccentText = Color.White;
            p.RawSystemAccent = p.Accent;

            p.DangerSoft = Color.FromArgb(254, 232, 232);
            p.DangerText = Color.FromArgb(210, 48, 48);
            p.Success = Color.FromArgb(22, 163, 74);
            p.SuccessSoft = Color.FromArgb(236, 253, 243);
            p.Warning = Color.FromArgb(217, 119, 6);
            p.WarningSoft = Color.FromArgb(255, 247, 237);
            p.ToggleOffBg = Color.FromArgb(228, 230, 238);
            p.ToggleOffBorder = Color.FromArgb(162, 166, 180);
            p.ToggleKnob = Color.FromArgb(255, 255, 255);
            p.Divider = Color.FromArgb(235, 235, 240);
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

        public static bool ApplyMenuChrome(IntPtr hwnd, bool isDark, Color borderColor)
        {
            if (hwnd == IntPtr.Zero)
            {
                return false;
            }

            bool roundedApplied = false;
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
                int hr = NativeMethods.DwmSetWindowAttribute(hwnd, NativeMethods.DWMWA_WINDOW_CORNER_PREFERENCE, ref roundValue, sizeof(int));
                roundedApplied = (hr == 0);
            }
            catch
            {
                roundedApplied = false;
            }

            try
            {
                int colorRef = borderColor.R | (borderColor.G << 8) | (borderColor.B << 16);
                NativeMethods.DwmSetWindowAttribute(hwnd, NativeMethods.DWMWA_BORDER_COLOR, ref colorRef, sizeof(int));
            }
            catch
            {
                // Older Windows builds ignore this attribute
            }

            return roundedApplied;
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
