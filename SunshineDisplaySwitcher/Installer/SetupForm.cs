using System;
using System.Drawing;
using System.Windows.Forms;

namespace SunshineDisplaySwitcherSetup
{
    public class SetupForm : Form
    {
        private readonly bool _isUninstallMode;
        private bool _completed;

        private TextBox _installDirBox;
        private Button _browseButton;
        private CheckBox _startMenuCheck;
        private CheckBox _desktopCheck;
        private CheckBox _startupCheck;
        private CheckBox _launchAfterCheck;
        private CheckBox _removeSettingsCheck;

        private ProgressBar _progressBar;
        private Label _statusLabel;
        private Button _actionButton;
        private Button _cancelButton;

        public SetupForm(bool isUninstallMode)
        {
            _isUninstallMode = isUninstallMode;
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            Text = _isUninstallMode
                ? "Uninstall " + SetupCore.AppName
                : SetupCore.AppName + " Setup (v" + SetupCore.AppVersion + ")";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = true;
            ClientSize = new Size(520, _isUninstallMode ? 280 : 375);
            Font = new Font("Segoe UI", 9.5f);
            BackColor = Color.FromArgb(245, 247, 250);
            AutoScaleMode = AutoScaleMode.Dpi;

            var header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 68,
                BackColor = Color.FromArgb(24, 34, 53)
            };

            var title = new Label
            {
                Text = _isUninstallMode ? "Uninstall " + SetupCore.AppName : "Install " + SetupCore.AppName,
                ForeColor = Color.White,
                Font = new Font("Segoe UI Semibold", 13f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(18, 12)
            };

            var sub = new Label
            {
                Text = _isUninstallMode
                    ? "Remove application files, shortcuts, and startup registration"
                    : "Auto display & main audio switcher for Sunshine remote sessions",
                ForeColor = Color.FromArgb(186, 200, 220),
                Font = new Font("Segoe UI", 8.75f),
                AutoSize = true,
                Location = new Point(19, 39)
            };

            header.Controls.Add(title);
            header.Controls.Add(sub);

            var content = new Panel
            {
                Location = new Point(18, 82),
                Size = new Size(484, _isUninstallMode ? 140 : 235),
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };

            if (!_isUninstallMode)
            {
                var lblDir = new Label
                {
                    Text = "Install Location:",
                    AutoSize = true,
                    Location = new Point(16, 16)
                };

                _installDirBox = new TextBox
                {
                    Text = SetupCore.GetDefaultInstallDir(),
                    Location = new Point(16, 38),
                    Size = new Size(364, 25)
                };

                _browseButton = new Button
                {
                    Text = "Browse...",
                    Location = new Point(388, 37),
                    Size = new Size(78, 27)
                };
                _browseButton.Click += BrowseButton_Click;

                _startMenuCheck = new CheckBox
                {
                    Text = "Create Start Menu shortcut",
                    Checked = true,
                    AutoSize = true,
                    Location = new Point(16, 78)
                };

                _desktopCheck = new CheckBox
                {
                    Text = "Create Desktop shortcut",
                    Checked = true,
                    AutoSize = true,
                    Location = new Point(250, 78)
                };

                _startupCheck = new CheckBox
                {
                    Text = "Start automatically with Windows (minimized to tray)",
                    Checked = true,
                    AutoSize = true,
                    Location = new Point(16, 108)
                };

                _launchAfterCheck = new CheckBox
                {
                    Text = "Launch Sunshine Display Switcher after setup",
                    Checked = true,
                    AutoSize = true,
                    Location = new Point(16, 138)
                };

                _statusLabel = new Label
                {
                    Text = "Ready to install. No administrator privileges required.",
                    ForeColor = Color.DimGray,
                    AutoSize = false,
                    Size = new Size(450, 20),
                    Location = new Point(16, 174)
                };

                _progressBar = new ProgressBar
                {
                    Location = new Point(16, 198),
                    Size = new Size(450, 18),
                    Minimum = 0,
                    Maximum = 100
                };

                content.Controls.AddRange(new Control[]
                {
                    lblDir, _installDirBox, _browseButton,
                    _startMenuCheck, _desktopCheck, _startupCheck, _launchAfterCheck,
                    _statusLabel, _progressBar
                });
            }
            else
            {
                var info = new Label
                {
                    Text = "This will uninstall " + SetupCore.AppName + " and remove shortcuts and startup entries.",
                    AutoSize = false,
                    Size = new Size(450, 38),
                    Location = new Point(16, 16)
                };

                _removeSettingsCheck = new CheckBox
                {
                    Text = "Also remove saved user settings (" + SetupCore.GetSavedSettingsDir() + ")",
                    Checked = false,
                    AutoSize = true,
                    Location = new Point(16, 58)
                };

                _statusLabel = new Label
                {
                    Text = "Click Uninstall to proceed.",
                    ForeColor = Color.DimGray,
                    AutoSize = false,
                    Size = new Size(450, 20),
                    Location = new Point(16, 86)
                };

                _progressBar = new ProgressBar
                {
                    Location = new Point(16, 108),
                    Size = new Size(450, 18),
                    Minimum = 0,
                    Maximum = 100
                };

                content.Controls.AddRange(new Control[]
                {
                    info, _removeSettingsCheck, _statusLabel, _progressBar
                });
            }

            int btnY = _isUninstallMode ? 236 : 330;
            _actionButton = new Button
            {
                Text = _isUninstallMode ? "Uninstall" : "Install",
                Size = new Size(105, 32),
                Location = new Point(282, btnY),
                BackColor = Color.FromArgb(37, 99, 235),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            _actionButton.FlatAppearance.BorderSize = 0;
            _actionButton.Click += ActionButton_Click;

            _cancelButton = new Button
            {
                Text = "Cancel",
                Size = new Size(95, 32),
                Location = new Point(397, btnY)
            };
            _cancelButton.Click += delegate { Close(); };

            Controls.Add(header);
            Controls.Add(content);
            Controls.Add(_actionButton);
            Controls.Add(_cancelButton);
        }

        private void BrowseButton_Click(object sender, EventArgs e)
        {
            using (var dlg = new FolderBrowserDialog())
            {
                dlg.Description = "Choose installation folder for " + SetupCore.AppName;
                dlg.SelectedPath = _installDirBox.Text;
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    _installDirBox.Text = dlg.SelectedPath;
                }
            }
        }

        private void ActionButton_Click(object sender, EventArgs e)
        {
            if (_completed)
            {
                Close();
                return;
            }

            _actionButton.Enabled = false;
            _cancelButton.Enabled = false;

            try
            {
                if (!_isUninstallMode)
                {
                    _progressBar.Value = 20;
                    SetupCore.Install(
                        _installDirBox.Text.Trim(),
                        _startMenuCheck.Checked,
                        _desktopCheck.Checked,
                        _startupCheck.Checked,
                        _launchAfterCheck.Checked,
                        UpdateStatus);
                }
                else
                {
                    _progressBar.Value = 20;
                    SetupCore.Uninstall(null, _removeSettingsCheck.Checked, UpdateStatus);
                }

                _progressBar.Value = 100;
                _completed = true;
                _actionButton.Text = "Finish";
                _actionButton.Enabled = true;
                _cancelButton.Visible = false;
            }
            catch (Exception ex)
            {
                _statusLabel.Text = "Error: " + ex.Message;
                MessageBox.Show(this, ex.Message, SetupCore.AppName + " Setup Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                _actionButton.Enabled = true;
                _cancelButton.Enabled = true;
            }
        }

        private void UpdateStatus(string text)
        {
            _statusLabel.Text = text;
            if (_progressBar.Value < 90)
            {
                _progressBar.Value = Math.Min(90, _progressBar.Value + 12);
            }
            Application.DoEvents();
        }
    }
}
