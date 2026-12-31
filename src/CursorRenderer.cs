using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace ShakeCursor
{
    public static class CursorRenderer
    {
        // Windows 11 crisp modern arrow (normalized to height 1.0, hotspot at 0,0)
        private static readonly PointF[] WindowsArrow = new PointF[]
        {
            new PointF(0.00f, 0.00f),
            new PointF(0.00f, 0.79f),
            new PointF(0.18f, 0.62f),
            new PointF(0.31f, 0.96f),
            new PointF(0.44f, 0.91f),
            new PointF(0.31f, 0.58f),
            new PointF(0.56f, 0.57f)
        };

        // Classic macOS pointer silhouette (normalized to height 1.0, hotspot at 0,0)
        private static readonly PointF[] MacOsArrow = new PointF[]
        {
            new PointF(0.00f, 0.00f),
            new PointF(0.00f, 0.83f),
            new PointF(0.21f, 0.63f),
            new PointF(0.37f, 0.96f),
            new PointF(0.51f, 0.90f),
            new PointF(0.35f, 0.58f),
            new PointF(0.64f, 0.57f)
        };

        public const float ArrowWidthRatio = 0.72f;

        public static void DrawArrow(Graphics g, float originX, float originY, float heightPx, string style)
        {
            if (g == null || heightPx <= 1.0f)
            {
                return;
            }

            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.CompositingQuality = CompositingQuality.HighQuality;

            bool isMacOs = string.Equals(style, "MacOS", StringComparison.OrdinalIgnoreCase);
            PointF[] source = isMacOs ? MacOsArrow : WindowsArrow;

            PointF[] pts = new PointF[source.Length];
            for (int i = 0; i < source.Length; i++)
            {
                pts[i] = new PointF(
                    originX + source[i].X * heightPx,
                    originY + source[i].Y * heightPx);
            }

            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddPolygon(pts);

                // Streamlined 2-pass soft drop shadow (crisp macOS depth at ~1/3 the GDI+ cost)
                float shadowX = Math.Max(0.4f, heightPx * 0.012f);
                float shadowY = Math.Max(1.0f, heightPx * 0.032f);
                GraphicsState shadowState = g.Save();
                g.TranslateTransform(shadowX, shadowY);
                using (Pen softShadowPen = new Pen(Color.FromArgb(26, 0, 0, 0), heightPx * 0.085f))
                {
                    softShadowPen.LineJoin = LineJoin.Round;
                    g.DrawPath(softShadowPen, path);
                }
                using (SolidBrush tightShadowFill = new SolidBrush(Color.FromArgb(46, 0, 0, 0)))
                {
                    g.FillPath(tightShadowFill, path);
                }
                g.Restore(shadowState);

                if (isMacOs)
                {
                    float strokeWidth = Math.Max(1.6f, heightPx * 0.050f);
                    // Subtle outer edge so the white border stands out cleanly on light windows
                    using (Pen outerEdge = new Pen(Color.FromArgb(145, 0, 0, 0), strokeWidth + Math.Max(0.9f, heightPx * 0.015f)))
                    {
                        outerEdge.LineJoin = LineJoin.Round;
                        g.DrawPath(outerEdge, path);
                    }

                    using (Pen whiteBorder = new Pen(Color.FromArgb(255, 255, 255, 255), strokeWidth))
                    {
                        whiteBorder.LineJoin = LineJoin.Round;
                        g.DrawPath(whiteBorder, path);
                    }

                    using (SolidBrush blackFill = new SolidBrush(Color.FromArgb(255, 8, 8, 10)))
                    {
                        g.FillPath(blackFill, path);
                    }
                }
                else
                {
                    float strokeWidth = Math.Max(1.4f, heightPx * 0.036f);
                    using (SolidBrush whiteFill = new SolidBrush(Color.FromArgb(255, 255, 255, 255)))
                    {
                        g.FillPath(whiteFill, path);
                    }

                    using (Pen darkOutline = new Pen(Color.FromArgb(255, 20, 20, 24), strokeWidth))
                    {
                        darkOutline.LineJoin = LineJoin.Round;
                        g.DrawPath(darkOutline, path);
                    }
                }
            }
        }

        public static void DrawLocateRing(Graphics g, float centerX, float centerY, float maxRadius, double pulseProgress, Color accentColor)
        {
            if (g == null || pulseProgress >= 1.0 || maxRadius <= 4.0f)
            {
                return;
            }

            double t = pulseProgress < 0.0 ? 0.0 : pulseProgress;
            double eased = 1.0 - (1.0 - t) * (1.0 - t) * (1.0 - t);
            float radius = (float)(10.0 + (maxRadius - 10.0) * eased);
            int alpha = (int)Math.Round(195.0 * (1.0 - t) * (1.0 - t * 0.4));
            if (alpha <= 2)
            {
                return;
            }

            g.SmoothingMode = SmoothingMode.AntiAlias;
            float strokeW = (float)Math.Max(1.6, 4.2 * (1.0 - t * 0.55));
            RectangleF rect = new RectangleF(centerX - radius, centerY - radius, radius * 2.0f, radius * 2.0f);

            bool isBrightWhite = accentColor.R > 215 && accentColor.G > 215 && accentColor.B > 215;
            if (isBrightWhite)
            {
                using (Pen backingPen = new Pen(Color.FromArgb(alpha / 3, 18, 18, 24), strokeW * 2.4f))
                {
                    g.DrawEllipse(backingPen, rect);
                }
            }
            using (Pen glowPen = new Pen(Color.FromArgb(alpha / 3, accentColor), strokeW * 2.8f))
            {
                g.DrawEllipse(glowPen, rect);
            }
            using (Pen mainPen = new Pen(Color.FromArgb(alpha, accentColor), strokeW))
            {
                g.DrawEllipse(mainPen, rect);
            }
        }

        public static void DrawClickRipple(Graphics g, float centerX, float centerY, float maxRadius, double progress, Color color, bool isRightClick)
        {
            if (g == null || progress >= 1.0 || maxRadius <= 4.0f)
            {
                return;
            }

            double t = progress < 0.0 ? 0.0 : progress;
            double eased = 1.0 - (1.0 - t) * (1.0 - t) * (1.0 - t);
            float radius = (float)(5.0 + (maxRadius - 5.0) * eased);
            int alpha = (int)Math.Round(215.0 * (1.0 - t) * (1.0 - t * 0.35));
            if (alpha <= 2)
            {
                return;
            }

            g.SmoothingMode = SmoothingMode.AntiAlias;
            bool isBrightWhite = color.R > 215 && color.G > 215 && color.B > 215;
            float strokeW = (float)Math.Max(1.4, 3.2 * (1.0 - t * 0.55));
            RectangleF rect = new RectangleF(centerX - radius, centerY - radius, radius * 2.0f, radius * 2.0f);

            if (isBrightWhite)
            {
                using (Pen backingPen = new Pen(Color.FromArgb(alpha / 3, 18, 18, 24), strokeW * 2.4f))
                {
                    g.DrawEllipse(backingPen, rect);
                }
            }
            using (Pen glowPen = new Pen(Color.FromArgb(alpha / 4, color), strokeW * 2.6f))
            {
                g.DrawEllipse(glowPen, rect);
            }
            using (Pen mainPen = new Pen(Color.FromArgb(alpha, color), strokeW))
            {
                g.DrawEllipse(mainPen, rect);
            }

            if (t < 0.35)
            {
                double dotFade = 1.0 - (t / 0.35);
                float dotR = (float)(3.5 * dotFade + 1.5);
                int dotAlpha = (int)Math.Round(160.0 * dotFade);
                if (dotAlpha > 2)
                {
                    using (SolidBrush dotBrush = new SolidBrush(Color.FromArgb(dotAlpha, color)))
                    {
                        g.FillEllipse(dotBrush, centerX - dotR, centerY - dotR, dotR * 2.0f, dotR * 2.0f);
                    }
                }
            }

            if (isRightClick && t > 0.14)
            {
                double t2 = (t - 0.14) / 0.86;
                double eased2 = 1.0 - (1.0 - t2) * (1.0 - t2) * (1.0 - t2);
                float r2 = (float)(4.0 + (maxRadius * 0.72 - 4.0) * eased2);
                int alpha2 = (int)Math.Round(185.0 * (1.0 - t2) * (1.0 - t2 * 0.35));
                if (alpha2 > 2)
                {
                    float sw2 = (float)Math.Max(1.1, 2.2 * (1.0 - t2 * 0.5));
                    RectangleF rect2 = new RectangleF(centerX - r2, centerY - r2, r2 * 2.0f, r2 * 2.0f);
                    if (isBrightWhite)
                    {
                        using (Pen back2 = new Pen(Color.FromArgb(alpha2 / 3, 18, 18, 24), sw2 * 2.2f))
                        {
                            g.DrawEllipse(back2, rect2);
                        }
                    }
                    using (Pen pen2 = new Pen(Color.FromArgb(alpha2, color), sw2))
                    {
                        g.DrawEllipse(pen2, rect2);
                    }
                }
            }
        }

        public static void DrawCapturedCursor(Graphics g, float hotspotX, float hotspotY, float heightPx, CapturedCursor captured)
        {
            if (captured == null)
            {
                return;
            }

            DrawCapturedCursor(g, hotspotX, hotspotY, heightPx, captured.PrimaryFrame);
        }

        public static void DrawCapturedCursor(Graphics g, float hotspotX, float hotspotY, float heightPx, CursorFrame frame)
        {
            if (g == null || frame == null || frame.Image == null || heightPx <= 1.0f)
            {
                return;
            }

            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.SmoothingMode = SmoothingMode.HighQuality;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.CompositingQuality = CompositingQuality.HighQuality;

            float drawH = heightPx;
            float drawW = heightPx * frame.AspectRatio;
            float destX = hotspotX - drawW * frame.HotspotRatioX;
            float destY = hotspotY - drawH * frame.HotspotRatioY;

            // Soft drop shadow beneath the enlarged custom cursor
            float shadowDx = Math.Max(0.8f, heightPx * 0.015f);
            float shadowDy = Math.Max(1.4f, heightPx * 0.032f);
            RectangleF shadowRect = new RectangleF(destX + shadowDx, destY + shadowDy, drawW, drawH);

            ColorMatrix shadowMatrix = new ColorMatrix(new float[][]
            {
                new float[] { 0, 0, 0, 0, 0 },
                new float[] { 0, 0, 0, 0, 0 },
                new float[] { 0, 0, 0, 0, 0 },
                new float[] { 0, 0, 0, 0.24f, 0 },
                new float[] { 0, 0, 0, 0, 1 }
            });

            using (ImageAttributes attrs = new ImageAttributes())
            {
                attrs.SetColorMatrix(shadowMatrix, ColorMatrixFlag.Default, ColorAdjustType.Bitmap);
                PointF[] shadowDest = new PointF[]
                {
                    new PointF(shadowRect.Left, shadowRect.Top),
                    new PointF(shadowRect.Right, shadowRect.Top),
                    new PointF(shadowRect.Left, shadowRect.Bottom)
                };
                g.DrawImage(
                    frame.Image,
                    shadowDest,
                    new RectangleF(0, 0, frame.Image.Width, frame.Image.Height),
                    GraphicsUnit.Pixel,
                    attrs);
            }

            RectangleF destRect = new RectangleF(destX, destY, drawW, drawH);
            if (frame.IsPixelArt)
            {
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
            }
            g.DrawImage(frame.Image, destRect);
        }

        public static Icon CreateTrayIcon(bool paused)
        {
            const int size = 32;
            using (Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.Transparent);
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;

                    using (GraphicsPath bg = CreateRoundedRect(1, 1, size - 2, size - 2, 7))
                    {
                        Color bgColor = paused
                            ? Color.FromArgb(230, 76, 78, 86)
                            : Color.FromArgb(245, 37, 99, 235);
                        using (SolidBrush bgBrush = new SolidBrush(bgColor))
                        {
                            g.FillPath(bgBrush, bg);
                        }
                    }

                    PointF[] pts = new PointF[WindowsArrow.Length];
                    float h = 21.0f;
                    float ox = 9.5f;
                    float oy = 5.0f;
                    for (int i = 0; i < WindowsArrow.Length; i++)
                    {
                        pts[i] = new PointF(ox + WindowsArrow[i].X * h, oy + WindowsArrow[i].Y * h);
                    }

                    using (GraphicsPath arrow = new GraphicsPath())
                    {
                        arrow.AddPolygon(pts);
                        Color fillColor = paused ? Color.FromArgb(220, 212, 214, 220) : Color.White;
                        Color strokeColor = paused ? Color.FromArgb(210, 42, 44, 50) : Color.FromArgb(235, 16, 40, 96);
                        using (SolidBrush fill = new SolidBrush(fillColor))
                        {
                            g.FillPath(fill, arrow);
                        }
                        using (Pen stroke = new Pen(strokeColor, 1.5f))
                        {
                            stroke.LineJoin = LineJoin.Round;
                            g.DrawPath(stroke, arrow);
                        }
                    }

                    if (paused)
                    {
                        using (SolidBrush badgeBg = new SolidBrush(Color.FromArgb(255, 245, 158, 11)))
                        {
                            g.FillEllipse(badgeBg, 18, 18, 13, 13);
                        }
                        using (SolidBrush bar = new SolidBrush(Color.FromArgb(255, 24, 24, 28)))
                        {
                            g.FillRectangle(bar, 21.5f, 21.0f, 2.2f, 7.0f);
                            g.FillRectangle(bar, 25.3f, 21.0f, 2.2f, 7.0f);
                        }
                    }
                }

                IntPtr hIcon = bmp.GetHicon();
                try
                {
                    using (Icon temp = Icon.FromHandle(hIcon))
                    {
                        return (Icon)temp.Clone();
                    }
                }
                finally
                {
                    NativeMethods.DestroyIcon(hIcon);
                }
            }
        }

        private static GraphicsPath CreateRoundedRect(float x, float y, float w, float h, float r)
        {
            GraphicsPath path = new GraphicsPath();
            float d = r * 2.0f;
            path.AddArc(x, y, d, d, 180, 90);
            path.AddArc(x + w - d, y, d, d, 270, 90);
            path.AddArc(x + w - d, y + h - d, d, d, 0, 90);
            path.AddArc(x, y + h - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
