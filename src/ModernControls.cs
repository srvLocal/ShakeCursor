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
                using (Pen border = new Pen(_theme.CardBorder, 1.0f))
                {
                    g.DrawPath(border, path);
                }
            }

            base.OnPaint(e);
        }
    }

    public sealed class ToggleSwitch : Control
    {
        private readonly ThemePalette _theme;
        private bool _checked;
        private bool _hovered;
        private bool _pressed;

        public event EventHandler CheckedChanged;

        public bool Checked
        {
            get { return _checked; }
            set
            {
                if (_checked != value)
                {
                    _checked = value;
                    Invalidate();
                    EventHandler handler = CheckedChanged;
                    if (handler != null)
                    {
                        handler(this, EventArgs.Empty);
                    }
                }
            }
        }

        public ToggleSwitch(ThemePalette theme)
        {
            _theme = theme;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor |
                     ControlStyles.Selectable, true);
            Size = new Size(44, 24);
            Cursor = Cursors.Hand;
            BackColor = theme.CardBg;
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
                if (_checked)
                {
                    Color fillColor = _pressed ? _theme.AccentPressed : (_hovered ? _theme.AccentHover : _theme.Accent);
                    using (SolidBrush fill = new SolidBrush(fillColor))
                    {
                        g.FillPath(fill, track);
                    }
                }
                else
                {
                    Color offFill = _hovered ? _theme.SurfaceHover : _theme.ToggleOffBg;
                    using (SolidBrush fill = new SolidBrush(offFill))
                    {
                        g.FillPath(fill, track);
                    }
                    using (Pen border = new Pen(_theme.ToggleOffBorder, 1.2f))
                    {
                        g.DrawPath(border, track);
                    }
                }
            }

            float knobSize = _pressed ? h - 6.0f : h - 8.0f;
            float knobY = pad + (h - knobSize) / 2.0f;
            float knobX = _checked ? (pad + w - knobSize - 4.0f) : (pad + 4.0f);

            Color knobColor = _checked ? Color.White : (_theme.IsDark ? _theme.TextSecondary : Color.FromArgb(90, 94, 108));
            using (SolidBrush knobBrush = new SolidBrush(knobColor))
            {
                g.FillEllipse(knobBrush, knobX, knobY, knobSize, knobSize);
            }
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
                using (SolidBrush fill = new SolidBrush(bg))
                {
                    g.FillPath(fill, path);
                }
                using (Pen pen = new Pen(border, 1.0f))
                {
                    g.DrawPath(pen, path);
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

    public sealed class StyleCardButton : Control
    {
        private readonly ThemePalette _theme;
        private readonly string _styleKey;
        private readonly string _title;
        private string _subtitle;
        private CapturedCursor _previewCursor;
        private bool _selected;
        private bool _hovered;

        public string StyleKey
        {
            get { return _styleKey; }
        }

        public void UpdatePreview(string subtitle, CapturedCursor previewCursor)
        {
            _subtitle = subtitle;
            _previewCursor = previewCursor;
            Invalidate();
        }

        public bool Selected
        {
            get { return _selected; }
            set
            {
                if (_selected != value)
                {
                    _selected = value;
                    Invalidate();
                }
            }
        }

        public StyleCardButton(ThemePalette theme, string styleKey, string title, string subtitle, CapturedCursor previewCursor)
        {
            _theme = theme;
            _styleKey = styleKey;
            _title = title;
            _subtitle = subtitle;
            _previewCursor = previewCursor;

            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable, true);
            Size = new Size(150, 96);
            Cursor = Cursors.Hand;
            BackColor = theme.CardBg;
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

        protected override void OnClick(EventArgs e)
        {
            Focus();
            base.OnClick(e);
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

            Color cardBg = _selected ? _theme.AccentSoft : (_hovered ? _theme.SurfaceHover : _theme.SurfaceSubtle);
            Color borderColor = _selected ? _theme.Accent : (_hovered ? _theme.ToggleOffBorder : _theme.CardBorder);
            float borderWidth = _selected ? 1.8f : 1.0f;

            using (GraphicsPath cardPath = ThemePalette.CreateRoundedRectPath(1.0f, 1.0f, Width - 2.5f, Height - 2.5f, 9.0f))
            {
                using (SolidBrush fill = new SolidBrush(cardBg))
                {
                    g.FillPath(fill, cardPath);
                }

                // Preview stage box
                RectangleF stage = new RectangleF(8.0f, 8.0f, Width - 16.0f, 48.0f);
                using (GraphicsPath stagePath = ThemePalette.CreateRoundedRectPath(stage.X, stage.Y, stage.Width, stage.Height, 6.0f))
                {
                    using (SolidBrush stageFill = new SolidBrush(_theme.PreviewBg))
                    {
                        g.FillPath(stageFill, stagePath);
                    }

                    // Subtle dot grid inside preview stage
                    using (SolidBrush dot = new SolidBrush(_theme.PreviewGridDot))
                    {
                        for (float dx = stage.X + 8; dx < stage.Right - 4; dx += 12)
                        {
                            for (float dy = stage.Y + 8; dy < stage.Bottom - 4; dy += 12)
                            {
                                g.FillEllipse(dot, dx, dy, 1.8f, 1.8f);
                            }
                        }
                    }

                    GraphicsState clipState = g.Save();
                    g.SetClip(stagePath);

                    if (_previewCursor != null && _previewCursor.Image != null)
                    {
                        float h = 30.0f;
                        float cx = stage.Left + stage.Width / 2.0f;
                        float cy = stage.Top + stage.Height / 2.0f - h * 0.45f + h * _previewCursor.HotspotRatioY;
                        CursorRenderer.DrawCapturedCursor(g, cx, cy, h, _previewCursor);
                    }
                    else
                    {
                        float h = 31.0f;
                        string drawStyle = string.Equals(_styleKey, "MacOS", StringComparison.OrdinalIgnoreCase) ? "MacOS" : "Windows";
                        float ox = stage.Left + (stage.Width - h * 0.56f) / 2.0f;
                        float oy = stage.Top + (stage.Height - h) / 2.0f + 1.0f;
                        CursorRenderer.DrawArrow(g, ox, oy, h, drawStyle);
                    }

                    g.Restore(clipState);
                }

                // Selected check dot in top-right of card
                if (_selected)
                {
                    float dotSize = 14.0f;
                    float dx = Width - dotSize - 11.0f;
                    float dy = 11.0f;
                    using (SolidBrush badge = new SolidBrush(_theme.Accent))
                    {
                        g.FillEllipse(badge, dx, dy, dotSize, dotSize);
                    }
                    using (Pen check = new Pen(Color.White, 1.7f))
                    {
                        check.StartCap = LineCap.Round;
                        check.EndCap = LineCap.Round;
                        check.LineJoin = LineJoin.Round;
                        g.DrawLines(check, new PointF[]
                        {
                            new PointF(dx + 3.6f, dy + 7.2f),
                            new PointF(dx + 6.1f, dy + 9.7f),
                            new PointF(dx + 10.4f, dy + 4.8f)
                        });
                    }
                }

                using (Pen borderPen = new Pen(borderColor, borderWidth))
                {
                    g.DrawPath(borderPen, cardPath);
                }
            }

            using (Font titleFont = new Font("Segoe UI", 8.8F, FontStyle.Bold))
            {
                Rectangle titleRect = new Rectangle(6, 58, Width - 12, 18);
                TextRenderer.DrawText(
                    g,
                    _title,
                    titleFont,
                    titleRect,
                    _selected ? (_theme.IsDark ? Color.White : _theme.AccentPressed) : _theme.TextPrimary,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            }

            using (Font subFont = new Font("Segoe UI", 7.6F, FontStyle.Regular))
            {
                Rectangle subRect = new Rectangle(4, 74, Width - 8, 16);
                TextRenderer.DrawText(
                    g,
                    _subtitle,
                    subFont,
                    subRect,
                    _theme.TextSecondary,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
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
            Size = new Size(106, 28);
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

            Color bg = _active ? _theme.SuccessSoft : _theme.WarningSoft;
            Color fg = _active ? _theme.Success : _theme.Warning;

            using (GraphicsPath path = ThemePalette.CreateRoundedRectPath(0.5f, 0.5f, Width - 1.5f, Height - 1.5f, (Height - 2.0f) / 2.0f))
            {
                using (SolidBrush fill = new SolidBrush(bg))
                {
                    g.FillPath(fill, path);
                }
                if (_hovered)
                {
                    using (Pen pen = new Pen(Color.FromArgb(140, fg), 1.0f))
                    {
                        g.DrawPath(pen, path);
                    }
                }
            }

            using (SolidBrush dot = new SolidBrush(fg))
            {
                g.FillEllipse(dot, 12.0f, (Height - 7.0f) / 2.0f, 7.0f, 7.0f);
            }

            string text = _active ? "Активен" : "На паузе";
            Rectangle textRect = new Rectangle(22, 0, Width - 26, Height);
            TextRenderer.DrawText(
                g,
                text,
                Font,
                textRect,
                fg,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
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
}
