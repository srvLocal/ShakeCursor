using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace ShakeCursor
{
    public sealed class SettingsForm : Form
    {
        private readonly AppSettings _settings;
        private readonly uint _ownProcessId;
        private bool _loading;

        private CheckBox _chkAutoStart;
        private CheckBox _chkPauseFullscreen;
        private TrackBar _tbSensitivity;
        private Label _lblSensitivityValue;
        private TrackBar _tbMaxScale;
        private Label _lblMaxScaleValue;
        private RadioButton _rbWindows;
        private RadioButton _rbMacOs;
        private ListBox _lstExclusions;
        private Button _btnAddRunning;
        private Button _btnAddManual;
        private Button _btnRemove;
        private Button _btnPreview;
        private Button _btnClose;

        public event Action<AppSettings> SettingsChanged;
        public event Action PreviewRequested;

        public SettingsForm(AppSettings settings, Icon appIcon, uint ownProcessId)
        {
            _settings = settings;
            _ownProcessId = ownProcessId;

            if (appIcon != null)
            {
                Icon = appIcon;
            }

            InitializeLayout();
            LoadFromSettings();
        }

        private void InitializeLayout()
        {
            Text = "Настройки ShakeCursor";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96F, 96F);
            Font = new Font("Segoe UI", 9.5F, FontStyle.Regular, GraphicsUnit.Point);
            BackColor = SystemColors.Window;
            ClientSize = new Size(490, 505);

            int pad = 16;
            int contentW = ClientSize.Width - pad * 2;
            int y = 14;

            // Group 1: Основные
            GroupBox grpGeneral = new GroupBox();
            grpGeneral.Text = "Основные";
            grpGeneral.Location = new Point(pad, y);
            grpGeneral.Size = new Size(contentW, 82);

            _chkAutoStart = new CheckBox();
            _chkAutoStart.Text = "Запускать вместе с Windows";
            _chkAutoStart.AutoSize = true;
            _chkAutoStart.Location = new Point(14, 24);
            _chkAutoStart.CheckedChanged += OnControlChanged;

            _chkPauseFullscreen = new CheckBox();
            _chkPauseFullscreen.Text = "Автопауза в полноэкранных приложениях и играх";
            _chkPauseFullscreen.AutoSize = true;
            _chkPauseFullscreen.Location = new Point(14, 50);
            _chkPauseFullscreen.CheckedChanged += OnControlChanged;

            grpGeneral.Controls.Add(_chkAutoStart);
            grpGeneral.Controls.Add(_chkPauseFullscreen);
            Controls.Add(grpGeneral);
            y += grpGeneral.Height + 12;

            // Group 2: Внешний вид и поведение
            GroupBox grpBehavior = new GroupBox();
            grpBehavior.Text = "Внешний вид и поведение";
            grpBehavior.Location = new Point(pad, y);
            grpBehavior.Size = new Size(contentW, 148);

            Label lblSens = new Label();
            lblSens.Text = "Чувствительность:";
            lblSens.AutoSize = true;
            lblSens.Location = new Point(14, 28);

            _tbSensitivity = new TrackBar();
            _tbSensitivity.Minimum = 1;
            _tbSensitivity.Maximum = 10;
            _tbSensitivity.TickFrequency = 1;
            _tbSensitivity.TickStyle = TickStyle.BottomRight;
            _tbSensitivity.Location = new Point(150, 22);
            _tbSensitivity.Size = new Size(190, 34);
            _tbSensitivity.ValueChanged += OnSensitivityChanged;

            _lblSensitivityValue = new Label();
            _lblSensitivityValue.AutoSize = false;
            _lblSensitivityValue.Location = new Point(345, 28);
            _lblSensitivityValue.Size = new Size(105, 22);
            _lblSensitivityValue.TextAlign = ContentAlignment.MiddleLeft;

            Label lblScale = new Label();
            lblScale.Text = "Макс. размер:";
            lblScale.AutoSize = true;
            lblScale.Location = new Point(14, 70);

            // TrackBar 4..14 maps to 2.0x..7.0x in 0.5x steps
            _tbMaxScale = new TrackBar();
            _tbMaxScale.Minimum = 4;
            _tbMaxScale.Maximum = 14;
            _tbMaxScale.TickFrequency = 2;
            _tbMaxScale.TickStyle = TickStyle.BottomRight;
            _tbMaxScale.Location = new Point(150, 64);
            _tbMaxScale.Size = new Size(190, 34);
            _tbMaxScale.ValueChanged += OnMaxScaleChanged;

            _lblMaxScaleValue = new Label();
            _lblMaxScaleValue.AutoSize = false;
            _lblMaxScaleValue.Location = new Point(345, 70);
            _lblMaxScaleValue.Size = new Size(100, 22);
            _lblMaxScaleValue.TextAlign = ContentAlignment.MiddleLeft;

            Label lblStyle = new Label();
            lblStyle.Text = "Стиль курсора:";
            lblStyle.AutoSize = true;
            lblStyle.Location = new Point(14, 112);

            _rbWindows = new RadioButton();
            _rbWindows.Text = "Windows (белый)";
            _rbWindows.AutoSize = true;
            _rbWindows.Location = new Point(156, 110);
            _rbWindows.CheckedChanged += OnControlChanged;

            _rbMacOs = new RadioButton();
            _rbMacOs.Text = "macOS (чёрный)";
            _rbMacOs.AutoSize = true;
            _rbMacOs.Location = new Point(304, 110);
            _rbMacOs.CheckedChanged += OnControlChanged;

            grpBehavior.Controls.Add(lblSens);
            grpBehavior.Controls.Add(_tbSensitivity);
            grpBehavior.Controls.Add(_lblSensitivityValue);
            grpBehavior.Controls.Add(lblScale);
            grpBehavior.Controls.Add(_tbMaxScale);
            grpBehavior.Controls.Add(_lblMaxScaleValue);
            grpBehavior.Controls.Add(lblStyle);
            grpBehavior.Controls.Add(_rbWindows);
            grpBehavior.Controls.Add(_rbMacOs);
            Controls.Add(grpBehavior);
            y += grpBehavior.Height + 12;

            // Group 3: Исключения
            GroupBox grpExcl = new GroupBox();
            grpExcl.Text = "Исключения (процессы, где утилита на паузе)";
            grpExcl.Location = new Point(pad, y);
            grpExcl.Size = new Size(contentW, 180);

            _lstExclusions = new ListBox();
            _lstExclusions.Location = new Point(14, 24);
            _lstExclusions.Size = new Size(contentW - 28, 108);
            _lstExclusions.IntegralHeight = false;
            _lstExclusions.SelectedIndexChanged += OnExclusionSelectionChanged;

            int btnY = 140;
            _btnAddRunning = new Button();
            _btnAddRunning.Text = "+ Из запущенных...";
            _btnAddRunning.Location = new Point(14, btnY);
            _btnAddRunning.Size = new Size(156, 28);
            _btnAddRunning.Click += OnAddRunningClick;

            _btnAddManual = new Button();
            _btnAddManual.Text = "Добавить вручную...";
            _btnAddManual.Location = new Point(178, btnY);
            _btnAddManual.Size = new Size(156, 28);
            _btnAddManual.Click += OnAddManualClick;

            _btnRemove = new Button();
            _btnRemove.Text = "Удалить";
            _btnRemove.Location = new Point(342, btnY);
            _btnRemove.Size = new Size(contentW - 356, 28);
            _btnRemove.Enabled = false;
            _btnRemove.Click += OnRemoveExclusionClick;

            grpExcl.Controls.Add(_lstExclusions);
            grpExcl.Controls.Add(_btnAddRunning);
            grpExcl.Controls.Add(_btnAddManual);
            grpExcl.Controls.Add(_btnRemove);
            Controls.Add(grpExcl);
            y += grpExcl.Height + 14;

            // Footer
            Label lblAuthor = new Label();
            lblAuthor.Text = "ShakeCursor v1.0 · SystemFix";
            lblAuthor.ForeColor = SystemColors.GrayText;
            lblAuthor.AutoSize = true;
            lblAuthor.Location = new Point(pad + 2, y + 7);

            _btnPreview = new Button();
            _btnPreview.Text = "Проверить эффект";
            _btnPreview.Location = new Point(ClientSize.Width - pad - 246, y);
            _btnPreview.Size = new Size(146, 30);
            _btnPreview.Click += OnPreviewClick;

            _btnClose = new Button();
            _btnClose.Text = "Закрыть";
            _btnClose.Location = new Point(ClientSize.Width - pad - 92, y);
            _btnClose.Size = new Size(92, 30);
            _btnClose.Click += OnCloseClick;

            Controls.Add(lblAuthor);
            Controls.Add(_btnPreview);
            Controls.Add(_btnClose);

            AcceptButton = _btnClose;
            CancelButton = _btnClose;
        }

        private void LoadFromSettings()
        {
            _loading = true;
            try
            {
                _settings.Normalize();
                _chkAutoStart.Checked = _settings.AutoStart;
                _chkPauseFullscreen.Checked = _settings.PauseInFullscreen;

                _tbSensitivity.Value = _settings.Sensitivity;
                UpdateSensitivityLabel(_settings.Sensitivity);

                int scaleTick = (int)Math.Round(_settings.MaxScale * 2.0);
                if (scaleTick < _tbMaxScale.Minimum)
                {
                    scaleTick = _tbMaxScale.Minimum;
                }
                else if (scaleTick > _tbMaxScale.Maximum)
                {
                    scaleTick = _tbMaxScale.Maximum;
                }
                _tbMaxScale.Value = scaleTick;
                UpdateMaxScaleLabel(scaleTick / 2.0);

                if (string.Equals(_settings.CursorStyle, "MacOS", StringComparison.OrdinalIgnoreCase))
                {
                    _rbMacOs.Checked = true;
                }
                else
                {
                    _rbWindows.Checked = true;
                }

                RefreshExclusionsList();
            }
            finally
            {
                _loading = false;
            }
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
            _btnRemove.Enabled = _lstExclusions.SelectedIndex >= 0;
        }

        private void UpdateSensitivityLabel(int value)
        {
            string desc;
            if (value <= 3)
            {
                desc = "Низкая";
            }
            else if (value <= 7)
            {
                desc = "Средняя";
            }
            else
            {
                desc = "Высокая";
            }

            _lblSensitivityValue.Text = value.ToString() + " (" + desc + ")";
        }

        private void UpdateMaxScaleLabel(double scale)
        {
            _lblMaxScaleValue.Text = scale.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "x";
        }

        private void OnSensitivityChanged(object sender, EventArgs e)
        {
            UpdateSensitivityLabel(_tbSensitivity.Value);
            OnControlChanged(sender, e);
        }

        private void OnMaxScaleChanged(object sender, EventArgs e)
        {
            UpdateMaxScaleLabel(_tbMaxScale.Value / 2.0);
            OnControlChanged(sender, e);
        }

        private void OnControlChanged(object sender, EventArgs e)
        {
            if (_loading)
            {
                return;
            }

            _settings.AutoStart = _chkAutoStart.Checked;
            _settings.PauseInFullscreen = _chkPauseFullscreen.Checked;
            _settings.Sensitivity = _tbSensitivity.Value;
            _settings.MaxScale = _tbMaxScale.Value / 2.0;
            _settings.CursorStyle = _rbMacOs.Checked ? "MacOS" : "Windows";
            _settings.Normalize();

            NotifySettingsChanged();
        }

        private void OnExclusionSelectionChanged(object sender, EventArgs e)
        {
            _btnRemove.Enabled = _lstExclusions.SelectedIndex >= 0;
        }

        private void OnAddRunningClick(object sender, EventArgs e)
        {
            string selected = ShowRunningProcessesDialog();
            if (!string.IsNullOrEmpty(selected))
            {
                AddExclusion(selected);
            }
        }

        private void OnAddManualClick(object sender, EventArgs e)
        {
            string entered = ShowManualProcessDialog();
            if (!string.IsNullOrEmpty(entered))
            {
                AddExclusion(entered);
            }
        }

        private void OnRemoveExclusionClick(object sender, EventArgs e)
        {
            if (_lstExclusions.SelectedIndex < 0)
            {
                return;
            }

            string item = _lstExclusions.SelectedItem as string;
            if (!string.IsNullOrEmpty(item))
            {
                _settings.ExcludedProcesses.Remove(item);
                RefreshExclusionsList();
                NotifySettingsChanged();
            }
        }

        private void AddExclusion(string rawName)
        {
            string normalized = AppSettings.NormalizeProcessName(rawName);
            if (normalized.Length == 0)
            {
                return;
            }

            _settings.ExcludedProcesses.Add(normalized);
            _settings.Normalize();
            RefreshExclusionsList();
            NotifySettingsChanged();
        }

        private void OnPreviewClick(object sender, EventArgs e)
        {
            Action handler = PreviewRequested;
            if (handler != null)
            {
                handler();
            }
        }

        private void OnCloseClick(object sender, EventArgs e)
        {
            Hide();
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
                    if ((uint)p.Id == _ownProcessId)
                    {
                        continue;
                    }
                    if (p.MainWindowHandle == IntPtr.Zero)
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
                        if (title.Length > 50)
                        {
                            title = title.Substring(0, 47) + "...";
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

            using (Form dialog = new Form())
            {
                dialog.Text = "Выберите запущенное приложение";
                dialog.FormBorderStyle = FormBorderStyle.FixedDialog;
                dialog.MaximizeBox = false;
                dialog.MinimizeBox = false;
                dialog.StartPosition = FormStartPosition.CenterParent;
                dialog.Font = Font;
                dialog.ClientSize = new Size(440, 310);

                ListBox list = new ListBox();
                list.Location = new Point(14, 14);
                list.Size = new Size(412, 240);
                list.IntegralHeight = false;

                List<string> keys = new List<string>(entries.Keys);
                keys.Sort(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < keys.Count; i++)
                {
                    list.Items.Add(new ProcessItem(keys[i], entries[keys[i]]));
                }

                Label emptyHint = null;
                if (keys.Count == 0)
                {
                    emptyHint = new Label();
                    emptyHint.Text = "Нет подходящих открытых окон.";
                    emptyHint.ForeColor = SystemColors.GrayText;
                    emptyHint.AutoSize = true;
                    emptyHint.Location = new Point(24, 30);
                }

                Button btnOk = new Button();
                btnOk.Text = "Добавить";
                btnOk.DialogResult = DialogResult.OK;
                btnOk.Location = new Point(236, 266);
                btnOk.Size = new Size(92, 28);
                btnOk.Enabled = keys.Count > 0;

                Button btnCancel = new Button();
                btnCancel.Text = "Отмена";
                btnCancel.DialogResult = DialogResult.Cancel;
                btnCancel.Location = new Point(334, 266);
                btnCancel.Size = new Size(92, 28);

                list.SelectedIndexChanged += delegate
                {
                    btnOk.Enabled = list.SelectedItem != null;
                };
                list.DoubleClick += delegate
                {
                    if (list.SelectedItem != null)
                    {
                        dialog.DialogResult = DialogResult.OK;
                        dialog.Close();
                    }
                };

                dialog.Controls.Add(list);
                if (emptyHint != null)
                {
                    dialog.Controls.Add(emptyHint);
                    emptyHint.BringToFront();
                }
                dialog.Controls.Add(btnOk);
                dialog.Controls.Add(btnCancel);
                dialog.AcceptButton = btnOk;
                dialog.CancelButton = btnCancel;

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
            using (Form dialog = new Form())
            {
                dialog.Text = "Добавить исключение";
                dialog.FormBorderStyle = FormBorderStyle.FixedDialog;
                dialog.MaximizeBox = false;
                dialog.MinimizeBox = false;
                dialog.StartPosition = FormStartPosition.CenterParent;
                dialog.Font = Font;
                dialog.ClientSize = new Size(390, 128);

                Label lbl = new Label();
                lbl.Text = "Имя процесса (например, cs2.exe):";
                lbl.AutoSize = true;
                lbl.Location = new Point(14, 14);

                TextBox txt = new TextBox();
                txt.Location = new Point(14, 38);
                txt.Size = new Size(276, 25);

                Button btnBrowse = new Button();
                btnBrowse.Text = "Обзор...";
                btnBrowse.Location = new Point(296, 36);
                btnBrowse.Size = new Size(80, 27);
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

                Button btnOk = new Button();
                btnOk.Text = "Добавить";
                btnOk.DialogResult = DialogResult.OK;
                btnOk.Location = new Point(186, 82);
                btnOk.Size = new Size(92, 28);

                Button btnCancel = new Button();
                btnCancel.Text = "Отмена";
                btnCancel.DialogResult = DialogResult.Cancel;
                btnCancel.Location = new Point(284, 82);
                btnCancel.Size = new Size(92, 28);

                dialog.Controls.Add(lbl);
                dialog.Controls.Add(txt);
                dialog.Controls.Add(btnBrowse);
                dialog.Controls.Add(btnOk);
                dialog.Controls.Add(btnCancel);
                dialog.AcceptButton = btnOk;
                dialog.CancelButton = btnCancel;

                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    return txt.Text;
                }
            }

            return null;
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
