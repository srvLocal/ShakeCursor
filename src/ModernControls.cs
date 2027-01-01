using System;
using System.Diagnostics;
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
            if (Parent != null)
            {
                Parent.Invalidate();
            }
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
            using (SolidBrush shadow = new SolidBrush(Color.FromArgb(_theme.IsDark ? 72 : 42, 0, 0, 0)))
            {
                g.FillEllipse(shadow, knobX + 0.5f, knobY + 1.0f, knobSize, knobSize);
            }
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
                using (LinearGradientBrush grad = new LinearGradientBrush(
                    new RectangleF(thumbPad, trackY, Math.Max(1.0f, filledW), trackH),
                    _theme.AccentPressed,
                    _theme.AccentHover,
                    LinearGradientMode.Horizontal))
                {
                    g.FillPath(grad, fillTrack);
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

            // Thumb with subtle drop shadow & crisp white outer rim
            float outerR = (_hovered || _dragging) ? 8.4f : 7.8f;
            using (SolidBrush shadowBrush = new SolidBrush(Color.FromArgb(_theme.IsDark ? 90 : 48, 0, 0, 0)))
            {
                g.FillEllipse(shadowBrush, thumbX - outerR + 0.5f, centerY - outerR + 1.0f, outerR * 2.0f, outerR * 2.0f);
            }
            using (SolidBrush outerBrush = new SolidBrush(Color.White))
            {
                g.FillEllipse(outerBrush, thumbX - outerR, centerY - outerR, outerR * 2.0f, outerR * 2.0f);
            }
            using (Pen outerPen = new Pen(Color.FromArgb(_theme.IsDark ? 55 : 185, 160, 168, 188), 1.0f))
            {
                g.DrawEllipse(outerPen, thumbX - outerR, centerY - outerR, outerR * 2.0f, outerR * 2.0f);
            }

            float innerR = _dragging ? 3.5f : (_hovered ? 4.6f : 4.2f);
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
        private bool _showPlayGlyph;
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

        public bool ShowPlayGlyph
        {
            get { return _showPlayGlyph; }
            set { _showPlayGlyph = value; Invalidate(); }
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

            if (_showPlayGlyph)
            {
                TextFormatFlags mFlags = TextFormatFlags.SingleLine | TextFormatFlags.NoPadding;
                Size textSize = TextRenderer.MeasureText(g, Text, Font, new Size(int.MaxValue, int.MaxValue), mFlags);
                int iconW = 9;
                int gap = 7;
                int totalW = iconW + gap + textSize.Width;
                float startX = (Width - totalW) / 2.0f;
                float cy = Height / 2.0f;
                using (SolidBrush triBrush = new SolidBrush(fg))
                {
                    PointF[] tri = new PointF[]
                    {
                        new PointF(startX, cy - 4.4f),
                        new PointF(startX + 8.0f, cy),
                        new PointF(startX, cy + 4.4f)
                    };
                    g.FillPolygon(triBrush, tri);
                }

                Rectangle textRect = new Rectangle((int)Math.Round(startX + iconW + gap), 0, textSize.Width + 4, Height);
                TextRenderer.DrawText(
                    g,
                    Text,
                    Font,
                    textRect,
                    fg,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
            }
            else
            {
                TextRenderer.DrawText(
                    g,
                    Text,
                    Font,
                    ClientRectangle,
                    fg,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            }
        }
    }

    public sealed class CursorPreviewBanner : Control
    {
        private enum PreviewAnimMode
        {
            None,
            ScaleSmooth,
            ShakeDemo,
            HoldDemo,
            RingPop
        }

        private readonly ThemePalette _theme;
        private readonly Timer _animTimer;
        private readonly Stopwatch _clock;
        private string _title;
        private string _subtitle;
        private CapturedCursor _previewCursor;

        private int _sensitivity = 5;
        private double _maxScale = 4.0;
        private double _holdDurationMs = 450.0;
        private bool _showLocateRing;
        private bool _previewSpotlight;
        private bool _previewCrosshair;
        private Color _ringColor;

        private PreviewAnimMode _animMode = PreviewAnimMode.None;
        private float _currentHeightPx = 26.2f;
        private float _targetHeightPx = 26.2f;
        private float _wiggleOffsetX;
        private float _holdProgress = -1.0f;
        private long _animStartMs;
        private bool _shakePopTriggered;
        private bool _demoWithWiggle;
        private long _pulseStartMs = -1;
        private double _pulseProgress = 1.0;
        private long _lastScalePulseMs = -1000;
        private bool _stageHovered;
        private bool _bannerHovered;
        private string _actionHintText = "Тест";

        public string ActionHintText
        {
            get { return _actionHintText; }
            set { _actionHintText = string.IsNullOrEmpty(value) ? "Test" : value; Invalidate(); }
        }

        public static float MapScaleToHeightPx(double maxScale)
        {
            double clamped = maxScale;
            if (double.IsNaN(clamped) || double.IsInfinity(clamped)) clamped = 4.0;
            if (clamped < 2.0) clamped = 2.0;
            if (clamped > 7.0) clamped = 7.0;
            return (float)(17.0 + ((clamped - 2.0) / 5.0) * 23.0);
        }

        public void UpdatePreview(string title, string subtitle, CapturedCursor previewCursor)
        {
            _title = title;
            _subtitle = subtitle;
            _previewCursor = previewCursor;
            if (Visible && _previewCursor != null && _previewCursor.IsAnimated)
            {
                EnsureTimerRunning();
            }
            Invalidate();
        }

        public void SyncParametersSilently(int sensitivity, double maxScale, double holdDurationMs, bool showLocateRing, Color ringColor)
        {
            SyncParametersSilently(sensitivity, maxScale, holdDurationMs, showLocateRing, ringColor, false, false);
        }

        public void SyncParametersSilently(int sensitivity, double maxScale, double holdDurationMs, bool showLocateRing, Color ringColor, bool previewSpotlight)
        {
            SyncParametersSilently(sensitivity, maxScale, holdDurationMs, showLocateRing, ringColor, previewSpotlight, false);
        }

        public void SyncParametersSilently(int sensitivity, double maxScale, double holdDurationMs, bool showLocateRing, Color ringColor, bool previewSpotlight, bool previewCrosshair)
        {
            _sensitivity = Math.Max(1, Math.Min(10, sensitivity));
            _maxScale = maxScale;
            _holdDurationMs = Math.Max(150.0, Math.Min(1500.0, holdDurationMs));
            _showLocateRing = showLocateRing;
            _ringColor = ringColor;
            _previewSpotlight = previewSpotlight;
            _previewCrosshair = previewCrosshair;

            _targetHeightPx = MapScaleToHeightPx(_maxScale);
            _currentHeightPx = _targetHeightPx;
            _animMode = PreviewAnimMode.None;
            _wiggleOffsetX = 0.0f;
            _holdProgress = -1.0f;
            _pulseStartMs = -1;
            _pulseProgress = 1.0;
            Invalidate();
        }

        public void OnCrosshairPreview(bool enabled)
        {
            _previewCrosshair = enabled;
            if (enabled)
            {
                _animMode = PreviewAnimMode.RingPop;
                _animStartMs = _clock.ElapsedMilliseconds;
                _wiggleOffsetX = 0.0f;
                _holdProgress = -1.0f;
                EnsureTimerRunning();
            }
            Invalidate();
        }

        public void OnSpotlightPreview(bool enabled)
        {
            _previewSpotlight = enabled;
            if (enabled)
            {
                _animMode = PreviewAnimMode.RingPop;
                _animStartMs = _clock.ElapsedMilliseconds;
                _wiggleOffsetX = 0.0f;
                _holdProgress = -1.0f;
                EnsureTimerRunning();
            }
            Invalidate();
        }

        public void OnRingColorPreview(Color ringColor)
        {
            _ringColor = ringColor;
            _animMode = PreviewAnimMode.RingPop;
            _animStartMs = _clock.ElapsedMilliseconds;
            _pulseStartMs = _animStartMs;
            _pulseProgress = 0.0;
            _wiggleOffsetX = 0.0f;
            _holdProgress = -1.0f;
            EnsureTimerRunning();
            Invalidate();
        }

        public void OnMaxScalePreview(double maxScale)
        {
            _maxScale = maxScale;
            _targetHeightPx = MapScaleToHeightPx(_maxScale);
            _animMode = PreviewAnimMode.ScaleSmooth;
            _wiggleOffsetX = 0.0f;
            _holdProgress = -1.0f;

            long now = _clock.ElapsedMilliseconds;
            if (_showLocateRing && (now - _lastScalePulseMs) >= 320)
            {
                _pulseStartMs = now;
                _pulseProgress = 0.0;
                _lastScalePulseMs = now;
            }

            EnsureTimerRunning();
            Invalidate();
        }

        public void OnSensitivityPreview(int sensitivity)
        {
            _sensitivity = Math.Max(1, Math.Min(10, sensitivity));
            _animMode = PreviewAnimMode.ShakeDemo;
            _animStartMs = _clock.ElapsedMilliseconds;
            _shakePopTriggered = false;
            _holdProgress = -1.0f;
            EnsureTimerRunning();
        }

        public void OnHoldPresetPreview(double holdDurationMs)
        {
            _holdDurationMs = Math.Max(150.0, Math.Min(1500.0, holdDurationMs));
            _animMode = PreviewAnimMode.HoldDemo;
            _demoWithWiggle = false;
            _animStartMs = _clock.ElapsedMilliseconds;
            _wiggleOffsetX = 0.0f;
            _holdProgress = -1.0f;
            if (_showLocateRing)
            {
                _pulseStartMs = _animStartMs;
                _pulseProgress = 0.0;
            }
            EnsureTimerRunning();
        }

        public void OnLocateRingPreview(bool enabled)
        {
            _showLocateRing = enabled;
            if (enabled)
            {
                _animMode = PreviewAnimMode.RingPop;
                _animStartMs = _clock.ElapsedMilliseconds;
                _pulseStartMs = _animStartMs;
                _pulseProgress = 0.0;
                _wiggleOffsetX = 0.0f;
                _holdProgress = -1.0f;
                EnsureTimerRunning();
            }
            else
            {
                _pulseStartMs = -1;
                _pulseProgress = 1.0;
                Invalidate();
            }
        }

        public void PlayFullDemo()
        {
            _animMode = PreviewAnimMode.HoldDemo;
            _demoWithWiggle = true;
            _animStartMs = _clock.ElapsedMilliseconds;
            _holdProgress = -1.0f;
            _shakePopTriggered = false;
            EnsureTimerRunning();
        }

        private void EnsureTimerRunning()
        {
            if (Visible && !IsDisposed && !_animTimer.Enabled)
            {
                _animTimer.Start();
            }
        }

        public CursorPreviewBanner(ThemePalette theme)
        {
            _theme = theme;
            _ringColor = theme.Accent;
            _title = "Авторежим";
            _subtitle = string.Empty;
            _clock = Stopwatch.StartNew();
            _animTimer = new Timer();
            _animTimer.Interval = 16;
            _animTimer.Tick += OnAnimTick;

            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Size = new Size(468, 64);
            BackColor = theme.CardBg;
        }

        private RectangleF GetStageRect()
        {
            float stageSize = Height - 14.0f;
            return new RectangleF(8.0f, 7.0f, stageSize, stageSize);
        }

        private void OnAnimTick(object sender, EventArgs e)
        {
            if (!Visible || IsDisposed)
            {
                _animTimer.Stop();
                return;
            }

            long nowMs = _clock.ElapsedMilliseconds;

            if (_pulseStartMs >= 0)
            {
                _pulseProgress = Math.Min(1.0, (nowMs - _pulseStartMs) / 360.0);
                if (_pulseProgress >= 1.0)
                {
                    _pulseStartMs = -1;
                }
            }

            if (_animMode == PreviewAnimMode.ScaleSmooth)
            {
                float diff = _targetHeightPx - _currentHeightPx;
                if (Math.Abs(diff) < 0.15f)
                {
                    _currentHeightPx = _targetHeightPx;
                    _animMode = PreviewAnimMode.None;
                }
                else
                {
                    _currentHeightPx += diff * 0.34f;
                }
            }
            else if (_animMode == PreviewAnimMode.ShakeDemo)
            {
                double elapsed = Math.Max(0.0, nowMs - _animStartMs);
                double sensNorm = (_sensitivity - 1) / 9.0;

                if (elapsed <= 280.0)
                {
                    double wt = elapsed / 280.0;
                    double amp = 9.0 - sensNorm * 5.0;
                    double cycles = 1.75 + sensNorm * 1.45;
                    _wiggleOffsetX = (float)(Math.Sin(wt * Math.PI * 2.0 * cycles) * Math.Sin(wt * Math.PI) * amp);
                }
                else
                {
                    _wiggleOffsetX = 0.0f;
                }

                double triggerMs = 155.0 - sensNorm * 105.0;
                float compactH = Math.Max(14.0f, _targetHeightPx * 0.52f);
                if (elapsed < triggerMs)
                {
                    _currentHeightPx += (compactH - _currentHeightPx) * 0.28f;
                }
                else
                {
                    if (!_shakePopTriggered)
                    {
                        _shakePopTriggered = true;
                        if (_showLocateRing)
                        {
                            _pulseStartMs = nowMs;
                            _pulseProgress = 0.0;
                        }
                    }

                    double popElapsed = elapsed - triggerMs;
                    if (popElapsed < 170.0)
                    {
                        double pt = popElapsed / 170.0;
                        double eased = 1.0 - Math.Pow(1.0 - pt, 3.0);
                        double overshoot = Math.Sin(pt * Math.PI) * 0.06 * _targetHeightPx;
                        _currentHeightPx = (float)(compactH + (_targetHeightPx - compactH) * eased + overshoot);
                    }
                    else
                    {
                        _currentHeightPx += (_targetHeightPx - _currentHeightPx) * 0.3f;
                    }
                }

                if (elapsed >= 560.0)
                {
                    _wiggleOffsetX = 0.0f;
                    _currentHeightPx = _targetHeightPx;
                    _animMode = PreviewAnimMode.None;
                }
            }
            else if (_animMode == PreviewAnimMode.HoldDemo)
            {
                double elapsed = Math.Max(0.0, nowMs - _animStartMs);
                double preWiggleMs = _demoWithWiggle ? 180.0 : 0.0;
                const float baseH = 13.5f;
                const double growMs = 120.0;
                const double shrinkMs = 220.0;
                const double pauseMs = 220.0;
                const double restoreMs = 200.0;

                if (elapsed < preWiggleMs)
                {
                    double wt = elapsed / preWiggleMs;
                    _wiggleOffsetX = (float)(Math.Sin(wt * Math.PI * 4.5) * Math.Sin(wt * Math.PI) * 5.5);
                    _currentHeightPx = baseH;
                    _holdProgress = -1.0f;
                }
                else
                {
                    _wiggleOffsetX = 0.0f;
                    double t0 = elapsed - preWiggleMs;
                    if (_demoWithWiggle && !_shakePopTriggered)
                    {
                        _shakePopTriggered = true;
                        if (_showLocateRing)
                        {
                            _pulseStartMs = nowMs;
                            _pulseProgress = 0.0;
                        }
                    }

                    if (t0 < growMs)
                    {
                        double u = t0 / growMs;
                        double eased = 1.0 - Math.Pow(1.0 - u, 3.0);
                        _currentHeightPx = (float)(baseH + (_targetHeightPx - baseH) * eased);
                        _holdProgress = -1.0f;
                    }
                    else if (t0 < growMs + _holdDurationMs)
                    {
                        double ht = (t0 - growMs) / _holdDurationMs;
                        _currentHeightPx = _targetHeightPx;
                        _holdProgress = (float)Math.Max(0.0, Math.Min(1.0, 1.0 - ht));
                    }
                    else if (t0 < growMs + _holdDurationMs + shrinkMs)
                    {
                        double u = (t0 - growMs - _holdDurationMs) / shrinkMs;
                        double eased = (u < 0.5)
                            ? (4.0 * u * u * u)
                            : (1.0 - Math.Pow(-2.0 * u + 2.0, 3.0) / 2.0);
                        _currentHeightPx = (float)(_targetHeightPx + (baseH - _targetHeightPx) * eased);
                        _holdProgress = -1.0f;
                    }
                    else if (t0 < growMs + _holdDurationMs + shrinkMs + pauseMs)
                    {
                        _currentHeightPx = baseH;
                        _holdProgress = -1.0f;
                    }
                    else if (t0 < growMs + _holdDurationMs + shrinkMs + pauseMs + restoreMs)
                    {
                        double u = (t0 - growMs - _holdDurationMs - shrinkMs - pauseMs) / restoreMs;
                        double eased = 1.0 - Math.Pow(1.0 - u, 3.0);
                        _currentHeightPx = (float)(baseH + (_targetHeightPx - baseH) * eased);
                        _holdProgress = -1.0f;
                    }
                    else
                    {
                        _currentHeightPx = _targetHeightPx;
                        _holdProgress = -1.0f;
                        _animMode = PreviewAnimMode.None;
                    }
                }
            }
            else if (_animMode == PreviewAnimMode.RingPop)
            {
                double elapsed = Math.Max(0.0, nowMs - _animStartMs);
                double u = Math.Min(1.0, elapsed / 360.0);
                _currentHeightPx = _targetHeightPx * (1.0f + 0.08f * (float)Math.Sin(u * Math.PI));
                if (u >= 1.0)
                {
                    _currentHeightPx = _targetHeightPx;
                    _animMode = PreviewAnimMode.None;
                }
            }

            if (_animMode == PreviewAnimMode.None && _pulseStartMs < 0 && !(_previewCursor != null && _previewCursor.IsAnimated))
            {
                _animTimer.Stop();
            }

            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            bool stageHov = GetStageRect().Contains(e.X, e.Y);
            if (!_bannerHovered || stageHov != _stageHovered)
            {
                _bannerHovered = true;
                _stageHovered = stageHov;
                Cursor = Cursors.Hand;
                Invalidate();
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            if (_bannerHovered || _stageHovered)
            {
                _bannerHovered = false;
                _stageHovered = false;
                Cursor = Cursors.Default;
                Invalidate();
            }
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                PlayFullDemo();
            }
            base.OnMouseDown(e);
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (!Visible)
            {
                _animTimer.Stop();
                _animMode = PreviewAnimMode.None;
                _wiggleOffsetX = 0.0f;
                _holdProgress = -1.0f;
                _pulseStartMs = -1;
                _pulseProgress = 1.0;
                _currentHeightPx = _targetHeightPx;
            }
            else if (_previewCursor != null && _previewCursor.IsAnimated)
            {
                EnsureTimerRunning();
            }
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

            RectangleF stage = GetStageRect();
            using (GraphicsPath stagePath = ThemePalette.CreateRoundedRectPath(stage.X, stage.Y, stage.Width, stage.Height, 7.0f))
            {
                using (SolidBrush stageFill = new SolidBrush(_theme.PreviewBg))
                {
                    g.FillPath(stageFill, stagePath);
                }

                using (SolidBrush dot = new SolidBrush(_theme.PreviewGridDot))
                {
                    for (float dx = stage.X + 9; dx < stage.Right - 4; dx += 12)
                    {
                        for (float dy = stage.Y + 9; dy < stage.Bottom - 4; dy += 12)
                        {
                            g.FillEllipse(dot, dx, dy, 1.7f, 1.7f);
                        }
                    }
                }

                GraphicsState clipState = g.Save();
                g.SetClip(stagePath);

                float stageCenterX = stage.Left + stage.Width * 0.5f;
                float stageCenterY = stage.Top + stage.Height * 0.5f;

                // Subtle studio ambient accent glow inside preview stage
                float glowR = stage.Width * 0.58f;
                using (GraphicsPath glowPath = new GraphicsPath())
                {
                    glowPath.AddEllipse(stageCenterX - glowR, stageCenterY - glowR, glowR * 2.0f, glowR * 2.0f);
                    using (PathGradientBrush pgb = new PathGradientBrush(glowPath))
                    {
                        pgb.CenterPoint = new PointF(stageCenterX, stageCenterY);
                        pgb.CenterColor = Color.FromArgb(_theme.IsDark ? 36 : 24, _ringColor);
                        pgb.SurroundColors = new Color[] { Color.FromArgb(0, _ringColor) };
                        g.FillPath(pgb, glowPath);
                    }
                }

                if (_previewSpotlight)
                {
                    using (SolidBrush dim = new SolidBrush(Color.FromArgb(_theme.IsDark ? 128 : 110, 8, 10, 16)))
                    {
                        g.FillRectangle(dim, stage);
                    }
                    float spotR = stage.Width * 0.36f;
                    float spotCx = stageCenterX + _wiggleOffsetX;
                    using (GraphicsPath spotPath = new GraphicsPath())
                    {
                        spotPath.AddEllipse(spotCx - spotR, stageCenterY - spotR, spotR * 2.0f, spotR * 2.0f);
                        using (PathGradientBrush pgb = new PathGradientBrush(spotPath))
                        {
                            pgb.CenterPoint = new PointF(spotCx, stageCenterY);
                            pgb.CenterColor = Color.FromArgb(_theme.IsDark ? 72 : 120, 240, 246, 255);
                            pgb.SurroundColors = new Color[] { Color.FromArgb(0, 8, 10, 16) };
                            g.FillPath(pgb, spotPath);
                        }
                    }
                }

                if (_previewCrosshair)
                {
                    float chCx = stageCenterX + _wiggleOffsetX;
                    float chCy = stageCenterY;
                    float gap = 11.0f;
                    bool isWhiteLine = _ringColor.R > 215 && _ringColor.G > 215 && _ringColor.B > 215;
                    if (isWhiteLine)
                    {
                        using (Pen backPen = new Pen(Color.FromArgb(90, 18, 18, 24), 3.0f))
                        {
                            if (chCx - gap > stage.Left + 2.0f) g.DrawLine(backPen, stage.Left + 2.0f, chCy, chCx - gap, chCy);
                            if (chCx + gap < stage.Right - 2.0f) g.DrawLine(backPen, chCx + gap, chCy, stage.Right - 2.0f, chCy);
                            if (chCy - gap > stage.Top + 2.0f) g.DrawLine(backPen, chCx, stage.Top + 2.0f, chCx, chCy - gap);
                            if (chCy + gap < stage.Bottom - 2.0f) g.DrawLine(backPen, chCx, chCy + gap, chCx, stage.Bottom - 2.0f);
                        }
                    }
                    using (Pen chPen = new Pen(Color.FromArgb(190, _ringColor), 1.3f))
                    {
                        if (chCx - gap > stage.Left + 2.0f) g.DrawLine(chPen, stage.Left + 2.0f, chCy, chCx - gap, chCy);
                        if (chCx + gap < stage.Right - 2.0f) g.DrawLine(chPen, chCx + gap, chCy, stage.Right - 2.0f, chCy);
                        if (chCy - gap > stage.Top + 2.0f) g.DrawLine(chPen, chCx, stage.Top + 2.0f, chCx, chCy - gap);
                        if (chCy + gap < stage.Bottom - 2.0f) g.DrawLine(chPen, chCx, chCy + gap, chCx, stage.Bottom - 2.0f);
                    }
                }

                if (_pulseProgress < 1.0)
                {
                    double t = Math.Max(0.0, Math.Min(1.0, _pulseProgress));
                    double eased = 1.0 - (1.0 - t) * (1.0 - t) * (1.0 - t);
                    float maxR = stage.Width * 0.44f;
                    float r = (float)(6.0 + (maxR - 6.0) * eased);
                    int alpha = (int)Math.Round(210.0 * (1.0 - t) * (1.0 - t * 0.35));
                    if (alpha > 2)
                    {
                        float strokeW = (float)Math.Max(1.1, 2.3 * (1.0 - t * 0.5));
                        float ringCx = stageCenterX + _wiggleOffsetX;
                        RectangleF ringRect = new RectangleF(ringCx - r, stageCenterY - r, r * 2.0f, r * 2.0f);
                        bool isBrightWhite = _ringColor.R > 215 && _ringColor.G > 215 && _ringColor.B > 215;
                        if (isBrightWhite)
                        {
                            using (Pen backingPen = new Pen(Color.FromArgb(alpha / 3, 18, 18, 24), strokeW * 2.2f))
                            {
                                g.DrawEllipse(backingPen, ringRect);
                            }
                        }
                        using (Pen glowPen = new Pen(Color.FromArgb(alpha / 3, _ringColor), strokeW * 2.3f))
                        {
                            g.DrawEllipse(glowPen, ringRect);
                        }
                        using (Pen mainPen = new Pen(Color.FromArgb(alpha, _ringColor), strokeW))
                        {
                            g.DrawEllipse(mainPen, ringRect);
                        }
                    }
                }

                float clampedH = Math.Min(Math.Max(10.0f, _currentHeightPx), stage.Height - 8.0f);
                if (_previewCursor != null && _previewCursor.Image != null)
                {
                    CursorFrame frame = _previewCursor.IsAnimated
                        ? _previewCursor.GetFrameAt(_clock.ElapsedMilliseconds)
                        : _previewCursor.PrimaryFrame;
                    if (frame != null && frame.Image != null)
                    {
                        float maxFit = stage.Width - 10.0f;
                        float drawH = clampedH;
                        float drawW = drawH * frame.AspectRatio;
                        if (drawW > maxFit)
                        {
                            drawW = maxFit;
                            drawH = drawW / Math.Max(0.05f, frame.AspectRatio);
                        }
                        if (drawH > maxFit)
                        {
                            drawH = maxFit;
                            drawW = drawH * frame.AspectRatio;
                        }
                        float hotspotX = stageCenterX + _wiggleOffsetX - drawW * 0.5f + drawW * frame.HotspotRatioX;
                        float hotspotY = stageCenterY - drawH * 0.5f + drawH * frame.HotspotRatioY;
                        CursorRenderer.DrawCapturedCursor(g, hotspotX, hotspotY, drawH, frame);
                    }
                }
                else
                {
                    float drawH = Math.Min(Math.Max(10.0f, _currentHeightPx), stage.Height - 10.0f);
                    float ox = stageCenterX + _wiggleOffsetX - drawH * 0.28f;
                    float oy = stageCenterY - drawH * 0.48f;
                    CursorRenderer.DrawArrow(g, ox, oy, drawH, "Windows");
                }

                if (_holdProgress >= 0.0f)
                {
                    float barW = stage.Width * Math.Max(0.0f, Math.Min(1.0f, _holdProgress));
                    if (barW > 0.5f)
                    {
                        using (SolidBrush barBrush = new SolidBrush(Color.FromArgb(215, _theme.Accent)))
                        {
                            g.FillRectangle(barBrush, stage.X, stage.Bottom - 2.5f, barW, 2.5f);
                        }
                    }
                }

                g.Restore(clipState);

                Color stageBorderColor = _stageHovered
                    ? (_theme.IsDark ? Color.FromArgb(88, 92, 112) : Color.FromArgb(180, 188, 206))
                    : _theme.CardBorder;
                using (Pen stageBorder = new Pen(stageBorderColor, 1.0f))
                {
                    g.DrawPath(stageBorder, stagePath);
                }
            }

            float pillW = 64.0f;
            float pillH = 24.0f;
            float pillX = Width - pillW - 12.0f;
            float pillY = (Height - pillH) / 2.0f;
            RectangleF pillRect = new RectangleF(pillX, pillY, pillW, pillH);

            int textX = (int)stage.Right + 13;
            int textW = Math.Max(10, (int)pillX - textX - 10);

            using (Font titleFont = new Font("Segoe UI", 9.2F, FontStyle.Bold))
            {
                int midY = Height / 2;
                Rectangle titleRect = new Rectangle(textX, midY - 19, textW, 20);
                TextRenderer.DrawText(
                    g,
                    _title,
                    titleFont,
                    titleRect,
                    _theme.TextPrimary,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }

            using (Font subFont = new Font("Segoe UI", 8.1F, FontStyle.Regular))
            {
                int midY = Height / 2;
                Rectangle subRect = new Rectangle(textX, midY + 1, textW, 18);
                TextRenderer.DrawText(
                    g,
                    _subtitle,
                    subFont,
                    subRect,
                    _theme.TextSecondary,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }

            // Interactive right-side "▶ Test" pill badge
            using (GraphicsPath pillPath = ThemePalette.CreateRoundedRectPath(pillRect.X, pillRect.Y, pillRect.Width, pillRect.Height, 12.0f))
            {
                Color pBg = _bannerHovered
                    ? Color.FromArgb(_theme.IsDark ? 50 : 32, _theme.Accent)
                    : (_theme.IsDark ? Color.FromArgb(40, 40, 50) : Color.White);
                Color pBorder = _bannerHovered
                    ? Color.FromArgb(_theme.IsDark ? 120 : 95, _theme.Accent)
                    : _theme.CardBorder;
                using (SolidBrush pf = new SolidBrush(pBg))
                {
                    g.FillPath(pf, pillPath);
                }
                using (Pen pp = new Pen(pBorder, 1.0f))
                {
                    g.DrawPath(pp, pillPath);
                }
            }

            Color pFg = _bannerHovered
                ? (_theme.IsDark ? Color.FromArgb(147, 197, 253) : _theme.Accent)
                : _theme.TextSecondary;
            using (Font hintFont = new Font("Segoe UI", 7.8F, FontStyle.Bold))
            {
                TextFormatFlags mFlags = TextFormatFlags.SingleLine | TextFormatFlags.NoPadding;
                Size hs = TextRenderer.MeasureText(g, _actionHintText, hintFont, new Size(int.MaxValue, int.MaxValue), mFlags);
                int iconW = 7;
                int gap = 5;
                float sx = pillRect.X + (pillRect.Width - (iconW + gap + hs.Width)) / 2.0f;
                float cy = pillRect.Y + pillRect.Height / 2.0f;
                using (SolidBrush triBrush = new SolidBrush(pFg))
                {
                    PointF[] tri = new PointF[]
                    {
                        new PointF(sx, cy - 3.6f),
                        new PointF(sx + 6.4f, cy),
                        new PointF(sx, cy + 3.6f)
                    };
                    g.FillPolygon(triBrush, tri);
                }
                Rectangle hr = new Rectangle((int)Math.Round(sx + iconW + gap), (int)Math.Round(pillRect.Y), hs.Width + 4, (int)Math.Round(pillRect.Height));
                TextRenderer.DrawText(
                    g,
                    _actionHintText,
                    hintFont,
                    hr,
                    pFg,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
            }
        }
    }

    public sealed class ExclusionsListControl : Control
    {
        private const int RowHeight = 30;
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

                            // Mini rounded process icon tile
                            float iconSize = 18.0f;
                            float iconX = PadX + 6.0f;
                            float iconY = rowY + (RowHeight - iconSize) / 2.0f;
                            using (GraphicsPath ip = ThemePalette.CreateRoundedRectPath(iconX, iconY, iconSize, iconSize, 5.0f))
                            {
                                using (SolidBrush ib = new SolidBrush(entry.IsAuto ? _theme.AccentSoft : _theme.SurfaceSubtle))
                                {
                                    g.FillPath(ib, ip);
                                }
                                Color iBorder = entry.IsAuto
                                    ? Color.FromArgb(65, _theme.Accent)
                                    : _theme.CardBorder;
                                using (Pen ipen = new Pen(iBorder, 1.0f))
                                {
                                    g.DrawPath(ipen, ip);
                                }
                            }
                            float icx = iconX + iconSize / 2.0f;
                            float icy = iconY + iconSize / 2.0f;
                            Color iColor = entry.IsAuto
                                ? (_theme.IsDark ? Color.FromArgb(147, 197, 253) : _theme.Accent)
                                : _theme.TextSecondary;
                            using (Pen gp = new Pen(iColor, 1.1f))
                            {
                                gp.StartCap = LineCap.Round;
                                gp.EndCap = LineCap.Round;
                                gp.LineJoin = LineJoin.Round;
                                if (entry.IsAuto)
                                {
                                    PointF[] miniShield = new PointF[]
                                    {
                                        new PointF(icx, icy - 4.4f),
                                        new PointF(icx + 3.8f, icy - 2.8f),
                                        new PointF(icx + 3.3f, icy + 1.0f),
                                        new PointF(icx, icy + 4.4f),
                                        new PointF(icx - 3.3f, icy + 1.0f),
                                        new PointF(icx - 3.8f, icy - 2.8f)
                                    };
                                    g.DrawPolygon(gp, miniShield);
                                }
                                else
                                {
                                    using (GraphicsPath wp = ThemePalette.CreateRoundedRectPath(icx - 4.0f, icy - 3.4f, 8.0f, 6.8f, 1.3f))
                                    {
                                        g.DrawPath(gp, wp);
                                    }
                                    g.DrawLine(gp, icx - 3.6f, icy - 1.2f, icx + 3.6f, icy - 1.2f);
                                }
                            }

                            int textRight = rowRight - 28;
                            if (entry.IsAuto)
                            {
                                int badgeW = 38;
                                int badgeH = 16;
                                int badgeX = (isHovered ? rowRight - 28 : rowRight - 6) - badgeW;
                                int badgeY = rowY + (RowHeight - badgeH) / 2;
                                textRight = badgeX - 6;

                                using (GraphicsPath bp = ThemePalette.CreateRoundedRectPath(badgeX, badgeY, badgeW, badgeH, 8.0f))
                                {
                                    using (SolidBrush bb = new SolidBrush(_theme.AccentSoft))
                                    {
                                        g.FillPath(bb, bp);
                                    }
                                    using (Pen bpen = new Pen(Color.FromArgb(65, _theme.Accent), 1.0f))
                                    {
                                        g.DrawPath(bpen, bp);
                                    }
                                }

                                TextRenderer.DrawText(
                                    g,
                                    _autoBadgeText,
                                    badgeFont,
                                    new Rectangle(badgeX, badgeY, badgeW, badgeH),
                                    _theme.IsDark ? Color.FromArgb(147, 197, 253) : _theme.AccentPressed,
                                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
                            }

                            Rectangle textRect = new Rectangle(PadX + 30, rowY, Math.Max(20, textRight - (PadX + 30)), RowHeight);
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

            Color bg;
            Color border;
            Color dotColor;
            Color textColor;

            if (_active)
            {
                bg = _theme.IsDark
                    ? (_hovered ? Color.FromArgb(28, 54, 40) : Color.FromArgb(20, 40, 30))
                    : (_hovered ? Color.FromArgb(220, 250, 232) : _theme.SuccessSoft);
                border = Color.FromArgb(_theme.IsDark ? (_hovered ? 100 : 72) : (_hovered ? 120 : 85), _theme.Success);
                dotColor = _theme.Success;
                textColor = _theme.IsDark ? Color.FromArgb(187, 247, 208) : Color.FromArgb(21, 128, 61);
            }
            else
            {
                bg = _theme.IsDark
                    ? (_hovered ? Color.FromArgb(60, 46, 24) : _theme.WarningSoft)
                    : _theme.WarningSoft;
                border = Color.FromArgb(_theme.IsDark ? 95 : 105, _theme.Warning);
                dotColor = _theme.Warning;
                textColor = _theme.IsDark ? Color.FromArgb(253, 230, 138) : Color.FromArgb(180, 83, 9);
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

            float dotX = 12.0f;
            float dotY = (Height - 7.0f) / 2.0f;
            using (SolidBrush halo = new SolidBrush(Color.FromArgb(72, dotColor)))
            {
                g.FillEllipse(halo, dotX - 3.0f, dotY - 3.0f, 13.0f, 13.0f);
            }
            using (SolidBrush dot = new SolidBrush(dotColor))
            {
                g.FillEllipse(dot, dotX, dotY, 7.0f, 7.0f);
            }

            string text = _active ? Localizer.T("status.active") : Localizer.T("status.paused");
            Rectangle textRect = new Rectangle(24, 0, Width - 28, Height);
            TextRenderer.DrawText(
                g,
                text,
                Font,
                textRect,
                textColor,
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

    public sealed class ThemePillButton : Control
    {
        private readonly ThemePalette _theme;
        private string _themeMode = "Auto";
        private bool _hovered;

        public string ThemeMode
        {
            get { return _themeMode; }
            set
            {
                _themeMode = ThemePalette.NormalizeThemeMode(value);
                Invalidate();
            }
        }

        public ThemePillButton(ThemePalette theme)
        {
            _theme = theme;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer, true);
            Size = new Size(34, 30);
            Cursor = Cursors.Hand;
        }

        public string NextSetting()
        {
            if (_themeMode == "Auto") return "Dark";
            if (_themeMode == "Dark") return "Light";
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

            Color iconColor = _hovered ? _theme.TextPrimary : _theme.TextSecondary;
            float cx = Width / 2.0f;
            float cy = Height / 2.0f;

            using (Pen p = new Pen(iconColor, 1.25f))
            using (SolidBrush b = new SolidBrush(iconColor))
            {
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;

                if (_themeMode == "Dark")
                {
                    // Crescent moon
                    using (GraphicsPath moon = new GraphicsPath())
                    {
                        moon.AddArc(cx - 5.5f, cy - 5.5f, 11.0f, 11.0f, 55, 250);
                        moon.AddArc(cx - 2.0f, cy - 6.0f, 9.0f, 9.5f, 250, -185);
                        moon.CloseFigure();
                        g.FillPath(b, moon);
                    }
                }
                else if (_themeMode == "Light")
                {
                    // Sun with crisp rays
                    g.DrawEllipse(p, cx - 3.2f, cy - 3.2f, 6.4f, 6.4f);
                    for (int i = 0; i < 8; i++)
                    {
                        double angle = i * (Math.PI / 4.0);
                        float x1 = cx + (float)(Math.Cos(angle) * 5.0);
                        float y1 = cy + (float)(Math.Sin(angle) * 5.0);
                        float x2 = cx + (float)(Math.Cos(angle) * 6.8);
                        float y2 = cy + (float)(Math.Sin(angle) * 6.8);
                        g.DrawLine(p, x1, y1, x2, y2);
                    }
                }
                else
                {
                    // Auto: half-filled contrast circle
                    g.DrawEllipse(p, cx - 5.5f, cy - 5.5f, 11.0f, 11.0f);
                    g.FillPie(b, cx - 5.5f, cy - 5.5f, 11.0f, 11.0f, 90, 180);
                }
            }
        }
    }

    public sealed class SegmentedControl : Control
    {
        private const int AnimDurationMs = 115;

        private readonly ThemePalette _theme;
        private readonly Timer _animTimer;
        private string[] _keys = new string[0];
        private string[] _labels = new string[0];
        private string[] _iconKeys = new string[0];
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
            SetOptions(keys, labels, null);
        }

        public void SetOptions(string[] keys, string[] labels, string[] iconKeys)
        {
            _keys = keys ?? new string[0];
            _labels = labels ?? new string[0];
            _iconKeys = iconKeys ?? new string[0];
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

                    // Smoothly sliding active indicator (elevated pill with top sheen + bottom accent bar)
                    RectangleF activeRect = new RectangleF(3.0f + _slideProgress * segW, 3.0f, segW, Height - 6.0f);
                    using (GraphicsPath ap = ThemePalette.CreateRoundedRectPath(activeRect.X, activeRect.Y, activeRect.Width, activeRect.Height, 5.5f))
                    {
                        if (_theme.IsDark)
                        {
                            using (LinearGradientBrush grad = new LinearGradientBrush(
                                activeRect,
                                Color.FromArgb(52, 52, 64),
                                Color.FromArgb(40, 40, 50),
                                LinearGradientMode.Vertical))
                            {
                                g.FillPath(grad, ap);
                            }

                            GraphicsState clip = g.Save();
                            g.SetClip(ap);
                            using (Pen sheen = new Pen(Color.FromArgb(26, 255, 255, 255), 1.0f))
                            {
                                g.DrawLine(sheen, activeRect.X + 5.0f, activeRect.Y + 1.0f, activeRect.Right - 5.0f, activeRect.Y + 1.0f);
                            }
                            g.Restore(clip);

                            using (Pen apPen = new Pen(Color.FromArgb(72, 72, 88), 1.0f))
                            {
                                g.DrawPath(apPen, ap);
                            }
                        }
                        else
                        {
                            using (SolidBrush ab = new SolidBrush(Color.White))
                            {
                                g.FillPath(ab, ap);
                            }
                            using (Pen apPen = new Pen(Color.FromArgb(214, 216, 226), 1.0f))
                            {
                                g.DrawPath(apPen, ap);
                            }
                        }
                    }

                    // Bottom sliding accent micro-pill
                    float indW = Math.Min(28.0f, Math.Max(14.0f, activeRect.Width * 0.22f));
                    float indX = activeRect.X + (activeRect.Width - indW) / 2.0f;
                    float indY = activeRect.Bottom - 3.2f;
                    using (GraphicsPath indPath = ThemePalette.CreateRoundedRectPath(indX, indY, indW, 2.5f, 1.25f))
                    using (SolidBrush indBrush = new SolidBrush(_theme.Accent))
                    {
                        g.FillPath(indBrush, indPath);
                    }

                    for (int i = 0; i < _keys.Length; i++)
                    {
                        RectangleF segRect = new RectangleF(3.0f + i * segW, 3.0f, segW, Height - 6.0f);
                        bool isSel = (i == _selectedIndex);
                        string text = i < _labels.Length ? _labels[i] : _keys[i];
                        string iconKey = (i < _iconKeys.Length) ? _iconKeys[i] : null;
                        Color fg = isSel ? _theme.TextPrimary : _theme.TextSecondary;
                        Color iconColor = isSel
                            ? (_theme.IsDark ? Color.FromArgb(147, 197, 253) : _theme.Accent)
                            : _theme.TextSecondary;

                        using (Font f = new Font(Font.FontFamily, Font.Size, isSel ? FontStyle.Bold : FontStyle.Regular))
                        {
                            if (!string.IsNullOrEmpty(iconKey))
                            {
                                TextFormatFlags mFlags = TextFormatFlags.SingleLine | TextFormatFlags.NoPadding;
                                Size ts = TextRenderer.MeasureText(g, text, f, new Size(int.MaxValue, int.MaxValue), mFlags);
                                int iconW = 13;
                                int gap = 6;
                                float sx = segRect.X + (segRect.Width - (iconW + gap + ts.Width)) / 2.0f;
                                float icy = segRect.Y + segRect.Height / 2.0f - 0.5f;
                                DrawTabIcon(g, sx + iconW / 2.0f, icy, iconKey, iconColor);

                                Rectangle textRect = new Rectangle((int)Math.Round(sx + iconW + gap), (int)Math.Round(segRect.Y - 0.5f), ts.Width + 4, (int)Math.Round(segRect.Height));
                                TextRenderer.DrawText(
                                    g,
                                    text,
                                    f,
                                    textRect,
                                    fg,
                                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
                            }
                            else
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
                }

                using (Pen borderPen = new Pen(_theme.CardBorder, 1.0f))
                {
                    g.DrawPath(borderPen, track);
                }
            }
        }

        private static void DrawTabIcon(Graphics g, float cx, float cy, string key, Color color)
        {
            using (Pen p = new Pen(color, 1.25f))
            using (SolidBrush b = new SolidBrush(color))
            {
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                p.LineJoin = LineJoin.Round;

                if (string.Equals(key, "general", StringComparison.OrdinalIgnoreCase))
                {
                    g.DrawLine(p, cx - 5.2f, cy - 2.6f, cx + 5.2f, cy - 2.6f);
                    g.DrawLine(p, cx - 5.2f, cy + 2.6f, cx + 5.2f, cy + 2.6f);
                    g.FillEllipse(b, cx - 2.8f, cy - 4.4f, 3.6f, 3.6f);
                    g.FillEllipse(b, cx + 0.4f, cy + 0.8f, 3.6f, 3.6f);
                }
                else if (string.Equals(key, "appearance", StringComparison.OrdinalIgnoreCase))
                {
                    PointF[] sparkle = new PointF[]
                    {
                        new PointF(cx, cy - 5.2f),
                        new PointF(cx + 1.4f, cy - 1.4f),
                        new PointF(cx + 5.2f, cy),
                        new PointF(cx + 1.4f, cy + 1.4f),
                        new PointF(cx, cy + 5.2f),
                        new PointF(cx - 1.4f, cy + 1.4f),
                        new PointF(cx - 5.2f, cy),
                        new PointF(cx - 1.4f, cy - 1.4f)
                    };
                    g.DrawPolygon(p, sparkle);
                }
                else if (string.Equals(key, "games", StringComparison.OrdinalIgnoreCase))
                {
                    PointF[] shield = new PointF[]
                    {
                        new PointF(cx, cy - 5.2f),
                        new PointF(cx + 4.4f, cy - 3.4f),
                        new PointF(cx + 3.8f, cy + 1.0f),
                        new PointF(cx, cy + 5.2f),
                        new PointF(cx - 3.8f, cy + 1.0f),
                        new PointF(cx - 4.4f, cy - 3.4f)
                    };
                    g.DrawPolygon(p, shield);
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

    public enum TrayMenuIconKind
    {
        None,
        Settings,
        Preview,
        Pause,
        Play,
        Clock,
        ClickRipple,
        Autostart,
        Update,
        Refresh,
        Export,
        Import,
        Preset,
        Reset,
        Exit
    }

    public sealed class ColorSwatchPicker : Control
    {
        private const int SwatchSize = 18;
        private const int SwatchGap = 10;

        private readonly ThemePalette _theme;
        private readonly string[] _keys = new string[] { "Sapphire", "White", "Emerald", "Amber", "System" };
        private int _selectedIndex;
        private int _hoverIndex = -1;

        public event EventHandler SelectedKeyChanged;

        public string SelectedKey
        {
            get
            {
                if (_selectedIndex >= 0 && _selectedIndex < _keys.Length)
                {
                    return _keys[_selectedIndex];
                }
                return "Sapphire";
            }
        }

        public ColorSwatchPicker(ThemePalette theme)
        {
            _theme = theme;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Size = new Size(_keys.Length * SwatchSize + (_keys.Length - 1) * SwatchGap + 12, 28);
            Cursor = Cursors.Hand;
            BackColor = theme.CardBg;
        }

        public void SetSelectedKeySilently(string key)
        {
            for (int i = 0; i < _keys.Length; i++)
            {
                if (string.Equals(_keys[i], key, StringComparison.OrdinalIgnoreCase))
                {
                    _selectedIndex = i;
                    Invalidate();
                    return;
                }
            }
            _selectedIndex = 0;
            Invalidate();
        }

        private RectangleF GetSwatchRect(int index)
        {
            float x = 6.0f + index * (SwatchSize + SwatchGap);
            float y = (Height - SwatchSize) / 2.0f;
            return new RectangleF(x, y, SwatchSize, SwatchSize);
        }

        private int HitTest(Point pt)
        {
            for (int i = 0; i < _keys.Length; i++)
            {
                RectangleF r = GetSwatchRect(i);
                r.Inflate(4.0f, 4.0f);
                if (r.Contains(pt))
                {
                    return i;
                }
            }
            return -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int idx = HitTest(e.Location);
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
                int idx = HitTest(e.Location);
                if (idx >= 0 && idx != _selectedIndex)
                {
                    _selectedIndex = idx;
                    Invalidate();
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
            using (SolidBrush bg = new SolidBrush(parentBg))
            {
                g.FillRectangle(bg, ClientRectangle);
            }

            for (int i = 0; i < _keys.Length; i++)
            {
                RectangleF r = GetSwatchRect(i);
                Color swatchColor = ThemePalette.ResolveRingColor(_keys[i], _theme);
                bool isSel = (i == _selectedIndex);
                bool isHov = (i == _hoverIndex);

                if (isSel)
                {
                    RectangleF ringRect = new RectangleF(r.X - 2.5f, r.Y - 2.5f, r.Width + 5.0f, r.Height + 5.0f);
                    using (Pen ringPen = new Pen(_theme.TextPrimary, 1.5f))
                    {
                        g.DrawEllipse(ringPen, ringRect);
                    }
                }
                else if (isHov)
                {
                    RectangleF ringRect = new RectangleF(r.X - 2.0f, r.Y - 2.0f, r.Width + 4.0f, r.Height + 4.0f);
                    using (Pen ringPen = new Pen(_theme.TextMuted, 1.2f))
                    {
                        g.DrawEllipse(ringPen, ringRect);
                    }
                }

                RectangleF inner = new RectangleF(r.X + 1.0f, r.Y + 1.0f, r.Width - 2.0f, r.Height - 2.0f);
                using (SolidBrush fill = new SolidBrush(swatchColor))
                {
                    g.FillEllipse(fill, inner);
                }

                bool isBrightWhite = swatchColor.R > 215 && swatchColor.G > 215 && swatchColor.B > 215;
                if (isBrightWhite)
                {
                    using (Pen border = new Pen(Color.FromArgb(_theme.IsDark ? 95 : 155, 113, 113, 122), 1.0f))
                    {
                        g.DrawEllipse(border, inner);
                    }
                }

                if (string.Equals(_keys[i], "System", StringComparison.OrdinalIgnoreCase))
                {
                    float cx = inner.Left + inner.Width / 2.0f;
                    float cy = inner.Top + inner.Height / 2.0f;
                    Color dotColor = ThemePalette.GetContrastTextColor(swatchColor);
                    using (SolidBrush dot = new SolidBrush(dotColor))
                    {
                        g.FillEllipse(dot, cx - 2.5f, cy - 2.5f, 5.0f, 5.0f);
                    }
                }
            }
        }
    }

    public sealed class TrayMenuHeaderControl : Control
    {
        private ThemePalette _theme;
        private readonly string _title = "ShakeCursor";
        private readonly string _version = AppVersion.Badge;
        private string _statusText = string.Empty;
        private bool _isActive = true;

        public TrayMenuHeaderControl(ThemePalette theme)
        {
            _theme = theme;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.Selectable, false);
            BackColor = theme.MenuBg;
            Size = new Size(232, 46);
        }

        public void UpdateTheme(ThemePalette theme)
        {
            _theme = theme;
            BackColor = theme.MenuBg;
            Invalidate();
        }

        public void SetStatus(bool isActive, string statusText)
        {
            _isActive = isActive;
            _statusText = statusText ?? string.Empty;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            using (SolidBrush bg = new SolidBrush(_theme.MenuBg))
            {
                g.FillRectangle(bg, ClientRectangle);
            }

            PremiumBadgeRenderer.DrawAppBadge(g, new Rectangle(9, 11, 24, 24), _theme);

            using (Font titleFont = new Font("Segoe UI", 9.0F, FontStyle.Bold))
            using (Font verFont = new Font("Segoe UI", 8.0F, FontStyle.Regular))
            {
                TextFormatFlags flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding;
                Size titleSize = TextRenderer.MeasureText(g, _title, titleFont, new Size(int.MaxValue, int.MaxValue), flags);
                TextRenderer.DrawText(g, _title, titleFont, new Rectangle(40, 7, titleSize.Width + 2, 18), _theme.TextPrimary, flags);
                int verX = 40 + titleSize.Width + 5;
                int verW = Math.Max(10, Width - verX - 8);
                TextRenderer.DrawText(g, _version, verFont, new Rectangle(verX, 8, verW, 17), _theme.TextMuted, flags | TextFormatFlags.EndEllipsis);
            }

            Color dotColor = _isActive ? _theme.Success : _theme.Warning;
            using (SolidBrush dotBrush = new SolidBrush(dotColor))
            {
                g.FillEllipse(dotBrush, 40.5f, 30.0f, 6.5f, 6.5f);
            }

            using (Font statusFont = new Font("Segoe UI", 8.0F, FontStyle.Regular))
            {
                TextRenderer.DrawText(
                    g,
                    _statusText,
                    statusFont,
                    new Rectangle(51, 25, Math.Max(10, Width - 59), 17),
                    _theme.TextSecondary,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            }
        }
    }

    public sealed class ThemedMenuRenderer : ToolStripProfessionalRenderer
    {
        private readonly ThemePalette _theme;

        public bool NativeRoundedCorners { get; set; }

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

        protected override void OnRenderImageMargin(ToolStripRenderEventArgs e)
        {
            // Keep uniform menu background with no legacy image margin strip
        }

        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            // Custom vector checkmark is drawn in OnRenderMenuItemBackground
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            if (NativeRoundedCorners)
            {
                return;
            }

            Rectangle r = new Rectangle(0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
            using (Pen pen = new Pen(_theme.MenuBorder, 1.0f))
            {
                e.Graphics.DrawRectangle(pen, r);
            }
        }

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            // Submenu chevron is rendered in OnRenderMenuItemBackground to avoid ArrowRectangle clipping on partial repaints
        }

        private static int GetVisibleItemWidth(ToolStripItem item, ToolStrip toolStrip)
        {
            if (toolStrip != null && toolStrip.ClientSize.Width > 0)
            {
                int avail = toolStrip.ClientSize.Width - item.Bounds.Left;
                if (avail > 0)
                {
                    return Math.Min(item.Width, avail);
                }
            }
            return item.Width;
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            TrayMenuIconKind icon = (e.Item.Tag is TrayMenuIconKind) ? (TrayMenuIconKind)e.Item.Tag : TrayMenuIconKind.None;
            ToolStripMenuItem mi = e.Item as ToolStripMenuItem;
            bool isChecked = (mi != null && mi.Checked);
            int visibleW = GetVisibleItemWidth(e.Item, e.ToolStrip);

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            if (e.Item.Selected && e.Item.Enabled)
            {
                RectangleF rect = new RectangleF(6.0f, 1.0f, Math.Max(10, visibleW - 12.0f), e.Item.Height - 2.0f);
                Color hoverColor;
                if (icon == TrayMenuIconKind.Exit || icon == TrayMenuIconKind.Reset)
                {
                    hoverColor = _theme.DangerSoft;
                }
                else if (icon == TrayMenuIconKind.Update)
                {
                    hoverColor = _theme.AccentSoft;
                }
                else
                {
                    hoverColor = _theme.MenuHover;
                }

                using (GraphicsPath path = ThemePalette.CreateRoundedRectPath(rect.X, rect.Y, rect.Width, rect.Height, 6.0f))
                using (SolidBrush hover = new SolidBrush(hoverColor))
                {
                    g.FillPath(hover, path);
                }
            }

            if (icon != TrayMenuIconKind.None || isChecked)
            {
                Color fg;
                if (isChecked)
                {
                    fg = _theme.Accent;
                }
                else if (icon == TrayMenuIconKind.Update)
                {
                    fg = _theme.Accent;
                }
                else if ((icon == TrayMenuIconKind.Exit || icon == TrayMenuIconKind.Reset) && e.Item.Selected)
                {
                    fg = _theme.DangerText;
                }
                else if (e.Item.Selected)
                {
                    fg = _theme.TextPrimary;
                }
                else
                {
                    fg = _theme.TextSecondary;
                }

                DrawMenuGlyph(g, 21.0f, e.Item.Height / 2.0f, icon, isChecked, fg);
            }

            if (mi != null && mi.HasDropDownItems)
            {
                float cx = visibleW - 18.0f;
                float cy = e.Item.Height / 2.0f;
                Color arrowColor = e.Item.Selected ? _theme.TextPrimary : _theme.TextSecondary;
                using (Pen arrowPen = new Pen(arrowColor, 1.4f))
                {
                    arrowPen.StartCap = LineCap.Round;
                    arrowPen.EndCap = LineCap.Round;
                    arrowPen.LineJoin = LineJoin.Round;
                    g.DrawLines(arrowPen, new PointF[]
                    {
                        new PointF(cx - 2.0f, cy - 3.6f),
                        new PointF(cx + 1.8f, cy),
                        new PointF(cx - 2.0f, cy + 3.6f)
                    });
                }
            }

            if (ShouldDrawRowHairline(e.Item))
            {
                Color hairline = _theme.IsDark
                    ? Color.FromArgb(43, 43, 52)
                    : Color.FromArgb(228, 230, 238);
                int y = e.Item.Height - 1;
                using (Pen div = new Pen(hairline, 1.0f))
                {
                    g.DrawLine(div, 40, y, Math.Max(42, visibleW - 14), y);
                }
            }
        }

        private static bool ShouldDrawRowHairline(ToolStripItem item)
        {
            if (item == null || item.Owner == null || item.Selected)
            {
                return false;
            }

            ToolStripItemCollection items = item.Owner.Items;
            int idx = items.IndexOf(item);
            if (idx < 0)
            {
                return false;
            }

            for (int i = idx + 1; i < items.Count; i++)
            {
                ToolStripItem next = items[i];
                if (!next.Available)
                {
                    continue;
                }

                if (next is ToolStripSeparator)
                {
                    return false;
                }

                return true;
            }

            return false;
        }

        private static void DrawMenuGlyph(Graphics g, float cx, float cy, TrayMenuIconKind icon, bool isChecked, Color color)
        {
            using (Pen p = new Pen(color, 1.35f))
            {
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                p.LineJoin = LineJoin.Round;

                if (isChecked)
                {
                    g.DrawLines(p, new PointF[]
                    {
                        new PointF(cx - 4.2f, cy + 0.2f),
                        new PointF(cx - 1.2f, cy + 3.4f),
                        new PointF(cx + 4.4f, cy - 3.2f)
                    });
                    return;
                }

                switch (icon)
                {
                    case TrayMenuIconKind.Settings:
                        g.DrawEllipse(p, cx - 4.1f, cy - 4.1f, 8.2f, 8.2f);
                        g.DrawEllipse(p, cx - 1.8f, cy - 1.8f, 3.6f, 3.6f);
                        g.DrawLine(p, cx, cy - 5.8f, cx, cy - 4.2f);
                        g.DrawLine(p, cx, cy + 4.2f, cx, cy + 5.8f);
                        g.DrawLine(p, cx - 5.8f, cy, cx - 4.2f, cy);
                        g.DrawLine(p, cx + 4.2f, cy, cx + 5.8f, cy);
                        g.DrawLine(p, cx - 4.1f, cy - 4.1f, cx - 3.0f, cy - 3.0f);
                        g.DrawLine(p, cx + 3.0f, cy + 3.0f, cx + 4.1f, cy + 4.1f);
                        g.DrawLine(p, cx + 4.1f, cy - 4.1f, cx + 3.0f, cy - 3.0f);
                        g.DrawLine(p, cx - 3.0f, cy + 3.0f, cx - 4.1f, cy + 4.1f);
                        break;

                    case TrayMenuIconKind.Preview:
                        g.DrawEllipse(p, cx - 5.2f, cy - 5.2f, 10.4f, 10.4f);
                        g.DrawEllipse(p, cx - 2.0f, cy - 2.0f, 4.0f, 4.0f);
                        break;

                    case TrayMenuIconKind.Pause:
                        using (SolidBrush b = new SolidBrush(color))
                        {
                            using (GraphicsPath l = ThemePalette.CreateRoundedRectPath(cx - 3.2f, cy - 4.2f, 1.8f, 8.4f, 0.9f))
                            using (GraphicsPath r = ThemePalette.CreateRoundedRectPath(cx + 1.4f, cy - 4.2f, 1.8f, 8.4f, 0.9f))
                            {
                                g.FillPath(b, l);
                                g.FillPath(b, r);
                            }
                        }
                        break;

                    case TrayMenuIconKind.Play:
                        PointF[] tri = new PointF[]
                        {
                            new PointF(cx - 2.8f, cy - 4.4f),
                            new PointF(cx + 4.0f, cy),
                            new PointF(cx - 2.8f, cy + 4.4f)
                        };
                        g.DrawPolygon(p, tri);
                        break;

                    case TrayMenuIconKind.Clock:
                        g.DrawEllipse(p, cx - 5.2f, cy - 5.2f, 10.4f, 10.4f);
                        g.DrawLines(p, new PointF[]
                        {
                            new PointF(cx, cy - 3.0f),
                            new PointF(cx, cy),
                            new PointF(cx + 2.6f, cy + 1.2f)
                        });
                        break;

                    case TrayMenuIconKind.ClickRipple:
                        g.DrawEllipse(p, cx - 4.8f, cy - 4.8f, 9.6f, 9.6f);
                        using (SolidBrush dot = new SolidBrush(color))
                        {
                            g.FillEllipse(dot, cx - 1.7f, cy - 1.7f, 3.4f, 3.4f);
                        }
                        break;

                    case TrayMenuIconKind.Export:
                        g.DrawLine(p, cx, cy + 2.2f, cx, cy - 4.5f);
                        g.DrawLines(p, new PointF[]
                        {
                            new PointF(cx - 2.6f, cy - 1.9f),
                            new PointF(cx, cy - 4.6f),
                            new PointF(cx + 2.6f, cy - 1.9f)
                        });
                        g.DrawLine(p, cx - 4.2f, cy + 4.5f, cx + 4.2f, cy + 4.5f);
                        break;

                    case TrayMenuIconKind.Import:
                        g.DrawLine(p, cx, cy - 4.5f, cx, cy + 2.0f);
                        g.DrawLines(p, new PointF[]
                        {
                            new PointF(cx - 2.6f, cy - 0.6f),
                            new PointF(cx, cy + 2.1f),
                            new PointF(cx + 2.6f, cy - 0.6f)
                        });
                        g.DrawLine(p, cx - 4.2f, cy + 4.5f, cx + 4.2f, cy + 4.5f);
                        break;

                    case TrayMenuIconKind.Preset:
                        PointF[] sparkle = new PointF[]
                        {
                            new PointF(cx, cy - 5.2f),
                            new PointF(cx + 1.5f, cy - 1.5f),
                            new PointF(cx + 5.2f, cy),
                            new PointF(cx + 1.5f, cy + 1.5f),
                            new PointF(cx, cy + 5.2f),
                            new PointF(cx - 1.5f, cy + 1.5f),
                            new PointF(cx - 5.2f, cy),
                            new PointF(cx - 1.5f, cy - 1.5f)
                        };
                        g.DrawPolygon(p, sparkle);
                        break;

                    case TrayMenuIconKind.Reset:
                        g.DrawArc(p, cx - 4.6f, cy - 4.6f, 9.2f, 9.2f, 210, 285);
                        g.DrawLines(p, new PointF[]
                        {
                            new PointF(cx - 4.4f, cy - 4.4f),
                            new PointF(cx - 4.6f, cy - 1.4f),
                            new PointF(cx - 1.8f, cy - 2.0f)
                        });
                        break;

                    case TrayMenuIconKind.Autostart:
                        g.DrawArc(p, cx - 4.6f, cy - 4.0f, 9.2f, 9.2f, 305, 290);
                        g.DrawLine(p, cx, cy - 5.4f, cx, cy - 1.0f);
                        break;

                    case TrayMenuIconKind.Update:
                        g.DrawLine(p, cx, cy - 4.5f, cx, cy + 2.0f);
                        g.DrawLines(p, new PointF[]
                        {
                            new PointF(cx - 2.8f, cy - 0.6f),
                            new PointF(cx, cy + 2.2f),
                            new PointF(cx + 2.8f, cy - 0.6f)
                        });
                        g.DrawLine(p, cx - 4.2f, cy + 4.6f, cx + 4.2f, cy + 4.6f);
                        break;

                    case TrayMenuIconKind.Refresh:
                        g.DrawArc(p, cx - 4.6f, cy - 4.6f, 9.2f, 9.2f, 35, 285);
                        g.DrawLines(p, new PointF[]
                        {
                            new PointF(cx + 1.8f, cy - 4.8f),
                            new PointF(cx + 4.2f, cy - 2.6f),
                            new PointF(cx + 1.5f, cy - 2.2f)
                        });
                        break;

                    case TrayMenuIconKind.Exit:
                        g.DrawLines(p, new PointF[]
                        {
                            new PointF(cx - 1.0f, cy - 4.6f),
                            new PointF(cx - 4.6f, cy - 4.6f),
                            new PointF(cx - 4.6f, cy + 4.6f),
                            new PointF(cx - 1.0f, cy + 4.6f)
                        });
                        g.DrawLine(p, cx - 1.6f, cy, cx + 4.6f, cy);
                        g.DrawLines(p, new PointF[]
                        {
                            new PointF(cx + 2.2f, cy - 2.4f),
                            new PointF(cx + 4.6f, cy),
                            new PointF(cx + 2.2f, cy + 2.4f)
                        });
                        break;
                }
            }
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            TrayMenuIconKind icon = (e.Item.Tag is TrayMenuIconKind) ? (TrayMenuIconKind)e.Item.Tag : TrayMenuIconKind.None;
            if (icon == TrayMenuIconKind.Update)
            {
                e.TextColor = _theme.Accent;
            }
            else if ((icon == TrayMenuIconKind.Exit || icon == TrayMenuIconKind.Reset) && e.Item.Selected)
            {
                e.TextColor = _theme.DangerText;
            }
            else
            {
                e.TextColor = _theme.TextPrimary;
            }
            int visibleW = GetVisibleItemWidth(e.Item, e.ToolStrip);
            e.TextRectangle = new Rectangle(40, 0, Math.Max(10, visibleW - 64), e.Item.Height);
            e.TextFormat = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            int y = e.Item.Height / 2;
            Color sepColor = _theme.IsDark
                ? Color.FromArgb(60, 60, 74)
                : Color.FromArgb(208, 211, 222);
            using (Pen pen = new Pen(sepColor, 1.0f))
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
        Browser,
        GameShield,
        Keyboard,
        Monitors,
        PulseRing,
        Spotlight,
        Crosshair,
        ClickRipple,
        QuickHotkeys,
        TrayIcon,
        Wake,
        Shortcut,
        Launch
    }

    public static class PremiumBadgeRenderer
    {
        public static void DrawAppBadge(Graphics g, Rectangle rect, ThemePalette theme)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF r = new RectangleF(rect.X + 0.5f, rect.Y + 0.5f, rect.Width - 1.5f, rect.Height - 1.5f);
            float cornerRadius = Math.Max(4.5f, Math.Min(11.0f, rect.Height * 0.26f));
            using (GraphicsPath path = ThemePalette.CreateRoundedRectPath(r.X, r.Y, r.Width, r.Height, cornerRadius))
            {
                Color top = theme.IsDark ? Color.FromArgb(42, 46, 62) : Color.White;
                Color bot = theme.IsDark ? Color.FromArgb(24, 26, 35) : Color.FromArgb(242, 244, 250);
                Color rim = theme.IsDark ? Color.FromArgb(68, 74, 96) : Color.FromArgb(216, 220, 232);

                using (LinearGradientBrush grad = new LinearGradientBrush(
                    r,
                    top,
                    bot,
                    LinearGradientMode.Vertical))
                {
                    g.FillPath(grad, path);
                }

                if (theme.IsDark)
                {
                    GraphicsState clip = g.Save();
                    g.SetClip(path);
                    using (Pen sheen = new Pen(Color.FromArgb(32, 255, 255, 255), 1.0f))
                    {
                        g.DrawLine(sheen, r.X + cornerRadius * 0.7f, r.Y + 1.0f, r.Right - cornerRadius * 0.7f, r.Y + 1.0f);
                    }
                    g.Restore(clip);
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
            Size = new Size(width, string.IsNullOrEmpty(_subtitle) ? 38 : 46);
            Cursor = Cursors.Hand;

            _toggle = new ToggleSwitch(theme);
            _toggle.Location = new Point(Width - _toggle.Width - 16, (Height - _toggle.Height) / 2);
            _toggle.Anchor = AnchorStyles.Right;
            _toggle.CheckedChanged += delegate { Invalidate(); };
            Controls.Add(_toggle);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (_toggle != null)
            {
                _toggle.Location = new Point(Width - _toggle.Width - 16, (Height - _toggle.Height) / 2);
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

            // Left rounded vector icon tile (reacts subtly to active toggle state)
            bool hasSubtitle = !string.IsNullOrEmpty(_subtitle);
            bool isOn = (_toggle != null && _toggle.Checked);
            float tileSize = hasSubtitle ? 28.0f : 24.0f;
            float tx = hasSubtitle ? 16.0f : 14.0f;
            float ty = (Height - tileSize) / 2.0f;
            RectangleF tileRect = new RectangleF(tx, ty, tileSize, tileSize);
            using (GraphicsPath tp = ThemePalette.CreateRoundedRectPath(tileRect.X, tileRect.Y, tileRect.Width, tileRect.Height, 7.0f))
            {
                Color tileFill;
                Color tileBorder;
                if (isOn)
                {
                    tileFill = _theme.IsDark
                        ? Color.FromArgb(_hovered ? 52 : 36, _theme.Accent)
                        : Color.FromArgb(_hovered ? 36 : 24, _theme.Accent);
                    tileBorder = _theme.IsDark
                        ? Color.FromArgb(_hovered ? 115 : 82, _theme.Accent)
                        : Color.FromArgb(_hovered ? 95 : 68, _theme.Accent);
                }
                else
                {
                    tileFill = _hovered ? _theme.SurfaceHover : _theme.IconTileBg;
                    tileBorder = _hovered
                        ? (_theme.IsDark ? Color.FromArgb(58, 58, 70) : _theme.CardBorder)
                        : _theme.CardBorder;
                }

                using (SolidBrush tb = new SolidBrush(tileFill))
                {
                    g.FillPath(tb, tp);
                }
                using (Pen tpen = new Pen(tileBorder, 1.0f))
                {
                    g.DrawPath(tpen, tp);
                }
            }

            Color glyphColor = isOn
                ? (_theme.IsDark ? Color.FromArgb(147, 197, 253) : _theme.Accent)
                : (_hovered ? _theme.TextPrimary : _theme.TextSecondary);
            DrawIconGlyph(g, tx + tileSize / 2.0f, ty + tileSize / 2.0f, glyphColor);

            int textX = hasSubtitle ? 56 : 52;
            int textW = Math.Max(40, _toggle.Left - textX - 12);

            if (!hasSubtitle)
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
                        new Rectangle(textX, 5, textW, 19),
                        _theme.TextPrimary,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                }
                using (Font sf = new Font("Segoe UI", 8.0F, FontStyle.Regular))
                {
                    TextRenderer.DrawText(
                        g,
                        _subtitle,
                        sf,
                        new Rectangle(textX, 24, textW, 16),
                        _theme.TextMuted,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                }
            }

            if (_showDivider)
            {
                using (Pen div = new Pen(_theme.Divider, 1.0f))
                {
                    g.DrawLine(div, textX, Height - 1, Width - 18, Height - 1);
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

                    case SettingIconKind.Browser:
                        // Rounded browser frame + title bar + 2 tiny dots
                        using (GraphicsPath bp = ThemePalette.CreateRoundedRectPath(cx - 5.8f, cy - 4.6f, 11.6f, 9.2f, 2.0f))
                        {
                            g.DrawPath(p, bp);
                        }
                        g.DrawLine(p, cx - 5.4f, cy - 1.5f, cx + 5.4f, cy - 1.5f);
                        using (SolidBrush bdot = new SolidBrush(color))
                        {
                            g.FillEllipse(bdot, cx - 3.9f, cy - 3.6f, 1.5f, 1.5f);
                            g.FillEllipse(bdot, cx - 1.5f, cy - 3.6f, 1.5f, 1.5f);
                        }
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

                    case SettingIconKind.Spotlight:
                        // Spotlight halo: solid center dot + dashed/soft outer arcs
                        g.DrawArc(p, cx - 5.8f, cy - 5.8f, 11.6f, 11.6f, 15, 60);
                        g.DrawArc(p, cx - 5.8f, cy - 5.8f, 11.6f, 11.6f, 105, 60);
                        g.DrawArc(p, cx - 5.8f, cy - 5.8f, 11.6f, 11.6f, 195, 60);
                        g.DrawArc(p, cx - 5.8f, cy - 5.8f, 11.6f, 11.6f, 285, 60);
                        using (SolidBrush core = new SolidBrush(color))
                        {
                            g.FillEllipse(core, cx - 2.6f, cy - 2.6f, 5.2f, 5.2f);
                        }
                        break;

                    case SettingIconKind.Crosshair:
                        // Four cardinal reticle lines around an open center gap
                        g.DrawLine(p, cx - 6.0f, cy, cx - 2.3f, cy);
                        g.DrawLine(p, cx + 2.3f, cy, cx + 6.0f, cy);
                        g.DrawLine(p, cx, cy - 6.0f, cx, cy - 2.3f);
                        g.DrawLine(p, cx, cy + 2.3f, cx, cy + 6.0f);
                        break;

                    case SettingIconKind.Wake:
                        // Horizon line + rising half-sun arc + 3 short rays
                        g.DrawLine(p, cx - 5.8f, cy + 2.8f, cx + 5.8f, cy + 2.8f);
                        g.DrawArc(p, cx - 3.6f, cy - 0.8f, 7.2f, 7.2f, 180, 180);
                        g.DrawLine(p, cx, cy - 5.2f, cx, cy - 3.2f);
                        g.DrawLine(p, cx - 4.2f, cy - 3.2f, cx - 2.9f, cy - 1.9f);
                        g.DrawLine(p, cx + 4.2f, cy - 3.2f, cx + 2.9f, cy - 1.9f);
                        break;

                    case SettingIconKind.QuickHotkeys:
                        // Lightning bolt for quick hotkeys
                        PointF[] bolt = new PointF[]
                        {
                            new PointF(cx + 1.0f, cy - 5.8f),
                            new PointF(cx - 4.0f, cy + 0.6f),
                            new PointF(cx - 0.3f, cy + 0.6f),
                            new PointF(cx - 1.4f, cy + 5.8f),
                            new PointF(cx + 4.0f, cy - 0.8f),
                            new PointF(cx + 0.3f, cy - 0.8f)
                        };
                        g.DrawPolygon(p, bolt);
                        break;

                    case SettingIconKind.ClickRipple:
                        // Outer click wave + crisp center dot + ripple burst
                        g.DrawArc(p, cx - 5.6f, cy - 5.6f, 11.2f, 11.2f, 195, 195);
                        g.DrawLine(p, cx, cy - 0.5f, cx + 4.4f, cy + 4.6f);
                        g.DrawLine(p, cx, cy - 0.5f, cx + 0.5f, cy + 5.2f);
                        using (SolidBrush dot = new SolidBrush(color))
                        {
                            g.FillEllipse(dot, cx - 1.5f, cy - 1.5f, 3.0f, 3.0f);
                        }
                        break;

                    case SettingIconKind.TrayIcon:
                        // Minimal eye visibility icon
                        g.DrawArc(p, cx - 5.8f, cy - 3.6f, 11.6f, 11.0f, 200, 140);
                        g.DrawArc(p, cx - 5.8f, cy - 7.4f, 11.6f, 11.0f, 20, 140);
                        using (SolidBrush pupil = new SolidBrush(color))
                        {
                            g.FillEllipse(pupil, cx - 1.7f, cy - 1.7f, 3.4f, 3.4f);
                        }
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

    public sealed class ValuePillBadge : Control
    {
        private readonly ThemePalette _theme;

        public ValuePillBadge(ThemePalette theme)
        {
            _theme = theme;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Size = new Size(100, 22);
            BackColor = theme.CardBg;
            Font = new Font("Segoe UI", 8.1F, FontStyle.Regular);
        }

        protected override void OnTextChanged(EventArgs e)
        {
            Invalidate();
            base.OnTextChanged(e);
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

            string text = Text ?? string.Empty;
            TextFormatFlags mFlags = TextFormatFlags.SingleLine | TextFormatFlags.NoPadding;
            Size ts = TextRenderer.MeasureText(g, text, Font, new Size(int.MaxValue, int.MaxValue), mFlags);
            float pillW = Math.Min(Width - 1.0f, Math.Max(42.0f, ts.Width + 16.0f));
            float pillH = Math.Max(18.0f, Height - 1.5f);
            float pillX = Width - pillW - 0.5f;
            float pillY = (Height - pillH) / 2.0f;

            using (GraphicsPath path = ThemePalette.CreateRoundedRectPath(pillX, pillY, pillW, pillH, 6.0f))
            {
                using (SolidBrush fill = new SolidBrush(_theme.SurfaceSubtle))
                {
                    g.FillPath(fill, path);
                }
                using (Pen pen = new Pen(_theme.CardBorder, 1.0f))
                {
                    g.DrawPath(pen, path);
                }
            }

            Rectangle textRect = new Rectangle((int)Math.Round(pillX), 0, (int)Math.Round(pillW), Height);
            TextRenderer.DrawText(
                g,
                text,
                Font,
                textRect,
                _theme.TextPrimary,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
        }
    }

    public enum GhostLinkIcon
    {
        None,
        Updates,
        Profile
    }

    public sealed class GhostLinkButton : Control
    {
        private readonly ThemePalette _theme;
        private readonly GhostLinkIcon _icon;
        private bool _hovered;
        private bool _isMuted;

        public bool IsMuted
        {
            get { return _isMuted; }
            set { _isMuted = value; Cursor = value ? Cursors.Default : Cursors.Hand; Invalidate(); }
        }

        public GhostLinkButton(ThemePalette theme, GhostLinkIcon icon)
        {
            _theme = theme;
            _icon = icon;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Size = new Size(92, 24);
            BackColor = theme.WindowBg;
            Font = new Font("Segoe UI", 8.1F, FontStyle.Regular);
            Cursor = Cursors.Hand;
        }

        public void FitToText()
        {
            Size ts = TextRenderer.MeasureText(Text ?? string.Empty, Font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
            int iconSpace = (_icon != GhostLinkIcon.None) ? 16 : 0;
            Width = Math.Max(48, ts.Width + iconSpace + 16);
            Invalidate();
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
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color parentBg = Parent != null ? Parent.BackColor : _theme.WindowBg;
            using (SolidBrush bg = new SolidBrush(parentBg))
            {
                g.FillRectangle(bg, ClientRectangle);
            }

            if (_hovered && !_isMuted)
            {
                using (GraphicsPath path = ThemePalette.CreateRoundedRectPath(0.5f, 0.5f, Width - 1.5f, Height - 1.5f, 6.0f))
                {
                    using (SolidBrush fill = new SolidBrush(_theme.SurfaceSubtle))
                    {
                        g.FillPath(fill, path);
                    }
                    using (Pen pen = new Pen(_theme.CardBorder, 1.0f))
                    {
                        g.DrawPath(pen, path);
                    }
                }
            }

            Color fg = _isMuted
                ? _theme.TextMuted
                : (_hovered ? _theme.TextPrimary : _theme.TextSecondary);

            int textX = 7;
            if (_icon != GhostLinkIcon.None)
            {
                float cx = 12.5f;
                float cy = Height / 2.0f;
                using (Pen p = new Pen(fg, 1.25f))
                {
                    p.StartCap = LineCap.Round;
                    p.EndCap = LineCap.Round;
                    p.LineJoin = LineJoin.Round;
                    if (_icon == GhostLinkIcon.Updates)
                    {
                        g.DrawArc(p, cx - 4.0f, cy - 4.0f, 8.0f, 8.0f, 35, 285);
                        g.DrawLines(p, new PointF[]
                        {
                            new PointF(cx + 1.5f, cy - 4.2f),
                            new PointF(cx + 3.8f, cy - 2.2f),
                            new PointF(cx + 1.2f, cy - 1.8f)
                        });
                    }
                    else if (_icon == GhostLinkIcon.Profile)
                    {
                        g.DrawLine(p, cx - 4.0f, cy - 2.2f, cx + 4.0f, cy - 2.2f);
                        g.DrawLine(p, cx - 4.0f, cy + 2.2f, cx + 4.0f, cy + 2.2f);
                        using (SolidBrush b = new SolidBrush(fg))
                        {
                            g.FillEllipse(b, cx - 2.2f, cy - 3.8f, 3.2f, 3.2f);
                            g.FillEllipse(b, cx + 0.2f, cy + 0.6f, 3.2f, 3.2f);
                        }
                    }
                }
                textX = 22;
            }

            Rectangle textRect = new Rectangle(textX, 0, Math.Max(10, Width - textX - 4), Height);
            TextRenderer.DrawText(
                g,
                Text ?? string.Empty,
                Font,
                textRect,
                fg,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
        }
    }

    public sealed class HotkeyRecorderButton : Control
    {
        private readonly ThemePalette _theme;
        private string _displayText = string.Empty;
        private string _recordingText = "Press keys…";
        private bool _isRecording;
        private bool _hovered;

        public event Action<bool> RecordingStateChanged;
        public event Action<bool, bool, bool, int> KeyComboCaptured;
        public event Action ResetToDefaultRequested;

        public string DisplayText
        {
            get { return _displayText; }
            set { _displayText = value ?? string.Empty; Invalidate(); }
        }

        public string RecordingText
        {
            get { return _recordingText; }
            set { _recordingText = string.IsNullOrEmpty(value) ? "Press keys…" : value; Invalidate(); }
        }

        public bool IsRecording
        {
            get { return _isRecording; }
        }

        public HotkeyRecorderButton(ThemePalette theme)
        {
            _theme = theme;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable |
                     ControlStyles.ResizeRedraw, true);
            Size = new Size(146, 20);
            BackColor = theme.CardBg;
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI", 7.8F, FontStyle.Bold);
        }

        public void CancelRecording()
        {
            SetRecording(false);
        }

        private void SetRecording(bool recording)
        {
            if (_isRecording == recording)
            {
                return;
            }
            _isRecording = recording;
            Invalidate();
            Action<bool> handler = RecordingStateChanged;
            if (handler != null)
            {
                handler(recording);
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

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                Focus();
                SetRecording(!_isRecording);
            }
            else if (e.Button == MouseButtons.Right)
            {
                SetRecording(false);
                Action reset = ResetToDefaultRequested;
                if (reset != null)
                {
                    reset();
                }
            }
            base.OnMouseDown(e);
        }

        protected override void OnPreviewKeyDown(PreviewKeyDownEventArgs e)
        {
            if (_isRecording)
            {
                e.IsInputKey = true;
            }
            base.OnPreviewKeyDown(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (!_isRecording)
            {
                base.OnKeyDown(e);
                return;
            }

            e.Handled = true;
            e.SuppressKeyPress = true;

            int vk = (int)e.KeyCode;
            if (vk == 0x1B) // Escape cancels
            {
                SetRecording(false);
                return;
            }

            // Ignore bare modifier press while user builds chord
            if (vk == 0x10 || vk == 0x11 || vk == 0x12 || vk == 0x5B || vk == 0x5C || (vk >= 0xA0 && vk <= 0xA5))
            {
                return;
            }

            Action<bool, bool, bool, int> captured = KeyComboCaptured;
            if (captured != null)
            {
                captured(e.Control, e.Alt, e.Shift, vk);
            }
            SetRecording(false);
        }

        protected override void OnLostFocus(EventArgs e)
        {
            SetRecording(false);
            base.OnLostFocus(e);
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

            Color fillColor;
            Color borderColor;
            Color textColor;

            if (_isRecording)
            {
                fillColor = _theme.AccentSoft;
                borderColor = _theme.Accent;
                textColor = _theme.IsDark ? Color.FromArgb(147, 197, 253) : _theme.Accent;
            }
            else if (_hovered)
            {
                fillColor = _theme.SurfaceHover;
                borderColor = Color.FromArgb(_theme.IsDark ? 120 : 100, _theme.Accent);
                textColor = _theme.TextPrimary;
            }
            else
            {
                fillColor = _theme.SurfaceSubtle;
                borderColor = _theme.CardBorder;
                textColor = _theme.TextPrimary;
            }

            using (GraphicsPath kp = ThemePalette.CreateRoundedRectPath(0.5f, 0.5f, Width - 1.5f, Height - 1.5f, 5.0f))
            {
                using (SolidBrush kf = new SolidBrush(fillColor))
                {
                    g.FillPath(kf, kp);
                }
                using (Pen bp = new Pen(borderColor, _isRecording ? 1.3f : 1.0f))
                {
                    g.DrawPath(bp, kp);
                }
            }

            TextRenderer.DrawText(
                g,
                _isRecording ? _recordingText : _displayText,
                Font,
                ClientRectangle,
                textColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }
    }
}
