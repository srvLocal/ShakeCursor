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

        private ThemePillButton _themePill;
        private ToolTip _headerTip;
        private LanguagePillButton _langPill;
        private StatusPillButton _statusPill;
        private UpdateBannerControl _updateBanner;
        private string _pendingDownloadUrl;
        private bool _autoCheckedUpdates;

        private SegmentedControl _tabBar;
        private Panel _tabGeneral;
        private Panel _tabAppearance;
        private Panel _tabGames;
        private string _activeTabKey = "General";

        private Panel _footerDivider;
        private Label _lblAuthor;

        private ToggleSwitch _tglAutoStart;
        private ToggleSwitch _tglPauseFullscreen;
        private ToggleSwitch _tglAllowFullscreenBrowsers;
        private ToggleSwitch _tglAutoDetectGames;
        private ToggleSwitch _tglDoubleCtrl;
        private ToggleSwitch _tglTeleport;
        private ToggleSwitch _tglQuickHotkeys;
        private ToggleSwitch _tglLocateRing;
        private ToggleSwitch _tglSpotlight;
        private ToggleSwitch _tglCrosshair;
        private ToggleSwitch _tglClickHighlight;
        private ToggleSwitch _tglShowTrayIcon;
        private ToggleSwitch _tglLocateOnWake;

        private CursorPreviewBanner _cursorBanner;

        private ModernSlider _sliderSensitivity;
        private ValuePillBadge _lblSensBadge;
        private ModernSlider _sliderMaxScale;
        private ValuePillBadge _lblScaleBadge;
        private ModernSlider _sliderHoldDuration;
        private ValuePillBadge _lblHoldBadge;
        private ColorSwatchPicker _ringColorPicker;
        private ValuePillBadge _lblRingColorBadge;

        private ExclusionsListControl _exclusionsList;
        private ModernButton _btnScanGames;
        private ModernButton _btnAddRunning;
        private ModernButton _btnAddManual;

        private GhostLinkButton _btnUpdates;
        private GhostLinkButton _btnProfile;
        private ContextMenuStrip _profileMenu;
        private ThemedMenuRenderer _profileMenuRenderer;
        private bool _checkingUpdates;
        private ModernButton _btnPreview;
        private ModernButton _btnClose;

        private HotkeyRecorderButton _hkPause;
        private HotkeyRecorderButton _hkSettings;
        private HotkeyRecorderButton _hkTeleportLeft;
        private HotkeyRecorderButton _hkTeleportRight;

        public string ActiveTabKey
        {
            get { return _activeTabKey; }
        }

        public event Action<AppSettings> SettingsChanged;
        public event Action PreviewRequested;
        public event Action TogglePauseRequested;
        public event Action<string> LanguageSwitchRequested;
        public event Action<string> ThemeSwitchRequested;
        public event Action ResetRequested;
        public event Action<string> StylePresetRequested;
        public event Action<bool> HotkeyRecordingChanged;
        public event Action<AppSettings> ImportRequested;
        public event Action ExitRequested;

        public SettingsForm(AppSettings settings, Icon appIcon, uint ownProcessId, ThemePalette theme)
            : this(settings, appIcon, ownProcessId, theme, "General")
        {
        }

        public SettingsForm(AppSettings settings, Icon appIcon, uint ownProcessId, ThemePalette theme, string initialTabKey)
        {
            _settings = settings;
            _ownProcessId = ownProcessId;
            _theme = theme ?? ThemePalette.CreateCurrent();
            _activeTabKey = NormalizeTabKey(initialTabKey);

            if (appIcon != null)
            {
                Icon = appIcon;
            }

            InitializeLayout();
            RefreshAutoCursorPreview();
            LoadFromSettings();
            SelectTab(_activeTabKey);
        }

        private static string NormalizeTabKey(string raw)
        {
            if (string.Equals(raw, "Appearance", StringComparison.OrdinalIgnoreCase))
            {
                return "Appearance";
            }
            if (string.Equals(raw, "Games", StringComparison.OrdinalIgnoreCase))
            {
                return "Games";
            }
            return "General";
        }

        public void SelectTab(string tabKey)
        {
            string normalized = NormalizeTabKey(tabKey);
            _activeTabKey = normalized;
            if (_tabBar != null)
            {
                _tabBar.SetSelectedKeySilently(normalized);
            }
            if (_tabGeneral != null) _tabGeneral.Visible = (normalized == "General");
            if (_tabAppearance != null) _tabAppearance.Visible = (normalized == "Appearance");
            if (_tabGames != null) _tabGames.Visible = (normalized == "Games");
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ThemePalette.ApplyWindowChrome(Handle, _theme.IsDark);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            // Ultra-soft radial studio glow behind the header app badge
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float cx = 44.0f;
            float cy = 38.0f;
            float r = 210.0f;
            using (GraphicsPath gp = new GraphicsPath())
            {
                gp.AddEllipse(cx - r, cy - r, r * 2.0f, r * 2.0f);
                using (PathGradientBrush pgb = new PathGradientBrush(gp))
                {
                    pgb.CenterPoint = new PointF(cx, cy);
                    pgb.CenterColor = Color.FromArgb(_theme.IsDark ? 28 : 16, _theme.Accent);
                    pgb.SurroundColors = new Color[] { Color.FromArgb(0, _theme.Accent) };
                    g.FillPath(pgb, gp);
                }
            }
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
            else
            {
                CancelAllHotkeyRecording();
            }
        }

        private void CancelAllHotkeyRecording()
        {
            if (_hkPause != null) _hkPause.CancelRecording();
            if (_hkSettings != null) _hkSettings.CancelRecording();
            if (_hkTeleportLeft != null) _hkTeleportLeft.CancelRecording();
            if (_hkTeleportRight != null) _hkTeleportRight.CancelRecording();
        }

        private void StartSilentUpdateCheck()
        {
            string currentVersion = AppVersion.Full;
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
            int y = 16 + 64;
            if (_updateBanner.Visible)
            {
                _updateBanner.Location = new Point(pad, y);
                y += _updateBanner.Height + 12;
            }

            _tabBar.Location = new Point(pad, y);
            y += _tabBar.Height + 14;

            _tabGeneral.Location = new Point(pad, y);
            _tabAppearance.Location = new Point(pad, y);
            _tabGames.Location = new Point(pad, y);
            y += _tabGeneral.Height + 14;

            _footerDivider.Location = new Point(pad, y);
            _footerDivider.Size = new Size(ClientSize.Width - pad * 2, 1);
            y += 12;

            _lblAuthor.Location = new Point(pad + 2, y + 1);
            _btnUpdates.Location = new Point(pad - 5, y + 17);
            PositionFooterLinks();
            _btnClose.Location = new Point(ClientSize.Width - pad - 100, y);
            _btnPreview.Location = new Point(_btnClose.Left - 170, y);

            ClientSize = new Size(600, y + 36 + 18);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_headerTip != null)
                {
                    _headerTip.Dispose();
                    _headerTip = null;
                }
                if (_profileMenu != null)
                {
                    _profileMenu.Dispose();
                    _profileMenu = null;
                }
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
            ClientSize = new Size(600, 698);

            int pad = 20;
            int cardW = ClientSize.Width - pad * 2;
            int y = 16;

            _headerTip = new ToolTip();

            // Header
            Panel headerBadge = new Panel();
            headerBadge.Location = new Point(pad, y + 1);
            headerBadge.Size = new Size(44, 44);
            headerBadge.BackColor = Color.Transparent;
            headerBadge.Paint += OnHeaderBadgePaint;
            Controls.Add(headerBadge);

            Label lblTitle = new Label();
            lblTitle.Text = "ShakeCursor";
            lblTitle.Font = new Font("Segoe UI", 15.5F, FontStyle.Bold);
            lblTitle.ForeColor = _theme.TextPrimary;
            lblTitle.BackColor = Color.Transparent;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(pad + 56, y - 2);
            Controls.Add(lblTitle);

            Label lblSubtitle = new Label();
            lblSubtitle.Text = Localizer.T("app.subtitle");
            lblSubtitle.Font = new Font("Segoe UI", 8.9F, FontStyle.Regular);
            lblSubtitle.ForeColor = _theme.TextSecondary;
            lblSubtitle.BackColor = Color.Transparent;
            lblSubtitle.AutoSize = true;
            lblSubtitle.Location = new Point(pad + 57, y + 27);
            Controls.Add(lblSubtitle);

            _statusPill = new StatusPillButton(_theme);
            _statusPill.Location = new Point(ClientSize.Width - pad - _statusPill.Width, y + 9);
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
            _langPill.Location = new Point(_statusPill.Left - _langPill.Width - 8, y + 9);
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

            _themePill = new ThemePillButton(_theme);
            _themePill.Location = new Point(_langPill.Left - _themePill.Width - 8, y + 9);
            _themePill.Click += delegate
            {
                string next = _themePill.NextSetting();
                _themePill.ThemeMode = next;
                UpdateThemeTooltip();
                Action<string> handler = ThemeSwitchRequested;
                if (handler != null)
                {
                    handler(next);
                }
            };
            Controls.Add(_themePill);

            y += 64;

            _updateBanner = new UpdateBannerControl(_theme);
            _updateBanner.Location = new Point(pad, y);
            _updateBanner.Size = new Size(cardW, 44);
            _updateBanner.Visible = false;
            _updateBanner.DownloadClicked += OnDownloadUpdateClick;
            _updateBanner.DismissClicked += HideUpdateBanner;
            Controls.Add(_updateBanner);

            // Compact 3-tab navigation bar
            _tabBar = new SegmentedControl(_theme);
            _tabBar.Location = new Point(pad, y);
            _tabBar.Size = new Size(cardW, 36);
            _tabBar.SetOptions(
                new string[] { "General", "Appearance", "Games" },
                new string[] { Localizer.T("tab.general"), Localizer.T("tab.appearance"), Localizer.T("tab.games") },
                new string[] { "general", "appearance", "games" });
            _tabBar.SelectedKeyChanged += delegate
            {
                SelectTab(_tabBar.SelectedKey);
            };
            Controls.Add(_tabBar);
            y += _tabBar.Height + 14;

            const int tabH = 488;
            const int rowH = 46;

            // --- Tab 0: General (System + Hotkeys + Quick Reference) ---
            _tabGeneral = new Panel();
            _tabGeneral.Location = new Point(pad, y);
            _tabGeneral.Size = new Size(cardW, tabH);
            _tabGeneral.BackColor = _theme.WindowBg;

            RoundedCardPanel cardSystem = new RoundedCardPanel(_theme);
            cardSystem.Location = new Point(0, 0);
            cardSystem.Size = new Size(cardW, 174);
            AddCardHeader(cardSystem, Localizer.T("card.system"), 18, 10);

            int sy = 28;
            _tglAutoStart = AddToggleRow(
                cardSystem,
                SettingIconKind.Autostart,
                Localizer.T("general.autostart.title"),
                Localizer.T("general.autostart.sub"),
                sy,
                true);
            sy += rowH;

            _tglShowTrayIcon = AddToggleRow(
                cardSystem,
                SettingIconKind.TrayIcon,
                Localizer.T("general.tray_icon.title"),
                Localizer.T("general.tray_icon.sub"),
                sy,
                true);
            sy += rowH;

            _tglLocateOnWake = AddToggleRow(
                cardSystem,
                SettingIconKind.Wake,
                Localizer.T("general.locate_wake.title"),
                Localizer.T("general.locate_wake.sub"),
                sy,
                false);
            _tabGeneral.Controls.Add(cardSystem);

            RoundedCardPanel cardHotkeys = new RoundedCardPanel(_theme);
            cardHotkeys.Location = new Point(0, 184);
            cardHotkeys.Size = new Size(cardW, 174);
            AddCardHeader(cardHotkeys, Localizer.T("card.hotkeys"), 18, 10);

            int hy = 28;
            _tglDoubleCtrl = AddToggleRow(
                cardHotkeys,
                SettingIconKind.Keyboard,
                Localizer.T("general.doublectrl.title"),
                Localizer.T("general.doublectrl.sub"),
                hy,
                true);
            hy += rowH;

            _tglTeleport = AddToggleRow(
                cardHotkeys,
                SettingIconKind.Monitors,
                Localizer.T("general.teleport.title"),
                Localizer.T("general.teleport.sub"),
                hy,
                true);
            hy += rowH;

            _tglQuickHotkeys = AddToggleRow(
                cardHotkeys,
                SettingIconKind.QuickHotkeys,
                Localizer.T("general.quick_hotkeys.title"),
                Localizer.T("general.quick_hotkeys.sub"),
                hy,
                false);
            _tabGeneral.Controls.Add(cardHotkeys);

            RoundedCardPanel cardShortcuts = new RoundedCardPanel(_theme);
            cardShortcuts.Location = new Point(0, 368);
            cardShortcuts.Size = new Size(cardW, 120);
            AddCardHeader(cardShortcuts, Localizer.T("card.shortcuts"), 18, 10);

            int qy = 28;
            _hkPause = AddHotkeyRecorderRow(cardShortcuts, "Pause", Localizer.T("hotkey.pause_desc"), qy, cardW);
            qy += 22;
            _hkSettings = AddHotkeyRecorderRow(cardShortcuts, "Settings", Localizer.T("hotkey.settings_desc"), qy, cardW);
            qy += 22;
            _hkTeleportLeft = AddHotkeyRecorderRow(cardShortcuts, "Left", Localizer.T("hotkey.left_desc"), qy, cardW);
            qy += 22;
            _hkTeleportRight = AddHotkeyRecorderRow(cardShortcuts, "Right", Localizer.T("hotkey.right_desc"), qy, cardW);
            _tabGeneral.Controls.Add(cardShortcuts);

            Controls.Add(_tabGeneral);

            // --- Tab 1: Appearance & Visual Effects ---
            _tabAppearance = new Panel();
            _tabAppearance.Location = new Point(pad, y);
            _tabAppearance.Size = new Size(cardW, tabH);
            _tabAppearance.BackColor = _theme.WindowBg;
            _tabAppearance.Visible = false;

            RoundedCardPanel cardAppearance = new RoundedCardPanel(_theme);
            cardAppearance.Location = new Point(0, 0);
            cardAppearance.Size = new Size(cardW, 256);

            AddCardHeader(cardAppearance, Localizer.T("card.appearance"), 18, 11);

            _cursorBanner = new CursorPreviewBanner(_theme);
            _cursorBanner.ActionHintText = Localizer.T("banner.test_hint");
            _cursorBanner.Location = new Point(18, 32);
            _cursorBanner.Size = new Size(cardW - 36, 68);
            cardAppearance.Controls.Add(_cursorBanner);

            int row1Y = 114;
            Label lblSens = new Label();
            lblSens.Text = Localizer.T("slider.sensitivity");
            lblSens.ForeColor = _theme.TextPrimary;
            lblSens.BackColor = _theme.CardBg;
            lblSens.AutoSize = true;
            lblSens.Location = new Point(18, row1Y + 4);

            _sliderSensitivity = new ModernSlider(_theme);
            _sliderSensitivity.Minimum = 1;
            _sliderSensitivity.Maximum = 10;
            _sliderSensitivity.Location = new Point(174, row1Y);
            _sliderSensitivity.Size = new Size(250, 24);
            _sliderSensitivity.ValueChanged += OnSensitivityChanged;

            _lblSensBadge = new ValuePillBadge(_theme);
            _lblSensBadge.Location = new Point(428, row1Y + 1);
            _lblSensBadge.Size = new Size(cardW - 446, 22);

            int row2Y = 148;
            Label lblScale = new Label();
            lblScale.Text = Localizer.T("slider.maxscale");
            lblScale.ForeColor = _theme.TextPrimary;
            lblScale.BackColor = _theme.CardBg;
            lblScale.AutoSize = true;
            lblScale.Location = new Point(18, row2Y + 4);

            _sliderMaxScale = new ModernSlider(_theme);
            _sliderMaxScale.Minimum = 4;
            _sliderMaxScale.Maximum = 14;
            _sliderMaxScale.Location = new Point(174, row2Y);
            _sliderMaxScale.Size = new Size(250, 24);
            _sliderMaxScale.ValueChanged += OnMaxScaleChanged;

            _lblScaleBadge = new ValuePillBadge(_theme);
            _lblScaleBadge.Location = new Point(428, row2Y + 1);
            _lblScaleBadge.Size = new Size(cardW - 446, 22);

            int row3Y = 182;
            Label lblHold = new Label();
            lblHold.Text = Localizer.T("slider.hold");
            lblHold.ForeColor = _theme.TextPrimary;
            lblHold.BackColor = _theme.CardBg;
            lblHold.AutoSize = true;
            lblHold.Location = new Point(18, row3Y + 4);

            _sliderHoldDuration = new ModernSlider(_theme);
            _sliderHoldDuration.Minimum = 3;
            _sliderHoldDuration.Maximum = 30;
            _sliderHoldDuration.Location = new Point(174, row3Y);
            _sliderHoldDuration.Size = new Size(250, 24);
            _sliderHoldDuration.ValueChanged += OnHoldDurationChanged;

            _lblHoldBadge = new ValuePillBadge(_theme);
            _lblHoldBadge.Location = new Point(428, row3Y + 1);
            _lblHoldBadge.Size = new Size(cardW - 446, 22);

            int row4Y = 218;
            Label lblRingColor = new Label();
            lblRingColor.Text = Localizer.T("slider.ring_color");
            lblRingColor.ForeColor = _theme.TextPrimary;
            lblRingColor.BackColor = _theme.CardBg;
            lblRingColor.AutoSize = true;
            lblRingColor.Location = new Point(18, row4Y + 6);

            _ringColorPicker = new ColorSwatchPicker(_theme);
            _ringColorPicker.Location = new Point(170, row4Y);
            _ringColorPicker.SelectedKeyChanged += OnRingColorChanged;

            _lblRingColorBadge = new ValuePillBadge(_theme);
            _lblRingColorBadge.Location = new Point(342, row4Y + 3);
            _lblRingColorBadge.Size = new Size(cardW - 360, 22);

            cardAppearance.Controls.Add(lblSens);
            cardAppearance.Controls.Add(_sliderSensitivity);
            cardAppearance.Controls.Add(_lblSensBadge);
            cardAppearance.Controls.Add(lblScale);
            cardAppearance.Controls.Add(_sliderMaxScale);
            cardAppearance.Controls.Add(_lblScaleBadge);
            cardAppearance.Controls.Add(lblHold);
            cardAppearance.Controls.Add(_sliderHoldDuration);
            cardAppearance.Controls.Add(_lblHoldBadge);
            cardAppearance.Controls.Add(lblRingColor);
            cardAppearance.Controls.Add(_ringColorPicker);
            cardAppearance.Controls.Add(_lblRingColorBadge);

            _tabAppearance.Controls.Add(cardAppearance);

            RoundedCardPanel cardEffects = new RoundedCardPanel(_theme);
            cardEffects.Location = new Point(0, 268);
            cardEffects.Size = new Size(cardW, 220);
            AddCardHeader(cardEffects, Localizer.T("card.effects"), 18, 10);

            int ey = 28;
            _tglLocateRing = AddToggleRow(
                cardEffects,
                SettingIconKind.PulseRing,
                Localizer.T("general.ring.title"),
                Localizer.T("general.ring.sub"),
                ey,
                true);
            _tglLocateRing.CheckedChanged += OnLocateRingToggled;
            ey += rowH;

            _tglSpotlight = AddToggleRow(
                cardEffects,
                SettingIconKind.Spotlight,
                Localizer.T("general.spotlight.title"),
                Localizer.T("general.spotlight.sub"),
                ey,
                true);
            _tglSpotlight.CheckedChanged += OnSpotlightToggled;
            ey += rowH;

            _tglCrosshair = AddToggleRow(
                cardEffects,
                SettingIconKind.Crosshair,
                Localizer.T("general.crosshair.title"),
                Localizer.T("general.crosshair.sub"),
                ey,
                true);
            _tglCrosshair.CheckedChanged += OnCrosshairToggled;
            ey += rowH;

            _tglClickHighlight = AddToggleRow(
                cardEffects,
                SettingIconKind.ClickRipple,
                Localizer.T("general.click_highlight.title"),
                Localizer.T("general.click_highlight.sub"),
                ey,
                false);
            _tabAppearance.Controls.Add(cardEffects);

            Controls.Add(_tabAppearance);

            // --- Tab 2: Games & Exclusions ---
            _tabGames = new Panel();
            _tabGames.Location = new Point(pad, y);
            _tabGames.Size = new Size(cardW, tabH);
            _tabGames.BackColor = _theme.WindowBg;
            _tabGames.Visible = false;

            RoundedCardPanel cardProtection = new RoundedCardPanel(_theme);
            cardProtection.Location = new Point(0, 0);
            cardProtection.Size = new Size(cardW, 174);
            AddCardHeader(cardProtection, Localizer.T("card.game_protection"), 18, 10);

            int py = 28;
            _tglPauseFullscreen = AddToggleRow(
                cardProtection,
                SettingIconKind.Fullscreen,
                Localizer.T("general.fullscreen.title"),
                Localizer.T("general.fullscreen.sub"),
                py,
                true);
            py += rowH;

            _tglAllowFullscreenBrowsers = AddToggleRow(
                cardProtection,
                SettingIconKind.Browser,
                Localizer.T("general.fullscreen_browsers.title"),
                Localizer.T("general.fullscreen_browsers.sub"),
                py,
                true);
            py += rowH;

            _tglAutoDetectGames = AddToggleRow(
                cardProtection,
                SettingIconKind.GameShield,
                Localizer.T("general.autogames.title"),
                Localizer.T("general.autogames.sub"),
                py,
                false);
            _tabGames.Controls.Add(cardProtection);

            RoundedCardPanel cardExcl = new RoundedCardPanel(_theme);
            cardExcl.Location = new Point(0, 186);
            cardExcl.Size = new Size(cardW, 302);

            AddCardHeader(cardExcl, Localizer.T("card.exclusions"), 18, 12);

            _exclusionsList = new ExclusionsListControl(_theme);
            _exclusionsList.EmptyText = Localizer.T("excl.empty");
            _exclusionsList.AutoBadgeText = Localizer.T("excl.auto_badge");
            _exclusionsList.Location = new Point(18, 34);
            _exclusionsList.Size = new Size(cardW - 36, 208);
            _exclusionsList.RemoveRequested += OnRemoveExclusionByName;
            cardExcl.Controls.Add(_exclusionsList);

            int btnY = 254;
            int innerW = cardW - 36;
            int bGap = 10;
            int btnW = (innerW - bGap * 2) / 3;
            int lastW = innerW - btnW * 2 - bGap * 2;

            _btnScanGames = new ModernButton(_theme);
            _btnScanGames.Text = Localizer.T("excl.scan");
            _btnScanGames.Location = new Point(18, btnY);
            _btnScanGames.Size = new Size(btnW, 32);
            _btnScanGames.Click += OnScanGamesClick;

            _btnAddRunning = new ModernButton(_theme);
            _btnAddRunning.Text = Localizer.T("excl.running");
            _btnAddRunning.Location = new Point(18 + btnW + bGap, btnY);
            _btnAddRunning.Size = new Size(btnW, 32);
            _btnAddRunning.Click += OnAddRunningClick;

            _btnAddManual = new ModernButton(_theme);
            _btnAddManual.Text = Localizer.T("excl.manual");
            _btnAddManual.Location = new Point(18 + (btnW + bGap) * 2, btnY);
            _btnAddManual.Size = new Size(lastW, 32);
            _btnAddManual.Click += OnAddManualClick;

            cardExcl.Controls.Add(_btnScanGames);
            cardExcl.Controls.Add(_btnAddRunning);
            cardExcl.Controls.Add(_btnAddManual);

            _tabGames.Controls.Add(cardExcl);
            Controls.Add(_tabGames);

            y += tabH + 14;

            _footerDivider = new Panel();
            _footerDivider.BackColor = _theme.Divider;
            _footerDivider.Location = new Point(pad, y);
            _footerDivider.Size = new Size(cardW, 1);
            Controls.Add(_footerDivider);
            y += 12;

            // Footer
            Label lblAuthor = new Label();
            _lblAuthor = lblAuthor;
            lblAuthor.Text = "ShakeCursor " + AppVersion.Badge + " · SystemFix";
            lblAuthor.Font = new Font("Segoe UI", 8.4F, FontStyle.Regular);
            lblAuthor.ForeColor = _theme.TextMuted;
            lblAuthor.BackColor = _theme.WindowBg;
            lblAuthor.AutoSize = true;
            lblAuthor.Location = new Point(pad + 2, y + 1);
            Controls.Add(lblAuthor);

            _btnUpdates = new GhostLinkButton(_theme, GhostLinkIcon.Updates);
            _btnUpdates.Text = Localizer.T("footer.updates");
            _btnUpdates.Location = new Point(pad - 5, y + 17);
            _btnUpdates.Click += OnCheckUpdatesClick;
            Controls.Add(_btnUpdates);

            _btnProfile = new GhostLinkButton(_theme, GhostLinkIcon.Profile);
            _btnProfile.Text = Localizer.T("footer.profile");
            _btnProfile.Location = new Point(_btnUpdates.Right + 6, y + 17);
            _btnProfile.Click += OnProfileMenuClick;
            Controls.Add(_btnProfile);
            PositionFooterLinks();

            BuildProfileMenu();

            _btnClose = new ModernButton(_theme);
            _btnClose.Text = Localizer.T("footer.close");
            _btnClose.Location = new Point(ClientSize.Width - pad - 100, y);
            _btnClose.Size = new Size(100, 36);
            _btnClose.Click += delegate { Hide(); };

            _btnPreview = new ModernButton(_theme);
            _btnPreview.Text = Localizer.T("footer.preview");
            _btnPreview.IsPrimary = true;
            _btnPreview.ShowPlayGlyph = true;
            _btnPreview.Location = new Point(_btnClose.Left - 170, y);
            _btnPreview.Size = new Size(160, 36);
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

            ClientSize = new Size(600, y + 36 + 18);
        }

        private void AddCardHeader(Control card, string text, int x, int y)
        {
            Label lbl = new Label();
            lbl.Text = text.ToUpperInvariant();
            lbl.UseMnemonic = false;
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

        private HotkeyRecorderButton AddHotkeyRecorderRow(Control card, string slot, string description, int y, int cardW)
        {
            HotkeyRecorderButton rec = new HotkeyRecorderButton(_theme);
            rec.Location = new Point(18, y);
            rec.Size = new Size(146, 20);
            rec.RecordingText = Localizer.T("hotkey.press_keys");
            rec.RecordingStateChanged += delegate(bool isRecording)
            {
                Action<bool> handler = HotkeyRecordingChanged;
                if (handler != null)
                {
                    handler(isRecording);
                }
            };
            rec.KeyComboCaptured += delegate(bool ctrl, bool alt, bool shift, int vk)
            {
                OnHotkeyCaptured(slot, ctrl, alt, shift, vk);
            };
            rec.ResetToDefaultRequested += delegate
            {
                OnHotkeyReset(slot);
            };
            if (_headerTip != null)
            {
                _headerTip.SetToolTip(rec, Localizer.T("hotkey.tooltip"));
            }
            card.Controls.Add(rec);

            Label desc = new Label();
            desc.Text = description;
            desc.Font = new Font("Segoe UI", 8.5F, FontStyle.Regular);
            desc.ForeColor = _theme.TextSecondary;
            desc.BackColor = _theme.CardBg;
            desc.Location = new Point(176, y);
            desc.Size = new Size(cardW - 194, 20);
            desc.TextAlign = ContentAlignment.MiddleLeft;
            card.Controls.Add(desc);

            return rec;
        }

        private string GetHotkeySlotValue(string slot)
        {
            if (slot == "Pause") return _settings.HotkeyPause;
            if (slot == "Settings") return _settings.HotkeySettings;
            if (slot == "Left") return _settings.HotkeyTeleportLeft;
            return _settings.HotkeyTeleportRight;
        }

        private void SetHotkeySlotValue(string slot, string canonical)
        {
            if (slot == "Pause") _settings.HotkeyPause = canonical;
            else if (slot == "Settings") _settings.HotkeySettings = canonical;
            else if (slot == "Left") _settings.HotkeyTeleportLeft = canonical;
            else _settings.HotkeyTeleportRight = canonical;
        }

        private void OnHotkeyCaptured(string slot, bool ctrl, bool alt, bool shift, int vk)
        {
            HotkeySpec spec;
            if (!HotkeySpec.TryFromKeyInput(ctrl, alt, shift, vk, out spec))
            {
                return;
            }

            string newCanonical = spec.FormatCanonical();
            string oldCanonical = GetHotkeySlotValue(slot);
            if (string.Equals(newCanonical, oldCanonical, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            // If another slot already uses this combo, swap them cleanly
            string[] allSlots = new string[] { "Pause", "Settings", "Left", "Right" };
            for (int i = 0; i < allSlots.Length; i++)
            {
                if (allSlots[i] != slot && string.Equals(GetHotkeySlotValue(allSlots[i]), newCanonical, StringComparison.OrdinalIgnoreCase))
                {
                    SetHotkeySlotValue(allSlots[i], oldCanonical);
                    break;
                }
            }

            SetHotkeySlotValue(slot, newCanonical);
            _settings.Normalize();
            RefreshHotkeyButtons();
            NotifySettingsChanged();
        }

        private void OnHotkeyReset(string slot)
        {
            if (slot == "Pause") _settings.HotkeyPause = "Ctrl+Alt+P";
            else if (slot == "Settings") _settings.HotkeySettings = "Ctrl+Alt+S";
            else if (slot == "Left") _settings.HotkeyTeleportLeft = "Ctrl+Alt+Left";
            else _settings.HotkeyTeleportRight = "Ctrl+Alt+Right";

            _settings.Normalize();
            RefreshHotkeyButtons();
            NotifySettingsChanged();
        }

        private void RefreshHotkeyButtons()
        {
            if (_hkPause != null) _hkPause.DisplayText = HotkeySpec.FormatDisplayOrFallback(_settings.HotkeyPause, "Ctrl+Alt+P");
            if (_hkSettings != null) _hkSettings.DisplayText = HotkeySpec.FormatDisplayOrFallback(_settings.HotkeySettings, "Ctrl+Alt+S");
            if (_hkTeleportLeft != null) _hkTeleportLeft.DisplayText = HotkeySpec.FormatDisplayOrFallback(_settings.HotkeyTeleportLeft, "Ctrl+Alt+Left");
            if (_hkTeleportRight != null) _hkTeleportRight.DisplayText = HotkeySpec.FormatDisplayOrFallback(_settings.HotkeyTeleportRight, "Ctrl+Alt+Right");
        }

        private void UpdateThemeTooltip()
        {
            if (_headerTip == null || _themePill == null)
            {
                return;
            }
            string mode = ThemePalette.NormalizeThemeMode(_themePill.ThemeMode);
            string label = mode == "Dark"
                ? Localizer.T("theme.dark")
                : (mode == "Light" ? Localizer.T("theme.light") : Localizer.T("theme.auto"));
            _headerTip.SetToolTip(_themePill, Localizer.F("theme.tooltip", label));
        }

        private void LoadFromSettings()
        {
            _loading = true;
            try
            {
                _settings.Normalize();
                _statusPill.Active = _settings.Enabled;
                _langPill.LanguageSetting = _settings.Language;
                _themePill.ThemeMode = _settings.ThemeMode;
                UpdateThemeTooltip();

                _tglAutoStart.SetCheckedSilently(_settings.AutoStart);
                _tglPauseFullscreen.SetCheckedSilently(_settings.PauseInFullscreen);
                _tglAllowFullscreenBrowsers.SetCheckedSilently(_settings.AllowFullscreenBrowsers);
                _tglAutoDetectGames.SetCheckedSilently(_settings.AutoDetectGames);
                _tglDoubleCtrl.SetCheckedSilently(_settings.DoubleCtrlLocate);
                _tglTeleport.SetCheckedSilently(_settings.MonitorTeleportHotkey);
                _tglQuickHotkeys.SetCheckedSilently(_settings.QuickHotkeys);
                _tglLocateRing.SetCheckedSilently(_settings.ShowLocateRing);
                _tglSpotlight.SetCheckedSilently(_settings.SpotlightOnLocate);
                _tglCrosshair.SetCheckedSilently(_settings.CrosshairOnLocate);
                _tglClickHighlight.SetCheckedSilently(_settings.ClickHighlight);
                _tglShowTrayIcon.SetCheckedSilently(_settings.ShowTrayIcon);
                _tglLocateOnWake.SetCheckedSilently(_settings.LocateOnWake);
                RefreshHotkeyButtons();
                int holdTick = (int)Math.Round(_settings.GetEffectiveHoldDurationMs() / 50.0);
                if (holdTick < _sliderHoldDuration.Minimum) holdTick = _sliderHoldDuration.Minimum;
                if (holdTick > _sliderHoldDuration.Maximum) holdTick = _sliderHoldDuration.Maximum;
                _sliderHoldDuration.Value = holdTick;
                UpdateHoldDurationBadge(holdTick * 50);
                _ringColorPicker.SetSelectedKeySilently(_settings.RingColorPreset);
                UpdateRingColorBadge(_settings.RingColorPreset);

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
                    _settings.GetEffectiveHoldDurationMs(),
                    _settings.ShowLocateRing,
                    ThemePalette.ResolveRingColor(_settings.RingColorPreset, _theme),
                    _settings.SpotlightOnLocate,
                    _settings.CrosshairOnLocate);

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

        private void UpdateHoldDurationBadge(int holdMs)
        {
            _lblHoldBadge.Text = (holdMs / 1000.0).ToString("0.00", CultureInfo.InvariantCulture) + " " + Localizer.T("unit.sec");
        }

        private void OnHoldDurationChanged(object sender, EventArgs e)
        {
            int holdMs = _sliderHoldDuration.Value * 50;
            UpdateHoldDurationBadge(holdMs);
            OnControlChanged(sender, e);
            if (!_loading)
            {
                _cursorBanner.OnHoldPresetPreview(holdMs);
            }
        }

        private void OnLocateRingToggled(object sender, EventArgs e)
        {
            if (!_loading)
            {
                _cursorBanner.OnLocateRingPreview(_tglLocateRing.Checked);
            }
        }

        private void OnSpotlightToggled(object sender, EventArgs e)
        {
            if (!_loading)
            {
                _cursorBanner.OnSpotlightPreview(_tglSpotlight.Checked);
            }
        }

        private void OnCrosshairToggled(object sender, EventArgs e)
        {
            if (!_loading)
            {
                _cursorBanner.OnCrosshairPreview(_tglCrosshair.Checked);
            }
        }

        private void UpdateRingColorBadge(string preset)
        {
            string norm = AppSettings.NormalizeRingColorPreset(preset);
            if (norm == "White") _lblRingColorBadge.Text = Localizer.T("ring.white");
            else if (norm == "Emerald") _lblRingColorBadge.Text = Localizer.T("ring.emerald");
            else if (norm == "Amber") _lblRingColorBadge.Text = Localizer.T("ring.amber");
            else if (norm == "System") _lblRingColorBadge.Text = Localizer.T("ring.system");
            else _lblRingColorBadge.Text = Localizer.T("ring.sapphire");
        }

        private void OnRingColorChanged(object sender, EventArgs e)
        {
            UpdateRingColorBadge(_ringColorPicker.SelectedKey);
            OnControlChanged(sender, e);
            if (!_loading)
            {
                _cursorBanner.OnRingColorPreview(ThemePalette.ResolveRingColor(_ringColorPicker.SelectedKey, _theme));
            }
        }

        private void BuildProfileMenu()
        {
            _profileMenu = new ContextMenuStrip();
            _profileMenuRenderer = new ThemedMenuRenderer(_theme);
            _profileMenu.Renderer = _profileMenuRenderer;
            _profileMenu.ShowImageMargin = false;
            _profileMenu.ShowCheckMargin = false;
            _profileMenu.Padding = new Padding(0, 5, 0, 5);
            _profileMenu.MinimumSize = new Size(216, 0);
            _profileMenu.Font = new Font("Segoe UI", 9.0F, FontStyle.Regular);

            Padding itemPad = new Padding(16, 6, 14, 6);

            ToolStripMenuItem miPresets = new ToolStripMenuItem(Localizer.T("profile.presets"));
            miPresets.Tag = TrayMenuIconKind.Preset;
            miPresets.Padding = itemPad;

            ToolStripMenuItem miPresetMac = new ToolStripMenuItem(Localizer.T("preset.mac"));
            miPresetMac.Padding = itemPad;
            miPresetMac.Click += delegate { ApplyStylePresetFromMenu("Mac"); };

            ToolStripMenuItem miPresetUltra = new ToolStripMenuItem(Localizer.T("preset.ultra"));
            miPresetUltra.Padding = itemPad;
            miPresetUltra.Click += delegate { ApplyStylePresetFromMenu("Ultra"); };

            ToolStripMenuItem miPresetPresentation = new ToolStripMenuItem(Localizer.T("preset.presentation"));
            miPresetPresentation.Padding = itemPad;
            miPresetPresentation.Click += delegate { ApplyStylePresetFromMenu("Presentation"); };

            miPresets.DropDownItems.Add(miPresetMac);
            miPresets.DropDownItems.Add(miPresetUltra);
            miPresets.DropDownItems.Add(miPresetPresentation);

            ToolStripDropDownMenu presetsDropDown = miPresets.DropDown as ToolStripDropDownMenu;
            if (presetsDropDown != null)
            {
                presetsDropDown.ShowImageMargin = false;
                presetsDropDown.ShowCheckMargin = false;
                presetsDropDown.Padding = new Padding(0, 5, 0, 5);
                presetsDropDown.MinimumSize = new Size(224, 0);
                presetsDropDown.Font = _profileMenu.Font;
                presetsDropDown.Opening += delegate
                {
                    if (_profileMenuRenderer != null)
                    {
                        _profileMenuRenderer.NativeRoundedCorners = ThemePalette.ApplyMenuChrome(presetsDropDown.Handle, _theme.IsDark, _theme.MenuBorder);
                    }
                };
            }

            ToolStripSeparator sepPresets = new ToolStripSeparator();
            sepPresets.Margin = new Padding(0, 4, 0, 4);

            ToolStripMenuItem miExport = new ToolStripMenuItem(Localizer.T("profile.export"));
            miExport.Tag = TrayMenuIconKind.Export;
            miExport.Padding = itemPad;
            miExport.Click += OnExportSettingsClick;

            ToolStripMenuItem miImport = new ToolStripMenuItem(Localizer.T("profile.import"));
            miImport.Tag = TrayMenuIconKind.Import;
            miImport.Padding = itemPad;
            miImport.Click += OnImportSettingsClick;

            ToolStripSeparator sep = new ToolStripSeparator();
            sep.Margin = new Padding(0, 4, 0, 4);

            ToolStripMenuItem miReset = new ToolStripMenuItem(Localizer.T("profile.reset"));
            miReset.Tag = TrayMenuIconKind.Reset;
            miReset.Padding = itemPad;
            miReset.Click += OnResetSettingsClick;

            ToolStripSeparator sepExit = new ToolStripSeparator();
            sepExit.Margin = new Padding(0, 4, 0, 4);

            ToolStripMenuItem miExit = new ToolStripMenuItem(Localizer.T("profile.exit"));
            miExit.Tag = TrayMenuIconKind.Exit;
            miExit.Padding = itemPad;
            miExit.Click += delegate
            {
                Action handler = ExitRequested;
                if (handler != null)
                {
                    handler();
                }
            };

            _profileMenu.Items.Add(miPresets);
            _profileMenu.Items.Add(sepPresets);
            _profileMenu.Items.Add(miExport);
            _profileMenu.Items.Add(miImport);
            _profileMenu.Items.Add(sep);
            _profileMenu.Items.Add(miReset);
            _profileMenu.Items.Add(sepExit);
            _profileMenu.Items.Add(miExit);

            _profileMenu.Opening += delegate
            {
                string match = _settings.GetMatchingStylePreset();
                miPresetMac.Checked = string.Equals(match, "Mac", StringComparison.OrdinalIgnoreCase);
                miPresetUltra.Checked = string.Equals(match, "Ultra", StringComparison.OrdinalIgnoreCase);
                miPresetPresentation.Checked = string.Equals(match, "Presentation", StringComparison.OrdinalIgnoreCase);
                _profileMenuRenderer.NativeRoundedCorners = ThemePalette.ApplyMenuChrome(_profileMenu.Handle, _theme.IsDark, _theme.MenuBorder);
            };
        }

        private void ApplyStylePresetFromMenu(string presetKey)
        {
            Action<string> handler = StylePresetRequested;
            if (handler != null)
            {
                handler(presetKey);
            }
            if (_cursorBanner != null && !_cursorBanner.IsDisposed)
            {
                _cursorBanner.PlayFullDemo();
            }
        }

        private void PositionFooterLinks()
        {
            if (_btnUpdates == null || _btnProfile == null)
            {
                return;
            }
            _btnUpdates.FitToText();
            _btnProfile.FitToText();
            _btnProfile.Location = new Point(_btnUpdates.Right + 6, _btnUpdates.Top);
        }

        private void OnProfileMenuClick(object sender, EventArgs e)
        {
            if (_profileMenu == null || _btnProfile == null)
            {
                return;
            }

            _profileMenu.Show(_btnProfile, new Point(0, -4), ToolStripDropDownDirection.AboveRight);
        }

        private void OnExportSettingsClick(object sender, EventArgs e)
        {
            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Title = Localizer.T("profile.export_title");
                sfd.Filter = Localizer.T("profile.file_filter");
                sfd.FileName = "ShakeCursor-settings.json";
                sfd.OverwritePrompt = true;
                if (sfd.ShowDialog(this) == DialogResult.OK)
                {
                    try
                    {
                        AppSettings.Export(_settings, sfd.FileName);
                        MessageBox.Show(this, Localizer.T("profile.export_ok"), "ShakeCursor", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(this, ex.Message, "ShakeCursor", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void OnImportSettingsClick(object sender, EventArgs e)
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Title = Localizer.T("profile.import_title");
                ofd.Filter = Localizer.T("profile.file_filter");
                ofd.CheckFileExists = true;
                if (ofd.ShowDialog(this) == DialogResult.OK)
                {
                    AppSettings imported;
                    string err;
                    if (!AppSettings.TryImport(ofd.FileName, out imported, out err))
                    {
                        MessageBox.Show(this, Localizer.F("profile.import_err", err), "ShakeCursor", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    Action<AppSettings> handler = ImportRequested;
                    if (handler != null)
                    {
                        handler(imported);
                    }
                    IWin32Window owner = (!IsDisposed && !Disposing) ? (IWin32Window)this : null;
                    MessageBox.Show(owner, Localizer.T("profile.import_ok"), "ShakeCursor", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
        }

        private void OnResetSettingsClick(object sender, EventArgs e)
        {
            DialogResult dr = MessageBox.Show(
                this,
                Localizer.T("profile.reset_confirm"),
                "ShakeCursor",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);
            if (dr == DialogResult.Yes)
            {
                Action handler = ResetRequested;
                if (handler != null)
                {
                    handler();
                }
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
            _settings.AllowFullscreenBrowsers = _tglAllowFullscreenBrowsers.Checked;
            _settings.AutoDetectGames = _tglAutoDetectGames.Checked;
            _settings.DoubleCtrlLocate = _tglDoubleCtrl.Checked;
            _settings.MonitorTeleportHotkey = _tglTeleport.Checked;
            _settings.QuickHotkeys = _tglQuickHotkeys.Checked;
            _settings.ShowLocateRing = _tglLocateRing.Checked;
            _settings.SpotlightOnLocate = _tglSpotlight.Checked;
            _settings.CrosshairOnLocate = _tglCrosshair.Checked;
            _settings.ClickHighlight = _tglClickHighlight.Checked;
            _settings.ShowTrayIcon = _tglShowTrayIcon.Checked;
            _settings.LocateOnWake = _tglLocateOnWake.Checked;
            _settings.HoldDurationMs = _sliderHoldDuration.Value * 50;
            _settings.RingColorPreset = AppSettings.NormalizeRingColorPreset(_ringColorPicker.SelectedKey);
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
            _btnUpdates.Text = Localizer.T("update.checking");
            _btnUpdates.IsMuted = true;
            PositionFooterLinks();

            string currentVersion = AppVersion.Full;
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
                        _btnUpdates.Text = Localizer.T("footer.updates");
                        _btnUpdates.IsMuted = false;
                        PositionFooterLinks();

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
                            MessageBox.Show(this, Localizer.F("update.latest", AppVersion.Display), "ShakeCursor", MessageBoxButtons.OK, MessageBoxIcon.Information);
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
