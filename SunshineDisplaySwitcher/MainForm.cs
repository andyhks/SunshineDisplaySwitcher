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
        private const float BaseWidth = 780f;
        private const float BaseHeight = 840f;

        private AppSettings _settings;
        private AppLanguage _language;
        private SunshineLogMonitor _monitor;
        private DisplaySnapshot _activeSnapshot;
        private bool _switchedForCurrentSession;
        private bool _allowClose;
        private bool _shownMinimizeBalloon;

        private Timer _pollTimer;
        private Timer _delayedConnectTimer;
        private Timer _audioRetryTimer;
        private int _audioRetryAttempts;
        private string _audioRetryReasonKey;
        private DateTime _lastWakeHandledUtc = DateTime.MinValue;
        private DisplayTopology _lastKnownTopology = DisplayTopology.Unknown;
        private bool _updatingUi;
        private bool _isUserResizing;
        private float _currentFontScale = 1.0f;

        // Cached fonts (disposed only when form closes, preventing GroupBox OnPaint disposed-font errors)
        private readonly Dictionary<string, Font> _fontCache = new Dictionary<string, Font>();

        // Tray components
        private NotifyIcon _trayIcon;
        private ContextMenuStrip _trayMenu;
        private ToolStripMenuItem _trayStatusItem;
        private ToolStripMenuItem _trayEnabledItem;
        private ToolStripMenuItem _traySwitchNowItem;
        private ToolStripMenuItem _trayRestoreNowItem;
        private ToolStripMenuItem _trayAudioNowItem;
        private ToolStripMenuItem _trayOpenItem;
        private ToolStripMenuItem _trayExitItem;
        private Icon _currentTrayIcon;
        private Icon _currentFormIcon;

        // Header controls
        private TableLayoutPanel _headerPanel;
        private Label _titleLabel;
        private Label _subtitleLabel;
        private Label _languageLabel;
        private ComboBox _languageCombo;
        private Label _statusBadgeLabel;

        // Layout containers
        private Panel _scrollContainer;
        private TableLayoutPanel _rootStack;
        private GroupBox _statusGroup;
        private GroupBox _settingsGroup;
        private GroupBox _audioGroup;
        private FlowLayoutPanel _actionsPanel;
        private GroupBox _logGroup;

        // Status controls
        private CheckBox _enabledCheckBox;
        private Label _sunshineLabel;
        private Label _sunshineStatusValue;
        private Label _displayLabel;
        private Label _displayStatusValue;
        private Label _audioLabel;
        private Label _audioStatusValue;
        private Label _snapshotLabel;
        private Label _snapshotStatusValue;

        // Rules controls
        private Label _onConnectLabel;
        private ComboBox _connectActionCombo;
        private Label _delayLabel;
        private NumericUpDown _delayNumeric;
        private Label _targetDisplayLabel;
        private ComboBox _targetDisplayCombo;
        private Label _onDisconnectLabel;
        private ComboBox _disconnectActionCombo;
        private Label _logPathLabel;
        private TextBox _logPathTextBox;
        private Button _browseLogButton;
        private CheckBox _restoreOnlyIfSwitchedCheck;
        private CheckBox _notificationsCheck;
        private CheckBox _startMinimizedCheck;
        private CheckBox _startWithWindowsCheck;
        private Label _noteLabel;

        // Audio controls
        private Label _mainAudioLabel;
        private ComboBox _mainAudioCombo;
        private Button _switchAudioNowButton;
        private CheckBox _switchAudioOnStartupCheck;
        private CheckBox _switchAudioOnMainScreenCheck;
        private CheckBox _switchAudioOnWakeCheck;
        private CheckBox _setVolumeCheck;
        private NumericUpDown _volumeNumeric;

        // Action buttons
        private Button _switchNowButton;
        private Button _restoreNowButton;
        private Button _refreshDisplaysButton;
        private Button _minimizeTrayButton;
        private Button _exitButton;

        // Log controls
        private TextBox _activityLogBox;
        private Button _clearLogButton;

        public MainForm(bool startMinimizedArg)
        {
            _settings = AppSettings.Load();
            _language = Localization.ParseLanguage(_settings.Language);
            _activeSnapshot = AppSettings.LoadSnapshot();
            _monitor = new SunshineLogMonitor(_settings.SunshineLogPath);

            InitializeComponent();
            WireEvents();
            LoadSettingsIntoUi();
            ApplyLanguageAndScale(true);
            RefreshDisplaysAndStatus();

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

            AppendLog(T("LogStarted") + _settings.SunshineLogPath);

            if (_settings.SwitchAudioOnStartup && !_monitor.IsSessionActive)
            {
                ScheduleMainAudioSwitch("ReasonStartup");
            }

            if (startMinimizedArg || _settings.StartMinimized)
            {
                WindowState = FormWindowState.Minimized;
                ShowInTaskbar = false;
            }
        }

        private string T(string key)
        {
            return Localization.Get(_language, key);
        }

        private void InitializeComponent()
        {
            Text = "Sunshine Display Switcher";
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(580, 540);
            ClientSize = new Size((int)BaseWidth, (int)BaseHeight);
            BackColor = Color.FromArgb(245, 247, 250);
            AutoScaleMode = AutoScaleMode.Dpi;
            DoubleBuffered = true;

            _currentFormIcon = IconHelper.CreateTrayIcon(TrayVisualState.IdleEnabled, 32);
            Icon = _currentFormIcon;

            // Header Panel
            _headerPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = Color.FromArgb(24, 34, 53),
                Padding = new Padding(16, 12, 16, 12),
                Margin = new Padding(0)
            };
            _headerPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            _headerPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            var headerLeft = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                RowCount = 2,
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, 12, 0)
            };
            headerLeft.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            _titleLabel = new Label
            {
                ForeColor = Color.White,
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 4)
            };

            _subtitleLabel = new Label
            {
                ForeColor = Color.FromArgb(186, 200, 220),
                AutoSize = true,
                Margin = new Padding(0)
            };

            headerLeft.Controls.Add(_titleLabel, 0, 0);
            headerLeft.Controls.Add(_subtitleLabel, 0, 1);

            var headerRight = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Anchor = AnchorStyles.Right,
                Margin = new Padding(0, 4, 0, 4)
            };

            _languageLabel = new Label
            {
                ForeColor = Color.FromArgb(203, 213, 225),
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, 6, 6, 0)
            };

            _languageCombo = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Width = 110,
                Margin = new Padding(0, 2, 12, 0)
            };
            _languageCombo.Items.AddRange(new object[]
            {
                "English",
                "粵語",
                "繁體中文"
            });

            _statusBadgeLabel = new Label
            {
                ForeColor = Color.White,
                BackColor = Color.FromArgb(37, 99, 235),
                AutoSize = true,
                Padding = new Padding(14, 5, 14, 5),
                TextAlign = ContentAlignment.MiddleCenter,
                Margin = new Padding(0, 1, 0, 0)
            };

            headerRight.Controls.Add(_languageLabel);
            headerRight.Controls.Add(_languageCombo);
            headerRight.Controls.Add(_statusBadgeLabel);

            _headerPanel.Controls.Add(headerLeft, 0, 0);
            _headerPanel.Controls.Add(headerRight, 1, 0);

            // Scrollable Main Container
            _scrollContainer = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Padding = new Padding(14)
            };

            _rootStack = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                RowCount = 5,
                Margin = new Padding(0)
            };
            _rootStack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            // 1. Live Status Group
            _statusGroup = new GroupBox
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                BackColor = Color.White,
                Padding = new Padding(12, 8, 12, 10),
                Margin = new Padding(0, 0, 0, 10)
            };

            var statusGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                RowCount = 5
            };
            statusGrid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            statusGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            _enabledCheckBox = new CheckBox
            {
                AutoSize = true,
                Margin = new Padding(2, 2, 2, 8)
            };
            statusGrid.Controls.Add(_enabledCheckBox, 0, 0);
            statusGrid.SetColumnSpan(_enabledCheckBox, 2);

            _sunshineLabel = new Label { AutoSize = true, ForeColor = Color.DimGray, Margin = new Padding(2, 3, 10, 4) };
            _sunshineStatusValue = new Label { AutoSize = true, Margin = new Padding(0, 3, 2, 4) };
            _displayLabel = new Label { AutoSize = true, ForeColor = Color.DimGray, Margin = new Padding(2, 3, 10, 4) };
            _displayStatusValue = new Label { AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(0, 3, 2, 4) };
            _audioLabel = new Label { AutoSize = true, ForeColor = Color.DimGray, Margin = new Padding(2, 3, 10, 4) };
            _audioStatusValue = new Label { AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(0, 3, 2, 4) };
            _snapshotLabel = new Label { AutoSize = true, ForeColor = Color.DimGray, Margin = new Padding(2, 3, 10, 2) };
            _snapshotStatusValue = new Label { AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(0, 3, 2, 2) };

            statusGrid.Controls.Add(_sunshineLabel, 0, 1);
            statusGrid.Controls.Add(_sunshineStatusValue, 1, 1);
            statusGrid.Controls.Add(_displayLabel, 0, 2);
            statusGrid.Controls.Add(_displayStatusValue, 1, 2);
            statusGrid.Controls.Add(_audioLabel, 0, 3);
            statusGrid.Controls.Add(_audioStatusValue, 1, 3);
            statusGrid.Controls.Add(_snapshotLabel, 0, 4);
            statusGrid.Controls.Add(_snapshotStatusValue, 1, 4);

            _statusGroup.Controls.Add(statusGrid);

            // 2. Switching Rules Group
            _settingsGroup = new GroupBox
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                BackColor = Color.White,
                Padding = new Padding(12, 8, 12, 10),
                Margin = new Padding(0, 0, 0, 10)
            };

            var rulesGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 4,
                RowCount = 7
            };
            rulesGrid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            rulesGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60f));
            rulesGrid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            rulesGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40f));

            _onConnectLabel = new Label { AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(2, 6, 10, 6) };
            _connectActionCombo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill, Margin = new Padding(0, 3, 14, 5) };
            _delayLabel = new Label { AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(2, 6, 8, 6) };
            _delayNumeric = new NumericUpDown { Minimum = 0, Maximum = 15000, Increment = 100, Width = 96, Anchor = AnchorStyles.Left, Margin = new Padding(0, 3, 2, 5) };

            rulesGrid.Controls.Add(_onConnectLabel, 0, 0);
            rulesGrid.Controls.Add(_connectActionCombo, 1, 0);
            rulesGrid.Controls.Add(_delayLabel, 2, 0);
            rulesGrid.Controls.Add(_delayNumeric, 3, 0);

            _targetDisplayLabel = new Label { AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(2, 6, 10, 6) };
            _targetDisplayCombo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill, Margin = new Padding(0, 3, 2, 5) };
            rulesGrid.Controls.Add(_targetDisplayLabel, 0, 1);
            rulesGrid.Controls.Add(_targetDisplayCombo, 1, 1);
            rulesGrid.SetColumnSpan(_targetDisplayCombo, 3);

            _onDisconnectLabel = new Label { AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(2, 6, 10, 6) };
            _disconnectActionCombo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill, Margin = new Padding(0, 3, 2, 5) };
            rulesGrid.Controls.Add(_onDisconnectLabel, 0, 2);
            rulesGrid.Controls.Add(_disconnectActionCombo, 1, 2);
            rulesGrid.SetColumnSpan(_disconnectActionCombo, 3);

            _logPathLabel = new Label { AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(2, 6, 10, 6) };
            _logPathTextBox = new TextBox { Dock = DockStyle.Fill, Margin = new Padding(0, 4, 8, 5) };
            _browseLogButton = new Button { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(10, 3, 10, 3), Anchor = AnchorStyles.Left, Margin = new Padding(0, 2, 2, 4) };
            rulesGrid.Controls.Add(_logPathLabel, 0, 3);
            rulesGrid.Controls.Add(_logPathTextBox, 1, 3);
            rulesGrid.SetColumnSpan(_logPathTextBox, 2);
            rulesGrid.Controls.Add(_browseLogButton, 3, 3);

            var rulesChecksGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                RowCount = 2,
                Margin = new Padding(0, 4, 0, 4)
            };
            rulesChecksGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55f));
            rulesChecksGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45f));

            _restoreOnlyIfSwitchedCheck = new CheckBox { AutoSize = true, Margin = new Padding(2, 3, 12, 3) };
            _notificationsCheck = new CheckBox { AutoSize = true, Margin = new Padding(2, 3, 2, 3) };
            _startMinimizedCheck = new CheckBox { AutoSize = true, Margin = new Padding(2, 3, 12, 3) };
            _startWithWindowsCheck = new CheckBox { AutoSize = true, Margin = new Padding(2, 3, 2, 3) };

            rulesChecksGrid.Controls.Add(_restoreOnlyIfSwitchedCheck, 0, 0);
            rulesChecksGrid.Controls.Add(_notificationsCheck, 1, 0);
            rulesChecksGrid.Controls.Add(_startMinimizedCheck, 0, 1);
            rulesChecksGrid.Controls.Add(_startWithWindowsCheck, 1, 1);

            rulesGrid.Controls.Add(rulesChecksGrid, 0, 4);
            rulesGrid.SetColumnSpan(rulesChecksGrid, 4);

            _noteLabel = new Label
            {
                ForeColor = Color.DimGray,
                AutoSize = true,
                Margin = new Padding(2, 4, 2, 2)
            };
            rulesGrid.Controls.Add(_noteLabel, 0, 5);
            rulesGrid.SetColumnSpan(_noteLabel, 4);

            _settingsGroup.Controls.Add(rulesGrid);

            // 3. Main Screen Audio Group
            _audioGroup = new GroupBox
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                BackColor = Color.White,
                Padding = new Padding(12, 8, 12, 10),
                Margin = new Padding(0, 0, 0, 10)
            };

            var audioGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 3,
                RowCount = 4
            };
            audioGrid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            audioGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            audioGrid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            _mainAudioLabel = new Label { AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(2, 6, 10, 6) };
            _mainAudioCombo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill, Margin = new Padding(0, 3, 8, 5) };
            _switchAudioNowButton = new Button { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(10, 3, 10, 3), Anchor = AnchorStyles.Right, Margin = new Padding(0, 2, 2, 4) };

            audioGrid.Controls.Add(_mainAudioLabel, 0, 0);
            audioGrid.Controls.Add(_mainAudioCombo, 1, 0);
            audioGrid.Controls.Add(_switchAudioNowButton, 2, 0);

            var audioChecksGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                RowCount = 2,
                Margin = new Padding(0, 4, 0, 4)
            };
            audioChecksGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            audioChecksGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));

            _switchAudioOnStartupCheck = new CheckBox { AutoSize = true, Margin = new Padding(2, 3, 12, 3) };
            _switchAudioOnMainScreenCheck = new CheckBox { AutoSize = true, Margin = new Padding(2, 3, 2, 3) };
            _switchAudioOnWakeCheck = new CheckBox { AutoSize = true, Margin = new Padding(2, 3, 12, 3) };

            audioChecksGrid.Controls.Add(_switchAudioOnStartupCheck, 0, 0);
            audioChecksGrid.Controls.Add(_switchAudioOnMainScreenCheck, 1, 0);
            audioChecksGrid.Controls.Add(_switchAudioOnWakeCheck, 0, 1);
            audioChecksGrid.SetColumnSpan(_switchAudioOnWakeCheck, 2);

            audioGrid.Controls.Add(audioChecksGrid, 0, 1);
            audioGrid.SetColumnSpan(audioChecksGrid, 3);

            var volumeRow = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                Margin = new Padding(0, 2, 0, 0)
            };
            _setVolumeCheck = new CheckBox { AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(2, 5, 8, 2) };
            _volumeNumeric = new NumericUpDown { Minimum = 0, Maximum = 100, Increment = 5, Width = 75, Margin = new Padding(0, 2, 2, 2) };
            volumeRow.Controls.Add(_setVolumeCheck);
            volumeRow.Controls.Add(_volumeNumeric);

            audioGrid.Controls.Add(volumeRow, 0, 2);
            audioGrid.SetColumnSpan(volumeRow, 3);

            _audioGroup.Controls.Add(audioGrid);

            // 4. Actions Flow Row (wraps cleanly when window shrinks or font grows)
            _actionsPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                Margin = new Padding(0, 0, 0, 10)
            };

            _switchNowButton = new Button { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(10, 5, 10, 5), Margin = new Padding(0, 2, 8, 4) };
            _restoreNowButton = new Button { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(10, 5, 10, 5), Margin = new Padding(0, 2, 8, 4) };
            _refreshDisplaysButton = new Button { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(10, 5, 10, 5), Margin = new Padding(0, 2, 8, 4) };
            _minimizeTrayButton = new Button { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(10, 5, 10, 5), Margin = new Padding(0, 2, 8, 4) };
            _exitButton = new Button { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(10, 5, 10, 5), Margin = new Padding(0, 2, 0, 4) };

            _actionsPanel.Controls.AddRange(new Control[]
            {
                _switchNowButton, _restoreNowButton, _refreshDisplaysButton, _minimizeTrayButton, _exitButton
            });

            // 5. Activity Log Group
            _logGroup = new GroupBox
            {
                Dock = DockStyle.Top,
                Height = 148,
                BackColor = Color.White,
                Padding = new Padding(12, 8, 12, 10),
                Margin = new Padding(0)
            };

            var logLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2
            };
            logLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            logLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            logLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            _activityLogBox = new TextBox
            {
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = Color.FromArgb(250, 250, 252),
                Dock = DockStyle.Fill,
                Margin = new Padding(2, 2, 2, 6)
            };

            var clearWrap = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.RightToLeft,
                Margin = new Padding(0)
            };
            _clearLogButton = new Button
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(10, 3, 10, 3),
                Margin = new Padding(0)
            };
            clearWrap.Controls.Add(_clearLogButton);

            logLayout.Controls.Add(_activityLogBox, 0, 0);
            logLayout.Controls.Add(clearWrap, 0, 1);
            _logGroup.Controls.Add(logLayout);

            _rootStack.Controls.Add(_statusGroup, 0, 0);
            _rootStack.Controls.Add(_settingsGroup, 0, 1);
            _rootStack.Controls.Add(_audioGroup, 0, 2);
            _rootStack.Controls.Add(_actionsPanel, 0, 3);
            _rootStack.Controls.Add(_logGroup, 0, 4);

            _scrollContainer.Controls.Add(_rootStack);
            Controls.Add(_scrollContainer);
            Controls.Add(_headerPanel);

            // System Tray Icon & Context Menu
            _trayMenu = new ContextMenuStrip();
            _trayStatusItem = new ToolStripMenuItem("Status") { Enabled = false };
            _trayEnabledItem = new ToolStripMenuItem("Auto-Switch") { CheckOnClick = true };
            _traySwitchNowItem = new ToolStripMenuItem("Switch");
            _trayRestoreNowItem = new ToolStripMenuItem("Restore");
            _trayAudioNowItem = new ToolStripMenuItem("Audio");
            _trayOpenItem = new ToolStripMenuItem("Open");
            _trayExitItem = new ToolStripMenuItem("Exit");

            _trayMenu.Items.AddRange(new ToolStripItem[]
            {
                _trayStatusItem,
                new ToolStripSeparator(),
                _trayEnabledItem,
                _traySwitchNowItem,
                _trayRestoreNowItem,
                _trayAudioNowItem,
                new ToolStripSeparator(),
                _trayOpenItem,
                _trayExitItem
            });

            _trayIcon = new NotifyIcon
            {
                Visible = true,
                Text = "Sunshine Display Switcher",
                ContextMenuStrip = _trayMenu
            };

            _traySwitchNowItem.Click += delegate { PerformManualConnectSwitch(); };
            _trayRestoreNowItem.Click += delegate { PerformManualRestore(); };
            _trayAudioNowItem.Click += delegate { ScheduleMainAudioSwitch("ReasonManual"); };
            _trayOpenItem.Click += delegate { RestoreWindowFromTray(); };
            _trayExitItem.Click += delegate { ExitApplication(); };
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

            _languageCombo.SelectedIndexChanged += LanguageCombo_SelectedIndexChanged;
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
            _switchAudioNowButton.Click += delegate { ScheduleMainAudioSwitch("ReasonManual"); };
            _switchNowButton.Click += delegate { PerformManualConnectSwitch(); };
            _restoreNowButton.Click += delegate { PerformManualRestore(); };
            _refreshDisplaysButton.Click += delegate { RefreshDisplaysAndStatus(); AppendLog(T("LogRefreshed")); };
            _minimizeTrayButton.Click += delegate { HideToTray(); };
            _exitButton.Click += delegate { ExitApplication(); };
            _clearLogButton.Click += delegate { _activityLogBox.Clear(); };

            _trayIcon.DoubleClick += delegate { RestoreWindowFromTray(); };
            ResizeBegin += delegate { _isUserResizing = true; };
            ResizeEnd += delegate { _isUserResizing = false; ApplyResponsiveResize(); };
            SizeChanged += MainForm_SizeChanged;

            SystemEvents.DisplaySettingsChanged += SystemEvents_DisplaySettingsChanged;
            SystemEvents.PowerModeChanged += SystemEvents_PowerModeChanged;
            FormClosing += MainForm_FormClosing;
        }

        private void MainForm_SizeChanged(object sender, EventArgs e)
        {
            if (WindowState == FormWindowState.Minimized || IsDisposed) return;
            if (_isUserResizing) return;
            ApplyResponsiveResize();
        }

        private void ApplyResponsiveResize()
        {
            if (WindowState == FormWindowState.Minimized || IsDisposed) return;

            float wScale = ClientSize.Width / BaseWidth;
            float hScale = ClientSize.Height / BaseHeight;
            float targetScale = Math.Max(0.86f, Math.Min(1.75f, Math.Min(wScale, hScale * 1.04f)));

            if (Math.Abs(targetScale - _currentFontScale) >= 0.04f)
            {
                _currentFontScale = targetScale;
                ApplyFontScale();
            }
            else
            {
                UpdateDynamicLabelWrappingAndLogHeight();
            }
        }

        private void ApplyLanguageAndScale(bool updateComboItems)
        {
            _updatingUi = true;
            SuspendLayout();
            try
            {
                Text = T("AppTitle");
                _titleLabel.Text = T("AppTitle");
                _subtitleLabel.Text = T("AppSubtitle");
                _languageLabel.Text = T("LanguageLabel");

                _statusGroup.Text = T("GroupStatus");
                _enabledCheckBox.Text = T("EnableAutoSwitch");
                _sunshineLabel.Text = T("LabelSunshine");
                _displayLabel.Text = T("LabelDisplay");
                _audioLabel.Text = T("LabelAudio");
                _snapshotLabel.Text = T("LabelSnapshot");

                _settingsGroup.Text = T("GroupRules");
                _onConnectLabel.Text = T("LabelOnConnect");
                _delayLabel.Text = T("LabelDelay");
                _targetDisplayLabel.Text = T("LabelTargetDisplay");
                _onDisconnectLabel.Text = T("LabelOnDisconnect");
                _logPathLabel.Text = T("LabelLogPath");
                _browseLogButton.Text = T("Browse");
                _restoreOnlyIfSwitchedCheck.Text = T("RestoreOnlyIfSwitched");
                _notificationsCheck.Text = T("ShowNotifications");
                _startMinimizedCheck.Text = T("StartMinimized");
                _startWithWindowsCheck.Text = T("StartWithWindows");
                _noteLabel.Text = T("TrayTip");

                _audioGroup.Text = T("GroupAudio");
                _mainAudioLabel.Text = T("LabelMainAudio");
                _switchAudioNowButton.Text = T("SwitchAudioNow");
                _switchAudioOnStartupCheck.Text = T("SwitchAudioStartup");
                _switchAudioOnMainScreenCheck.Text = T("SwitchAudioMainScreen");
                _switchAudioOnWakeCheck.Text = T("SwitchAudioWake");
                _setVolumeCheck.Text = T("SetVolume");

                _switchNowButton.Text = T("BtnTestSwitch");
                _restoreNowButton.Text = T("BtnTestRestore");
                _refreshDisplaysButton.Text = T("BtnRefresh");
                _minimizeTrayButton.Text = T("BtnHideTray");
                _exitButton.Text = T("BtnExit");

                _logGroup.Text = T("GroupLog");
                _clearLogButton.Text = T("BtnClearLog");

                _trayEnabledItem.Text = T("TrayAutoSwitchEnabled");
                _traySwitchNowItem.Text = T("TraySwitchNow");
                _trayRestoreNowItem.Text = T("TrayRestoreNow");
                _trayAudioNowItem.Text = T("TrayAudioNow");
                _trayOpenItem.Text = T("TrayOpen");
                _trayExitItem.Text = T("TrayExit");

                if (updateComboItems)
                {
                    int connIdx = Math.Max(0, Math.Min(2, (int)_settings.OnConnect));
                    _connectActionCombo.Items.Clear();
                    _connectActionCombo.Items.AddRange(new object[]
                    {
                        T("ConnectSecondOnly"),
                        T("ConnectExtend"),
                        T("ConnectSpecific")
                    });
                    _connectActionCombo.SelectedIndex = connIdx;

                    int discIdx = Math.Max(0, Math.Min(2, (int)_settings.OnDisconnect));
                    _disconnectActionCombo.Items.Clear();
                    _disconnectActionCombo.Items.AddRange(new object[]
                    {
                        T("DisconnectRestore"),
                        T("DisconnectPcOnly"),
                        T("DisconnectExtend")
                    });
                    _disconnectActionCombo.SelectedIndex = discIdx;
                }

                ApplyFontScale();
            }
            finally
            {
                ResumeLayout(true);
                _updatingUi = false;
            }
        }

        private Font GetCachedFont(string family, float sizePt, FontStyle style)
        {
            float rounded = (float)Math.Round(sizePt * 4f) / 4f;
            string key = family + "|" + rounded.ToString("0.00") + "|" + (int)style;
            Font font;
            if (!_fontCache.TryGetValue(key, out font))
            {
                font = new Font(family, rounded, style);
                _fontCache[key] = font;
            }
            return font;
        }

        private void ApplyFontScale()
        {
            string family = Localization.GetFontFamily(_language);
            float s = _currentFontScale;

            Font newBody = GetCachedFont(family, 9.5f * s, FontStyle.Regular);
            Font newBold = GetCachedFont(family, 9.5f * s, FontStyle.Bold);
            Font newTitle = GetCachedFont(family, 13.5f * s, FontStyle.Bold);
            Font newSubtitle = GetCachedFont(family, 8.75f * s, FontStyle.Regular);
            Font newSmall = GetCachedFont(family, 8.5f * s, FontStyle.Regular);
            Font newMono = GetCachedFont("Consolas", 8.75f * s, FontStyle.Regular);

            SuspendLayout();
            try
            {
                Font = newBody;
                _titleLabel.Font = newTitle;
                _subtitleLabel.Font = newSubtitle;
                _languageLabel.Font = newSubtitle;
                _languageCombo.Font = newSubtitle;
                _languageCombo.Width = Math.Max(105, (int)(118 * s));
                _statusBadgeLabel.Font = newBold;

                _enabledCheckBox.Font = newBold;
                _noteLabel.Font = newSmall;
                _activityLogBox.Font = newMono;
                _trayOpenItem.Font = newBold;

                _delayNumeric.Width = Math.Max(88, (int)(98 * s));
                _volumeNumeric.Width = Math.Max(68, (int)(76 * s));

                UpdateDynamicLabelWrappingAndLogHeight();
            }
            finally
            {
                ResumeLayout(true);
            }
        }

        private void UpdateDynamicLabelWrappingAndLogHeight()
        {
            int maxWrap = Math.Max(260, ClientSize.Width - 190);
            _subtitleLabel.MaximumSize = new Size(Math.Max(220, ClientSize.Width - 360), 0);
            _noteLabel.MaximumSize = new Size(Math.Max(280, ClientSize.Width - 80), 0);
            _displayStatusValue.MaximumSize = new Size(maxWrap, 0);
            _audioStatusValue.MaximumSize = new Size(maxWrap, 0);
            _snapshotStatusValue.MaximumSize = new Size(maxWrap, 0);

            int scaledMinLog = (int)(140 * _currentFontScale);
            int remaining = ClientSize.Height - _headerPanel.Height - _statusGroup.Height - _settingsGroup.Height - _audioGroup.Height - _actionsPanel.Height - 72;
            _logGroup.Height = Math.Max(scaledMinLog, remaining);
        }

        private void DisposeManagedFonts()
        {
            foreach (var kv in _fontCache)
            {
                kv.Value.Dispose();
            }
            _fontCache.Clear();
        }

        private void LanguageCombo_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_updatingUi) return;

            _language = (AppLanguage)Math.Max(0, Math.Min(2, _languageCombo.SelectedIndex));
            _settings.Language = Localization.ToCode(_language);
            _settings.Save();

            ApplyLanguageAndScale(true);
            RefreshDisplaysAndStatus();
        }

        private void LoadSettingsIntoUi()
        {
            _updatingUi = true;
            try
            {
                _languageCombo.SelectedIndex = Math.Max(0, Math.Min(2, (int)_language));
                _enabledCheckBox.Checked = _settings.Enabled;
                _trayEnabledItem.Checked = _settings.Enabled;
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
            if (_connectActionCombo.SelectedIndex >= 0)
            {
                _settings.OnConnect = (ConnectAction)_connectActionCombo.SelectedIndex;
            }
            if (_disconnectActionCombo.SelectedIndex >= 0)
            {
                _settings.OnDisconnect = (DisconnectAction)_disconnectActionCombo.SelectedIndex;
            }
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
                    ? T("LogStartupEnabled")
                    : T("LogStartupDisabled"));
            }
            catch (Exception ex)
            {
                AppendLog(T("LogStartupFailed") + ex.Message);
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
                AppendLog(T("LogPathUpdated") + newPath);
                RefreshDisplaysAndStatus();
            }
        }

        private void BrowseLogButton_Click(object sender, EventArgs e)
        {
            using (var dlg = new OpenFileDialog())
            {
                dlg.Title = T("DialogSelectLog");
                dlg.Filter = T("DialogLogFilter");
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
            AppendLog(T("LogConnected"));
            UpdateStatusVisuals();

            if (!_settings.Enabled)
            {
                AppendLog(T("LogPausedSkipSwitch"));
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
            AppendLog(T("LogDisconnected"));
            UpdateStatusVisuals();

            if (!_settings.Enabled)
            {
                AppendLog(T("LogPausedSkipRestore"));
                return;
            }

            if (_settings.RestoreOnlyIfSwitched && !_switchedForCurrentSession)
            {
                AppendLog(T("LogNoActiveSwitch"));
                return;
            }

            ExecuteDisconnectRestore(false);
        }

        private void Monitor_LogResetDetected(object sender, EventArgs e)
        {
            _delayedConnectTimer.Stop();
            AppendLog(T("LogReset"));
            if (_settings.Enabled && _switchedForCurrentSession)
            {
                AppendLog(T("LogResetRestore"));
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
            if (!_switchedForCurrentSession || _activeSnapshot == null)
            {
                _activeSnapshot = DisplayManager.CaptureSnapshot();
                AppSettings.SaveSnapshot(_activeSnapshot);
                AppendLog(T("LogSnapshotSaved") + _activeSnapshot.Summary);
            }

            var result = DisplayManager.ApplyConnectAction(_settings.OnConnect, _settings.TargetDisplayDevicePath);
            AppendLog((isManual ? "[Manual] " : "[Auto] ") + result.Message);

            if (result.Success)
            {
                _switchedForCurrentSession = true;
                ShowTrayNotification(T("NotifySwitchedTitle"), result.Message, ToolTipIcon.Info);
            }
            else
            {
                ShowTrayNotification(T("NotifySwitchFailTitle"), result.Message, ToolTipIcon.Warning);
            }

            RefreshDisplaysAndStatus();
        }

        private void ExecuteDisconnectRestore(bool isManual)
        {
            if (_settings.OnDisconnect == DisconnectAction.RestorePrevious && _activeSnapshot == null)
            {
                AppendLog((isManual ? "[Manual] " : "[Auto] ") + T("LogNoSnapshot"));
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
                ShowTrayNotification(T("NotifyRestoredTitle"), result.Message, ToolTipIcon.Info);

                if (_settings.SwitchAudioOnMainScreen)
                {
                    ScheduleMainAudioSwitch("ReasonMainScreen");
                }
            }
            else
            {
                ShowTrayNotification(T("NotifyRestoreFailTitle"), result.Message, ToolTipIcon.Warning);
            }

            RefreshDisplaysAndStatus();
        }

        private void ScheduleMainAudioSwitch(string reasonKey)
        {
            if (_audioRetryTimer != null)
            {
                _audioRetryTimer.Stop();
            }

            _audioRetryAttempts = 0;
            _audioRetryReasonKey = reasonKey;

            if (!TrySwitchMainAudioOnce(reasonKey))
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
            if (TrySwitchMainAudioOnce(_audioRetryReasonKey) || _audioRetryAttempts >= 16)
            {
                _audioRetryTimer.Stop();
                if (_audioRetryAttempts >= 16)
                {
                    AppendLog(string.Format(T("LogAudioTimeout"), T(_audioRetryReasonKey), _settings.MainAudioDeviceName));
                }
            }
        }

        private bool TrySwitchMainAudioOnce(string reasonKey)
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
                AppendLog("[" + T(reasonKey) + "] " + res.Message);
                RefreshAudioStatusAndCombo();
                return true;
            }

            if (!res.DeviceNotReady)
            {
                AppendLog("[" + T(reasonKey) + "] " + res.Message);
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

            AppendLog(string.Format(T("LogWake"), source));
            RefreshDisplaysAndStatus();

            if (_settings.SwitchAudioOnWake && !_monitor.IsSessionActive)
            {
                ScheduleMainAudioSwitch("ReasonWake");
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
                    ScheduleMainAudioSwitch("ReasonSwitchedMain");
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

            string dispText = Localization.FormatTopology(_language, topo);
            if (activeSummaries.Count > 0)
            {
                dispText += " - " + string.Join(", ", activeSummaries.ToArray());
            }
            dispText += " [" + string.Format(T("DetectedCount"), displays.Count) + "]";
            _displayStatusValue.Text = dispText;

            _snapshotStatusValue.Text = _activeSnapshot != null
                ? _activeSnapshot.Summary
                : T("SnapshotNone");

            RefreshAudioStatusAndCombo();
            UpdateStatusVisuals();
            UpdateDynamicLabelWrappingAndLogHeight();
        }

        private void RefreshAudioStatusAndCombo()
        {
            var audioDevices = AudioManager.GetActivePlaybackDevices();
            var currentDefault = AudioManager.GetDefaultPlaybackDevice();
            _audioStatusValue.Text = currentDefault != null
                ? currentDefault.FriendlyName
                : T("NoPlayback");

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
            string logState = sunStatus.LogFileExists ? T("LogOk") : T("LogMissing");
            _sunshineStatusValue.Text = sunStatus.ServiceStatusText + " | " + logState;

            TrayVisualState visualState;
            string badgeText;
            Color badgeColor;

            if (!_settings.Enabled)
            {
                visualState = TrayVisualState.Paused;
                badgeText = T("BadgePaused");
                badgeColor = Color.FromArgb(100, 116, 139);
            }
            else if (_monitor.IsSessionActive)
            {
                visualState = TrayVisualState.StreamingActive;
                badgeText = T("BadgeStreaming");
                badgeColor = Color.FromArgb(16, 185, 129);
            }
            else
            {
                visualState = TrayVisualState.IdleEnabled;
                badgeText = T("BadgeIdle");
                badgeColor = Color.FromArgb(37, 99, 235);
            }

            _statusBadgeLabel.Text = badgeText;
            _statusBadgeLabel.BackColor = badgeColor;
            _trayStatusItem.Text = T("TrayStatusPrefix") + badgeText + (_switchedForCurrentSession ? T("TraySecondScreenActive") : "");
            string fullTooltip = T("AppTitle") + " (" + badgeText + ")";
            _trayIcon.Text = fullTooltip.Length > 63 ? fullTooltip.Substring(0, 63) : fullTooltip;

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
                    T("AppTitle"),
                    T("TrayStillRunning"),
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
            DisposeManagedFonts();
        }

        private void ExitApplication()
        {
            _allowClose = true;
            Close();
            Application.Exit();
        }
    }
}
