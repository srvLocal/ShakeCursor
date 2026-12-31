using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace ShakeCursor
{
    public static class CursorRenderer
    {
        private static readonly PointF[] NormalizedArrow = new PointF[]
        {
            new PointF(0.00f, 0.00f),
            new PointF(0.00f, 0.84f),
            new PointF(0.21f, 0.65f),
            new PointF(0.36f, 0.96f),
            new PointF(0.48f, 0.90f),
            new PointF(0.33f, 0.59f),
            new PointF(0.60f, 0.59f)
        };

        public const float ArrowWidthRatio = 0.65f;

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

            PointF[] pts = new PointF[NormalizedArrow.Length];
            for (int i = 0; i < NormalizedArrow.Length; i++)
            {
                pts[i] = new PointF(
                    originX + NormalizedArrow[i].X * heightPx,
                    originY + NormalizedArrow[i].Y * heightPx);
            }

            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddPolygon(pts);

                // Soft multi-pass translucent drop shadow (macOS-like depth without slow CPU blur)
                float baseShadowOffsetY = Math.Max(1.2f, heightPx * 0.028f);
                float baseShadowOffsetX = Math.Max(0.4f, heightPx * 0.009f);
                int[] alphas = new int[] { 20, 28, 36 };
                float[] spreads = new float[] { heightPx * 0.085f, heightPx * 0.052f, heightPx * 0.028f };

                for (int i = 0; i < alphas.Length; i++)
                {
                    GraphicsState state = g.Save();
                    g.TranslateTransform(baseShadowOffsetX, baseShadowOffsetY);
                    using (Pen shadowPen = new Pen(Color.FromArgb(alphas[i], 0, 0, 0), spreads[i]))
                    {
                        shadowPen.LineJoin = LineJoin.Round;
                        g.DrawPath(shadowPen, path);
                    }
                    using (SolidBrush shadowBrush = new SolidBrush(Color.FromArgb(alphas[i] + 10, 0, 0, 0)))
                    {
                        g.FillPath(shadowBrush, path);
                    }
                    g.Restore(state);
                }

                if (isMacOs)
                {
                    float strokeWidth = Math.Max(1.6f, heightPx * 0.044f);
                    // Subtle outer dark hairline so white outline stays crisp on white backgrounds
                    using (Pen outerPen = new Pen(Color.FromArgb(145, 0, 0, 0), strokeWidth + Math.Max(1.0f, heightPx * 0.014f)))
                    {
                        outerPen.LineJoin = LineJoin.Round;
                        g.DrawPath(outerPen, path);
                    }

                    using (Pen whiteOutline = new Pen(Color.FromArgb(255, 255, 255, 255), strokeWidth))
                    {
                        whiteOutline.LineJoin = LineJoin.Round;
                        g.DrawPath(whiteOutline, path);
                    }

                    using (SolidBrush fill = new SolidBrush(Color.FromArgb(255, 10, 10, 12)))
                    {
                        g.FillPath(fill, path);
                    }
                }
                else
                {
                    float strokeWidth = Math.Max(1.5f, heightPx * 0.038f);
                    using (SolidBrush fill = new SolidBrush(Color.FromArgb(255, 255, 255, 255)))
                    {
                        g.FillPath(fill, path);
                    }

                    using (Pen outline = new Pen(Color.FromArgb(255, 18, 18, 22), strokeWidth))
                    {
                        outline.LineJoin = LineJoin.Round;
                        g.DrawPath(outline, path);
                    }
                }
            }
        }

        public static Icon CreateTrayIcon(bool paused)
        {
            const int size = 32;
            using (Bitmap bmp = new Bitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.Transparent);
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;

                    // Subtle rounded badge background for crisp visibility on both light & dark taskbars
                    using (GraphicsPath bg = CreateRoundedRect(1, 1, size - 2, size - 2, 7))
                    {
                        Color bgColor = paused
                            ? Color.FromArgb(220, 72, 72, 78)
                            : Color.FromArgb(235, 32, 112, 224);
                        using (SolidBrush bgBrush = new SolidBrush(bgColor))
                        {
                            g.FillPath(bgBrush, bg);
                        }
                    }

                    // Arrow centered in badge
                    PointF[] pts = new PointF[NormalizedArrow.Length];
                    float h = 21.0f;
                    float ox = 9.0f;
                    float oy = 5.0f;
                    for (int i = 0; i < NormalizedArrow.Length; i++)
                    {
                        pts[i] = new PointF(ox + NormalizedArrow[i].X * h, oy + NormalizedArrow[i].Y * h);
                    }

                    using (GraphicsPath arrow = new GraphicsPath())
                    {
                        arrow.AddPolygon(pts);
                        Color fillColor = paused ? Color.FromArgb(215, 210, 210, 215) : Color.White;
                        Color strokeColor = paused ? Color.FromArgb(200, 45, 45, 50) : Color.FromArgb(230, 15, 42, 95);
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
                        // Small amber pause bars badge in bottom-right corner
                        using (SolidBrush badgeBg = new SolidBrush(Color.FromArgb(255, 232, 162, 28)))
                        {
                            g.FillEllipse(badgeBg, 18, 18, 13, 13);
                        }
                        using (SolidBrush bar = new SolidBrush(Color.FromArgb(255, 25, 25, 28)))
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
