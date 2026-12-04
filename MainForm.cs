using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Microsoft.Win32;

namespace SunshineDisplaySwitcher
{
    public class MainForm : Form
    {
        private AppSettings _settings;
        private SunshineLogMonitor _monitor;
        private DisplaySnapshot _activeSnapshot;
        private bool _switchedForCurrentSession;
        private bool _allowClose;
        private bool _shownMinimizeBalloon;

        private Timer _pollTimer;
        private Timer _delayedConnectTimer;
        private Timer _audioRetryTimer;
        private int _audioRetryAttempts;
        private string _audioRetryReason;
        private DateTime _lastWakeHandledUtc = DateTime.MinValue;
        private DisplayTopology _lastKnownTopology = DisplayTopology.Unknown;
        private bool _updatingUi;

        // Tray components
        private NotifyIcon _trayIcon;
        private ContextMenuStrip _trayMenu;
        private ToolStripMenuItem _trayStatusItem;
        private ToolStripMenuItem _trayEnabledItem;
        private Icon _currentTrayIcon;
        private Icon _currentFormIcon;

        // UI Controls
        private Panel _headerPanel;
        private Label _titleLabel;
        private Label _subtitleLabel;
        private Label _statusBadgeLabel;
        private CheckBox _enabledCheckBox;

        private Label _sunshineStatusValue;
        private Label _displayStatusValue;
        private Label _audioStatusValue;
        private Label _snapshotStatusValue;

        private ComboBox _connectActionCombo;
        private ComboBox _targetDisplayCombo;
        private Label _targetDisplayLabel;
        private ComboBox _disconnectActionCombo;
        private TextBox _logPathTextBox;
        private Button _browseLogButton;
        private NumericUpDown _delayNumeric;
        private CheckBox _restoreOnlyIfSwitchedCheck;
        private CheckBox _notificationsCheck;
        private CheckBox _startMinimizedCheck;
        private CheckBox _startWithWindowsCheck;

        private ComboBox _mainAudioCombo;
        private Button _switchAudioNowButton;
        private CheckBox _switchAudioOnStartupCheck;
        private CheckBox _switchAudioOnMainScreenCheck;
        private CheckBox _switchAudioOnWakeCheck;
        private CheckBox _setVolumeCheck;
        private NumericUpDown _volumeNumeric;

        private Button _switchNowButton;
        private Button _restoreNowButton;
        private Button _refreshDisplaysButton;
        private Button _minimizeTrayButton;
        private Button _exitButton;

        private TextBox _activityLogBox;
        private Button _clearLogButton;

        public MainForm(bool startMinimizedArg)
        {
            _settings = AppSettings.Load();
            _activeSnapshot = AppSettings.LoadSnapshot();
            _monitor = new SunshineLogMonitor(_settings.SunshineLogPath);

            InitializeComponent();
            WireEvents();
            LoadSettingsIntoUi();
            RefreshDisplaysAndStatus();

            // Prime initial log position so we know if a session is already running
            _monitor.Poll();
            if (_monitor.IsSessionActive && _activeSnapshot != null)
            {
                _switchedForCurrentSession = true;
            }
            UpdateStatusVisuals();

            _pollTimer = new Timer();
            _pollTimer.Interval = 400;
            _pollTimer.Tick += PollTimer_Tick;
            _pollTimer.Start();

            _delayedConnectTimer = new Timer();
            _delayedConnectTimer.Tick += DelayedConnectTimer_Tick;

            _audioRetryTimer = new Timer();
            _audioRetryTimer.Interval = 450;
            _audioRetryTimer.Tick += AudioRetryTimer_Tick;

            AppendLog("Application started. Monitoring: " + _settings.SunshineLogPath);

            if (_settings.SwitchAudioOnStartup && !_monitor.IsSessionActive)
            {
                ScheduleMainAudioSwitch("Startup");
            }

            if (startMinimizedArg || _settings.StartMinimized)
            {
                WindowState = FormWindowState.Minimized;
                ShowInTaskbar = false;
            }
        }

        private void InitializeComponent()
        {
            Text = "Sunshine Display Switcher";
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(680, 798);
            ClientSize = new Size(720, 845);
            Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
            BackColor = Color.FromArgb(245, 247, 250);
            AutoScaleMode = AutoScaleMode.Dpi;

            _currentFormIcon = IconHelper.CreateTrayIcon(TrayVisualState.IdleEnabled, 32);
            Icon = _currentFormIcon;

            // Header Panel
            _headerPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 76,
                BackColor = Color.FromArgb(24, 34, 53),
                Padding = new Padding(18, 12, 18, 12)
            };

            _titleLabel = new Label
            {
                Text = "Sunshine Display Switcher",
                ForeColor = Color.White,
                Font = new Font("Segoe UI Semibold", 13.5f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(18, 12)
            };

            _subtitleLabel = new Label
            {
                Text = "Auto-switches to your second screen when Sunshine connects, and restores on disconnect",
                ForeColor = Color.FromArgb(186, 200, 220),
                Font = new Font("Segoe UI", 8.75f),
                AutoSize = true,
                Location = new Point(19, 42)
            };

            _statusBadgeLabel = new Label
            {
                Text = "IDLE",
                ForeColor = Color.White,
                BackColor = Color.FromArgb(37, 99, 235),
                Font = new Font("Segoe UI Semibold", 8.75f, FontStyle.Bold),
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter,
                Size = new Size(148, 28),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(552, 24)
            };

            _headerPanel.Controls.Add(_titleLabel);
            _headerPanel.Controls.Add(_subtitleLabel);
            _headerPanel.Controls.Add(_statusBadgeLabel);

            // Main scrollable/structured container
            var mainPanel = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(16)
            };

            // Status Group
            var statusGroup = new GroupBox
            {
                Text = "Live Status",
                Location = new Point(16, 12),
                Size = new Size(688, 156),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                BackColor = Color.White
            };

            _enabledCheckBox = new CheckBox
            {
                Text = "Enable Auto-Switch when Sunshine remote connects",
                Font = new Font("Segoe UI Semibold", 9.5f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(16, 24)
            };

            var lblSun = new Label { Text = "Sunshine:", AutoSize = true, ForeColor = Color.DimGray, Location = new Point(16, 54) };
            _sunshineStatusValue = new Label { Text = "Checking...", AutoSize = true, Location = new Point(140, 54) };

            var lblDisp = new Label { Text = "Current Display:", AutoSize = true, ForeColor = Color.DimGray, Location = new Point(16, 78) };
            _displayStatusValue = new Label { Text = "Checking...", AutoSize = false, Size = new Size(530, 20), AutoEllipsis = true, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right, Location = new Point(140, 78) };

            var lblAud = new Label { Text = "Current Audio:", AutoSize = true, ForeColor = Color.DimGray, Location = new Point(16, 102) };
            _audioStatusValue = new Label { Text = "Checking...", AutoSize = false, Size = new Size(530, 20), AutoEllipsis = true, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right, Location = new Point(140, 102) };

            var lblSnap = new Label { Text = "Saved Snapshot:", AutoSize = true, ForeColor = Color.DimGray, Location = new Point(16, 126) };
            _snapshotStatusValue = new Label { Text = "None", AutoSize = false, Size = new Size(530, 20), AutoEllipsis = true, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right, Location = new Point(140, 126) };

            statusGroup.Controls.AddRange(new Control[]
            {
                _enabledCheckBox, lblSun, _sunshineStatusValue, lblDisp, _displayStatusValue, lblAud, _audioStatusValue, lblSnap, _snapshotStatusValue
            });

            // Settings Group
            var settingsGroup = new GroupBox
            {
                Text = "Switching Rules & Preferences",
                Location = new Point(16, 174),
                Size = new Size(688, 248),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                BackColor = Color.White
            };

            var lblOnConnect = new Label { Text = "On Connect:", AutoSize = true, Location = new Point(16, 30) };
            _connectActionCombo = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(160, 26),
                Size = new Size(270, 25)
            };
            _connectActionCombo.Items.AddRange(new object[]
            {
                "Second screen only (Win+P -> External)",
                "Extend displays",
                "Specific display only"
            });

            _targetDisplayLabel = new Label { Text = "Target Display:", AutoSize = true, Location = new Point(16, 62) };
            _targetDisplayCombo = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(160, 58),
                Size = new Size(510, 25),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            var lblOnDisconnect = new Label { Text = "On Disconnect:", AutoSize = true, Location = new Point(16, 94) };
            _disconnectActionCombo = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(160, 90),
                Size = new Size(270, 25)
            };
            _disconnectActionCombo.Items.AddRange(new object[]
            {
                "Restore previous display setup",
                "PC screen only (Win+P -> Internal)",
                "Extend displays"
            });

            var lblDelay = new Label { Text = "Switch Delay (ms):", AutoSize = true, Location = new Point(450, 30) };
            _delayNumeric = new NumericUpDown
            {
                Minimum = 0,
                Maximum = 15000,
                Increment = 100,
                Location = new Point(575, 27),
                Size = new Size(95, 25)
            };

            var lblLogPath = new Label { Text = "Sunshine Log:", AutoSize = true, Location = new Point(16, 128) };
            _logPathTextBox = new TextBox
            {
                Location = new Point(160, 124),
                Size = new Size(422, 25),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            _browseLogButton = new Button
            {
                Text = "Browse...",
                Location = new Point(590, 123),
                Size = new Size(80, 27),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };

            _restoreOnlyIfSwitchedCheck = new CheckBox
            {
                Text = "Only restore on disconnect if auto-switch ran",
                AutoSize = true,
                Location = new Point(16, 162)
            };
            _notificationsCheck = new CheckBox
            {
                Text = "Show tray notifications",
                AutoSize = true,
                Location = new Point(360, 162)
            };
            _startMinimizedCheck = new CheckBox
            {
                Text = "Start minimized to system tray",
                AutoSize = true,
                Location = new Point(16, 192)
            };
            _startWithWindowsCheck = new CheckBox
            {
                Text = "Start automatically with Windows",
                AutoSize = true,
                Location = new Point(360, 192)
            };

            var noteLabel = new Label
            {
                Text = "Tip: Closing this window minimizes it to the tray. Use 'Exit App' to stop monitoring.",
                ForeColor = Color.DimGray,
                Font = new Font("Segoe UI", 8.5f),
                AutoSize = true,
                Location = new Point(16, 220)
            };

            settingsGroup.Controls.AddRange(new Control[]
            {
                lblOnConnect, _connectActionCombo,
                _targetDisplayLabel, _targetDisplayCombo,
                lblOnDisconnect, _disconnectActionCombo,
                lblDelay, _delayNumeric,
                lblLogPath, _logPathTextBox, _browseLogButton,
                _restoreOnlyIfSwitchedCheck, _notificationsCheck,
                _startMinimizedCheck, _startWithWindowsCheck,
                noteLabel
            });

            // Audio Group
            var audioGroup = new GroupBox
            {
                Text = "Main Screen Audio Output",
                Location = new Point(16, 430),
                Size = new Size(688, 152),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                BackColor = Color.White
            };

            var lblMainAudio = new Label { Text = "Main Audio Device:", AutoSize = true, Location = new Point(16, 30) };
            _mainAudioCombo = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(160, 26),
                Size = new Size(375, 25),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            _switchAudioNowButton = new Button
            {
                Text = "Switch Audio Now",
                Location = new Point(544, 25),
                Size = new Size(126, 27),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };

            _switchAudioOnStartupCheck = new CheckBox
            {
                Text = "Switch audio on computer/app startup",
                AutoSize = true,
                Location = new Point(16, 62)
            };
            _switchAudioOnMainScreenCheck = new CheckBox
            {
                Text = "Switch audio when returning to main screen",
                AutoSize = true,
                Location = new Point(360, 62)
            };
            _switchAudioOnWakeCheck = new CheckBox
            {
                Text = "Switch audio when waking from sleep / hibernate",
                AutoSize = true,
                Location = new Point(16, 90)
            };

            _setVolumeCheck = new CheckBox
            {
                Text = "Also set volume (%) when switching:",
                AutoSize = true,
                Location = new Point(16, 120)
            };
            _volumeNumeric = new NumericUpDown
            {
                Minimum = 0,
                Maximum = 100,
                Increment = 5,
                Location = new Point(265, 117),
                Size = new Size(70, 25)
            };

            audioGroup.Controls.AddRange(new Control[]
            {
                lblMainAudio, _mainAudioCombo, _switchAudioNowButton,
                _switchAudioOnStartupCheck, _switchAudioOnMainScreenCheck,
                _switchAudioOnWakeCheck, _setVolumeCheck, _volumeNumeric
            });

            // Actions Row
            var actionsPanel = new FlowLayoutPanel
            {
                Location = new Point(16, 590),
                Size = new Size(688, 38),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false
            };

            _switchNowButton = new Button { Text = "Test: Switch to 2nd Screen", Size = new Size(176, 32), Margin = new Padding(0, 2, 8, 2) };
            _restoreNowButton = new Button { Text = "Test: Restore Previous", Size = new Size(150, 32), Margin = new Padding(0, 2, 8, 2) };
            _refreshDisplaysButton = new Button { Text = "Refresh Displays", Size = new Size(122, 32), Margin = new Padding(0, 2, 8, 2) };
            _minimizeTrayButton = new Button { Text = "Hide to Tray", Size = new Size(106, 32), Margin = new Padding(0, 2, 8, 2) };
            _exitButton = new Button { Text = "Exit App", Size = new Size(90, 32), Margin = new Padding(0, 2, 0, 2) };

            actionsPanel.Controls.AddRange(new Control[]
            {
                _switchNowButton, _restoreNowButton, _refreshDisplaysButton, _minimizeTrayButton, _exitButton
            });

            // Activity Log Group
            var logGroup = new GroupBox
            {
                Text = "Activity Log",
                Location = new Point(16, 634),
                Size = new Size(688, 128),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                BackColor = Color.White
            };

            _activityLogBox = new TextBox
            {
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = Color.FromArgb(250, 250, 252),
                Font = new Font("Consolas", 8.75f),
                Location = new Point(12, 22),
                Size = new Size(664, 66),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
            };

            _clearLogButton = new Button
            {
                Text = "Clear Log",
                Size = new Size(88, 26),
                Location = new Point(588, 94),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Right
            };

            logGroup.Controls.Add(_activityLogBox);
            logGroup.Controls.Add(_clearLogButton);

            mainPanel.Controls.Add(statusGroup);
            mainPanel.Controls.Add(settingsGroup);
            mainPanel.Controls.Add(audioGroup);
            mainPanel.Controls.Add(actionsPanel);
            mainPanel.Controls.Add(logGroup);

            Controls.Add(mainPanel);
            Controls.Add(_headerPanel);

            // System Tray Icon & Context Menu
            _trayMenu = new ContextMenuStrip();
            _trayStatusItem = new ToolStripMenuItem("Status: Idle") { Enabled = false };
            _trayEnabledItem = new ToolStripMenuItem("Auto-Switch Enabled") { CheckOnClick = true };
            var traySwitchNow = new ToolStripMenuItem("Switch to Second Screen Now");
            var trayRestoreNow = new ToolStripMenuItem("Restore Previous Display");
            var trayAudioNow = new ToolStripMenuItem("Switch Audio to Main Device");
            var trayOpenItem = new ToolStripMenuItem("Open Window");
            var trayExitItem = new ToolStripMenuItem("Exit");

            trayOpenItem.Font = new Font(trayOpenItem.Font, FontStyle.Bold);

            _trayMenu.Items.AddRange(new ToolStripItem[]
            {
                _trayStatusItem,
                new ToolStripSeparator(),
                _trayEnabledItem,
                traySwitchNow,
                trayRestoreNow,
                trayAudioNow,
                new ToolStripSeparator(),
                trayOpenItem,
                trayExitItem
            });

            _trayIcon = new NotifyIcon
            {
                Visible = true,
                Text = "Sunshine Display Switcher",
                ContextMenuStrip = _trayMenu
            };

            traySwitchNow.Click += delegate { PerformManualConnectSwitch(); };
            trayRestoreNow.Click += delegate { PerformManualRestore(); };
            trayAudioNow.Click += delegate { ScheduleMainAudioSwitch("Manual"); };
            trayOpenItem.Click += delegate { RestoreWindowFromTray(); };
            trayExitItem.Click += delegate { ExitApplication(); };
            _trayEnabledItem.CheckedChanged += delegate
            {
                if (_updatingUi) return;
                _enabledCheckBox.Checked = _trayEnabledItem.Checked;
            };
        }

        private void WireEvents()
        {
            _monitor.ClientConnected += Monitor_ClientConnected;
            _monitor.ClientDisconnected += Monitor_ClientDisconnected;
            _monitor.LogResetDetected += Monitor_LogResetDetected;
            _monitor.MonitorError += Monitor_MonitorError;

            _enabledCheckBox.CheckedChanged += SettingsControl_Changed;
            _connectActionCombo.SelectedIndexChanged += SettingsControl_Changed;
            _targetDisplayCombo.SelectedIndexChanged += SettingsControl_Changed;
            _disconnectActionCombo.SelectedIndexChanged += SettingsControl_Changed;
            _delayNumeric.ValueChanged += SettingsControl_Changed;
            _restoreOnlyIfSwitchedCheck.CheckedChanged += SettingsControl_Changed;
            _notificationsCheck.CheckedChanged += SettingsControl_Changed;
            _startMinimizedCheck.CheckedChanged += SettingsControl_Changed;
            _startWithWindowsCheck.CheckedChanged += StartWithWindowsCheck_CheckedChanged;
            _mainAudioCombo.SelectedIndexChanged += SettingsControl_Changed;
            _switchAudioOnStartupCheck.CheckedChanged += SettingsControl_Changed;
            _switchAudioOnMainScreenCheck.CheckedChanged += SettingsControl_Changed;
            _switchAudioOnWakeCheck.CheckedChanged += SettingsControl_Changed;
            _setVolumeCheck.CheckedChanged += SettingsControl_Changed;
            _volumeNumeric.ValueChanged += SettingsControl_Changed;
            _logPathTextBox.Leave += LogPathTextBox_Leave;

            _browseLogButton.Click += BrowseLogButton_Click;
            _switchAudioNowButton.Click += delegate { ScheduleMainAudioSwitch("Manual"); };
            _switchNowButton.Click += delegate { PerformManualConnectSwitch(); };
            _restoreNowButton.Click += delegate { PerformManualRestore(); };
            _refreshDisplaysButton.Click += delegate { RefreshDisplaysAndStatus(); AppendLog("Refreshed display list."); };
            _minimizeTrayButton.Click += delegate { HideToTray(); };
            _exitButton.Click += delegate { ExitApplication(); };
            _clearLogButton.Click += delegate { _activityLogBox.Clear(); };

            _trayIcon.DoubleClick += delegate { RestoreWindowFromTray(); };

            SystemEvents.DisplaySettingsChanged += SystemEvents_DisplaySettingsChanged;
            SystemEvents.PowerModeChanged += SystemEvents_PowerModeChanged;
            FormClosing += MainForm_FormClosing;
        }

        private void LoadSettingsIntoUi()
        {
            _updatingUi = true;
            try
            {
                _enabledCheckBox.Checked = _settings.Enabled;
                _trayEnabledItem.Checked = _settings.Enabled;
                _connectActionCombo.SelectedIndex = Math.Max(0, Math.Min(2, (int)_settings.OnConnect));
                _disconnectActionCombo.SelectedIndex = Math.Max(0, Math.Min(2, (int)_settings.OnDisconnect));
                _logPathTextBox.Text = _settings.SunshineLogPath ?? "";
                _delayNumeric.Value = Math.Max(_delayNumeric.Minimum, Math.Min(_delayNumeric.Maximum, _settings.SwitchDelayMs));
                _restoreOnlyIfSwitchedCheck.Checked = _settings.RestoreOnlyIfSwitched;
                _notificationsCheck.Checked = _settings.ShowNotifications;
                _startMinimizedCheck.Checked = _settings.StartMinimized;
                _startWithWindowsCheck.Checked = AppSettings.IsStartWithWindowsEnabled();
                _switchAudioOnStartupCheck.Checked = _settings.SwitchAudioOnStartup;
                _switchAudioOnMainScreenCheck.Checked = _settings.SwitchAudioOnMainScreen;
                _switchAudioOnWakeCheck.Checked = _settings.SwitchAudioOnWake;
                _setVolumeCheck.Checked = _settings.SetMainAudioVolumeEnabled;
                _volumeNumeric.Value = Math.Max(_volumeNumeric.Minimum, Math.Min(_volumeNumeric.Maximum, _settings.MainAudioVolumePercent));
                _volumeNumeric.Enabled = _setVolumeCheck.Checked;

                UpdateTargetDisplayEnabledState();
            }
            finally
            {
                _updatingUi = false;
            }
        }

        private void SettingsControl_Changed(object sender, EventArgs e)
        {
            if (_updatingUi) return;

            _settings.Enabled = _enabledCheckBox.Checked;
            _settings.OnConnect = (ConnectAction)_connectActionCombo.SelectedIndex;
            _settings.OnDisconnect = (DisconnectAction)_disconnectActionCombo.SelectedIndex;
            _settings.SwitchDelayMs = (int)_delayNumeric.Value;
            _settings.RestoreOnlyIfSwitched = _restoreOnlyIfSwitchedCheck.Checked;
            _settings.ShowNotifications = _notificationsCheck.Checked;
            _settings.StartMinimized = _startMinimizedCheck.Checked;
            _settings.SwitchAudioOnStartup = _switchAudioOnStartupCheck.Checked;
            _settings.SwitchAudioOnMainScreen = _switchAudioOnMainScreenCheck.Checked;
            _settings.SwitchAudioOnWake = _switchAudioOnWakeCheck.Checked;
            _settings.SetMainAudioVolumeEnabled = _setVolumeCheck.Checked;
            _settings.MainAudioVolumePercent = (int)_volumeNumeric.Value;
            _volumeNumeric.Enabled = _setVolumeCheck.Checked;

            var selectedDisplay = _targetDisplayCombo.SelectedItem as DisplayInfoItem;
            if (selectedDisplay != null)
            {
                _settings.TargetDisplayDevicePath = selectedDisplay.DevicePath ?? "";
            }

            var selectedAudio = _mainAudioCombo.SelectedItem as AudioDeviceItem;
            if (selectedAudio != null)
            {
                _settings.MainAudioDeviceId = selectedAudio.Id ?? "";
                _settings.MainAudioDeviceName = selectedAudio.FriendlyName ?? "";
            }

            _updatingUi = true;
            _trayEnabledItem.Checked = _settings.Enabled;
            _updatingUi = false;

            UpdateTargetDisplayEnabledState();
            _settings.Save();
            UpdateStatusVisuals();
        }

        private void UpdateTargetDisplayEnabledState()
        {
            bool specificMode = (_connectActionCombo.SelectedIndex == (int)ConnectAction.SpecificDisplayOnly);
            _targetDisplayLabel.Enabled = specificMode;
            _targetDisplayCombo.Enabled = specificMode;
        }

        private void StartWithWindowsCheck_CheckedChanged(object sender, EventArgs e)
        {
            if (_updatingUi) return;
            try
            {
                AppSettings.SetStartWithWindows(_startWithWindowsCheck.Checked, Application.ExecutablePath);
                AppendLog(_startWithWindowsCheck.Checked
                    ? "Enabled Start with Windows."
                    : "Disabled Start with Windows.");
            }
            catch (Exception ex)
            {
                AppendLog("Failed to update Windows startup entry: " + ex.Message);
            }
        }

        private void LogPathTextBox_Leave(object sender, EventArgs e)
        {
            string newPath = (_logPathTextBox.Text ?? "").Trim();
            if (!string.Equals(_settings.SunshineLogPath, newPath, StringComparison.OrdinalIgnoreCase))
            {
                _settings.SunshineLogPath = newPath;
                _settings.Save();
                _monitor.LogPath = newPath;
                AppendLog("Updated Sunshine log path to: " + newPath);
                RefreshDisplaysAndStatus();
            }
        }

        private void BrowseLogButton_Click(object sender, EventArgs e)
        {
            using (var dlg = new OpenFileDialog())
            {
                dlg.Title = "Select sunshine.log";
                dlg.Filter = "Log files (*.log)|*.log|All files (*.*)|*.*";
                if (!string.IsNullOrEmpty(_logPathTextBox.Text))
                {
                    string dir = Path.GetDirectoryName(_logPathTextBox.Text);
                    if (Directory.Exists(dir)) dlg.InitialDirectory = dir;
                }
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    _logPathTextBox.Text = dlg.FileName;
                    LogPathTextBox_Leave(this, EventArgs.Empty);
                }
            }
        }

        private void PollTimer_Tick(object sender, EventArgs e)
        {
            _monitor.Poll();
        }

        private void Monitor_ClientConnected(object sender, string logLine)
        {
            AppendLog("[Sunshine] Client connected detected.");
            UpdateStatusVisuals();

            if (!_settings.Enabled)
            {
                AppendLog("Auto-switch is paused; skipping switch.");
                return;
            }

            if (_settings.SwitchDelayMs > 0)
            {
                _delayedConnectTimer.Stop();
                _delayedConnectTimer.Interval = _settings.SwitchDelayMs;
                _delayedConnectTimer.Start();
            }
            else
            {
                ExecuteConnectSwitch(false);
            }
        }

        private void DelayedConnectTimer_Tick(object sender, EventArgs e)
        {
            _delayedConnectTimer.Stop();
            ExecuteConnectSwitch(false);
        }

        private void Monitor_ClientDisconnected(object sender, string logLine)
        {
            _delayedConnectTimer.Stop();
            AppendLog("[Sunshine] Client disconnected detected.");
            UpdateStatusVisuals();

            if (!_settings.Enabled)
            {
                AppendLog("Auto-switch is paused; skipping restore.");
                return;
            }

            if (_settings.RestoreOnlyIfSwitched && !_switchedForCurrentSession)
            {
                AppendLog("No auto-switch was active for this session; skipping restore.");
                return;
            }

            ExecuteDisconnectRestore(false);
        }

        private void Monitor_LogResetDetected(object sender, EventArgs e)
        {
            _delayedConnectTimer.Stop();
            AppendLog("[Sunshine] Log rotated or service restarted.");
            if (_settings.Enabled && _switchedForCurrentSession)
            {
                AppendLog("Restoring display setup after Sunshine session ended/restarted.");
                ExecuteDisconnectRestore(false);
            }
            else
            {
                UpdateStatusVisuals();
            }
        }

        private void Monitor_MonitorError(object sender, string err)
        {
            AppendLog("[Monitor Error] " + err);
        }

        private void PerformManualConnectSwitch()
        {
            ExecuteConnectSwitch(true);
        }

        private void PerformManualRestore()
        {
            ExecuteDisconnectRestore(true);
        }

        private void ExecuteConnectSwitch(bool isManual)
        {
            // Capture snapshot only if we haven't already captured one for this active switch
            if (!_switchedForCurrentSession || _activeSnapshot == null)
            {
                _activeSnapshot = DisplayManager.CaptureSnapshot();
                AppSettings.SaveSnapshot(_activeSnapshot);
                AppendLog("Saved pre-stream snapshot: " + _activeSnapshot.Summary);
            }

            var result = DisplayManager.ApplyConnectAction(_settings.OnConnect, _settings.TargetDisplayDevicePath);
            AppendLog((isManual ? "[Manual] " : "[Auto] ") + result.Message);

            if (result.Success)
            {
                _switchedForCurrentSession = true;
                ShowTrayNotification("Switched to Second Screen", result.Message, ToolTipIcon.Info);
            }
            else
            {
                ShowTrayNotification("Display Switch Skipped / Failed", result.Message, ToolTipIcon.Warning);
            }

            RefreshDisplaysAndStatus();
        }

        private void ExecuteDisconnectRestore(bool isManual)
        {
            if (_settings.OnDisconnect == DisconnectAction.RestorePrevious && _activeSnapshot == null)
            {
                AppendLog((isManual ? "[Manual] " : "[Auto] ") + "No saved snapshot available to restore.");
                RefreshDisplaysAndStatus();
                return;
            }

            var result = DisplayManager.ApplyDisconnectAction(_settings.OnDisconnect, _activeSnapshot);
            AppendLog((isManual ? "[Manual] " : "[Auto] ") + result.Message);

            if (result.Success)
            {
                _switchedForCurrentSession = false;
                _activeSnapshot = null;
                AppSettings.SaveSnapshot(null);
                ShowTrayNotification("Display Restored", result.Message, ToolTipIcon.Info);

                if (_settings.SwitchAudioOnMainScreen)
                {
                    ScheduleMainAudioSwitch("Returned to main screen");
                }
            }
            else
            {
                ShowTrayNotification("Display Restore Failed", result.Message, ToolTipIcon.Warning);
            }

            RefreshDisplaysAndStatus();
        }

        private void ScheduleMainAudioSwitch(string reason)
        {
            if (_audioRetryTimer != null)
            {
                _audioRetryTimer.Stop();
            }

            _audioRetryAttempts = 0;
            _audioRetryReason = reason;

            if (!TrySwitchMainAudioOnce(reason))
            {
                _audioRetryAttempts = 1;
                if (_audioRetryTimer != null)
                {
                    _audioRetryTimer.Start();
                }
            }
        }

        private void AudioRetryTimer_Tick(object sender, EventArgs e)
        {
            _audioRetryAttempts++;
            if (TrySwitchMainAudioOnce(_audioRetryReason) || _audioRetryAttempts >= 16)
            {
                _audioRetryTimer.Stop();
                if (_audioRetryAttempts >= 16)
                {
                    AppendLog("[Audio - " + _audioRetryReason + "] Timed out waiting for '" + _settings.MainAudioDeviceName + "' to become active.");
                }
            }
        }

        private bool TrySwitchMainAudioOnce(string reason)
        {
            int? vol = _settings.SetMainAudioVolumeEnabled ? (int?)_settings.MainAudioVolumePercent : null;
            var res = AudioManager.SwitchDefaultPlaybackDevice(_settings.MainAudioDeviceId, _settings.MainAudioDeviceName, vol);
            if (res.Success)
            {
                if (!string.IsNullOrEmpty(res.MatchedDeviceId) &&
                    !string.Equals(_settings.MainAudioDeviceId, res.MatchedDeviceId, StringComparison.OrdinalIgnoreCase))
                {
                    _settings.MainAudioDeviceId = res.MatchedDeviceId;
                    _settings.MainAudioDeviceName = res.MatchedDeviceName;
                    _settings.Save();
                }
                AppendLog("[Audio - " + reason + "] " + res.Message);
                RefreshAudioStatusAndCombo();
                return true;
            }

            if (!res.DeviceNotReady)
            {
                AppendLog("[Audio - " + reason + "] " + res.Message);
                return true;
            }

            return false;
        }

        private void SystemEvents_PowerModeChanged(object sender, PowerModeChangedEventArgs e)
        {
            if (e.Mode != PowerModes.Resume || IsDisposed) return;
            try
            {
                BeginInvoke((MethodInvoker)delegate
                {
                    HandleSystemWake("PowerModeChanged");
                });
            }
            catch
            {
                // Ignore if window handle is not ready or closing
            }
        }

        protected override void WndProc(ref Message m)
        {
            const int WM_POWERBROADCAST = 0x0218;
            const int PBT_APMRESUMESUSPEND = 0x0007;
            const int PBT_APMRESUMEAUTOMATIC = 0x0012;

            if (m.Msg == WM_POWERBROADCAST)
            {
                int wp = m.WParam.ToInt32();
                if (wp == PBT_APMRESUMEAUTOMATIC || wp == PBT_APMRESUMESUSPEND)
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        HandleSystemWake("WM_POWERBROADCAST");
                    });
                }
            }

            base.WndProc(ref m);
        }

        private void HandleSystemWake(string source)
        {
            if (IsDisposed) return;
            if ((DateTime.UtcNow - _lastWakeHandledUtc).TotalSeconds < 4.0)
            {
                return;
            }
            _lastWakeHandledUtc = DateTime.UtcNow;

            AppendLog("[Power] System resumed from sleep/hibernate (" + source + ").");
            RefreshDisplaysAndStatus();

            if (_settings.SwitchAudioOnWake && !_monitor.IsSessionActive)
            {
                ScheduleMainAudioSwitch("Woke from sleep/hibernate");
            }
        }

        private void SystemEvents_DisplaySettingsChanged(object sender, EventArgs e)
        {
            if (IsDisposed) return;
            BeginInvoke((MethodInvoker)delegate
            {
                DisplayTopology prevTopo = _lastKnownTopology;
                RefreshDisplaysAndStatus();

                if (_settings.SwitchAudioOnMainScreen &&
                    prevTopo == DisplayTopology.External &&
                    (_lastKnownTopology == DisplayTopology.Internal || _lastKnownTopology == DisplayTopology.Extend) &&
                    (_audioRetryTimer == null || !_audioRetryTimer.Enabled))
                {
                    ScheduleMainAudioSwitch("Switched to main screen");
                }
            });
        }

        private void RefreshDisplaysAndStatus()
        {
            var displays = DisplayManager.GetDisplays();
            var topo = DisplayManager.GetCurrentTopology();
            _lastKnownTopology = topo;

            _updatingUi = true;
            try
            {
                string currentSelection = _settings.TargetDisplayDevicePath;
                _targetDisplayCombo.Items.Clear();
                int selectedIdx = -1;

                for (int i = 0; i < displays.Count; i++)
                {
                    _targetDisplayCombo.Items.Add(displays[i]);
                    if (!string.IsNullOrEmpty(currentSelection) &&
                        string.Equals(displays[i].DevicePath, currentSelection, StringComparison.OrdinalIgnoreCase))
                    {
                        selectedIdx = i;
                    }
                }

                if (selectedIdx >= 0)
                {
                    _targetDisplayCombo.SelectedIndex = selectedIdx;
                }
                else if (_targetDisplayCombo.Items.Count > 0)
                {
                    // Default to second display if available
                    _targetDisplayCombo.SelectedIndex = _targetDisplayCombo.Items.Count > 1 ? 1 : 0;
                }
            }
            finally
            {
                _updatingUi = false;
            }

            var activeSummaries = new List<string>();
            foreach (var d in displays)
            {
                if (d.IsActive)
                {
                    string name = string.IsNullOrEmpty(d.FriendlyName) ? d.GdiDeviceName : d.FriendlyName;
                    activeSummaries.Add(name + " (" + d.Width + "x" + d.Height + ")");
                }
            }

            string dispText = DisplayManager.FormatTopologyName(topo);
            if (activeSummaries.Count > 0)
            {
                dispText += " - " + string.Join(", ", activeSummaries.ToArray());
            }
            dispText += " [" + displays.Count + " detected]";
            _displayStatusValue.Text = dispText;

            _snapshotStatusValue.Text = _activeSnapshot != null
                ? _activeSnapshot.Summary
                : "None (captures automatically before switching)";

            RefreshAudioStatusAndCombo();
            UpdateStatusVisuals();
        }

        private void RefreshAudioStatusAndCombo()
        {
            var audioDevices = AudioManager.GetActivePlaybackDevices();
            var currentDefault = AudioManager.GetDefaultPlaybackDevice();
            _audioStatusValue.Text = currentDefault != null
                ? currentDefault.FriendlyName
                : "No active playback device";

            _updatingUi = true;
            try
            {
                _mainAudioCombo.Items.Clear();
                int matchIdx = -1;
                var matched = AudioManager.FindMatchingDevice(audioDevices, _settings.MainAudioDeviceId, _settings.MainAudioDeviceName);

                for (int i = 0; i < audioDevices.Count; i++)
                {
                    _mainAudioCombo.Items.Add(audioDevices[i]);
                    if (matched != null && string.Equals(audioDevices[i].Id, matched.Id, StringComparison.OrdinalIgnoreCase))
                    {
                        matchIdx = i;
                    }
                }

                // Preserve configured device name if currently inactive (e.g. while on 2nd screen)
                if (matchIdx < 0 && !string.IsNullOrEmpty(_settings.MainAudioDeviceName))
                {
                    _mainAudioCombo.Items.Add(new AudioDeviceItem
                    {
                        Id = _settings.MainAudioDeviceId ?? "",
                        FriendlyName = _settings.MainAudioDeviceName,
                        IsDefault = false
                    });
                    matchIdx = _mainAudioCombo.Items.Count - 1;
                }

                if (matchIdx >= 0)
                {
                    _mainAudioCombo.SelectedIndex = matchIdx;
                }
                else if (_mainAudioCombo.Items.Count > 0)
                {
                    _mainAudioCombo.SelectedIndex = 0;
                }
            }
            finally
            {
                _updatingUi = false;
            }
        }

        private void UpdateStatusVisuals()
        {
            var sunStatus = SunshineLogMonitor.GetSunshineStatus(_settings.SunshineLogPath, _monitor.IsSessionActive);
            string logState = sunStatus.LogFileExists ? "Log OK" : "Log not found";
            _sunshineStatusValue.Text = sunStatus.ServiceStatusText + " | " + logState;

            TrayVisualState visualState;
            string badgeText;
            Color badgeColor;
            string trayTooltip;

            if (!_settings.Enabled)
            {
                visualState = TrayVisualState.Paused;
                badgeText = "PAUSED";
                badgeColor = Color.FromArgb(100, 116, 139);
                trayTooltip = "Sunshine Display Switcher (Paused)";
            }
            else if (_monitor.IsSessionActive)
            {
                visualState = TrayVisualState.StreamingActive;
                badgeText = "STREAMING";
                badgeColor = Color.FromArgb(16, 185, 129);
                trayTooltip = "Sunshine Display Switcher (Streaming Active)";
            }
            else
            {
                visualState = TrayVisualState.IdleEnabled;
                badgeText = "MONITORING";
                badgeColor = Color.FromArgb(37, 99, 235);
                trayTooltip = "Sunshine Display Switcher (Monitoring)";
            }

            _statusBadgeLabel.Text = badgeText;
            _statusBadgeLabel.BackColor = badgeColor;
            _trayStatusItem.Text = "Status: " + badgeText + (_switchedForCurrentSession ? " (2nd Screen Active)" : "");
            _trayIcon.Text = trayTooltip;

            Icon nextTrayIcon = IconHelper.CreateTrayIcon(visualState, 16);
            Icon oldTray = _currentTrayIcon;
            _currentTrayIcon = nextTrayIcon;
            _trayIcon.Icon = _currentTrayIcon;
            if (oldTray != null) oldTray.Dispose();
        }

        private void ShowTrayNotification(string title, string text, ToolTipIcon icon)
        {
            if (_settings.ShowNotifications && _trayIcon != null)
            {
                _trayIcon.BalloonTipTitle = title;
                _trayIcon.BalloonTipText = text;
                _trayIcon.BalloonTipIcon = icon;
                _trayIcon.ShowBalloonTip(3000);
            }
        }

        private void AppendLog(string message)
        {
            if (IsDisposed) return;
            string line = "[" + DateTime.Now.ToString("HH:mm:ss") + "] " + message + Environment.NewLine;
            if (InvokeRequired)
            {
                BeginInvoke((MethodInvoker)delegate { AppendLog(message); });
                return;
            }
            _activityLogBox.AppendText(line);
        }

        public void RestoreWindowFromTray()
        {
            Show();
            ShowInTaskbar = true;
            WindowState = FormWindowState.Normal;
            Activate();
            RefreshDisplaysAndStatus();
        }

        private void HideToTray()
        {
            ShowInTaskbar = false;
            Hide();
            if (!_shownMinimizeBalloon)
            {
                _shownMinimizeBalloon = true;
                ShowTrayNotification(
                    "Sunshine Display Switcher",
                    "Still running in the system tray and monitoring Sunshine.",
                    ToolTipIcon.Info);
            }
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (!_allowClose && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                HideToTray();
                return;
            }

            SystemEvents.DisplaySettingsChanged -= SystemEvents_DisplaySettingsChanged;
            SystemEvents.PowerModeChanged -= SystemEvents_PowerModeChanged;
            if (_pollTimer != null) _pollTimer.Stop();
            if (_delayedConnectTimer != null) _delayedConnectTimer.Stop();
            if (_audioRetryTimer != null) _audioRetryTimer.Stop();
            if (_trayIcon != null) _trayIcon.Visible = false;
            if (_currentTrayIcon != null) _currentTrayIcon.Dispose();
            if (_currentFormIcon != null) _currentFormIcon.Dispose();
        }

        private void ExitApplication()
        {
            _allowClose = true;
            Close();
            Application.Exit();
        }
    }
}
