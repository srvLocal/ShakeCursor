using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Windows.Forms;

namespace ShakeCursor
{
    public sealed class SettingsForm : Form
    {
        private readonly AppSettings _settings;
        private readonly uint _ownProcessId;
        private readonly ThemePalette _theme;
        private CapturedCursor _previewUserCursor;
        private bool _loading;

        private StatusPillButton _statusPill;
        private ToggleSwitch _tglAutoStart;
        private ToggleSwitch _tglPauseFullscreen;
        private ToggleSwitch _tglAutoDetectGames;

        private StyleCardButton _cardAuto;
        private StyleCardButton _cardWindows;
        private StyleCardButton _cardMacOs;

        private ModernSlider _sliderSensitivity;
        private Label _lblSensBadge;
        private ModernSlider _sliderMaxScale;
        private Label _lblScaleBadge;

        private ListBox _lstExclusions;
        private Label _lblEmptyExclusions;
        private ModernButton _btnScanGames;
        private ModernButton _btnAddRunning;
        private ModernButton _btnAddManual;
        private ModernButton _btnRemove;

        private ModernButton _btnPreview;
        private ModernButton _btnClose;

        public event Action<AppSettings> SettingsChanged;
        public event Action PreviewRequested;
        public event Action TogglePauseRequested;

        public SettingsForm(AppSettings settings, Icon appIcon, uint ownProcessId, ThemePalette theme)
        {
            _settings = settings;
            _ownProcessId = ownProcessId;
            _theme = theme ?? ThemePalette.CreateCurrent();

            if (appIcon != null)
            {
                Icon = appIcon;
            }

            InitializeLayout();
            RefreshAutoCursorPreview();
            LoadFromSettings();
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (Visible && !Disposing && !IsDisposed)
            {
                RefreshAutoCursorPreview();
            }
        }

        private void RefreshAutoCursorPreview()
        {
            if (_cardAuto == null)
            {
                return;
            }

            if (_previewUserCursor != null)
            {
                _previewUserCursor.Dispose();
                _previewUserCursor = null;
            }

            UserCursorMode mode = CustomCursorCapture.DetectUserCursorMode();
            string subtitle;
            if (mode == UserCursorMode.AccessibilityStyled)
            {
                _previewUserCursor = CustomCursorCapture.CapturePreviewCursor(mode);
                subtitle = "Стиль Windows";
            }
            else if (mode == UserCursorMode.CustomFile)
            {
                _previewUserCursor = CustomCursorCapture.CapturePreviewCursor(mode);
                subtitle = "Твой кастомный";
            }
            else
            {
                subtitle = "Умный выбор";
            }

            _cardAuto.UpdatePreview(subtitle, _previewUserCursor);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ThemePalette.ApplyWindowChrome(Handle, _theme.IsDark);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_previewUserCursor != null)
                {
                    _previewUserCursor.Dispose();
                }
            }
            base.Dispose(disposing);
        }

        public void RefreshFromExternalChange()
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action(RefreshFromExternalChange));
                return;
            }

            RefreshAutoCursorPreview();
            LoadFromSettings();
        }

        private void InitializeLayout()
        {
            Text = "ShakeCursor — Настройки";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96F, 96F);
            Font = new Font("Segoe UI", 9.0F, FontStyle.Regular);
            BackColor = _theme.WindowBg;
            ForeColor = _theme.TextPrimary;
            ClientSize = new Size(540, 646);

            int pad = 18;
            int cardW = ClientSize.Width - pad * 2;
            int y = 16;

            // Header
            Panel headerBadge = new Panel();
            headerBadge.Location = new Point(pad, y + 2);
            headerBadge.Size = new Size(40, 40);
            headerBadge.BackColor = _theme.WindowBg;
            headerBadge.Paint += OnHeaderBadgePaint;
            Controls.Add(headerBadge);

            Label lblTitle = new Label();
            lblTitle.Text = "ShakeCursor";
            lblTitle.Font = new Font("Segoe UI", 14.5F, FontStyle.Bold);
            lblTitle.ForeColor = _theme.TextPrimary;
            lblTitle.BackColor = _theme.WindowBg;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(pad + 52, y - 1);
            Controls.Add(lblTitle);

            Label lblSubtitle = new Label();
            lblSubtitle.Text = "Увеличение курсора при встряхивании";
            lblSubtitle.Font = new Font("Segoe UI", 8.8F, FontStyle.Regular);
            lblSubtitle.ForeColor = _theme.TextSecondary;
            lblSubtitle.BackColor = _theme.WindowBg;
            lblSubtitle.AutoSize = true;
            lblSubtitle.Location = new Point(pad + 53, y + 26);
            Controls.Add(lblSubtitle);

            _statusPill = new StatusPillButton(_theme);
            _statusPill.Location = new Point(ClientSize.Width - pad - _statusPill.Width, y + 8);
            _statusPill.Click += delegate
            {
                Action handler = TogglePauseRequested;
                if (handler != null)
                {
                    handler();
                }
            };
            Controls.Add(_statusPill);

            y += 58;

            // Card 1: Общие настройки
            RoundedCardPanel cardGeneral = new RoundedCardPanel(_theme);
            cardGeneral.Location = new Point(pad, y);
            cardGeneral.Size = new Size(cardW, 174);

            AddCardHeader(cardGeneral, "Общие настройки", 16, 12);

            _tglAutoStart = AddToggleRow(
                cardGeneral,
                "Запускать вместе с Windows",
                "Утилита стартует тихо в области уведомлений",
                38,
                true);

            _tglPauseFullscreen = AddToggleRow(
                cardGeneral,
                "Автопауза в полноэкранном режиме",
                "Не мешает в играх, фильмах и презентациях",
                83,
                true);

            _tglAutoDetectGames = AddToggleRow(
                cardGeneral,
                "Автоопределение игр",
                "Steam, Epic, Riot и др. — добавляет игры сам",
                128,
                false);

            Controls.Add(cardGeneral);
            y += cardGeneral.Height + 12;

            // Card 2: Внешний вид и отклик
            RoundedCardPanel cardAppearance = new RoundedCardPanel(_theme);
            cardAppearance.Location = new Point(pad, y);
            cardAppearance.Size = new Size(cardW, 202);

            AddCardHeader(cardAppearance, "Внешний вид и отклик", 16, 12);

            int cardGap = 10;
            int styleW = (cardW - 32 - cardGap * 2) / 3;
            int styleY = 38;

            _cardAuto = new StyleCardButton(_theme, "Auto", "Авто", "Умный выбор", null);
            _cardAuto.Location = new Point(16, styleY);
            _cardAuto.Size = new Size(styleW, 96);
            _cardAuto.Click += OnStyleCardClick;

            _cardWindows = new StyleCardButton(_theme, "Windows", "Windows 11", "Белый вектор", null);
            _cardWindows.Location = new Point(16 + styleW + cardGap, styleY);
            _cardWindows.Size = new Size(styleW, 96);
            _cardWindows.Click += OnStyleCardClick;

            _cardMacOs = new StyleCardButton(_theme, "MacOS", "macOS", "Чёрный вектор", null);
            _cardMacOs.Location = new Point(16 + (styleW + cardGap) * 2, styleY);
            _cardMacOs.Size = new Size(styleW, 96);
            _cardMacOs.Click += OnStyleCardClick;

            cardAppearance.Controls.Add(_cardAuto);
            cardAppearance.Controls.Add(_cardWindows);
            cardAppearance.Controls.Add(_cardMacOs);

            // Sliders
            int row1Y = 144;
            Label lblSens = new Label();
            lblSens.Text = "Чувствительность";
            lblSens.ForeColor = _theme.TextPrimary;
            lblSens.BackColor = _theme.CardBg;
            lblSens.AutoSize = true;
            lblSens.Location = new Point(16, row1Y + 4);

            _sliderSensitivity = new ModernSlider(_theme);
            _sliderSensitivity.Minimum = 1;
            _sliderSensitivity.Maximum = 10;
            _sliderSensitivity.Location = new Point(156, row1Y);
            _sliderSensitivity.Size = new Size(218, 24);
            _sliderSensitivity.ValueChanged += OnSensitivityChanged;

            _lblSensBadge = new Label();
            _lblSensBadge.ForeColor = _theme.TextSecondary;
            _lblSensBadge.BackColor = _theme.CardBg;
            _lblSensBadge.Location = new Point(382, row1Y + 4);
            _lblSensBadge.Size = new Size(cardW - 398, 18);
            _lblSensBadge.TextAlign = ContentAlignment.MiddleRight;

            int row2Y = 171;
            Label lblScale = new Label();
            lblScale.Text = "Макс. размер";
            lblScale.ForeColor = _theme.TextPrimary;
            lblScale.BackColor = _theme.CardBg;
            lblScale.AutoSize = true;
            lblScale.Location = new Point(16, row2Y + 4);

            _sliderMaxScale = new ModernSlider(_theme);
            _sliderMaxScale.Minimum = 4;
            _sliderMaxScale.Maximum = 14;
            _sliderMaxScale.Location = new Point(156, row2Y);
            _sliderMaxScale.Size = new Size(218, 24);
            _sliderMaxScale.ValueChanged += OnMaxScaleChanged;

            _lblScaleBadge = new Label();
            _lblScaleBadge.ForeColor = _theme.TextSecondary;
            _lblScaleBadge.BackColor = _theme.CardBg;
            _lblScaleBadge.Location = new Point(382, row2Y + 4);
            _lblScaleBadge.Size = new Size(cardW - 398, 18);
            _lblScaleBadge.TextAlign = ContentAlignment.MiddleRight;

            cardAppearance.Controls.Add(lblSens);
            cardAppearance.Controls.Add(_sliderSensitivity);
            cardAppearance.Controls.Add(_lblSensBadge);
            cardAppearance.Controls.Add(lblScale);
            cardAppearance.Controls.Add(_sliderMaxScale);
            cardAppearance.Controls.Add(_lblScaleBadge);

            Controls.Add(cardAppearance);
            y += cardAppearance.Height + 12;

            // Card 3: Исключения
            RoundedCardPanel cardExcl = new RoundedCardPanel(_theme);
            cardExcl.Location = new Point(pad, y);
            cardExcl.Size = new Size(cardW, 134);

            AddCardHeader(cardExcl, "Исключения для игр и приложений", 16, 10);

            Panel listFrame = new Panel();
            listFrame.Location = new Point(16, 33);
            listFrame.Size = new Size(cardW - 32, 54);
            listFrame.BackColor = _theme.PreviewBg;
            listFrame.Paint += delegate(object s, PaintEventArgs pe)
            {
                using (Pen border = new Pen(_theme.CardBorder, 1.0f))
                {
                    pe.Graphics.DrawRectangle(border, 0, 0, listFrame.Width - 1, listFrame.Height - 1);
                }
            };

            _lstExclusions = new ListBox();
            _lstExclusions.BorderStyle = BorderStyle.None;
            _lstExclusions.BackColor = _theme.PreviewBg;
            _lstExclusions.ForeColor = _theme.TextPrimary;
            _lstExclusions.DrawMode = DrawMode.OwnerDrawFixed;
            _lstExclusions.ItemHeight = 22;
            _lstExclusions.Location = new Point(2, 2);
            _lstExclusions.Size = new Size(listFrame.Width - 4, listFrame.Height - 4);
            _lstExclusions.IntegralHeight = false;
            _lstExclusions.DrawItem += OnDrawExclusionItem;
            _lstExclusions.SelectedIndexChanged += OnExclusionSelectionChanged;

            _lblEmptyExclusions = new Label();
            _lblEmptyExclusions.Text = "Пока пусто — игры добавятся сами или нажми «Найти игры»";
            _lblEmptyExclusions.Font = new Font("Segoe UI", 8.2F, FontStyle.Regular);
            _lblEmptyExclusions.ForeColor = _theme.TextMuted;
            _lblEmptyExclusions.BackColor = _theme.PreviewBg;
            _lblEmptyExclusions.AutoSize = false;
            _lblEmptyExclusions.TextAlign = ContentAlignment.MiddleCenter;
            _lblEmptyExclusions.Location = new Point(6, 4);
            _lblEmptyExclusions.Size = new Size(listFrame.Width - 12, listFrame.Height - 8);

            listFrame.Controls.Add(_lstExclusions);
            listFrame.Controls.Add(_lblEmptyExclusions);
            _lblEmptyExclusions.BringToFront();
            cardExcl.Controls.Add(listFrame);

            int btnY = 95;
            int innerW = cardW - 32;
            int bGap = 8;
            int wScan = 114;
            int wRun = 132;
            int wMan = 112;
            int wDel = innerW - wScan - wRun - wMan - bGap * 3;

            _btnScanGames = new ModernButton(_theme);
            _btnScanGames.Text = "Найти игры";
            _btnScanGames.Location = new Point(16, btnY);
            _btnScanGames.Size = new Size(wScan, 29);
            _btnScanGames.Click += OnScanGamesClick;

            _btnAddRunning = new ModernButton(_theme);
            _btnAddRunning.Text = "+ Из запущенных";
            _btnAddRunning.Location = new Point(16 + wScan + bGap, btnY);
            _btnAddRunning.Size = new Size(wRun, 29);
            _btnAddRunning.Click += OnAddRunningClick;

            _btnAddManual = new ModernButton(_theme);
            _btnAddManual.Text = "+ Вручную";
            _btnAddManual.Location = new Point(16 + wScan + wRun + bGap * 2, btnY);
            _btnAddManual.Size = new Size(wMan, 29);
            _btnAddManual.Click += OnAddManualClick;

            _btnRemove = new ModernButton(_theme);
            _btnRemove.Text = "Удалить";
            _btnRemove.IsDanger = true;
            _btnRemove.Enabled = false;
            _btnRemove.Location = new Point(16 + wScan + wRun + wMan + bGap * 3, btnY);
            _btnRemove.Size = new Size(wDel, 29);
            _btnRemove.Click += OnRemoveExclusionClick;

            cardExcl.Controls.Add(_btnScanGames);
            cardExcl.Controls.Add(_btnAddRunning);
            cardExcl.Controls.Add(_btnAddManual);
            cardExcl.Controls.Add(_btnRemove);

            Controls.Add(cardExcl);
            y += cardExcl.Height + 12;

            // Footer
            Label lblAuthor = new Label();
            lblAuthor.Text = "ShakeCursor v1.1 · SystemFix";
            lblAuthor.Font = new Font("Segoe UI", 8.5F, FontStyle.Regular);
            lblAuthor.ForeColor = _theme.TextMuted;
            lblAuthor.BackColor = _theme.WindowBg;
            lblAuthor.AutoSize = true;
            lblAuthor.Location = new Point(pad + 2, y + 7);
            Controls.Add(lblAuthor);

            _btnClose = new ModernButton(_theme);
            _btnClose.Text = "Закрыть";
            _btnClose.Location = new Point(ClientSize.Width - pad - 94, y);
            _btnClose.Size = new Size(94, 32);
            _btnClose.Click += delegate { Hide(); };

            _btnPreview = new ModernButton(_theme);
            _btnPreview.Text = "Проверить эффект";
            _btnPreview.IsPrimary = true;
            _btnPreview.Location = new Point(_btnClose.Left - 156, y);
            _btnPreview.Size = new Size(146, 32);
            _btnPreview.Click += delegate
            {
                Action handler = PreviewRequested;
                if (handler != null)
                {
                    handler();
                }
            };

            Controls.Add(_btnPreview);
            Controls.Add(_btnClose);
        }

        private void AddCardHeader(Control card, string text, int x, int y)
        {
            Label lbl = new Label();
            lbl.Text = text;
            lbl.Font = new Font("Segoe UI", 8.6F, FontStyle.Bold);
            lbl.ForeColor = _theme.TextSecondary;
            lbl.BackColor = _theme.CardBg;
            lbl.AutoSize = true;
            lbl.Location = new Point(x, y);
            card.Controls.Add(lbl);
        }

        private ToggleSwitch AddToggleRow(Control card, string title, string subtitle, int y, bool addDivider)
        {
            Label lblTitle = new Label();
            lblTitle.Text = title;
            lblTitle.Font = new Font("Segoe UI", 9.2F, FontStyle.Regular);
            lblTitle.ForeColor = _theme.TextPrimary;
            lblTitle.BackColor = _theme.CardBg;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(16, y);

            Label lblSub = new Label();
            lblSub.Text = subtitle;
            lblSub.Font = new Font("Segoe UI", 8.0F, FontStyle.Regular);
            lblSub.ForeColor = _theme.TextMuted;
            lblSub.BackColor = _theme.CardBg;
            lblSub.AutoSize = true;
            lblSub.Location = new Point(16, y + 18);

            ToggleSwitch toggle = new ToggleSwitch(_theme);
            toggle.Location = new Point(card.Width - 60, y + 6);
            toggle.CheckedChanged += OnControlChanged;

            card.Controls.Add(lblTitle);
            card.Controls.Add(lblSub);
            card.Controls.Add(toggle);

            if (addDivider)
            {
                Panel div = new Panel();
                div.BackColor = _theme.Divider;
                div.Location = new Point(16, y + 39);
                div.Size = new Size(card.Width - 32, 1);
                card.Controls.Add(div);
            }

            return toggle;
        }

        private void OnHeaderBadgePaint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath bg = ThemePalette.CreateRoundedRectPath(1, 1, 38, 38, 10))
            using (SolidBrush brush = new SolidBrush(_theme.Accent))
            {
                g.FillPath(brush, bg);
            }

            CursorRenderer.DrawArrow(g, 13.0f, 7.0f, 25.0f, "Windows");
        }

        private void OnDrawExclusionItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= _lstExclusions.Items.Count)
            {
                return;
            }

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            using (SolidBrush bg = new SolidBrush(selected ? _theme.AccentSoft : _theme.PreviewBg))
            {
                g.FillRectangle(bg, e.Bounds);
            }

            string text = _lstExclusions.Items[e.Index].ToString();
            Rectangle textRect = new Rectangle(e.Bounds.Left + 8, e.Bounds.Top, e.Bounds.Width - 16, e.Bounds.Height);
            TextRenderer.DrawText(
                g,
                text,
                Font,
                textRect,
                selected ? (_theme.IsDark ? Color.White : _theme.AccentPressed) : _theme.TextPrimary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }

        private void LoadFromSettings()
        {
            _loading = true;
            try
            {
                _settings.Normalize();
                _statusPill.Active = _settings.Enabled;
                _tglAutoStart.Checked = _settings.AutoStart;
                _tglPauseFullscreen.Checked = _settings.PauseInFullscreen;
                _tglAutoDetectGames.Checked = _settings.AutoDetectGames;

                _sliderSensitivity.Value = _settings.Sensitivity;
                UpdateSensitivityBadge(_settings.Sensitivity);

                int scaleTick = (int)Math.Round(_settings.MaxScale * 2.0);
                if (scaleTick < _sliderMaxScale.Minimum) scaleTick = _sliderMaxScale.Minimum;
                if (scaleTick > _sliderMaxScale.Maximum) scaleTick = _sliderMaxScale.Maximum;
                _sliderMaxScale.Value = scaleTick;
                UpdateMaxScaleBadge(scaleTick / 2.0);

                UpdateStyleCards(_settings.CursorStyle);
                RefreshExclusionsList();
            }
            finally
            {
                _loading = false;
            }
        }

        private void UpdateStyleCards(string styleKey)
        {
            string normalized = AppSettings.NormalizeCursorStyle(styleKey);
            _cardAuto.Selected = string.Equals(normalized, "Auto", StringComparison.OrdinalIgnoreCase);
            _cardWindows.Selected = string.Equals(normalized, "Windows", StringComparison.OrdinalIgnoreCase);
            _cardMacOs.Selected = string.Equals(normalized, "MacOS", StringComparison.OrdinalIgnoreCase);
        }

        private void RefreshExclusionsList()
        {
            _lstExclusions.BeginUpdate();
            try
            {
                _lstExclusions.Items.Clear();
                for (int i = 0; i < _settings.ExcludedProcesses.Count; i++)
                {
                    _lstExclusions.Items.Add(_settings.ExcludedProcesses[i]);
                }
            }
            finally
            {
                _lstExclusions.EndUpdate();
            }

            _lblEmptyExclusions.Visible = _lstExclusions.Items.Count == 0;
            _btnRemove.Enabled = _lstExclusions.SelectedIndex >= 0;
        }

        private void UpdateSensitivityBadge(int value)
        {
            string desc;
            if (value <= 3) desc = "Низкая";
            else if (value <= 7) desc = "Средняя";
            else desc = "Высокая";
            _lblSensBadge.Text = value.ToString() + " · " + desc;
        }

        private void UpdateMaxScaleBadge(double scale)
        {
            _lblScaleBadge.Text = scale.ToString("0.0", CultureInfo.InvariantCulture) + "x";
        }

        private void OnStyleCardClick(object sender, EventArgs e)
        {
            StyleCardButton card = sender as StyleCardButton;
            if (card == null)
            {
                return;
            }

            _settings.CursorStyle = AppSettings.NormalizeCursorStyle(card.StyleKey);
            UpdateStyleCards(_settings.CursorStyle);
            if (!_loading)
            {
                NotifySettingsChanged();
            }
        }

        private void OnSensitivityChanged(object sender, EventArgs e)
        {
            UpdateSensitivityBadge(_sliderSensitivity.Value);
            OnControlChanged(sender, e);
        }

        private void OnMaxScaleChanged(object sender, EventArgs e)
        {
            UpdateMaxScaleBadge(_sliderMaxScale.Value / 2.0);
            OnControlChanged(sender, e);
        }

        private void OnControlChanged(object sender, EventArgs e)
        {
            if (_loading)
            {
                return;
            }

            _settings.AutoStart = _tglAutoStart.Checked;
            _settings.PauseInFullscreen = _tglPauseFullscreen.Checked;
            _settings.AutoDetectGames = _tglAutoDetectGames.Checked;
            _settings.Sensitivity = _sliderSensitivity.Value;
            _settings.MaxScale = _sliderMaxScale.Value / 2.0;
            _settings.Normalize();

            NotifySettingsChanged();
        }

        private void OnExclusionSelectionChanged(object sender, EventArgs e)
        {
            _btnRemove.Enabled = _lstExclusions.SelectedIndex >= 0;
        }

        private void OnScanGamesClick(object sender, EventArgs e)
        {
            Cursor previous = Cursor;
            Cursor = Cursors.WaitCursor;
            List<DiscoveredGame> found;
            try
            {
                found = GameDetector.ScanInstalledGames();
            }
            finally
            {
                Cursor = previous;
            }

            List<string> selected = ShowScanGamesDialog(found);
            if (selected != null && selected.Count > 0)
            {
                bool changed = false;
                for (int i = 0; i < selected.Count; i++)
                {
                    changed = _settings.AddManualExclusion(selected[i]) || changed;
                }
                if (changed)
                {
                    RefreshExclusionsList();
                    NotifySettingsChanged();
                }
            }
        }

        private void OnAddRunningClick(object sender, EventArgs e)
        {
            string selected = ShowRunningProcessesDialog();
            if (!string.IsNullOrEmpty(selected))
            {
                if (_settings.AddManualExclusion(selected))
                {
                    RefreshExclusionsList();
                    NotifySettingsChanged();
                }
            }
        }

        private void OnAddManualClick(object sender, EventArgs e)
        {
            string entered = ShowManualProcessDialog();
            if (!string.IsNullOrEmpty(entered))
            {
                if (_settings.AddManualExclusion(entered))
                {
                    RefreshExclusionsList();
                    NotifySettingsChanged();
                }
            }
        }

        private void OnRemoveExclusionClick(object sender, EventArgs e)
        {
            if (_lstExclusions.SelectedIndex < 0)
            {
                return;
            }

            string item = _lstExclusions.SelectedItem as string;
            if (!string.IsNullOrEmpty(item) && _settings.RemoveExclusion(item))
            {
                RefreshExclusionsList();
                NotifySettingsChanged();
            }
        }

        private void NotifySettingsChanged()
        {
            Action<AppSettings> handler = SettingsChanged;
            if (handler != null)
            {
                handler(_settings);
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                Hide();
                return;
            }

            base.OnFormClosing(e);
        }

        private List<string> ShowScanGamesDialog(List<DiscoveredGame> found)
        {
            List<DiscoveredGame> candidates = new List<DiscoveredGame>();
            for (int i = 0; i < found.Count; i++)
            {
                if (!GameGuard.IsProcessExcluded(found[i].ExeName, _settings.ExcludedProcesses))
                {
                    candidates.Add(found[i]);
                }
            }

            using (Form dialog = CreateThemedDialog("Найденные игры", 480, 360))
            {
                Label lbl = new Label();
                lbl.Text = candidates.Count > 0
                    ? "Отметь игры, которые нужно добавить в исключения:"
                    : "Новых игр не найдено (или они уже в списке исключений).";
                lbl.ForeColor = _theme.TextSecondary;
                lbl.BackColor = _theme.WindowBg;
                lbl.AutoSize = true;
                lbl.Location = new Point(16, 14);
                dialog.Controls.Add(lbl);

                CheckedListBox list = new CheckedListBox();
                list.Location = new Point(16, 40);
                list.Size = new Size(448, 258);
                list.BackColor = _theme.CardBg;
                list.ForeColor = _theme.TextPrimary;
                list.BorderStyle = BorderStyle.FixedSingle;
                list.CheckOnClick = true;
                list.IntegralHeight = false;

                for (int i = 0; i < candidates.Count; i++)
                {
                    list.Items.Add(candidates[i], true);
                }

                ModernButton btnToggleAll = new ModernButton(_theme);
                btnToggleAll.Text = "Снять все";
                btnToggleAll.Location = new Point(16, 310);
                btnToggleAll.Size = new Size(108, 32);
                btnToggleAll.Enabled = candidates.Count > 0;
                bool allChecked = true;
                btnToggleAll.Click += delegate
                {
                    allChecked = !allChecked;
                    for (int i = 0; i < list.Items.Count; i++)
                    {
                        list.SetItemChecked(i, allChecked);
                    }
                    btnToggleAll.Text = allChecked ? "Снять все" : "Выбрать все";
                };

                ModernButton btnAdd = new ModernButton(_theme);
                btnAdd.Text = "Добавить выбранные";
                btnAdd.IsPrimary = true;
                btnAdd.Enabled = candidates.Count > 0;
                btnAdd.Location = new Point(214, 310);
                btnAdd.Size = new Size(154, 32);
                btnAdd.Click += delegate
                {
                    dialog.DialogResult = DialogResult.OK;
                    dialog.Close();
                };

                ModernButton btnCancel = new ModernButton(_theme);
                btnCancel.Text = "Закрыть";
                btnCancel.Location = new Point(376, 310);
                btnCancel.Size = new Size(88, 32);
                btnCancel.Click += delegate
                {
                    dialog.DialogResult = DialogResult.Cancel;
                    dialog.Close();
                };

                dialog.Controls.Add(list);
                dialog.Controls.Add(btnToggleAll);
                dialog.Controls.Add(btnAdd);
                dialog.Controls.Add(btnCancel);

                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    List<string> result = new List<string>();
                    for (int i = 0; i < list.CheckedItems.Count; i++)
                    {
                        DiscoveredGame game = list.CheckedItems[i] as DiscoveredGame;
                        if (game != null)
                        {
                            result.Add(game.ExeName);
                        }
                    }
                    return result;
                }
            }

            return null;
        }

        private string ShowRunningProcessesDialog()
        {
            HashSet<string> ignored = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "explorer.exe",
                "applicationframehost.exe",
                "textinputhost.exe",
                "shellexperiencehost.exe",
                "startmenuexperiencehost.exe",
                "searchhost.exe",
                "systemsettings.exe"
            };

            Dictionary<string, string> entries = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            Process[] processes = Process.GetProcesses();
            for (int i = 0; i < processes.Length; i++)
            {
                Process p = processes[i];
                try
                {
                    if ((uint)p.Id == _ownProcessId || p.MainWindowHandle == IntPtr.Zero)
                    {
                        continue;
                    }

                    string exeName = AppSettings.NormalizeProcessName(p.ProcessName);
                    if (exeName.Length == 0 || ignored.Contains(exeName))
                    {
                        continue;
                    }

                    string title = (p.MainWindowTitle ?? string.Empty).Trim();
                    if (title.Length == 0)
                    {
                        continue;
                    }

                    if (!entries.ContainsKey(exeName))
                    {
                        if (title.Length > 48)
                        {
                            title = title.Substring(0, 45) + "...";
                        }
                        entries[exeName] = title + " — " + exeName;
                    }
                }
                catch
                {
                    // Skip protected/exiting processes
                }
                finally
                {
                    p.Dispose();
                }
            }

            using (Form dialog = CreateThemedDialog("Выберите запущенное приложение", 450, 326))
            {
                ListBox list = new ListBox();
                list.Location = new Point(16, 16);
                list.Size = new Size(418, 248);
                list.BackColor = _theme.CardBg;
                list.ForeColor = _theme.TextPrimary;
                list.BorderStyle = BorderStyle.FixedSingle;
                list.IntegralHeight = false;

                List<string> keys = new List<string>(entries.Keys);
                keys.Sort(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < keys.Count; i++)
                {
                    list.Items.Add(new ProcessItem(keys[i], entries[keys[i]]));
                }

                ModernButton btnOk = new ModernButton(_theme);
                btnOk.Text = "Добавить";
                btnOk.IsPrimary = true;
                btnOk.Location = new Point(242, 278);
                btnOk.Size = new Size(96, 32);
                btnOk.Enabled = keys.Count > 0;
                btnOk.Click += delegate
                {
                    dialog.DialogResult = DialogResult.OK;
                    dialog.Close();
                };

                ModernButton btnCancel = new ModernButton(_theme);
                btnCancel.Text = "Отмена";
                btnCancel.Location = new Point(346, 278);
                btnCancel.Size = new Size(88, 32);
                btnCancel.Click += delegate
                {
                    dialog.DialogResult = DialogResult.Cancel;
                    dialog.Close();
                };

                list.SelectedIndexChanged += delegate { btnOk.Enabled = list.SelectedItem != null; };
                list.DoubleClick += delegate
                {
                    if (list.SelectedItem != null)
                    {
                        dialog.DialogResult = DialogResult.OK;
                        dialog.Close();
                    }
                };

                dialog.Controls.Add(list);
                dialog.Controls.Add(btnOk);
                dialog.Controls.Add(btnCancel);

                if (list.Items.Count > 0)
                {
                    list.SelectedIndex = 0;
                }

                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    ProcessItem chosen = list.SelectedItem as ProcessItem;
                    if (chosen != null)
                    {
                        return chosen.ExeName;
                    }
                }
            }

            return null;
        }

        private string ShowManualProcessDialog()
        {
            using (Form dialog = CreateThemedDialog("Добавить исключение", 410, 142))
            {
                Label lbl = new Label();
                lbl.Text = "Имя процесса (например, cs2.exe):";
                lbl.ForeColor = _theme.TextSecondary;
                lbl.BackColor = _theme.WindowBg;
                lbl.AutoSize = true;
                lbl.Location = new Point(16, 16);

                TextBox txt = new TextBox();
                txt.Location = new Point(16, 42);
                txt.Size = new Size(286, 25);
                txt.BackColor = _theme.CardBg;
                txt.ForeColor = _theme.TextPrimary;
                txt.BorderStyle = BorderStyle.FixedSingle;

                ModernButton btnBrowse = new ModernButton(_theme);
                btnBrowse.Text = "Обзор...";
                btnBrowse.Location = new Point(310, 39);
                btnBrowse.Size = new Size(84, 30);
                btnBrowse.Click += delegate
                {
                    using (OpenFileDialog ofd = new OpenFileDialog())
                    {
                        ofd.Title = "Выберите исполняемый файл";
                        ofd.Filter = "Программы (*.exe)|*.exe|Все файлы (*.*)|*.*";
                        ofd.CheckFileExists = true;
                        if (ofd.ShowDialog(dialog) == DialogResult.OK)
                        {
                            txt.Text = Path.GetFileName(ofd.FileName);
                        }
                    }
                };

                ModernButton btnOk = new ModernButton(_theme);
                btnOk.Text = "Добавить";
                btnOk.IsPrimary = true;
                btnOk.Location = new Point(202, 92);
                btnOk.Size = new Size(96, 32);
                btnOk.Click += delegate
                {
                    dialog.DialogResult = DialogResult.OK;
                    dialog.Close();
                };

                ModernButton btnCancel = new ModernButton(_theme);
                btnCancel.Text = "Отмена";
                btnCancel.Location = new Point(306, 92);
                btnCancel.Size = new Size(88, 32);
                btnCancel.Click += delegate
                {
                    dialog.DialogResult = DialogResult.Cancel;
                    dialog.Close();
                };

                dialog.Controls.Add(lbl);
                dialog.Controls.Add(txt);
                dialog.Controls.Add(btnBrowse);
                dialog.Controls.Add(btnOk);
                dialog.Controls.Add(btnCancel);

                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    return txt.Text;
                }
            }

            return null;
        }

        private Form CreateThemedDialog(string title, int width, int height)
        {
            Form dialog = new Form();
            dialog.Text = title;
            dialog.FormBorderStyle = FormBorderStyle.FixedDialog;
            dialog.MaximizeBox = false;
            dialog.MinimizeBox = false;
            dialog.StartPosition = FormStartPosition.CenterParent;
            dialog.Font = Font;
            dialog.BackColor = _theme.WindowBg;
            dialog.ForeColor = _theme.TextPrimary;
            dialog.ClientSize = new Size(width, height);
            dialog.HandleCreated += delegate
            {
                ThemePalette.ApplyWindowChrome(dialog.Handle, _theme.IsDark);
            };
            return dialog;
        }

        private sealed class ProcessItem
        {
            public readonly string ExeName;
            public readonly string DisplayText;

            public ProcessItem(string exeName, string displayText)
            {
                ExeName = exeName;
                DisplayText = displayText;
            }

            public override string ToString()
            {
                return DisplayText;
            }
        }
    }
}
