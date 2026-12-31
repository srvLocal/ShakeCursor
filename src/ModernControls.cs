using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ShakeCursor
{
    public sealed class RoundedCardPanel : Panel
    {
        private readonly ThemePalette _theme;
        private int _cornerRadius = 10;

        public int CornerRadius
        {
            get { return _cornerRadius; }
            set { _cornerRadius = value; Invalidate(); }
        }

        public RoundedCardPanel(ThemePalette theme)
        {
            _theme = theme;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = theme.CardBg;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Color parentBg = Parent != null ? Parent.BackColor : _theme.WindowBg;
            using (SolidBrush outer = new SolidBrush(parentBg))
            {
                e.Graphics.FillRectangle(outer, ClientRectangle);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            RectangleF rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (GraphicsPath path = ThemePalette.CreateRoundedRectPath(rect.X, rect.Y, rect.Width, rect.Height, _cornerRadius))
            {
                using (SolidBrush fill = new SolidBrush(_theme.CardBg))
                {
                    g.FillPath(fill, path);
                }

                // Subtle top-edge specular sheen for tactile elevation in dark mode
                if (_theme.IsDark)
                {
                    GraphicsState clip = g.Save();
                    g.SetClip(path);
                    using (Pen sheen = new Pen(_theme.CardTopSheen, 1.0f))
                    {
                        g.DrawLine(sheen, _cornerRadius, 1.5f, Width - _cornerRadius, 1.5f);
                    }
                    g.Restore(clip);
                }

                using (Pen border = new Pen(_theme.CardBorder, 1.0f))
                {
                    g.DrawPath(border, path);
                }
            }

            if (!_theme.IsDark && Height > 4)
            {
                using (Pen drop = new Pen(Color.FromArgb(14, 15, 23, 42), 1.0f))
                {
                    g.DrawLine(drop, _cornerRadius, Height - 0.5f, Width - _cornerRadius, Height - 0.5f);
                }
            }

            base.OnPaint(e);
        }
    }

    public sealed class ToggleSwitch : Control
    {
        private const int AnimDurationMs = 115;

        private readonly ThemePalette _theme;
        private readonly Timer _animTimer;
        private bool _checked;
        private bool _hovered;
        private bool _pressed;
        private float _progress;
        private float _animStart;
        private float _animTarget;
        private long _animStartMs;

        public event EventHandler CheckedChanged;

        public bool Checked
        {
            get { return _checked; }
            set
            {
                if (_checked != value)
                {
                    _checked = value;
                    StartAnimation(_checked ? 1.0f : 0.0f);
                    EventHandler handler = CheckedChanged;
                    if (handler != null)
                    {
                        handler(this, EventArgs.Empty);
                    }
                }
            }
        }

        public void SetCheckedSilently(bool value)
        {
            _checked = value;
            _progress = value ? 1.0f : 0.0f;
            _animTarget = _progress;
            _animTimer.Stop();
            Invalidate();
        }

        public ToggleSwitch(ThemePalette theme)
        {
            _theme = theme;
            _animTimer = new Timer();
            _animTimer.Interval = 15;
            _animTimer.Tick += OnAnimTick;

            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor |
                     ControlStyles.Selectable, true);
            Size = new Size(44, 24);
            Cursor = Cursors.Hand;
            BackColor = theme.CardBg;
        }

        private void StartAnimation(float target)
        {
            _animStart = _progress;
            _animTarget = target;
            _animStartMs = Environment.TickCount;
            if (!_animTimer.Enabled)
            {
                _animTimer.Start();
            }
        }

        private void OnAnimTick(object sender, EventArgs e)
        {
            int elapsed = unchecked(Environment.TickCount - (int)_animStartMs);
            if (elapsed < 0) elapsed = 0;

            float t = Math.Min(1.0f, elapsed / (float)AnimDurationMs);
            float eased = 1.0f - (1.0f - t) * (1.0f - t) * (1.0f - t);
            _progress = _animStart + (_animTarget - _animStart) * eased;

            if (t >= 1.0f)
            {
                _progress = _animTarget;
                _animTimer.Stop();
            }

            Invalidate();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _animTimer.Stop();
                _animTimer.Dispose();
            }
            base.Dispose(disposing);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hovered = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hovered = false;
            _pressed = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                _pressed = true;
                Focus();
                Invalidate();
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && _pressed)
            {
                _pressed = false;
                if (ClientRectangle.Contains(e.Location))
                {
                    Checked = !Checked;
                }
                else
                {
                    Invalidate();
                }
            }
            base.OnMouseUp(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
            {
                Checked = !Checked;
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color parentBg = Parent != null ? Parent.BackColor : _theme.CardBg;
            using (SolidBrush bg = new SolidBrush(parentBg))
            {
                g.FillRectangle(bg, ClientRectangle);
            }

            float pad = 1.0f;
            float w = Width - pad * 2.0f - 0.5f;
            float h = Height - pad * 2.0f - 0.5f;
            float r = h / 2.0f;

            using (GraphicsPath track = ThemePalette.CreateRoundedRectPath(pad, pad, w, h, r))
            {
                Color offColor = _hovered ? _theme.SurfaceHover : _theme.ToggleOffBg;
                Color onColor = _pressed ? _theme.AccentPressed : (_hovered ? _theme.AccentHover : _theme.Accent);
                Color trackFillColor = LerpColor(offColor, onColor, _progress);
                using (SolidBrush fill = new SolidBrush(trackFillColor))
                {
                    g.FillPath(fill, track);
                }

                if (_progress < 0.99f)
                {
                    int borderAlpha = (int)Math.Round((1.0f - _progress) * 255.0f);
                    using (Pen border = new Pen(Color.FromArgb(borderAlpha, _theme.ToggleOffBorder), 1.2f))
                    {
                        g.DrawPath(border, track);
                    }
                }
            }

            float knobSize = _pressed ? h - 6.0f : h - 8.0f;
            float knobY = pad + (h - knobSize) / 2.0f;
            float minX = pad + 4.0f;
            float maxX = pad + w - knobSize - 4.0f;
            float knobX = minX + (maxX - minX) * _progress;

            Color offKnob = _theme.IsDark ? _theme.TextSecondary : Color.FromArgb(90, 94, 108);
            Color knobColor = LerpColor(offKnob, Color.White, _progress);
            using (SolidBrush knobBrush = new SolidBrush(knobColor))
            {
                g.FillEllipse(knobBrush, knobX, knobY, knobSize, knobSize);
            }
        }

        private static Color LerpColor(Color a, Color b, float t)
        {
            if (t <= 0.0f) return a;
            if (t >= 1.0f) return b;
            int r = (int)Math.Round(a.R + (b.R - a.R) * t);
            int g = (int)Math.Round(a.G + (b.G - a.G) * t);
            int bl = (int)Math.Round(a.B + (b.B - a.B) * t);
            return Color.FromArgb(255, r, g, bl);
        }
    }

    public sealed class ModernSlider : Control
    {
        private readonly ThemePalette _theme;
        private int _minimum = 1;
        private int _maximum = 10;
        private int _value = 5;
        private bool _dragging;
        private bool _hovered;

        public event EventHandler ValueChanged;

        public int Minimum
        {
            get { return _minimum; }
            set
            {
                _minimum = value;
                if (_maximum < _minimum) _maximum = _minimum;
                if (_value < _minimum) _value = _minimum;
                Invalidate();
            }
        }

        public int Maximum
        {
            get { return _maximum; }
            set
            {
                _maximum = value;
                if (_minimum > _maximum) _minimum = _maximum;
                if (_value > _maximum) _value = _maximum;
                Invalidate();
            }
        }

        public int Value
        {
            get { return _value; }
            set
            {
                int clamped = Math.Max(_minimum, Math.Min(_maximum, value));
                if (_value != clamped)
                {
                    _value = clamped;
                    Invalidate();
                    EventHandler handler = ValueChanged;
                    if (handler != null)
                    {
                        handler(this, EventArgs.Empty);
                    }
                }
            }
        }

        public ModernSlider(ThemePalette theme)
        {
            _theme = theme;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable, true);
            Size = new Size(200, 26);
            Cursor = Cursors.Hand;
            BackColor = theme.CardBg;
        }

        private void SetValueFromMouse(int x)
        {
            int thumbPad = 10;
            int usable = Math.Max(1, Width - thumbPad * 2);
            double frac = (x - thumbPad) / (double)usable;
            if (frac < 0.0) frac = 0.0;
            if (frac > 1.0) frac = 1.0;

            int newVal = _minimum + (int)Math.Round(frac * (_maximum - _minimum));
            Value = newVal;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hovered = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hovered = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                _dragging = true;
                Focus();
                SetValueFromMouse(e.X);
                Invalidate();
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (_dragging)
            {
                SetValueFromMouse(e.X);
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (_dragging)
            {
                _dragging = false;
                Invalidate();
            }
            base.OnMouseUp(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Left || e.KeyCode == Keys.Down)
            {
                Value = _value - 1;
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Right || e.KeyCode == Keys.Up)
            {
                Value = _value + 1;
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color parentBg = Parent != null ? Parent.BackColor : _theme.CardBg;
            using (SolidBrush bg = new SolidBrush(parentBg))
            {
                g.FillRectangle(bg, ClientRectangle);
            }

            float thumbPad = 10.0f;
            float trackW = Math.Max(1.0f, Width - thumbPad * 2.0f);
            float trackH = 4.5f;
            float centerY = Height / 2.0f;
            float trackY = centerY - trackH / 2.0f;

            double span = Math.Max(1, _maximum - _minimum);
            double frac = (_value - _minimum) / span;
            float thumbX = thumbPad + (float)(trackW * frac);

            // Base track
            using (GraphicsPath baseTrack = ThemePalette.CreateRoundedRectPath(thumbPad, trackY, trackW, trackH, trackH / 2.0f))
            {
                using (SolidBrush brush = new SolidBrush(_theme.IsDark ? Color.FromArgb(72, 74, 86) : Color.FromArgb(204, 208, 220)))
                {
                    g.FillPath(brush, baseTrack);
                }
            }

            // Filled accent track
            float filledW = Math.Max(0.0f, thumbX - thumbPad);
            if (filledW > 1.0f)
            {
                using (GraphicsPath fillTrack = ThemePalette.CreateRoundedRectPath(thumbPad, trackY, filledW, trackH, trackH / 2.0f))
                {
                    using (SolidBrush brush = new SolidBrush(_theme.Accent))
                    {
                        g.FillPath(brush, fillTrack);
                    }
                }
            }

            // Hover / drag halo
            if (_hovered || _dragging)
            {
                float haloR = 11.5f;
                using (SolidBrush halo = new SolidBrush(Color.FromArgb(_dragging ? 65 : 42, _theme.Accent)))
                {
                    g.FillEllipse(halo, thumbX - haloR, centerY - haloR, haloR * 2.0f, haloR * 2.0f);
                }
            }

            // Thumb
            float outerR = 8.0f;
            using (SolidBrush outerBrush = new SolidBrush(_theme.IsDark ? Color.FromArgb(52, 54, 64) : Color.White))
            {
                g.FillEllipse(outerBrush, thumbX - outerR, centerY - outerR, outerR * 2.0f, outerR * 2.0f);
            }
            using (Pen outerPen = new Pen(_theme.IsDark ? Color.FromArgb(90, 94, 110) : Color.FromArgb(190, 194, 208), 1.0f))
            {
                g.DrawEllipse(outerPen, thumbX - outerR, centerY - outerR, outerR * 2.0f, outerR * 2.0f);
            }

            float innerR = _dragging ? 4.2f : 5.0f;
            using (SolidBrush innerBrush = new SolidBrush(_theme.Accent))
            {
                g.FillEllipse(innerBrush, thumbX - innerR, centerY - innerR, innerR * 2.0f, innerR * 2.0f);
            }
        }
    }

    public sealed class ModernButton : Control
    {
        private readonly ThemePalette _theme;
        private bool _isPrimary;
        private bool _isDanger;
        private bool _hovered;
        private bool _pressed;

        public bool IsPrimary
        {
            get { return _isPrimary; }
            set { _isPrimary = value; Invalidate(); }
        }

        public bool IsDanger
        {
            get { return _isDanger; }
            set { _isDanger = value; Invalidate(); }
        }

        public ModernButton(ThemePalette theme)
        {
            _theme = theme;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable, true);
            Size = new Size(110, 32);
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI", 9.0F, FontStyle.Regular);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            Cursor = Enabled ? Cursors.Hand : Cursors.Default;
            Invalidate();
            base.OnEnabledChanged(e);
        }

        protected override void OnTextChanged(EventArgs e)
        {
            Invalidate();
            base.OnTextChanged(e);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hovered = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hovered = false;
            _pressed = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && Enabled)
            {
                _pressed = true;
                Focus();
                Invalidate();
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && _pressed)
            {
                _pressed = false;
                Invalidate();
                if (Enabled && ClientRectangle.Contains(e.Location))
                {
                    OnClick(EventArgs.Empty);
                }
            }
            base.OnMouseUp(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if ((e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) && Enabled)
            {
                OnClick(EventArgs.Empty);
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color parentBg = Parent != null ? Parent.BackColor : _theme.WindowBg;
            using (SolidBrush outer = new SolidBrush(parentBg))
            {
                g.FillRectangle(outer, ClientRectangle);
            }

            Color bg;
            Color fg;
            Color border;

            if (!Enabled)
            {
                bg = _theme.SurfaceSubtle;
                fg = _theme.TextMuted;
                border = _theme.CardBorder;
            }
            else if (_isPrimary)
            {
                bg = _pressed ? _theme.AccentPressed : (_hovered ? _theme.AccentHover : _theme.Accent);
                fg = Color.White;
                border = bg;
            }
            else if (_isDanger)
            {
                bg = _pressed ? _theme.DangerSoft : (_hovered ? _theme.DangerSoft : _theme.SurfaceSubtle);
                fg = _hovered || _pressed ? _theme.DangerText : _theme.TextSecondary;
                border = _hovered || _pressed ? Color.FromArgb(120, _theme.DangerText) : _theme.CardBorder;
            }
            else
            {
                bg = _pressed ? _theme.SurfacePressed : (_hovered ? _theme.SurfaceHover : _theme.SurfaceSubtle);
                fg = _theme.TextPrimary;
                border = _theme.CardBorder;
            }

            using (GraphicsPath path = ThemePalette.CreateRoundedRectPath(0.5f, 0.5f, Width - 1.5f, Height - 1.5f, 7.0f))
            {
                if (_isPrimary && Enabled)
                {
                    Color top = _pressed ? _theme.AccentPressed : (_hovered ? _theme.AccentHover : _theme.AccentHover);
                    Color bot = _pressed ? _theme.AccentPressed : (_hovered ? _theme.Accent : _theme.AccentPressed);
                    using (LinearGradientBrush grad = new LinearGradientBrush(
                        new RectangleF(0, 0, Width, Math.Max(1, Height)),
                        top,
                        bot,
                        LinearGradientMode.Vertical))
                    {
                        g.FillPath(grad, path);
                    }

                    // Crisp inner top specular highlight
                    GraphicsState clip = g.Save();
                    g.SetClip(path);
                    using (Pen sheen = new Pen(Color.FromArgb(_pressed ? 18 : 60, 255, 255, 255), 1.0f))
                    {
                        g.DrawLine(sheen, 6.0f, 1.5f, Width - 6.0f, 1.5f);
                    }
                    g.Restore(clip);

                    using (Pen pen = new Pen(Color.FromArgb(95, _theme.AccentPressed), 1.0f))
                    {
                        g.DrawPath(pen, path);
                    }

                    fg = _theme.AccentText;
                }
                else
                {
                    using (SolidBrush fill = new SolidBrush(bg))
                    {
                        g.FillPath(fill, path);
                    }
                    if (_hovered && Enabled && !_isDanger)
                    {
                        GraphicsState clip = g.Save();
                        g.SetClip(path);
                        using (Pen sheen = new Pen(Color.FromArgb(_theme.IsDark ? 26 : 160, 255, 255, 255), 1.0f))
                        {
                            g.DrawLine(sheen, 6.0f, 1.5f, Width - 6.0f, 1.5f);
                        }
                        g.Restore(clip);
                    }
                    using (Pen pen = new Pen(border, 1.0f))
                    {
                        g.DrawPath(pen, path);
                    }
                }
            }

            TextRenderer.DrawText(
                g,
                Text,
                Font,
                ClientRectangle,
                fg,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
    }

    public sealed class CursorPreviewBanner : Control
    {
        private readonly ThemePalette _theme;
        private string _title;
        private string _subtitle;
        private CapturedCursor _previewCursor;

        public void UpdatePreview(string title, string subtitle, CapturedCursor previewCursor)
        {
            _title = title;
            _subtitle = subtitle;
            _previewCursor = previewCursor;
            Invalidate();
        }

        public CursorPreviewBanner(ThemePalette theme)
        {
            _theme = theme;
            _title = "Авторежим";
            _subtitle = string.Empty;

            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Size = new Size(468, 60);
            BackColor = theme.CardBg;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color parentBg = Parent != null ? Parent.BackColor : _theme.CardBg;
            using (SolidBrush outer = new SolidBrush(parentBg))
            {
                g.FillRectangle(outer, ClientRectangle);
            }

            using (GraphicsPath bannerPath = ThemePalette.CreateRoundedRectPath(0.5f, 0.5f, Width - 1.5f, Height - 1.5f, 9.0f))
            {
                using (SolidBrush fill = new SolidBrush(_theme.SurfaceSubtle))
                {
                    g.FillPath(fill, bannerPath);
                }
                using (Pen borderPen = new Pen(_theme.CardBorder, 1.0f))
                {
                    g.DrawPath(borderPen, bannerPath);
                }
            }

            float stageSize = Height - 14.0f;
            RectangleF stage = new RectangleF(8.0f, 7.0f, stageSize, stageSize);
            using (GraphicsPath stagePath = ThemePalette.CreateRoundedRectPath(stage.X, stage.Y, stage.Width, stage.Height, 7.0f))
            {
                using (SolidBrush stageFill = new SolidBrush(_theme.PreviewBg))
                {
                    g.FillPath(stageFill, stagePath);
                }

                using (SolidBrush dot = new SolidBrush(_theme.PreviewGridDot))
                {
                    for (float dx = stage.X + 8; dx < stage.Right - 4; dx += 11)
                    {
                        for (float dy = stage.Y + 8; dy < stage.Bottom - 4; dy += 11)
                        {
                            g.FillEllipse(dot, dx, dy, 1.7f, 1.7f);
                        }
                    }
                }

                GraphicsState clipState = g.Save();
                g.SetClip(stagePath);

                if (_previewCursor != null && _previewCursor.Image != null)
                {
                    float h = 29.0f;
                    float cx = stage.Left + stage.Width / 2.0f;
                    float cy = stage.Top + stage.Height / 2.0f - h * 0.45f + h * _previewCursor.HotspotRatioY;
                    CursorRenderer.DrawCapturedCursor(g, cx, cy, h, _previewCursor);
                }
                else
                {
                    float h = 29.0f;
                    float ox = stage.Left + (stage.Width - h * 0.56f) / 2.0f;
                    float oy = stage.Top + (stage.Height - h) / 2.0f + 1.0f;
                    CursorRenderer.DrawArrow(g, ox, oy, h, "Windows");
                }

                g.Restore(clipState);

                using (Pen stageBorder = new Pen(_theme.CardBorder, 1.0f))
                {
                    g.DrawPath(stageBorder, stagePath);
                }
            }

            int textX = (int)stage.Right + 13;
            int textW = Math.Max(10, Width - textX - 12);

            using (Font titleFont = new Font("Segoe UI", 9.0F, FontStyle.Bold))
            {
                Rectangle titleRect = new Rectangle(textX, 11, textW, 20);
                TextRenderer.DrawText(
                    g,
                    _title,
                    titleFont,
                    titleRect,
                    _theme.TextPrimary,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }

            using (Font subFont = new Font("Segoe UI", 8.0F, FontStyle.Regular))
            {
                Rectangle subRect = new Rectangle(textX, 30, textW, 18);
                TextRenderer.DrawText(
                    g,
                    _subtitle,
                    subFont,
                    subRect,
                    _theme.TextSecondary,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }
        }
    }

    public sealed class ExclusionsListControl : Control
    {
        private const int RowHeight = 28;
        private const int PadX = 6;
        private const int PadY = 4;

        private sealed class RowEntry
        {
            public string Name;
            public bool IsAuto;
        }

        private readonly ThemePalette _theme;
        private readonly System.Collections.Generic.List<RowEntry> _items = new System.Collections.Generic.List<RowEntry>();
        private int _scrollOffset;
        private int _hoverIndex = -1;
        private bool _hoverRemove;
        private string _emptyText = "Пока пусто — игры добавятся сами или нажми «Найти игры»";
        private string _autoBadgeText = "авто";

        public event Action<string> RemoveRequested;

        public string EmptyText
        {
            get { return _emptyText; }
            set { _emptyText = value ?? string.Empty; Invalidate(); }
        }

        public string AutoBadgeText
        {
            get { return _autoBadgeText; }
            set { _autoBadgeText = string.IsNullOrEmpty(value) ? "auto" : value; Invalidate(); }
        }

        public ExclusionsListControl(ThemePalette theme)
        {
            _theme = theme;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = theme.CardBg;
            Font = new Font("Segoe UI", 8.8F, FontStyle.Regular);
        }

        public void SetItems(System.Collections.Generic.IList<string> items, Func<string, bool> isAutoPredicate)
        {
            _items.Clear();
            if (items != null)
            {
                for (int i = 0; i < items.Count; i++)
                {
                    RowEntry entry = new RowEntry();
                    entry.Name = items[i];
                    entry.IsAuto = isAutoPredicate != null && isAutoPredicate(items[i]);
                    _items.Add(entry);
                }
            }

            ClampScroll();
            _hoverIndex = -1;
            _hoverRemove = false;
            Invalidate();
        }

        private int ContentHeight
        {
            get { return _items.Count * RowHeight; }
        }

        private int ViewportHeight
        {
            get { return Math.Max(1, Height - PadY * 2); }
        }

        private int MaxScroll
        {
            get { return Math.Max(0, ContentHeight - ViewportHeight); }
        }

        private void ClampScroll()
        {
            if (_scrollOffset < 0) _scrollOffset = 0;
            int max = MaxScroll;
            if (_scrollOffset > max) _scrollOffset = max;
        }

        private RectangleF GetRemoveButtonRect(int visibleRowY, int rowRight)
        {
            float size = 20.0f;
            float x = rowRight - size - 4.0f;
            float y = visibleRowY + (RowHeight - size) / 2.0f;
            return new RectangleF(x, y, size, size);
        }

        private int GetRowRight()
        {
            bool hasScroll = MaxScroll > 0;
            return Width - PadX - (hasScroll ? 9 : 0);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int newHover = -1;
            bool newHoverRemove = false;

            if (e.X >= PadX && e.X <= GetRowRight() && e.Y >= PadY && e.Y <= Height - PadY)
            {
                int idx = (e.Y - PadY + _scrollOffset) / RowHeight;
                if (idx >= 0 && idx < _items.Count)
                {
                    newHover = idx;
                    int rowY = PadY + idx * RowHeight - _scrollOffset;
                    RectangleF removeRect = GetRemoveButtonRect(rowY, GetRowRight());
                    newHoverRemove = removeRect.Contains(e.Location);
                }
            }

            if (newHover != _hoverIndex || newHoverRemove != _hoverRemove)
            {
                _hoverIndex = newHover;
                _hoverRemove = newHoverRemove;
                Cursor = _hoverRemove ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }

            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            if (_hoverIndex != -1 || _hoverRemove)
            {
                _hoverIndex = -1;
                _hoverRemove = false;
                Cursor = Cursors.Default;
                Invalidate();
            }
            base.OnMouseLeave(e);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && _hoverIndex >= 0 && _hoverIndex < _items.Count && _hoverRemove)
            {
                string target = _items[_hoverIndex].Name;
                Action<string> handler = RemoveRequested;
                if (handler != null)
                {
                    handler(target);
                }
            }
            base.OnMouseClick(e);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            if (MaxScroll > 0)
            {
                int delta = e.Delta > 0 ? -RowHeight : RowHeight;
                _scrollOffset += delta;
                ClampScroll();
                Invalidate();
            }
            base.OnMouseWheel(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color parentBg = Parent != null ? Parent.BackColor : _theme.CardBg;
            using (SolidBrush outer = new SolidBrush(parentBg))
            {
                g.FillRectangle(outer, ClientRectangle);
            }

            using (GraphicsPath boxPath = ThemePalette.CreateRoundedRectPath(0.5f, 0.5f, Width - 1.5f, Height - 1.5f, 7.0f))
            {
                using (SolidBrush bg = new SolidBrush(_theme.PreviewBg))
                {
                    g.FillPath(bg, boxPath);
                }

                if (_items.Count == 0)
                {
                    using (Font hintFont = new Font("Segoe UI", 8.2F, FontStyle.Regular))
                    {
                        TextRenderer.DrawText(
                            g,
                            _emptyText,
                            hintFont,
                            ClientRectangle,
                            _theme.TextMuted,
                            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
                    }
                }
                else
                {
                    Rectangle clipRect = new Rectangle(PadX, PadY, Width - PadX * 2, Height - PadY * 2);
                    GraphicsState clipState = g.Save();
                    g.SetClip(clipRect);

                    int rowRight = GetRowRight();
                    using (Font badgeFont = new Font("Segoe UI", 7.2F, FontStyle.Regular))
                    {
                        for (int i = 0; i < _items.Count; i++)
                        {
                            int rowY = PadY + i * RowHeight - _scrollOffset;
                            if (rowY + RowHeight < PadY || rowY > Height - PadY)
                            {
                                continue;
                            }

                            RowEntry entry = _items[i];
                            bool isHovered = (i == _hoverIndex);

                            if (isHovered)
                            {
                                RectangleF rowRect = new RectangleF(PadX, rowY + 1, rowRight - PadX, RowHeight - 2);
                                using (GraphicsPath rowPath = ThemePalette.CreateRoundedRectPath(rowRect.X, rowRect.Y, rowRect.Width, rowRect.Height, 5.0f))
                                using (SolidBrush hoverBrush = new SolidBrush(_theme.SurfaceHover))
                                {
                                    g.FillPath(hoverBrush, rowPath);
                                }
                            }

                            int textRight = rowRight - 28;
                            if (entry.IsAuto)
                            {
                                int badgeW = 36;
                                int badgeH = 16;
                                int badgeX = (isHovered ? rowRight - 28 : rowRight - 6) - badgeW;
                                int badgeY = rowY + (RowHeight - badgeH) / 2;
                                textRight = badgeX - 6;

                                using (GraphicsPath bp = ThemePalette.CreateRoundedRectPath(badgeX, badgeY, badgeW, badgeH, 8.0f))
                                using (SolidBrush bb = new SolidBrush(_theme.AccentSoft))
                                {
                                    g.FillPath(bb, bp);
                                }

                                TextRenderer.DrawText(
                                    g,
                                    _autoBadgeText,
                                    badgeFont,
                                    new Rectangle(badgeX, badgeY, badgeW, badgeH),
                                    _theme.IsDark ? Color.FromArgb(147, 197, 253) : _theme.AccentPressed,
                                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
                            }

                            Rectangle textRect = new Rectangle(PadX + 8, rowY, Math.Max(20, textRight - (PadX + 8)), RowHeight);
                            TextRenderer.DrawText(
                                g,
                                entry.Name,
                                Font,
                                textRect,
                                _theme.TextPrimary,
                                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

                            if (isHovered)
                            {
                                RectangleF xRect = GetRemoveButtonRect(rowY, rowRight);
                                if (_hoverRemove)
                                {
                                    using (GraphicsPath xp = ThemePalette.CreateRoundedRectPath(xRect.X, xRect.Y, xRect.Width, xRect.Height, 5.0f))
                                    using (SolidBrush xb = new SolidBrush(_theme.DangerSoft))
                                    {
                                        g.FillPath(xb, xp);
                                    }
                                }

                                Color xColor = _hoverRemove ? _theme.DangerText : _theme.TextSecondary;
                                using (Pen xPen = new Pen(xColor, 1.5f))
                                {
                                    xPen.StartCap = LineCap.Round;
                                    xPen.EndCap = LineCap.Round;
                                    float cx = xRect.Left + xRect.Width / 2.0f;
                                    float cy = xRect.Top + xRect.Height / 2.0f;
                                    float d = 3.5f;
                                    g.DrawLine(xPen, cx - d, cy - d, cx + d, cy + d);
                                    g.DrawLine(xPen, cx + d, cy - d, cx - d, cy + d);
                                }
                            }
                        }
                    }

                    g.Restore(clipState);

                    // Minimal themed scrollbar thumb when content overflows
                    if (MaxScroll > 0)
                    {
                        float trackH = ViewportHeight - 4.0f;
                        float thumbH = Math.Max(18.0f, trackH * (ViewportHeight / (float)ContentHeight));
                        float thumbY = PadY + 2.0f + (trackH - thumbH) * (_scrollOffset / (float)MaxScroll);
                        float thumbX = Width - 6.0f;
                        using (GraphicsPath sp = ThemePalette.CreateRoundedRectPath(thumbX, thumbY, 3.5f, thumbH, 1.75f))
                        using (SolidBrush sb = new SolidBrush(_theme.ToggleOffBorder))
                        {
                            g.FillPath(sb, sp);
                        }
                    }
                }

                using (Pen borderPen = new Pen(_theme.CardBorder, 1.0f))
                {
                    g.DrawPath(borderPen, boxPath);
                }
            }
        }
    }

    public sealed class StatusPillButton : Control
    {
        private readonly ThemePalette _theme;
        private bool _active = true;
        private bool _hovered;

        public bool Active
        {
            get { return _active; }
            set
            {
                if (_active != value)
                {
                    _active = value;
                    Invalidate();
                }
            }
        }

        public StatusPillButton(ThemePalette theme)
        {
            _theme = theme;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer, true);
            Size = new Size(104, 30);
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI", 8.6F, FontStyle.Bold);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hovered = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hovered = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color parentBg = Parent != null ? Parent.BackColor : _theme.WindowBg;
            using (SolidBrush outer = new SolidBrush(parentBg))
            {
                g.FillRectangle(outer, ClientRectangle);
            }

            Color bg = _hovered
                ? _theme.SurfaceHover
                : (_theme.IsDark ? _theme.SurfaceSubtle : Color.White);
            Color border = _hovered ? _theme.ToggleOffBorder : _theme.CardBorder;
            Color dotColor = _active ? _theme.Success : _theme.Warning;

            using (GraphicsPath path = ThemePalette.CreateRoundedRectPath(0.5f, 0.5f, Width - 1.5f, Height - 1.5f, 7.0f))
            {
                using (SolidBrush fill = new SolidBrush(bg))
                {
                    g.FillPath(fill, path);
                }
                using (Pen pen = new Pen(border, 1.0f))
                {
                    g.DrawPath(pen, path);
                }
            }

            using (SolidBrush dot = new SolidBrush(dotColor))
            {
                g.FillEllipse(dot, 12.0f, (Height - 7.0f) / 2.0f, 7.0f, 7.0f);
            }

            string text = _active ? Localizer.T("status.active") : Localizer.T("status.paused");
            Rectangle textRect = new Rectangle(22, 0, Width - 26, Height);
            TextRenderer.DrawText(
                g,
                text,
                Font,
                textRect,
                _theme.TextPrimary,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
    }

    public sealed class LanguagePillButton : Control
    {
        private readonly ThemePalette _theme;
        private string _languageSetting = "Auto";
        private bool _hovered;

        public string LanguageSetting
        {
            get { return _languageSetting; }
            set
            {
                _languageSetting = Localizer.NormalizeLanguageSetting(value);
                Invalidate();
            }
        }

        public LanguagePillButton(ThemePalette theme)
        {
            _theme = theme;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer, true);
            Size = new Size(74, 30);
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI", 8.5F, FontStyle.Regular);
        }

        public string NextSetting()
        {
            if (_languageSetting == "Auto") return "ru";
            if (_languageSetting == "ru") return "en";
            return "Auto";
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hovered = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hovered = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color parentBg = Parent != null ? Parent.BackColor : _theme.WindowBg;
            using (SolidBrush outer = new SolidBrush(parentBg))
            {
                g.FillRectangle(outer, ClientRectangle);
            }

            Color bg = _hovered ? _theme.SurfaceHover : _theme.SurfaceSubtle;
            using (GraphicsPath path = ThemePalette.CreateRoundedRectPath(0.5f, 0.5f, Width - 1.5f, Height - 1.5f, 7.0f))
            {
                using (SolidBrush fill = new SolidBrush(bg))
                {
                    g.FillPath(fill, path);
                }
                using (Pen pen = new Pen(_hovered ? _theme.ToggleOffBorder : _theme.CardBorder, 1.0f))
                {
                    g.DrawPath(pen, path);
                }
            }

            // Crisp miniature vector globe icon on left
            Color iconColor = _hovered ? _theme.TextPrimary : _theme.TextSecondary;
            float gx = 10.0f;
            float gy = (Height - 12.0f) / 2.0f;
            using (Pen gp = new Pen(iconColor, 1.1f))
            {
                g.DrawEllipse(gp, gx, gy, 12.0f, 12.0f);
                g.DrawEllipse(gp, gx + 3.2f, gy, 5.6f, 12.0f);
                g.DrawLine(gp, gx + 0.6f, gy + 6.0f, gx + 11.4f, gy + 6.0f);
            }

            string label = _languageSetting == "Auto"
                ? Localizer.T("lang.auto")
                : (_languageSetting == "ru" ? Localizer.T("lang.ru") : Localizer.T("lang.en"));

            Rectangle textRect = new Rectangle(24, 0, Width - 28, Height);
            TextRenderer.DrawText(
                g,
                label,
                Font,
                textRect,
                iconColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
    }

    public sealed class SegmentedControl : Control
    {
        private const int AnimDurationMs = 115;

        private readonly ThemePalette _theme;
        private readonly Timer _animTimer;
        private string[] _keys = new string[0];
        private string[] _labels = new string[0];
        private int _selectedIndex;
        private int _hoverIndex = -1;
        private float _slideProgress;
        private float _animStart;
        private float _animTarget;
        private int _animStartTick;

        public event EventHandler SelectedKeyChanged;

        public string SelectedKey
        {
            get
            {
                if (_selectedIndex >= 0 && _selectedIndex < _keys.Length)
                {
                    return _keys[_selectedIndex];
                }
                return string.Empty;
            }
        }

        public SegmentedControl(ThemePalette theme)
        {
            _theme = theme;
            _animTimer = new Timer();
            _animTimer.Interval = 15;
            _animTimer.Tick += OnAnimTick;

            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Size = new Size(310, 28);
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI", 8.2F, FontStyle.Regular);
            BackColor = theme.CardBg;
        }

        private void OnAnimTick(object sender, EventArgs e)
        {
            int elapsed = unchecked(Environment.TickCount - _animStartTick);
            if (elapsed < 0) elapsed = 0;

            float t = Math.Min(1.0f, elapsed / (float)AnimDurationMs);
            float eased = 1.0f - (1.0f - t) * (1.0f - t) * (1.0f - t);
            _slideProgress = _animStart + (_animTarget - _animStart) * eased;

            if (t >= 1.0f)
            {
                _slideProgress = _animTarget;
                _animTimer.Stop();
            }

            Invalidate();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _animTimer.Stop();
                _animTimer.Dispose();
            }
            base.Dispose(disposing);
        }

        public void SetOptions(string[] keys, string[] labels)
        {
            _keys = keys ?? new string[0];
            _labels = labels ?? new string[0];
            if (_selectedIndex >= _keys.Length)
            {
                _selectedIndex = 0;
                _slideProgress = 0.0f;
            }
            Invalidate();
        }

        public void SetSelectedKeySilently(string key)
        {
            for (int i = 0; i < _keys.Length; i++)
            {
                if (string.Equals(_keys[i], key, StringComparison.OrdinalIgnoreCase))
                {
                    _selectedIndex = i;
                    _slideProgress = i;
                    _animTarget = i;
                    _animTimer.Stop();
                    Invalidate();
                    return;
                }
            }
        }

        private int HitTestIndex(int x)
        {
            if (_keys.Length == 0 || Width <= 0)
            {
                return -1;
            }
            int idx = (int)((x / (double)Width) * _keys.Length);
            if (idx < 0) idx = 0;
            if (idx >= _keys.Length) idx = _keys.Length - 1;
            return idx;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int idx = HitTestIndex(e.X);
            if (idx != _hoverIndex)
            {
                _hoverIndex = idx;
                Invalidate();
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            if (_hoverIndex != -1)
            {
                _hoverIndex = -1;
                Invalidate();
            }
            base.OnMouseLeave(e);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                int idx = HitTestIndex(e.X);
                if (idx >= 0 && idx != _selectedIndex)
                {
                    _selectedIndex = idx;
                    _animStart = _slideProgress;
                    _animTarget = idx;
                    _animStartTick = Environment.TickCount;
                    if (!_animTimer.Enabled)
                    {
                        _animTimer.Start();
                    }

                    EventHandler handler = SelectedKeyChanged;
                    if (handler != null)
                    {
                        handler(this, EventArgs.Empty);
                    }
                }
            }
            base.OnMouseClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color parentBg = Parent != null ? Parent.BackColor : _theme.CardBg;
            using (SolidBrush outer = new SolidBrush(parentBg))
            {
                g.FillRectangle(outer, ClientRectangle);
            }

            using (GraphicsPath track = ThemePalette.CreateRoundedRectPath(0.5f, 0.5f, Width - 1.5f, Height - 1.5f, 7.0f))
            {
                using (SolidBrush trackFill = new SolidBrush(_theme.PreviewBg))
                {
                    g.FillPath(trackFill, track);
                }

                if (_keys.Length > 0)
                {
                    float segW = (Width - 6.0f) / _keys.Length;

                    // Subtle hover background for inactive segment
                    if (_hoverIndex >= 0 && _hoverIndex < _keys.Length && _hoverIndex != _selectedIndex)
                    {
                        RectangleF hovRect = new RectangleF(3.0f + _hoverIndex * segW, 3.0f, segW, Height - 6.0f);
                        using (GraphicsPath hp = ThemePalette.CreateRoundedRectPath(hovRect.X, hovRect.Y, hovRect.Width, hovRect.Height, 5.0f))
                        using (SolidBrush hb = new SolidBrush(_theme.SurfaceHover))
                        {
                            g.FillPath(hb, hp);
                        }
                    }

                    // Smoothly sliding active indicator (elevated neutral pill)
                    RectangleF activeRect = new RectangleF(3.0f + _slideProgress * segW, 3.0f, segW, Height - 6.0f);
                    using (GraphicsPath ap = ThemePalette.CreateRoundedRectPath(activeRect.X, activeRect.Y, activeRect.Width, activeRect.Height, 5.0f))
                    {
                        Color pillFill = _theme.IsDark ? Color.FromArgb(44, 44, 54) : Color.White;
                        Color pillBorder = _theme.IsDark ? Color.FromArgb(66, 66, 80) : Color.FromArgb(216, 216, 224);
                        using (SolidBrush ab = new SolidBrush(pillFill))
                        {
                            g.FillPath(ab, ap);
                        }
                        using (Pen apPen = new Pen(pillBorder, 1.0f))
                        {
                            g.DrawPath(apPen, ap);
                        }
                    }

                    for (int i = 0; i < _keys.Length; i++)
                    {
                        RectangleF segRect = new RectangleF(3.0f + i * segW, 3.0f, segW, Height - 6.0f);
                        bool isSel = (i == _selectedIndex);
                        string text = i < _labels.Length ? _labels[i] : _keys[i];
                        Color fg = isSel ? _theme.TextPrimary : _theme.TextSecondary;
                        using (Font f = new Font(Font.FontFamily, Font.Size, isSel ? FontStyle.Bold : FontStyle.Regular))
                        {
                            TextRenderer.DrawText(
                                g,
                                text,
                                f,
                                Rectangle.Round(segRect),
                                fg,
                                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
                        }
                    }
                }

                using (Pen borderPen = new Pen(_theme.CardBorder, 1.0f))
                {
                    g.DrawPath(borderPen, track);
                }
            }
        }
    }

    public sealed class UpdateBannerControl : Control
    {
        private readonly ThemePalette _theme;
        private string _message = string.Empty;
        private string _buttonText = "Скачать";
        private bool _hoverDownload;
        private bool _hoverClose;

        public event Action DownloadClicked;
        public event Action DismissClicked;

        public UpdateBannerControl(ThemePalette theme)
        {
            _theme = theme;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Size = new Size(504, 42);
            BackColor = theme.WindowBg;
            Font = new Font("Segoe UI", 8.9F, FontStyle.Bold);
        }

        public void SetContent(string message, string buttonText)
        {
            _message = message ?? string.Empty;
            _buttonText = buttonText ?? string.Empty;
            Invalidate();
        }

        private RectangleF GetCloseRect()
        {
            return new RectangleF(Width - 30.0f, (Height - 24.0f) / 2.0f, 24.0f, 24.0f);
        }

        private RectangleF GetDownloadRect()
        {
            return new RectangleF(Width - 128.0f, (Height - 26.0f) / 2.0f, 92.0f, 26.0f);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            bool hDl = GetDownloadRect().Contains(e.Location);
            bool hCl = GetCloseRect().Contains(e.Location);
            if (hDl != _hoverDownload || hCl != _hoverClose)
            {
                _hoverDownload = hDl;
                _hoverClose = hCl;
                Cursor = (hDl || hCl) ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            if (_hoverDownload || _hoverClose)
            {
                _hoverDownload = false;
                _hoverClose = false;
                Cursor = Cursors.Default;
                Invalidate();
            }
            base.OnMouseLeave(e);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                if (GetDownloadRect().Contains(e.Location))
                {
                    Action handler = DownloadClicked;
                    if (handler != null) handler();
                }
                else if (GetCloseRect().Contains(e.Location))
                {
                    Action handler = DismissClicked;
                    if (handler != null) handler();
                }
            }
            base.OnMouseClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color parentBg = Parent != null ? Parent.BackColor : _theme.WindowBg;
            using (SolidBrush outer = new SolidBrush(parentBg))
            {
                g.FillRectangle(outer, ClientRectangle);
            }

            using (GraphicsPath path = ThemePalette.CreateRoundedRectPath(0.5f, 0.5f, Width - 1.5f, Height - 1.5f, 9.0f))
            {
                using (SolidBrush fill = new SolidBrush(_theme.AccentSoft))
                {
                    g.FillPath(fill, path);
                }
                using (Pen pen = new Pen(Color.FromArgb(165, _theme.Accent), 1.2f))
                {
                    g.DrawPath(pen, path);
                }
            }

            // Accent dot indicator
            using (SolidBrush dot = new SolidBrush(_theme.Accent))
            {
                g.FillEllipse(dot, 13.0f, (Height - 8.0f) / 2.0f, 8.0f, 8.0f);
            }

            RectangleF dlRect = GetDownloadRect();
            Rectangle msgRect = new Rectangle(28, 0, Math.Max(10, (int)dlRect.Left - 36), Height);
            TextRenderer.DrawText(
                g,
                _message,
                Font,
                msgRect,
                _theme.IsDark ? Color.White : _theme.AccentPressed,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

            using (GraphicsPath btnPath = ThemePalette.CreateRoundedRectPath(dlRect.X, dlRect.Y, dlRect.Width, dlRect.Height, 6.0f))
            using (SolidBrush btnFill = new SolidBrush(_hoverDownload ? _theme.AccentHover : _theme.Accent))
            {
                g.FillPath(btnFill, btnPath);
            }

            using (Font btnFont = new Font("Segoe UI", 8.4F, FontStyle.Bold))
            {
                TextRenderer.DrawText(
                    g,
                    _buttonText,
                    btnFont,
                    Rectangle.Round(dlRect),
                    _theme.AccentText,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            }

            RectangleF clRect = GetCloseRect();
            if (_hoverClose)
            {
                using (GraphicsPath clPath = ThemePalette.CreateRoundedRectPath(clRect.X, clRect.Y, clRect.Width, clRect.Height, 5.0f))
                using (SolidBrush clFill = new SolidBrush(Color.FromArgb(55, _theme.TextPrimary)))
                {
                    g.FillPath(clFill, clPath);
                }
            }

            using (Pen xPen = new Pen(_hoverClose ? _theme.TextPrimary : _theme.TextSecondary, 1.5f))
            {
                xPen.StartCap = LineCap.Round;
                xPen.EndCap = LineCap.Round;
                float cx = clRect.Left + clRect.Width / 2.0f;
                float cy = clRect.Top + clRect.Height / 2.0f;
                float d = 3.5f;
                g.DrawLine(xPen, cx - d, cy - d, cx + d, cy + d);
                g.DrawLine(xPen, cx + d, cy - d, cx - d, cy + d);
            }
        }
    }

    public sealed class ThemedMenuRenderer : ToolStripProfessionalRenderer
    {
        private readonly ThemePalette _theme;

        public ThemedMenuRenderer(ThemePalette theme)
            : base(new ThemedColorTable(theme))
        {
            _theme = theme;
            RoundedEdges = false;
        }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            using (SolidBrush bg = new SolidBrush(_theme.MenuBg))
            {
                e.Graphics.FillRectangle(bg, e.AffectedBounds);
            }
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            Rectangle r = new Rectangle(0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
            using (Pen pen = new Pen(_theme.MenuBorder, 1.0f))
            {
                e.Graphics.DrawRectangle(pen, r);
            }
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (!e.Item.Selected)
            {
                return;
            }

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF rect = new RectangleF(4.0f, 1.0f, e.Item.Width - 8.0f, e.Item.Height - 2.0f);
            using (GraphicsPath path = ThemePalette.CreateRoundedRectPath(rect.X, rect.Y, rect.Width, rect.Height, 5.0f))
            using (SolidBrush hover = new SolidBrush(_theme.MenuHover))
            {
                g.FillPath(hover, path);
            }
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = _theme.TextPrimary;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            int y = e.Item.Height / 2;
            using (Pen pen = new Pen(_theme.MenuBorder, 1.0f))
            {
                e.Graphics.DrawLine(pen, 10, y, e.Item.Width - 10, y);
            }
        }

        private sealed class ThemedColorTable : ProfessionalColorTable
        {
            private readonly ThemePalette _theme;

            public ThemedColorTable(ThemePalette theme)
            {
                _theme = theme;
            }

            public override Color ImageMarginGradientBegin { get { return _theme.MenuBg; } }
            public override Color ImageMarginGradientMiddle { get { return _theme.MenuBg; } }
            public override Color ImageMarginGradientEnd { get { return _theme.MenuBg; } }
            public override Color ToolStripDropDownBackground { get { return _theme.MenuBg; } }
            public override Color MenuBorder { get { return _theme.MenuBorder; } }
        }
    }

    public enum SettingIconKind
    {
        Autostart,
        Fullscreen,
        GameShield,
        Keyboard,
        Monitors,
        PulseRing,
        Shortcut,
        Launch
    }

    public static class PremiumBadgeRenderer
    {
        public static void DrawAppBadge(Graphics g, Rectangle rect, ThemePalette theme)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF r = new RectangleF(rect.X + 0.5f, rect.Y + 0.5f, rect.Width - 1.5f, rect.Height - 1.5f);
            using (GraphicsPath path = ThemePalette.CreateRoundedRectPath(r.X, r.Y, r.Width, r.Height, 11.0f))
            {
                Color top = theme.IsDark ? Color.FromArgb(38, 38, 48) : Color.White;
                Color bot = theme.IsDark ? Color.FromArgb(27, 27, 34) : Color.FromArgb(240, 240, 245);
                Color rim = theme.IsDark ? Color.FromArgb(60, 60, 74) : Color.FromArgb(220, 220, 228);

                using (LinearGradientBrush grad = new LinearGradientBrush(
                    r,
                    top,
                    bot,
                    LinearGradientMode.Vertical))
                {
                    g.FillPath(grad, path);
                }

                using (Pen innerRim = new Pen(rim, 1.0f))
                {
                    g.DrawPath(innerRim, path);
                }
            }

            float arrowH = rect.Height * 0.62f;
            float ox = rect.X + rect.Width * 0.32f;
            float oy = rect.Y + rect.Height * 0.18f;
            CursorRenderer.DrawArrow(g, ox, oy, arrowH, "Windows");
        }
    }

    public sealed class SettingRowControl : Control
    {
        private readonly ThemePalette _theme;
        private readonly SettingIconKind _icon;
        private readonly string _title;
        private readonly string _subtitle;
        private readonly bool _showDivider;
        private readonly ToggleSwitch _toggle;
        private bool _hovered;

        public ToggleSwitch Toggle
        {
            get { return _toggle; }
        }

        public SettingRowControl(ThemePalette theme, SettingIconKind icon, string title, string subtitle, bool showDivider, int width)
        {
            _theme = theme;
            _icon = icon;
            _title = title ?? string.Empty;
            _subtitle = subtitle ?? string.Empty;
            _showDivider = showDivider;

            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = theme.CardBg;
            Size = new Size(width, string.IsNullOrEmpty(_subtitle) ? 38 : 42);
            Cursor = Cursors.Hand;

            _toggle = new ToggleSwitch(theme);
            _toggle.Location = new Point(Width - _toggle.Width - 14, (Height - _toggle.Height) / 2);
            _toggle.Anchor = AnchorStyles.Right;
            Controls.Add(_toggle);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (_toggle != null)
            {
                _toggle.Location = new Point(Width - _toggle.Width - 14, (Height - _toggle.Height) / 2);
            }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hovered = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hovered = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                _toggle.Checked = !_toggle.Checked;
            }
            base.OnMouseClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            using (SolidBrush bg = new SolidBrush(_theme.CardBg))
            {
                g.FillRectangle(bg, ClientRectangle);
            }

            if (_hovered)
            {
                RectangleF hr = new RectangleF(6.0f, 2.0f, Width - 12.0f, Height - 4.0f);
                using (GraphicsPath hp = ThemePalette.CreateRoundedRectPath(hr.X, hr.Y, hr.Width, hr.Height, 7.0f))
                using (SolidBrush hb = new SolidBrush(Color.FromArgb(_theme.IsDark ? 16 : 10, _theme.TextPrimary)))
                {
                    g.FillPath(hb, hp);
                }
            }

            // Left 28x28 rounded vector icon tile
            float tileSize = 28.0f;
            float tx = 14.0f;
            float ty = (Height - tileSize) / 2.0f;
            RectangleF tileRect = new RectangleF(tx, ty, tileSize, tileSize);
            using (GraphicsPath tp = ThemePalette.CreateRoundedRectPath(tileRect.X, tileRect.Y, tileRect.Width, tileRect.Height, 7.0f))
            {
                Color tileFill = _hovered ? _theme.SurfaceHover : _theme.IconTileBg;
                using (SolidBrush tb = new SolidBrush(tileFill))
                {
                    g.FillPath(tb, tp);
                }
                Color tileBorder = _hovered
                    ? (_theme.IsDark ? Color.FromArgb(58, 58, 70) : _theme.CardBorder)
                    : _theme.CardBorder;
                using (Pen tpen = new Pen(tileBorder, 1.0f))
                {
                    g.DrawPath(tpen, tp);
                }
            }

            DrawIconGlyph(g, tx + tileSize / 2.0f, ty + tileSize / 2.0f, _hovered ? _theme.TextPrimary : _theme.TextSecondary);

            int textX = 52;
            int textW = Math.Max(40, _toggle.Left - textX - 10);

            if (string.IsNullOrEmpty(_subtitle))
            {
                using (Font f = new Font("Segoe UI", 9.1F, FontStyle.Regular))
                {
                    TextRenderer.DrawText(
                        g,
                        _title,
                        f,
                        new Rectangle(textX, 0, textW, Height),
                        _theme.TextPrimary,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                }
            }
            else
            {
                using (Font tf = new Font("Segoe UI", 9.1F, FontStyle.Regular))
                {
                    TextRenderer.DrawText(
                        g,
                        _title,
                        tf,
                        new Rectangle(textX, 4, textW, 18),
                        _theme.TextPrimary,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                }
                using (Font sf = new Font("Segoe UI", 7.8F, FontStyle.Regular))
                {
                    TextRenderer.DrawText(
                        g,
                        _subtitle,
                        sf,
                        new Rectangle(textX, 21, textW, 16),
                        _theme.TextMuted,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                }
            }

            if (_showDivider)
            {
                using (Pen div = new Pen(_theme.Divider, 1.0f))
                {
                    g.DrawLine(div, textX, Height - 1, Width - 16, Height - 1);
                }
            }
        }

        private void DrawIconGlyph(Graphics g, float cx, float cy, Color color)
        {
            using (Pen p = new Pen(color, 1.35f))
            {
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                p.LineJoin = LineJoin.Round;

                switch (_icon)
                {
                    case SettingIconKind.Autostart:
                        // Power / startup arc + stem
                        g.DrawArc(p, cx - 5.2f, cy - 4.4f, 10.4f, 10.4f, 305, 290);
                        g.DrawLine(p, cx, cy - 6.0f, cx, cy - 1.0f);
                        break;

                    case SettingIconKind.Fullscreen:
                        // Corner expand brackets
                        g.DrawLines(p, new PointF[] { new PointF(cx - 5.5f, cy - 2.0f), new PointF(cx - 5.5f, cy - 5.5f), new PointF(cx - 2.0f, cy - 5.5f) });
                        g.DrawLines(p, new PointF[] { new PointF(cx + 2.0f, cy - 5.5f), new PointF(cx + 5.5f, cy - 5.5f), new PointF(cx + 5.5f, cy - 2.0f) });
                        g.DrawLines(p, new PointF[] { new PointF(cx - 5.5f, cy + 2.0f), new PointF(cx - 5.5f, cy + 5.5f), new PointF(cx - 2.0f, cy + 5.5f) });
                        g.DrawLines(p, new PointF[] { new PointF(cx + 2.0f, cy + 5.5f), new PointF(cx + 5.5f, cy + 5.5f), new PointF(cx + 5.5f, cy + 2.0f) });
                        break;

                    case SettingIconKind.GameShield:
                        // Minimal shield + tiny checkmark
                        PointF[] shield = new PointF[]
                        {
                            new PointF(cx, cy - 6.0f),
                            new PointF(cx + 5.0f, cy - 4.0f),
                            new PointF(cx + 4.4f, cy + 1.2f),
                            new PointF(cx, cy + 6.0f),
                            new PointF(cx - 4.4f, cy + 1.2f),
                            new PointF(cx - 5.0f, cy - 4.0f)
                        };
                        g.DrawPolygon(p, shield);
                        g.DrawLines(p, new PointF[] { new PointF(cx - 2.0f, cy + 0.1f), new PointF(cx - 0.5f, cy + 1.8f), new PointF(cx + 2.3f, cy - 1.5f) });
                        break;

                    case SettingIconKind.Keyboard:
                        // Minimal keycap rounded rectangle + dot
                        using (GraphicsPath kp = ThemePalette.CreateRoundedRectPath(cx - 6.0f, cy - 4.0f, 12.0f, 8.0f, 2.0f))
                        {
                            g.DrawPath(p, kp);
                        }
                        g.DrawLine(p, cx - 3.0f, cy + 1.5f, cx + 3.0f, cy + 1.5f);
                        g.DrawLine(p, cx - 3.0f, cy - 1.3f, cx - 2.0f, cy - 1.3f);
                        g.DrawLine(p, cx + 2.0f, cy - 1.3f, cx + 3.0f, cy - 1.3f);
                        break;

                    case SettingIconKind.Monitors:
                        // Dual monitor outlines
                        g.DrawRectangle(p, cx - 6.5f, cy - 4.5f, 7.0f, 6.0f);
                        g.DrawRectangle(p, cx - 0.5f, cy - 2.0f, 7.0f, 6.0f);
                        g.DrawLine(p, cx - 4.0f, cy + 3.5f, cx - 1.8f, cy + 3.5f);
                        break;

                    case SettingIconKind.PulseRing:
                        // Concentric target rings
                        g.DrawEllipse(p, cx - 5.5f, cy - 5.5f, 11.0f, 11.0f);
                        g.DrawEllipse(p, cx - 2.2f, cy - 2.2f, 4.4f, 4.4f);
                        break;

                    case SettingIconKind.Shortcut:
                        // Minimal bookmark / shortcut star-box
                        using (GraphicsPath sp = ThemePalette.CreateRoundedRectPath(cx - 5.2f, cy - 5.2f, 10.4f, 10.4f, 2.5f))
                        {
                            g.DrawPath(p, sp);
                        }
                        g.DrawLines(p, new PointF[] { new PointF(cx - 2.2f, cy + 2.2f), new PointF(cx + 2.2f, cy - 2.2f) });
                        g.DrawLines(p, new PointF[] { new PointF(cx - 0.6f, cy - 2.2f), new PointF(cx + 2.2f, cy - 2.2f), new PointF(cx + 2.2f, cy + 0.6f) });
                        break;

                    case SettingIconKind.Launch:
                        // Play triangle
                        PointF[] tri = new PointF[]
                        {
                            new PointF(cx - 3.2f, cy - 4.6f),
                            new PointF(cx + 4.4f, cy),
                            new PointF(cx - 3.2f, cy + 4.6f)
                        };
                        g.DrawPolygon(p, tri);
                        break;
                }
            }
        }
    }
}
