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

        private LanguagePillButton _langPill;
        private StatusPillButton _statusPill;
        private UpdateBannerControl _updateBanner;
        private string _pendingDownloadUrl;
        private bool _autoCheckedUpdates;

        private RoundedCardPanel _cardGeneral;
        private RoundedCardPanel _cardAppearance;
        private RoundedCardPanel _cardExcl;
        private Panel _footerDivider;
        private Label _lblAuthor;

        private ToggleSwitch _tglAutoStart;
        private ToggleSwitch _tglPauseFullscreen;
        private ToggleSwitch _tglAutoDetectGames;
        private ToggleSwitch _tglDoubleCtrl;
        private ToggleSwitch _tglTeleport;
        private ToggleSwitch _tglLocateRing;

        private CursorPreviewBanner _cursorBanner;

        private ModernSlider _sliderSensitivity;
        private Label _lblSensBadge;
        private ModernSlider _sliderMaxScale;
        private Label _lblScaleBadge;
        private SegmentedControl _segHoldPreset;

        private ExclusionsListControl _exclusionsList;
        private ModernButton _btnScanGames;
        private ModernButton _btnAddRunning;
        private ModernButton _btnAddManual;

        private Label _lblUpdates;
        private bool _checkingUpdates;
        private ModernButton _btnPreview;
        private ModernButton _btnClose;

        public event Action<AppSettings> SettingsChanged;
        public event Action PreviewRequested;
        public event Action TogglePauseRequested;
        public event Action<string> LanguageSwitchRequested;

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

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ThemePalette.ApplyWindowChrome(Handle, _theme.IsDark);
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (Visible && !Disposing && !IsDisposed)
            {
                RefreshAutoCursorPreview();
                if (!_autoCheckedUpdates)
                {
                    _autoCheckedUpdates = true;
                    StartSilentUpdateCheck();
                }
            }
        }

        private void StartSilentUpdateCheck()
        {
            const string currentVersion = "1.5.0.0";
            bool preferPortable = AppSettings.IsCurrentProcessPortable();
            UpdateChecker.CheckAsync(currentVersion, preferPortable, delegate(UpdateCheckResult res)
            {
                if (IsDisposed || Disposing || !res.Success || !res.UpdateAvailable)
                {
                    return;
                }

                try
                {
                    BeginInvoke(new Action(delegate
                    {
                        ShowUpdateBanner(res.LatestVersion, res.DirectDownloadUrl ?? res.ReleaseUrl);
                    }));
                }
                catch
                {
                    // Ignore UI shutdown races
                }
            });
        }

        public void ShowUpdateBanner(string latestVersion, string downloadUrl)
        {
            if (_updateBanner == null)
            {
                return;
            }

            _pendingDownloadUrl = downloadUrl;
            _updateBanner.SetContent(
                Localizer.F("update.banner_text", latestVersion),
                Localizer.T("update.download"));
            if (!_updateBanner.Visible)
            {
                _updateBanner.Visible = true;
                ReflowLayout();
            }
        }

        public void HideUpdateBanner()
        {
            if (_updateBanner != null && _updateBanner.Visible)
            {
                _updateBanner.Visible = false;
                ReflowLayout();
            }
        }

        private void ReflowLayout()
        {
            int pad = 20;
            int y = 18 + 60;
            if (_updateBanner.Visible)
            {
                _updateBanner.Location = new Point(pad, y);
                y += _updateBanner.Height + 12;
            }

            _cardGeneral.Location = new Point(pad, y);
            y += _cardGeneral.Height + 12;

            _cardAppearance.Location = new Point(pad, y);
            y += _cardAppearance.Height + 12;

            _cardExcl.Location = new Point(pad, y);
            y += _cardExcl.Height + 14;

            _footerDivider.Location = new Point(pad, y);
            _footerDivider.Size = new Size(ClientSize.Width - pad * 2, 1);
            y += 12;

            _lblAuthor.Location = new Point(pad + 2, y + 1);
            _lblUpdates.Location = new Point(pad + 2, y + 17);
            _btnClose.Location = new Point(ClientSize.Width - pad - 96, y);
            _btnPreview.Location = new Point(_btnClose.Left - 158, y);

            ClientSize = new Size(560, y + 34 + pad);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_previewUserCursor != null)
                {
                    _previewUserCursor.Dispose();
                    _previewUserCursor = null;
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

        private void RefreshAutoCursorPreview()
        {
            if (_cursorBanner == null)
            {
                return;
            }

            if (_previewUserCursor != null)
            {
                _previewUserCursor.Dispose();
                _previewUserCursor = null;
            }

            UserCursorMode mode = CustomCursorCapture.DetectUserCursorMode();
            string title;
            string subtitle;
            if (mode == UserCursorMode.AccessibilityStyled)
            {
                _previewUserCursor = CustomCursorCapture.CapturePreviewCursor(mode);
                title = Localizer.T("banner.style.title");
                subtitle = Localizer.T("banner.style.sub");
            }
            else if (mode == UserCursorMode.CustomFile)
            {
                _previewUserCursor = CustomCursorCapture.CapturePreviewCursor(mode);
                string fileName = Path.GetFileName(CustomCursorCapture.GetConfiguredArrowCursorPath() ?? string.Empty);
                title = string.IsNullOrEmpty(fileName)
                    ? Localizer.T("banner.custom.title")
                    : Localizer.F("banner.custom.title_file", fileName);
                subtitle = Localizer.T("banner.custom.sub");
            }
            else
            {
                title = Localizer.T("banner.default.title");
                subtitle = Localizer.T("banner.default.sub");
            }

            _cursorBanner.UpdatePreview(title, subtitle, _previewUserCursor);
        }

        private void InitializeLayout()
        {
            Text = Localizer.T("window.settings_title");
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96F, 96F);
            DoubleBuffered = true;
            Font = new Font("Segoe UI", 9.0F, FontStyle.Regular);
            BackColor = _theme.WindowBg;
            ForeColor = _theme.TextPrimary;
            ClientSize = new Size(560, 720);

            int pad = 20;
            int cardW = ClientSize.Width - pad * 2;
            int y = 18;

            // Header
            Panel headerBadge = new Panel();
            headerBadge.Location = new Point(pad, y + 1);
            headerBadge.Size = new Size(42, 42);
            headerBadge.BackColor = Color.Transparent;
            headerBadge.Paint += OnHeaderBadgePaint;
            Controls.Add(headerBadge);

            Label lblTitle = new Label();
            lblTitle.Text = "ShakeCursor";
            lblTitle.Font = new Font("Segoe UI", 15.0F, FontStyle.Bold);
            lblTitle.ForeColor = _theme.TextPrimary;
            lblTitle.BackColor = Color.Transparent;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(pad + 54, y - 2);
            Controls.Add(lblTitle);

            Label lblSubtitle = new Label();
            lblSubtitle.Text = Localizer.T("app.subtitle");
            lblSubtitle.Font = new Font("Segoe UI", 8.8F, FontStyle.Regular);
            lblSubtitle.ForeColor = _theme.TextSecondary;
            lblSubtitle.BackColor = Color.Transparent;
            lblSubtitle.AutoSize = true;
            lblSubtitle.Location = new Point(pad + 55, y + 26);
            Controls.Add(lblSubtitle);

            _statusPill = new StatusPillButton(_theme);
            _statusPill.Location = new Point(ClientSize.Width - pad - _statusPill.Width, y + 7);
            _statusPill.Click += delegate
            {
                Action handler = TogglePauseRequested;
                if (handler != null)
                {
                    handler();
                }
            };
            Controls.Add(_statusPill);

            _langPill = new LanguagePillButton(_theme);
            _langPill.Location = new Point(_statusPill.Left - _langPill.Width - 8, y + 7);
            _langPill.Click += delegate
            {
                string next = _langPill.NextSetting();
                Action<string> handler = LanguageSwitchRequested;
                if (handler != null)
                {
                    handler(next);
                }
            };
            Controls.Add(_langPill);

            y += 60;

            _updateBanner = new UpdateBannerControl(_theme);
            _updateBanner.Location = new Point(pad, y);
            _updateBanner.Size = new Size(cardW, 42);
            _updateBanner.Visible = false;
            _updateBanner.DownloadClicked += OnDownloadUpdateClick;
            _updateBanner.DismissClicked += HideUpdateBanner;
            Controls.Add(_updateBanner);

            // Card 1: General (6 interactive icon rows)
            RoundedCardPanel cardGeneral = new RoundedCardPanel(_theme);
            _cardGeneral = cardGeneral;
            cardGeneral.Location = new Point(pad, y);
            cardGeneral.Size = new Size(cardW, 286);

            AddCardHeader(cardGeneral, Localizer.T("card.general"), 16, 11);

            int rowH = 42;
            int gy = 30;
            _tglAutoStart = AddToggleRow(
                cardGeneral,
                SettingIconKind.Autostart,
                Localizer.T("general.autostart.title"),
                Localizer.T("general.autostart.sub"),
                gy,
                true);
            gy += rowH;

            _tglPauseFullscreen = AddToggleRow(
                cardGeneral,
                SettingIconKind.Fullscreen,
                Localizer.T("general.fullscreen.title"),
                Localizer.T("general.fullscreen.sub"),
                gy,
                true);
            gy += rowH;

            _tglAutoDetectGames = AddToggleRow(
                cardGeneral,
                SettingIconKind.GameShield,
                Localizer.T("general.autogames.title"),
                Localizer.T("general.autogames.sub"),
                gy,
                true);
            gy += rowH;

            _tglDoubleCtrl = AddToggleRow(
                cardGeneral,
                SettingIconKind.Keyboard,
                Localizer.T("general.doublectrl.title"),
                Localizer.T("general.doublectrl.sub"),
                gy,
                true);
            gy += rowH;

            _tglTeleport = AddToggleRow(
                cardGeneral,
                SettingIconKind.Monitors,
                Localizer.T("general.teleport.title"),
                Localizer.T("general.teleport.sub"),
                gy,
                true);
            gy += rowH;

            _tglLocateRing = AddToggleRow(
                cardGeneral,
                SettingIconKind.PulseRing,
                Localizer.T("general.ring.title"),
                Localizer.T("general.ring.sub"),
                gy,
                false);
            _tglLocateRing.CheckedChanged += OnLocateRingToggled;

            Controls.Add(cardGeneral);
            y += cardGeneral.Height + 12;

            // Card 2: Appearance & Response
            RoundedCardPanel cardAppearance = new RoundedCardPanel(_theme);
            _cardAppearance = cardAppearance;
            cardAppearance.Location = new Point(pad, y);
            cardAppearance.Size = new Size(cardW, 212);

            AddCardHeader(cardAppearance, Localizer.T("card.appearance"), 16, 11);

            _cursorBanner = new CursorPreviewBanner(_theme);
            _cursorBanner.Location = new Point(16, 34);
            _cursorBanner.Size = new Size(cardW - 32, 74);
            cardAppearance.Controls.Add(_cursorBanner);

            int row1Y = 120;
            Label lblSens = new Label();
            lblSens.Text = Localizer.T("slider.sensitivity");
            lblSens.ForeColor = _theme.TextPrimary;
            lblSens.BackColor = _theme.CardBg;
            lblSens.AutoSize = true;
            lblSens.Location = new Point(16, row1Y + 4);

            _sliderSensitivity = new ModernSlider(_theme);
            _sliderSensitivity.Minimum = 1;
            _sliderSensitivity.Maximum = 10;
            _sliderSensitivity.Location = new Point(160, row1Y);
            _sliderSensitivity.Size = new Size(232, 24);
            _sliderSensitivity.ValueChanged += OnSensitivityChanged;

            _lblSensBadge = new Label();
            _lblSensBadge.ForeColor = _theme.TextSecondary;
            _lblSensBadge.BackColor = _theme.CardBg;
            _lblSensBadge.Location = new Point(400, row1Y + 4);
            _lblSensBadge.Size = new Size(cardW - 416, 18);
            _lblSensBadge.TextAlign = ContentAlignment.MiddleRight;

            int row2Y = 148;
            Label lblScale = new Label();
            lblScale.Text = Localizer.T("slider.maxscale");
            lblScale.ForeColor = _theme.TextPrimary;
            lblScale.BackColor = _theme.CardBg;
            lblScale.AutoSize = true;
            lblScale.Location = new Point(16, row2Y + 4);

            _sliderMaxScale = new ModernSlider(_theme);
            _sliderMaxScale.Minimum = 4;
            _sliderMaxScale.Maximum = 14;
            _sliderMaxScale.Location = new Point(160, row2Y);
            _sliderMaxScale.Size = new Size(232, 24);
            _sliderMaxScale.ValueChanged += OnMaxScaleChanged;

            _lblScaleBadge = new Label();
            _lblScaleBadge.ForeColor = _theme.TextSecondary;
            _lblScaleBadge.BackColor = _theme.CardBg;
            _lblScaleBadge.Location = new Point(400, row2Y + 4);
            _lblScaleBadge.Size = new Size(cardW - 416, 18);
            _lblScaleBadge.TextAlign = ContentAlignment.MiddleRight;

            int row3Y = 175;
            Label lblHold = new Label();
            lblHold.Text = Localizer.T("slider.hold");
            lblHold.ForeColor = _theme.TextPrimary;
            lblHold.BackColor = _theme.CardBg;
            lblHold.AutoSize = true;
            lblHold.Location = new Point(16, row3Y + 5);

            _segHoldPreset = new SegmentedControl(_theme);
            _segHoldPreset.Location = new Point(160, row3Y);
            _segHoldPreset.Size = new Size(cardW - 176, 26);
            _segHoldPreset.SetOptions(
                new string[] { "Fast", "Mac", "Long" },
                new string[] { Localizer.T("hold.fast"), Localizer.T("hold.mac"), Localizer.T("hold.long") });
            _segHoldPreset.SelectedKeyChanged += OnHoldPresetChanged;

            cardAppearance.Controls.Add(lblSens);
            cardAppearance.Controls.Add(_sliderSensitivity);
            cardAppearance.Controls.Add(_lblSensBadge);
            cardAppearance.Controls.Add(lblScale);
            cardAppearance.Controls.Add(_sliderMaxScale);
            cardAppearance.Controls.Add(_lblScaleBadge);
            cardAppearance.Controls.Add(lblHold);
            cardAppearance.Controls.Add(_segHoldPreset);

            Controls.Add(cardAppearance);
            y += cardAppearance.Height + 12;

            // Card 3: Exclusions
            RoundedCardPanel cardExcl = new RoundedCardPanel(_theme);
            _cardExcl = cardExcl;
            cardExcl.Location = new Point(pad, y);
            cardExcl.Size = new Size(cardW, 140);

            AddCardHeader(cardExcl, Localizer.T("card.exclusions"), 16, 11);

            _exclusionsList = new ExclusionsListControl(_theme);
            _exclusionsList.EmptyText = Localizer.T("excl.empty");
            _exclusionsList.AutoBadgeText = Localizer.T("excl.auto_badge");
            _exclusionsList.Location = new Point(16, 32);
            _exclusionsList.Size = new Size(cardW - 32, 62);
            _exclusionsList.RemoveRequested += OnRemoveExclusionByName;
            cardExcl.Controls.Add(_exclusionsList);

            int btnY = 102;
            int innerW = cardW - 32;
            int bGap = 8;
            int btnW = (innerW - bGap * 2) / 3;
            int lastW = innerW - btnW * 2 - bGap * 2;

            _btnScanGames = new ModernButton(_theme);
            _btnScanGames.Text = Localizer.T("excl.scan");
            _btnScanGames.Location = new Point(16, btnY);
            _btnScanGames.Size = new Size(btnW, 30);
            _btnScanGames.Click += OnScanGamesClick;

            _btnAddRunning = new ModernButton(_theme);
            _btnAddRunning.Text = Localizer.T("excl.running");
            _btnAddRunning.Location = new Point(16 + btnW + bGap, btnY);
            _btnAddRunning.Size = new Size(btnW, 30);
            _btnAddRunning.Click += OnAddRunningClick;

            _btnAddManual = new ModernButton(_theme);
            _btnAddManual.Text = Localizer.T("excl.manual");
            _btnAddManual.Location = new Point(16 + (btnW + bGap) * 2, btnY);
            _btnAddManual.Size = new Size(lastW, 30);
            _btnAddManual.Click += OnAddManualClick;

            cardExcl.Controls.Add(_btnScanGames);
            cardExcl.Controls.Add(_btnAddRunning);
            cardExcl.Controls.Add(_btnAddManual);

            Controls.Add(cardExcl);
            y += cardExcl.Height + 14;

            _footerDivider = new Panel();
            _footerDivider.BackColor = _theme.Divider;
            _footerDivider.Location = new Point(pad, y);
            _footerDivider.Size = new Size(cardW, 1);
            Controls.Add(_footerDivider);
            y += 12;

            // Footer
            Label lblAuthor = new Label();
            _lblAuthor = lblAuthor;
            lblAuthor.Text = "ShakeCursor v1.5 · SystemFix";
            lblAuthor.Font = new Font("Segoe UI", 8.4F, FontStyle.Regular);
            lblAuthor.ForeColor = _theme.TextMuted;
            lblAuthor.BackColor = _theme.WindowBg;
            lblAuthor.AutoSize = true;
            lblAuthor.Location = new Point(pad + 2, y + 1);
            Controls.Add(lblAuthor);

            _lblUpdates = new Label();
            _lblUpdates.Text = Localizer.T("footer.updates");
            _lblUpdates.Font = new Font("Segoe UI", 8.1F, FontStyle.Regular);
            _lblUpdates.ForeColor = _theme.TextSecondary;
            _lblUpdates.BackColor = _theme.WindowBg;
            _lblUpdates.Cursor = Cursors.Hand;
            _lblUpdates.AutoSize = true;
            _lblUpdates.Location = new Point(pad + 2, y + 17);
            _lblUpdates.MouseEnter += delegate
            {
                if (!_checkingUpdates)
                {
                    _lblUpdates.ForeColor = _theme.TextPrimary;
                }
            };
            _lblUpdates.MouseLeave += delegate
            {
                if (!_checkingUpdates)
                {
                    _lblUpdates.ForeColor = _theme.TextSecondary;
                }
            };
            _lblUpdates.Click += OnCheckUpdatesClick;
            Controls.Add(_lblUpdates);

            _btnClose = new ModernButton(_theme);
            _btnClose.Text = Localizer.T("footer.close");
            _btnClose.Location = new Point(ClientSize.Width - pad - 96, y);
            _btnClose.Size = new Size(96, 34);
            _btnClose.Click += delegate { Hide(); };

            _btnPreview = new ModernButton(_theme);
            _btnPreview.Text = Localizer.T("footer.preview");
            _btnPreview.IsPrimary = true;
            _btnPreview.Location = new Point(_btnClose.Left - 158, y);
            _btnPreview.Size = new Size(148, 34);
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

            ClientSize = new Size(560, y + 34 + pad);
        }

        private void AddCardHeader(Control card, string text, int x, int y)
        {
            Label lbl = new Label();
            lbl.Text = text.ToUpperInvariant();
            lbl.Font = new Font("Segoe UI", 7.4F, FontStyle.Bold);
            lbl.ForeColor = _theme.TextMuted;
            lbl.BackColor = _theme.CardBg;
            lbl.AutoSize = true;
            lbl.Location = new Point(x, y);
            card.Controls.Add(lbl);
        }

        private ToggleSwitch AddToggleRow(Control card, SettingIconKind icon, string title, string subtitle, int y, bool addDivider)
        {
            SettingRowControl row = new SettingRowControl(_theme, icon, title, subtitle, addDivider, card.Width - 2);
            row.Location = new Point(1, y);
            row.Toggle.CheckedChanged += OnControlChanged;
            card.Controls.Add(row);
            return row.Toggle;
        }

        private void OnHeaderBadgePaint(object sender, PaintEventArgs e)
        {
            Control c = sender as Control;
            if (c == null) return;
            PremiumBadgeRenderer.DrawAppBadge(e.Graphics, new Rectangle(0, 0, c.Width, c.Height), _theme);
        }

        private void LoadFromSettings()
        {
            _loading = true;
            try
            {
                _settings.Normalize();
                _statusPill.Active = _settings.Enabled;
                _langPill.LanguageSetting = _settings.Language;

                _tglAutoStart.SetCheckedSilently(_settings.AutoStart);
                _tglPauseFullscreen.SetCheckedSilently(_settings.PauseInFullscreen);
                _tglAutoDetectGames.SetCheckedSilently(_settings.AutoDetectGames);
                _tglDoubleCtrl.SetCheckedSilently(_settings.DoubleCtrlLocate);
                _tglTeleport.SetCheckedSilently(_settings.MonitorTeleportHotkey);
                _tglLocateRing.SetCheckedSilently(_settings.ShowLocateRing);
                _segHoldPreset.SetSelectedKeySilently(_settings.HoldDurationPreset);

                _sliderSensitivity.Value = _settings.Sensitivity;
                UpdateSensitivityBadge(_settings.Sensitivity);

                int scaleTick = (int)Math.Round(_settings.MaxScale * 2.0);
                if (scaleTick < _sliderMaxScale.Minimum) scaleTick = _sliderMaxScale.Minimum;
                if (scaleTick > _sliderMaxScale.Maximum) scaleTick = _sliderMaxScale.Maximum;
                _sliderMaxScale.Value = scaleTick;
                UpdateMaxScaleBadge(scaleTick / 2.0);

                _cursorBanner.SyncParametersSilently(
                    _settings.Sensitivity,
                    _settings.MaxScale,
                    AppSettings.GetHoldDurationMs(_settings.HoldDurationPreset),
                    _settings.ShowLocateRing);

                RefreshExclusionsList();
            }
            finally
            {
                _loading = false;
            }
        }

        private void RefreshExclusionsList()
        {
            _exclusionsList.SetItems(_settings.ExcludedProcesses, _settings.IsAutoAdded);
        }

        private void UpdateSensitivityBadge(int value)
        {
            string desc;
            if (value <= 3) desc = Localizer.T("sens.low");
            else if (value <= 7) desc = Localizer.T("sens.mid");
            else desc = Localizer.T("sens.high");
            _lblSensBadge.Text = value.ToString() + " · " + desc;
        }

        private void UpdateMaxScaleBadge(double scale)
        {
            _lblScaleBadge.Text = scale.ToString("0.0", CultureInfo.InvariantCulture) + "x";
        }

        private void OnSensitivityChanged(object sender, EventArgs e)
        {
            UpdateSensitivityBadge(_sliderSensitivity.Value);
            OnControlChanged(sender, e);
            if (!_loading)
            {
                _cursorBanner.OnSensitivityPreview(_sliderSensitivity.Value);
            }
        }

        private void OnMaxScaleChanged(object sender, EventArgs e)
        {
            UpdateMaxScaleBadge(_sliderMaxScale.Value / 2.0);
            OnControlChanged(sender, e);
            if (!_loading)
            {
                _cursorBanner.OnMaxScalePreview(_sliderMaxScale.Value / 2.0);
            }
        }

        private void OnHoldPresetChanged(object sender, EventArgs e)
        {
            OnControlChanged(sender, e);
            if (!_loading)
            {
                _cursorBanner.OnHoldPresetPreview(AppSettings.GetHoldDurationMs(_segHoldPreset.SelectedKey));
            }
        }

        private void OnLocateRingToggled(object sender, EventArgs e)
        {
            if (!_loading)
            {
                _cursorBanner.OnLocateRingPreview(_tglLocateRing.Checked);
            }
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
            _settings.DoubleCtrlLocate = _tglDoubleCtrl.Checked;
            _settings.MonitorTeleportHotkey = _tglTeleport.Checked;
            _settings.ShowLocateRing = _tglLocateRing.Checked;
            _settings.HoldDurationPreset = AppSettings.NormalizeHoldPreset(_segHoldPreset.SelectedKey);
            _settings.Sensitivity = _sliderSensitivity.Value;
            _settings.MaxScale = _sliderMaxScale.Value / 2.0;
            _settings.Normalize();

            NotifySettingsChanged();
        }

        private void OnDownloadUpdateClick()
        {
            if (string.IsNullOrEmpty(_pendingDownloadUrl))
            {
                return;
            }

            try
            {
                Process.Start(_pendingDownloadUrl);
            }
            catch (Exception ex)
            {
                AppLogger.LogError("OpenUpdateDownload", ex);
            }
        }

        private void OnCheckUpdatesClick(object sender, EventArgs e)
        {
            if (_checkingUpdates)
            {
                return;
            }

            _checkingUpdates = true;
            _lblUpdates.Text = Localizer.T("update.checking");
            _lblUpdates.ForeColor = _theme.TextMuted;

            const string currentVersion = "1.5.0.0";
            bool preferPortable = AppSettings.IsCurrentProcessPortable();
            UpdateChecker.CheckAsync(currentVersion, preferPortable, delegate(UpdateCheckResult res)
            {
                if (IsDisposed || Disposing)
                {
                    return;
                }

                try
                {
                    BeginInvoke(new Action(delegate
                    {
                        _checkingUpdates = false;
                        _lblUpdates.Text = Localizer.T("footer.updates");
                        _lblUpdates.ForeColor = _theme.TextSecondary;

                        if (!res.Success)
                        {
                            MessageBox.Show(this, Localizer.T("update.unavailable"), "ShakeCursor", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        }
                        else if (res.UpdateAvailable)
                        {
                            ShowUpdateBanner(res.LatestVersion, res.DirectDownloadUrl ?? res.ReleaseUrl);
                        }
                        else
                        {
                            MessageBox.Show(this, Localizer.F("update.latest", "1.5.0"), "ShakeCursor", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        }
                    }));
                }
                catch
                {
                    _checkingUpdates = false;
                }
            });
        }

        private void OnRemoveExclusionByName(string item)
        {
            if (!string.IsNullOrEmpty(item) && _settings.RemoveExclusion(item))
            {
                RefreshExclusionsList();
                NotifySettingsChanged();
            }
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

            using (Form dialog = CreateThemedDialog(Localizer.T("dlg.scan.title"), 480, 360))
            {
                Label lbl = new Label();
                lbl.Text = candidates.Count > 0
                    ? Localizer.T("dlg.scan.hint")
                    : Localizer.T("dlg.scan.empty");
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
                list.ItemHeight = 28;
                list.DrawMode = DrawMode.OwnerDrawFixed;
                list.DrawItem += delegate(object senderObj, DrawItemEventArgs de)
                {
                    if (de.Index < 0 || de.Index >= list.Items.Count) return;
                    Graphics dg = de.Graphics;
                    dg.SmoothingMode = SmoothingMode.AntiAlias;
                    bool isSel = (de.State & DrawItemState.Selected) == DrawItemState.Selected;
                    bool isChk = list.GetItemChecked(de.Index);
                    using (SolidBrush bgb = new SolidBrush(isSel ? _theme.AccentSoft : _theme.CardBg))
                    {
                        dg.FillRectangle(bgb, de.Bounds);
                    }
                    RectangleF cb = new RectangleF(de.Bounds.Left + 10, de.Bounds.Top + (de.Bounds.Height - 16) / 2.0f, 16, 16);
                    using (GraphicsPath cbp = ThemePalette.CreateRoundedRectPath(cb.X, cb.Y, cb.Width, cb.Height, 4.0f))
                    {
                        using (SolidBrush cbf = new SolidBrush(isChk ? _theme.Accent : _theme.PreviewBg))
                        {
                            dg.FillPath(cbf, cbp);
                        }
                        using (Pen cbpPen = new Pen(isChk ? _theme.Accent : _theme.ToggleOffBorder, 1.2f))
                        {
                            dg.DrawPath(cbpPen, cbp);
                        }
                    }
                    if (isChk)
                    {
                        using (Pen ck = new Pen(Color.White, 1.7f))
                        {
                            ck.StartCap = LineCap.Round;
                            ck.EndCap = LineCap.Round;
                            ck.LineJoin = LineJoin.Round;
                            dg.DrawLines(ck, new PointF[]
                            {
                                new PointF(cb.Left + 3.8f, cb.Top + 8.3f),
                                new PointF(cb.Left + 6.7f, cb.Top + 11.2f),
                                new PointF(cb.Left + 12.2f, cb.Top + 5.2f)
                            });
                        }
                    }
                    Rectangle tr = new Rectangle(de.Bounds.Left + 34, de.Bounds.Top, de.Bounds.Width - 42, de.Bounds.Height);
                    TextRenderer.DrawText(dg, list.Items[de.Index].ToString(), Font, tr, _theme.TextPrimary,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                };

                for (int i = 0; i < candidates.Count; i++)
                {
                    list.Items.Add(candidates[i], true);
                }

                ModernButton btnToggleAll = new ModernButton(_theme);
                btnToggleAll.Text = Localizer.T("dlg.scan.uncheck_all");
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
                    btnToggleAll.Text = allChecked
                        ? Localizer.T("dlg.scan.uncheck_all")
                        : Localizer.T("dlg.scan.check_all");
                };

                ModernButton btnAdd = new ModernButton(_theme);
                btnAdd.Text = Localizer.T("dlg.scan.add_selected");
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
                btnCancel.Text = Localizer.T("footer.close");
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

            using (Form dialog = CreateThemedDialog(Localizer.T("dlg.running.title"), 450, 326))
            {
                ListBox list = new ListBox();
                list.Location = new Point(16, 16);
                list.Size = new Size(418, 248);
                list.BackColor = _theme.CardBg;
                list.ForeColor = _theme.TextPrimary;
                list.BorderStyle = BorderStyle.FixedSingle;
                list.IntegralHeight = false;
                list.ItemHeight = 28;
                list.DrawMode = DrawMode.OwnerDrawFixed;
                list.DrawItem += delegate(object senderObj, DrawItemEventArgs de)
                {
                    if (de.Index < 0 || de.Index >= list.Items.Count) return;
                    Graphics dg = de.Graphics;
                    bool isSel = (de.State & DrawItemState.Selected) == DrawItemState.Selected;
                    using (SolidBrush bgb = new SolidBrush(isSel ? _theme.AccentSoft : _theme.CardBg))
                    {
                        dg.FillRectangle(bgb, de.Bounds);
                    }
                    Rectangle tr = new Rectangle(de.Bounds.Left + 10, de.Bounds.Top, de.Bounds.Width - 20, de.Bounds.Height);
                    TextRenderer.DrawText(dg, list.Items[de.Index].ToString(), Font, tr,
                        isSel ? (_theme.IsDark ? Color.White : _theme.AccentPressed) : _theme.TextPrimary,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                };

                List<string> keys = new List<string>(entries.Keys);
                keys.Sort(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < keys.Count; i++)
                {
                    list.Items.Add(new ProcessItem(keys[i], entries[keys[i]]));
                }

                ModernButton btnOk = new ModernButton(_theme);
                btnOk.Text = Localizer.T("dlg.add");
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
                btnCancel.Text = Localizer.T("dlg.cancel");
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
            using (Form dialog = CreateThemedDialog(Localizer.T("dlg.manual.title"), 410, 142))
            {
                Label lbl = new Label();
                lbl.Text = Localizer.T("dlg.manual.hint");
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
                btnBrowse.Text = Localizer.T("dlg.manual.browse");
                btnBrowse.Location = new Point(310, 39);
                btnBrowse.Size = new Size(84, 30);
                btnBrowse.Click += delegate
                {
                    using (OpenFileDialog ofd = new OpenFileDialog())
                    {
                        ofd.Title = Localizer.T("dlg.manual.file_title");
                        ofd.Filter = Localizer.T("dlg.manual.file_filter");
                        ofd.CheckFileExists = true;
                        if (ofd.ShowDialog(dialog) == DialogResult.OK)
                        {
                            txt.Text = Path.GetFileName(ofd.FileName);
                        }
                    }
                };

                ModernButton btnOk = new ModernButton(_theme);
                btnOk.Text = Localizer.T("dlg.add");
                btnOk.IsPrimary = true;
                btnOk.Location = new Point(202, 92);
                btnOk.Size = new Size(96, 32);
                btnOk.Click += delegate
                {
                    dialog.DialogResult = DialogResult.OK;
                    dialog.Close();
                };

                ModernButton btnCancel = new ModernButton(_theme);
                btnCancel.Text = Localizer.T("dlg.cancel");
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
