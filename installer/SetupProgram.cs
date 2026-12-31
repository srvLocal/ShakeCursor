using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace ShakeCursor.Setup
{
    internal static class InstallEngine
    {
        public const string AppVersion = "1.5.0";
        public const string PayloadResourceName = "ShakeCursor.Payload.exe";
        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string UninstallKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\ShakeCursor";

        public static string GetDefaultInstallDir()
        {
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            return Path.Combine(localAppData, "ShakeCursor");
        }

        public static string GetStartMenuShortcutPath()
        {
            string programs = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
            return Path.Combine(programs, "ShakeCursor.lnk");
        }

        public static bool IsAlreadyInstalled(string installDir)
        {
            if (string.IsNullOrEmpty(installDir))
            {
                return false;
            }
            return File.Exists(Path.Combine(installDir, "ShakeCursor.exe"));
        }

        public static bool IsAutoStartRegistered()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, false))
                {
                    if (key == null) return false;
                    object val = key.GetValue("ShakeCursor");
                    return val != null && !string.IsNullOrWhiteSpace(val.ToString());
                }
            }
            catch
            {
                return false;
            }
        }

        public static void StopRunningInstances()
        {
            Process[] procs = Process.GetProcessesByName("ShakeCursor");
            for (int i = 0; i < procs.Length; i++)
            {
                Process p = procs[i];
                try
                {
                    p.Kill();
                    p.WaitForExit(3000);
                }
                catch
                {
                    // Ignore already exited or inaccessible processes
                }
                finally
                {
                    p.Dispose();
                }
            }

            Thread.Sleep(250);
        }

        public static void PerformInstall(
            string installDir,
            bool registerSystem,
            bool createShortcut,
            bool enableAutoStart,
            bool launchAfter)
        {
            if (string.IsNullOrWhiteSpace(installDir))
            {
                installDir = GetDefaultInstallDir();
            }

            if (registerSystem)
            {
                StopRunningInstances();
            }

            if (!Directory.Exists(installDir))
            {
                Directory.CreateDirectory(installDir);
            }

            string targetExe = Path.Combine(installDir, "ShakeCursor.exe");
            string tempExe = targetExe + ".tmp";

            Assembly asm = Assembly.GetExecutingAssembly();
            using (Stream payload = asm.GetManifestResourceStream(PayloadResourceName))
            {
                if (payload == null)
                {
                    throw new InvalidOperationException("Embedded payload resource not found: " + PayloadResourceName);
                }

                using (FileStream fs = File.Create(tempExe))
                {
                    payload.CopyTo(fs);
                }
            }

            ReplaceFileSafe(tempExe, targetExe);

            if (registerSystem)
            {
                string currentExe = asm.Location;
                string uninstallExe = Path.Combine(installDir, "Uninstall.exe");
                if (!string.IsNullOrEmpty(currentExe) &&
                    !string.Equals(Path.GetFullPath(currentExe), Path.GetFullPath(uninstallExe), StringComparison.OrdinalIgnoreCase))
                {
                    try
                    {
                        File.Copy(currentExe, uninstallExe, true);
                    }
                    catch
                    {
                        // Non-fatal if locked
                    }
                }

                if (createShortcut)
                {
                    CreateStartMenuShortcut(targetExe, installDir);
                }

                ApplyAutoStartRegistry(enableAutoStart, targetExe);
                RegisterUninstallEntry(installDir, targetExe, uninstallExe);
            }

            if (launchAfter)
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = targetExe;
                psi.WorkingDirectory = installDir;
                psi.UseShellExecute = true;
                Process.Start(psi);
            }
        }

        public static void PerformUninstall(string installDir, bool removeSettings, bool registerSystem)
        {
            if (string.IsNullOrWhiteSpace(installDir))
            {
                installDir = GetDefaultInstallDir();
            }

            if (registerSystem)
            {
                StopRunningInstances();

                string shortcut = GetStartMenuShortcutPath();
                try
                {
                    if (File.Exists(shortcut)) File.Delete(shortcut);
                }
                catch { }

                ApplyAutoStartRegistry(false, null);

                try
                {
                    Registry.CurrentUser.DeleteSubKeyTree(UninstallKeyPath, false);
                }
                catch { }
            }

            string targetExe = Path.Combine(installDir, "ShakeCursor.exe");
            try
            {
                if (File.Exists(targetExe)) File.Delete(targetExe);
            }
            catch { }

            if (removeSettings)
            {
                string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                string settingsDir = Path.Combine(appData, "ShakeCursor");
                try
                {
                    if (Directory.Exists(settingsDir)) Directory.Delete(settingsDir, true);
                }
                catch { }
            }

            // If running from inside installDir, schedule delayed cleanup of Uninstall.exe and folder
            string selfPath = Assembly.GetExecutingAssembly().Location;
            bool selfInside = !string.IsNullOrEmpty(selfPath) &&
                              selfPath.StartsWith(Path.GetFullPath(installDir), StringComparison.OrdinalIgnoreCase);

            if (selfInside)
            {
                try
                {
                    string cmdArgs = "/C ping 127.0.0.1 -n 3 > nul & rmdir /S /Q \"" + installDir + "\"";
                    ProcessStartInfo psi = new ProcessStartInfo("cmd.exe", cmdArgs);
                    psi.CreateNoWindow = true;
                    psi.UseShellExecute = false;
                    Process.Start(psi);
                }
                catch { }
            }
            else if (Directory.Exists(installDir))
            {
                try
                {
                    Directory.Delete(installDir, true);
                }
                catch { }
            }
        }

        private static void ReplaceFileSafe(string tempPath, string targetPath)
        {
            try
            {
                if (File.Exists(targetPath))
                {
                    File.Replace(tempPath, targetPath, null);
                }
                else
                {
                    File.Move(tempPath, targetPath);
                }
            }
            catch
            {
                File.Copy(tempPath, targetPath, true);
                if (File.Exists(tempPath))
                {
                    File.Delete(tempPath);
                }
            }
        }

        private static void CreateStartMenuShortcut(string targetExe, string workingDir)
        {
            try
            {
                string shortcutPath = GetStartMenuShortcutPath();
                Type shellType = Type.GetTypeFromProgID("WScript.Shell");
                if (shellType == null)
                {
                    return;
                }

                object shell = Activator.CreateInstance(shellType);
                object shortcut = shellType.InvokeMember(
                    "CreateShortcut",
                    BindingFlags.InvokeMethod,
                    null,
                    shell,
                    new object[] { shortcutPath });

                Type scType = shortcut.GetType();
                scType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut, new object[] { targetExe });
                scType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, shortcut, new object[] { workingDir });
                scType.InvokeMember("Description", BindingFlags.SetProperty, null, shortcut, new object[] { "ShakeCursor — shake mouse pointer to locate" });
                scType.InvokeMember("IconLocation", BindingFlags.SetProperty, null, shortcut, new object[] { targetExe + ",0" });
                scType.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);
            }
            catch
            {
                // Non-fatal shortcut error
            }
        }

        private static void ApplyAutoStartRegistry(bool enable, string targetExe)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, true))
                {
                    if (key == null) return;
                    if (enable && !string.IsNullOrEmpty(targetExe))
                    {
                        key.SetValue("ShakeCursor", "\"" + targetExe + "\"", RegistryValueKind.String);
                    }
                    else
                    {
                        if (key.GetValue("ShakeCursor") != null)
                        {
                            key.DeleteValue("ShakeCursor", false);
                        }
                    }
                }
            }
            catch { }
        }

        private static void RegisterUninstallEntry(string installDir, string targetExe, string uninstallExe)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(UninstallKeyPath))
                {
                    if (key == null) return;
                    long sizeKb = 150;
                    try
                    {
                        if (File.Exists(targetExe))
                        {
                            sizeKb = Math.Max(1, new FileInfo(targetExe).Length / 1024);
                        }
                    }
                    catch { }

                    key.SetValue("DisplayName", "ShakeCursor", RegistryValueKind.String);
                    key.SetValue("DisplayVersion", AppVersion, RegistryValueKind.String);
                    key.SetValue("Publisher", "SystemFix", RegistryValueKind.String);
                    key.SetValue("DisplayIcon", targetExe + ",0", RegistryValueKind.String);
                    key.SetValue("InstallLocation", installDir, RegistryValueKind.String);
                    key.SetValue("UninstallString", "\"" + uninstallExe + "\" --uninstall", RegistryValueKind.String);
                    key.SetValue("URLInfoAbout", "https://github.com/SystemFix/ShakeCursor", RegistryValueKind.String);
                    key.SetValue("EstimatedSize", (int)sizeKb, RegistryValueKind.DWord);
                    key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                    key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                }
            }
            catch { }
        }
    }

    internal sealed class SetupForm : Form
    {
        private readonly ThemePalette _theme;
        private readonly string _installDir;
        private readonly bool _isUpdate;
        private readonly bool _registerSystem;
        private readonly bool _defaultLaunch;

        private ToggleSwitch _tglShortcut;
        private ToggleSwitch _tglAutoStart;
        private ToggleSwitch _tglLaunch;
        private ModernButton _btnPrimary;
        private ModernButton _btnCancel;
        private Label _lblStatus;
        private bool _finished;

        public SetupForm(ThemePalette theme, string installDir, bool registerSystem, bool defaultLaunch)
        {
            _theme = theme;
            _installDir = installDir;
            _isUpdate = InstallEngine.IsAlreadyInstalled(installDir);
            _registerSystem = registerSystem;
            _defaultLaunch = defaultLaunch;

            using (Icon icon = CursorRenderer.CreateTrayIcon(false))
            {
                Icon = (Icon)icon.Clone();
            }

            InitializeLayout();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ThemePalette.ApplyWindowChrome(Handle, _theme.IsDark);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath glowPath = new GraphicsPath())
            {
                glowPath.AddEllipse(-60, -70, 240, 165);
                using (PathGradientBrush pgb = new PathGradientBrush(glowPath))
                {
                    pgb.CenterColor = Color.FromArgb(_theme.IsDark ? 28 : 22, _theme.Accent);
                    pgb.SurroundColors = new Color[] { Color.FromArgb(0, _theme.WindowBg) };
                    g.FillPath(pgb, glowPath);
                }
            }
        }

        private void InitializeLayout()
        {
            Text = Localizer.T(_isUpdate ? "setup.title_update" : "setup.title_install");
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
            ClientSize = new Size(476, 344);

            int pad = 20;
            int cardW = ClientSize.Width - pad * 2;
            int y = 18;

            // Header
            Panel badge = new Panel();
            badge.Location = new Point(pad, y + 1);
            badge.Size = new Size(42, 42);
            badge.BackColor = Color.Transparent;
            badge.Paint += delegate(object s, PaintEventArgs pe)
            {
                PremiumBadgeRenderer.DrawAppBadge(pe.Graphics, new Rectangle(0, 0, badge.Width, badge.Height), _theme);
            };
            Controls.Add(badge);

            Label lblTitle = new Label();
            lblTitle.Text = Text + " v" + InstallEngine.AppVersion;
            lblTitle.Font = new Font("Segoe UI", 13.4F, FontStyle.Bold);
            lblTitle.ForeColor = _theme.TextPrimary;
            lblTitle.BackColor = Color.Transparent;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(pad + 54, y - 1);
            Controls.Add(lblTitle);

            Label lblSub = new Label();
            lblSub.Text = Localizer.T("setup.subtitle");
            lblSub.Font = new Font("Segoe UI", 8.5F, FontStyle.Regular);
            lblSub.ForeColor = _theme.TextSecondary;
            lblSub.BackColor = Color.Transparent;
            lblSub.AutoSize = true;
            lblSub.Location = new Point(pad + 55, y + 26);
            Controls.Add(lblSub);

            y += 60;

            // Card with rounded path box + interactive icon option rows
            RoundedCardPanel card = new RoundedCardPanel(_theme);
            card.Location = new Point(pad, y);
            card.Size = new Size(cardW, 198);

            Label lblPathCap = new Label();
            lblPathCap.Text = Localizer.T("setup.path_label").ToUpperInvariant();
            lblPathCap.Font = new Font("Segoe UI", 7.4F, FontStyle.Bold);
            lblPathCap.ForeColor = _theme.TextMuted;
            lblPathCap.BackColor = _theme.CardBg;
            lblPathCap.AutoSize = true;
            lblPathCap.Location = new Point(16, 12);
            card.Controls.Add(lblPathCap);

            Panel pathBox = new Panel();
            pathBox.Location = new Point(16, 30);
            pathBox.Size = new Size(cardW - 32, 30);
            pathBox.BackColor = _theme.CardBg;
            pathBox.Paint += delegate(object s, PaintEventArgs pe)
            {
                Graphics pg = pe.Graphics;
                pg.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath bp = ThemePalette.CreateRoundedRectPath(0.5f, 0.5f, pathBox.Width - 1.5f, pathBox.Height - 1.5f, 6.0f))
                {
                    using (SolidBrush bf = new SolidBrush(_theme.PreviewBg))
                    {
                        pg.FillPath(bf, bp);
                    }
                    using (Pen bpen = new Pen(_theme.CardBorder, 1.0f))
                    {
                        pg.DrawPath(bpen, bp);
                    }
                }
                using (Font pathFont = new Font("Segoe UI", 8.4F, FontStyle.Regular))
                {
                    TextRenderer.DrawText(
                        pg,
                        _installDir,
                        pathFont,
                        new Rectangle(10, 0, pathBox.Width - 20, pathBox.Height),
                        _theme.TextPrimary,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.PathEllipsis);
                }
            };
            card.Controls.Add(pathBox);

            int rowY = 72;
            _tglShortcut = AddOptionRow(card, SettingIconKind.Shortcut, Localizer.T("setup.opt_shortcut"), rowY, true, true);
            rowY += 38;
            bool autoStartNow = InstallEngine.IsAutoStartRegistered();
            _tglAutoStart = AddOptionRow(card, SettingIconKind.Autostart, Localizer.T("setup.opt_autostart"), rowY, autoStartNow, true);
            rowY += 38;
            _tglLaunch = AddOptionRow(card, SettingIconKind.Launch, Localizer.T("setup.opt_launch"), rowY, _defaultLaunch, false);

            Controls.Add(card);
            y += card.Height + 16;

            _btnCancel = new ModernButton(_theme);
            _btnCancel.Text = Localizer.T("setup.btn_cancel");
            _btnCancel.Location = new Point(ClientSize.Width - pad - 92, y);
            _btnCancel.Size = new Size(92, 32);
            _btnCancel.Click += delegate { Close(); };

            _btnPrimary = new ModernButton(_theme);
            _btnPrimary.Text = Localizer.T(_isUpdate ? "setup.btn_update" : "setup.btn_install");
            _btnPrimary.IsPrimary = true;
            _btnPrimary.Location = new Point(_btnCancel.Left - 126, y);
            _btnPrimary.Size = new Size(118, 32);
            _btnPrimary.Click += OnPrimaryClick;

            _lblStatus = new Label();
            _lblStatus.Text = string.Empty;
            _lblStatus.ForeColor = _theme.Success;
            _lblStatus.BackColor = _theme.WindowBg;
            _lblStatus.Font = new Font("Segoe UI", 8.8F, FontStyle.Bold);
            _lblStatus.Location = new Point(pad + 2, y + 6);
            _lblStatus.Size = new Size(Math.Max(80, _btnPrimary.Left - (pad + 2) - 10), 22);
            _lblStatus.Visible = false;

            Controls.Add(_lblStatus);
            Controls.Add(_btnPrimary);
            Controls.Add(_btnCancel);

            ClientSize = new Size(476, y + 32 + pad);
        }

        private ToggleSwitch AddOptionRow(Control card, SettingIconKind icon, string label, int y, bool initialValue, bool divider)
        {
            SettingRowControl row = new SettingRowControl(_theme, icon, label, null, divider, card.Width - 2);
            row.Location = new Point(1, y);
            row.Toggle.SetCheckedSilently(initialValue);
            card.Controls.Add(row);
            return row.Toggle;
        }

        private void OnPrimaryClick(object sender, EventArgs e)
        {
            if (_finished)
            {
                Close();
                return;
            }

            _btnPrimary.Enabled = false;
            try
            {
                InstallEngine.PerformInstall(
                    _installDir,
                    _registerSystem,
                    _tglShortcut.Checked,
                    _tglAutoStart.Checked,
                    _tglLaunch.Checked);

                _finished = true;
                _btnPrimary.Text = Localizer.T("footer.close");
                _btnPrimary.Enabled = true;
                _btnCancel.Visible = false;
                _btnPrimary.Location = _btnCancel.Location;

                _lblStatus.Text = Localizer.T(_isUpdate ? "setup.done_update" : "setup.done_install");
                _lblStatus.Width = Math.Max(80, _btnPrimary.Left - _lblStatus.Left - 10);
                _lblStatus.Visible = true;

                if (_tglLaunch.Checked)
                {
                    Close();
                }
            }
            catch (Exception ex)
            {
                _btnPrimary.Enabled = true;
                MessageBox.Show(this, ex.Message, Localizer.T("setup.error_title"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    internal sealed class UninstallForm : Form
    {
        private readonly ThemePalette _theme;
        private readonly string _installDir;
        private readonly bool _registerSystem;
        private ToggleSwitch _tglRemoveSettings;

        public UninstallForm(ThemePalette theme, string installDir, bool registerSystem)
        {
            _theme = theme;
            _installDir = installDir;
            _registerSystem = registerSystem;

            using (Icon icon = CursorRenderer.CreateTrayIcon(true))
            {
                Icon = (Icon)icon.Clone();
            }

            InitializeLayout();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ThemePalette.ApplyWindowChrome(Handle, _theme.IsDark);
        }

        private void InitializeLayout()
        {
            Text = Localizer.T("uninstall.title");
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96F, 96F);
            Font = new Font("Segoe UI", 9.0F, FontStyle.Regular);
            BackColor = _theme.WindowBg;
            ForeColor = _theme.TextPrimary;

            int pad = 18;
            int cardW = 440 - pad * 2;
            int y = 18;

            RoundedCardPanel card = new RoundedCardPanel(_theme);
            card.Location = new Point(pad, y);
            card.Size = new Size(cardW, 96);

            Label lblConfirm = new Label();
            lblConfirm.Text = Localizer.T("uninstall.confirm");
            lblConfirm.Font = new Font("Segoe UI", 10.0F, FontStyle.Bold);
            lblConfirm.ForeColor = _theme.TextPrimary;
            lblConfirm.BackColor = _theme.CardBg;
            lblConfirm.AutoSize = true;
            lblConfirm.Location = new Point(16, 16);
            card.Controls.Add(lblConfirm);

            Label lblOpt = new Label();
            lblOpt.Text = Localizer.T("uninstall.remove_settings");
            lblOpt.ForeColor = _theme.TextSecondary;
            lblOpt.BackColor = _theme.CardBg;
            lblOpt.AutoSize = true;
            lblOpt.Location = new Point(16, 54);
            card.Controls.Add(lblOpt);

            _tglRemoveSettings = new ToggleSwitch(_theme);
            _tglRemoveSettings.SetCheckedSilently(false);
            _tglRemoveSettings.Location = new Point(card.Width - 60, 50);
            card.Controls.Add(_tglRemoveSettings);

            Controls.Add(card);
            y += card.Height + 14;

            ModernButton btnCancel = new ModernButton(_theme);
            btnCancel.Text = Localizer.T("setup.btn_cancel");
            btnCancel.Location = new Point(440 - pad - 92, y);
            btnCancel.Size = new Size(92, 32);
            btnCancel.Click += delegate { Close(); };

            ModernButton btnRemove = new ModernButton(_theme);
            btnRemove.Text = Localizer.T("uninstall.btn_remove");
            btnRemove.IsDanger = true;
            btnRemove.Location = new Point(btnCancel.Left - 112, y);
            btnRemove.Size = new Size(104, 32);
            btnRemove.Click += delegate
            {
                try
                {
                    InstallEngine.PerformUninstall(_installDir, _tglRemoveSettings.Checked, _registerSystem);
                    MessageBox.Show(this, Localizer.T("uninstall.done"), "ShakeCursor", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    Close();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, ex.Message, "ShakeCursor", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            };

            Controls.Add(btnRemove);
            Controls.Add(btnCancel);

            ClientSize = new Size(440, y + 32 + pad);
        }
    }

    internal static class SetupProgram
    {
        [STAThread]
        private static int Main(string[] args)
        {
            bool silent = false;
            bool noStart = false;
            bool noRegister = false;
            bool uninstall = false;
            string customDir = null;

            for (int i = 0; i < args.Length; i++)
            {
                string arg = args[i];
                if (string.Equals(arg, "--silent", StringComparison.OrdinalIgnoreCase))
                {
                    silent = true;
                }
                else if (string.Equals(arg, "--no-start", StringComparison.OrdinalIgnoreCase))
                {
                    noStart = true;
                }
                else if (string.Equals(arg, "--no-register", StringComparison.OrdinalIgnoreCase))
                {
                    noRegister = true;
                }
                else if (string.Equals(arg, "--uninstall", StringComparison.OrdinalIgnoreCase))
                {
                    uninstall = true;
                }
                else if (string.Equals(arg, "--dir", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                {
                    customDir = args[++i];
                }
            }

            string installDir = string.IsNullOrWhiteSpace(customDir)
                ? InstallEngine.GetDefaultInstallDir()
                : Path.GetFullPath(customDir);
            bool registerSystem = !noRegister;

            if (silent)
            {
                try
                {
                    if (uninstall)
                    {
                        InstallEngine.PerformUninstall(installDir, false, registerSystem);
                    }
                    else
                    {
                        InstallEngine.PerformInstall(installDir, registerSystem, registerSystem, false, !noStart);
                    }
                    return 0;
                }
                catch
                {
                    return 1;
                }
            }

            Localizer.SetLanguage("Auto");
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            ThemePalette theme = ThemePalette.CreateCurrent();
            if (uninstall)
            {
                Application.Run(new UninstallForm(theme, installDir, registerSystem));
            }
            else
            {
                Application.Run(new SetupForm(theme, installDir, registerSystem, !noStart));
            }

            return 0;
        }
    }
}
