using MC2RobotIntegration31.Models;
using MC2RobotIntegration31.Services;
namespace MC2RobotIntegration31.Forms;

public sealed class MainForm : Form
{
    private readonly AppPaths _paths = new();
    private readonly AppState _state = new();
    private readonly SettingsService _settings = new();
    private readonly StatusFileService _status = new();
    private readonly LogBuffer _udpLog = new();
    private readonly LogBuffer _tcpLog = new();
    private readonly UdpService _udp = new();
    private readonly TcpService _tcp = new();
    private FileSystemWatcher? _watcher;
    private CommForm? _comm;
    private Label statusLabel = null!, robotLabel = null!, totalLabel = null!, visualInfoLabel = null!, b1Big = null!, b1Unit = null!, b2Big = null!, b2Unit = null!, b3Big = null!, b3Unit = null!;
    private Panel robotLight = null!, trayCanvas = null!, legendPlaced = null!, legendInitial = null!, legendBatch = null!, legendSpacer = null!, legendEmpty = null!;
    private FlowLayoutPanel _mainPanel = null!;
    private GroupBox visualGroup = null!;
    private ComboBox trayCombo = null!;
    private Button confirmTray = null!, openCommTop = null!, openCommBottom = null!, simDone = null!, hideTrayButton = null!;
    private TextBox initialBox = null!, batch1Box = null!, batch2Box = null!, batch3Box = null!;
    private Button minusInitial = null!, plusInitial = null!, b10_1 = null!, b15_1 = null!, b20_1 = null!, b30_1 = null!, bm1 = null!, bp1 = null!, lock1 = null!, b10_2 = null!, b15_2 = null!, b20_2 = null!, b30_2 = null!, bm2 = null!, bp2 = null!, lock2 = null!, b10_3 = null!, b15_3 = null!, b20_3 = null!, b30_3 = null!, bm3 = null!, bp3 = null!, lock3 = null!;
    private GroupBox batch2Group = null!, batch3Group = null!;
    private bool _suppressTrayChange;
    public MainForm() { Text = "MC2-Robot Integration V3.1"; StartPosition = FormStartPosition.CenterScreen; Size = new Size(820, 1180); BuildUi(); HookServices(); LoadSettingsDefaults(); ResetForNewTrayChoice(false); WriteStatus(); StartWatcher(); UpdateUi(false); FormClosing += (_, _) => { try { _watcher?.Dispose(); } catch { } _udp.Stop(); _tcp.Stop(); }; }
    private void BuildUi()
    {
        // root panel to center content (enable auto-scroll so large content gets scrollbars)
        var root = new Panel { Dock = DockStyle.Fill, BackColor = BackColor, AutoScroll = true };
        Controls.Add(root);

        _mainPanel = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Padding = new Padding(12)
        };

        // Header
        var head = new TableLayoutPanel { Width = 760, Height = 80, ColumnCount = 2 }; head.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50)); head.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        statusLabel = new Label { Text = "🔴 UNLOCKED - CONFIRM TRAY", AutoSize = true, Font = new Font("Arial", 14, FontStyle.Bold) };
        head.Controls.Add(statusLabel, 0, 0);
        var rp = new FlowLayoutPanel { AutoSize = true };
        robotLight = new Panel { Width = 14, Height = 14, BackColor = Color.Red, Margin = new Padding(0, 3, 6, 0) };
        robotLabel = new Label { Text = "Robot Disconnected", AutoSize = true, Font = new Font("Arial", 10, FontStyle.Bold), ForeColor = Color.Red };
        rp.Controls.Add(robotLight); rp.Controls.Add(robotLabel);
        head.Controls.Add(rp, 1, 0);
        openCommTop = new Button { Text = "OPEN COMM WINDOW", Width = 180, Height = 32 };
        openCommTop.Click += (_, _) => OpenComm();
        head.Controls.Add(openCommTop, 0, 1); head.SetColumnSpan(openCommTop, 2);
        _mainPanel.Controls.Add(head);

        // Tray selector
        var tray = new Panel { Width = 760, Height = 100 };
        tray.Controls.Add(new Label { Text = "How many batches to fit in tray", AutoSize = true, Location = new Point(240, 10) });
        trayCombo = new ComboBox { Location = new Point(260, 35), Width = 80, DropDownStyle = ComboBoxStyle.DropDownList };
        trayCombo.Items.AddRange(new object[] { 1, 2, 3 }); trayCombo.SelectedIndex = 0; trayCombo.SelectedIndexChanged += (_, _) => TrayChanged();
        confirmTray = new Button { Text = "CONFIRM", Location = new Point(360, 34), Width = 100 };
        confirmTray.Click += (_, _) => ConfirmTray(); tray.Controls.Add(trayCombo); tray.Controls.Add(confirmTray);
        _mainPanel.Controls.Add(tray);

        // Total label
        totalLabel = new Label { Text = "0 Molds Total", AutoSize = true, Font = new Font("Arial", 20), Width = 760, TextAlign = ContentAlignment.MiddleCenter };
        _mainPanel.Controls.Add(totalLabel);

        // Persistent hide/show button (kept outside the collapsible visual group so it's always accessible)
        hideTrayButton = new Button { Text = "Hide Tray", Width = 100, Height = 28, Anchor = AnchorStyles.Top | AnchorStyles.Right };
        hideTrayButton.Click += (_, _) => { _state.TrayHidden = !_state.TrayHidden; UpdateUi(false); };
        // add to root (so it's always reachable, even when visualGroup is collapsed)
        root.Controls.Add(hideTrayButton);
        // position it top-right with a margin (respect auto-scroll offset)
        hideTrayButton.Location = new Point(root.ClientSize.Width - hideTrayButton.Width - 24 + root.AutoScrollPosition.X, 18 + root.AutoScrollPosition.Y);
        hideTrayButton.BringToFront();

        // Visual group (collapsible)
        visualGroup = new GroupBox { Text = "Placed Illustration", Width = 760, Height = 270 };
        visualInfoLabel = new Label { Text = "Placed: 0 / 0   Initial: 0   Capacity Left: 30", AutoSize = false, Width = 720, Height = 25, Location = new Point(18, 28), TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Arial", 10, FontStyle.Bold) };
        trayCanvas = new Panel { Width = 340, Height = 150, Location = new Point(210, 55), BorderStyle = BorderStyle.FixedSingle, BackColor = Color.White };
        trayCanvas.Paint += TrayCanvas_Paint;
        legendPlaced = CreateLegend(Color.FromArgb(136, 201, 127), "Placed", 40, 215);
        legendInitial = CreateLegend(Color.CornflowerBlue, "Initial", 250, 215);
        legendBatch = CreateLegend(Color.FromArgb(240, 215, 106), "Batch", 460, 215);
        legendSpacer = CreateLegend(Color.White, "Spacer", 40, 240);
        legendEmpty = CreateLegend(Color.LightGray, "Empty", 250, 240);
        visualGroup.Controls.Add(visualInfoLabel); visualGroup.Controls.Add(trayCanvas); visualGroup.Controls.Add(legendPlaced); visualGroup.Controls.Add(legendInitial); visualGroup.Controls.Add(legendBatch); visualGroup.Controls.Add(legendSpacer); visualGroup.Controls.Add(legendEmpty);
        _mainPanel.Controls.Add(visualGroup);

        // Batches
        _mainPanel.Controls.Add(BuildBatch1()); batch2Group = BuildBatch2(); _mainPanel.Controls.Add(batch2Group); batch3Group = BuildBatch3(); _mainPanel.Controls.Add(batch3Group);

        var bottom = new Panel { Width = 760, Height = 50 };
        simDone = new Button { Text = "SIMULATE Done_Right (Robot)", Width = 260, Height = 34, Location = new Point(140, 8) };
        simDone.Click += (_, _) => { _state.Done = 1; UnlockCycle(); };
        openCommBottom = new Button { Text = "OPEN COMM WINDOW", Width = 180, Height = 34, Location = new Point(430, 8) };
        openCommBottom.Click += (_, _) => OpenComm();
        bottom.Controls.Add(simDone); bottom.Controls.Add(openCommBottom);
        _mainPanel.Controls.Add(bottom);

        // add panel to root and center
        root.Controls.Add(_mainPanel);
        Resize += (_, _) => RecenterFlowChildren();
        Shown += (_, _) => RecenterFlowChildren();
        RecenterFlowChildren();
    }
    private Panel CreateLegend(Color color, string text, int x, int y) { var p = new Panel { Width = 180, Height = 28, Location = new Point(x, y) }; var s = new Panel { Width = 20, Height = 14, BackColor = color, BorderStyle = BorderStyle.FixedSingle, Location = new Point(0, 6) }; var l = new Label { Text = text, AutoSize = true, Location = new Point(28, 6) }; p.Controls.Add(s); p.Controls.Add(l); return p; }
    private TableLayoutPanel BuildBatchPanelCommon() { var p = new TableLayoutPanel { Width = 700, Height = 190, Location = new Point(20, 25), ColumnCount = 4, RowCount = 6 }; for (int i = 0; i < 4; i++) p.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f)); for (int i = 0; i < 6; i++) p.RowStyles.Add(new RowStyle(SizeType.Absolute, 28)); return p; }
    private TableLayoutPanel BuildBatchPanelSimple() { var p = new TableLayoutPanel { Width = 700, Height = 145, Location = new Point(20, 25), ColumnCount = 4, RowCount = 4 }; for (int i = 0; i < 4; i++) p.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f)); for (int i = 0; i < 4; i++) p.RowStyles.Add(new RowStyle(SizeType.Absolute, 30)); return p; }
    private GroupBox BuildBatch1()
    {
        var g = new GroupBox { Text = "Batch 1 Mold Count", Width = 760, Height = 240 };
        var host = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0) };
        var main = new TableLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 5,
            RowCount = 5,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        main.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 68));
        main.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 68));
        main.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92));
        main.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 68));
        main.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 68));
        for (int i = 0; i < 5; i++) main.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var initialLabel = new Label { Text = "Initial", AutoSize = false, Width = 92, Height = 22, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Arial", 10, FontStyle.Bold), Anchor = AnchorStyles.None, Margin = new Padding(2) };
        main.Controls.Add(initialLabel, 2, 0);

        minusInitial = new Button { Text = "-", Width = 56, Height = 28, Anchor = AnchorStyles.None, Margin = new Padding(2) };
        minusInitial.Click += (_, _) => ChangeInitial(-1);
        initialBox = new TextBox { Text = "0", Width = 82, ReadOnly = true, TextAlign = HorizontalAlignment.Center, Height = 28, Anchor = AnchorStyles.None, Margin = new Padding(2) };
        initialBox.Click += (_, _) => OpenPad(FieldKind.Initial);
        plusInitial = new Button { Text = "+", Width = 56, Height = 28, Anchor = AnchorStyles.None, Margin = new Padding(2) };
        plusInitial.Click += (_, _) => ChangeInitial(1);
        main.Controls.Add(minusInitial, 1, 1);
        main.Controls.Add(initialBox, 2, 1);
        main.Controls.Add(plusInitial, 3, 1);

        b10_1 = new Button { Text = "10", Width = 56, Height = 28, Anchor = AnchorStyles.None, Margin = new Padding(2) }; b10_1.Click += (_, _) => SetBatch1(10);
        b15_1 = new Button { Text = "15", Width = 56, Height = 28, Anchor = AnchorStyles.None, Margin = new Padding(2) }; b15_1.Click += (_, _) => SetBatch1(15);
        var countLabel = new Label { Text = "Count", AutoSize = false, Width = 92, Height = 22, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Arial", 10, FontStyle.Bold), Anchor = AnchorStyles.None, Margin = new Padding(2) };
        b20_1 = new Button { Text = "20", Width = 56, Height = 28, Anchor = AnchorStyles.None, Margin = new Padding(2) }; b20_1.Click += (_, _) => SetBatch1(20);
        b30_1 = new Button { Text = "30", Width = 56, Height = 28, Anchor = AnchorStyles.None, Margin = new Padding(2) }; b30_1.Click += (_, _) => SetBatch1(30);
        main.Controls.Add(b10_1, 0, 2);
        main.Controls.Add(b15_1, 1, 2);
        main.Controls.Add(countLabel, 2, 2);
        main.Controls.Add(b20_1, 3, 2);
        main.Controls.Add(b30_1, 4, 2);

        bm1 = new Button { Text = "-", Width = 56, Height = 28, Anchor = AnchorStyles.None, Margin = new Padding(2) }; bm1.Click += (_, _) => ChangeBatch1(-1);
        batch1Box = new TextBox { Text = "0", Width = 82, ReadOnly = true, TextAlign = HorizontalAlignment.Center, Height = 28, Anchor = AnchorStyles.None, Margin = new Padding(2) }; batch1Box.Click += (_, _) => OpenPad(FieldKind.Batch1);
        bp1 = new Button { Text = "+", Width = 56, Height = 28, Anchor = AnchorStyles.None, Margin = new Padding(2) }; bp1.Click += (_, _) => ChangeBatch1(1);
        main.Controls.Add(bm1, 1, 3);
        main.Controls.Add(batch1Box, 2, 3);
        main.Controls.Add(bp1, 3, 3);

        b1Big = new Label
        {
            Text = "0",
            AutoSize = false,
            Width = 82,
            Height = 36,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Arial", 24, FontStyle.Bold),
            Visible = false,
            Anchor = AnchorStyles.None,
            Margin = new Padding(2)
        };
        b1Unit = new Label
        {
            Text = "",
            AutoSize = true,
            Font = new Font("Arial", 9),
            Visible = false,
            Anchor = AnchorStyles.None,
            Margin = new Padding(2)
        };
        main.Controls.Add(b1Big, 2, 3);
        main.Controls.Add(b1Unit, 2, 3);
        b1Big.BringToFront();

        lock1 = new Button { Text = "LOCK BATCH 1", Width = 156, Height = 32, Anchor = AnchorStyles.None, Margin = new Padding(2, 10, 2, 2) };
        lock1.Click += (_, _) => LockBatch1();
        main.Controls.Add(lock1, 1, 4);
        main.SetColumnSpan(lock1, 3);

        void Recenter() => main.Location = new Point(Math.Max((host.ClientSize.Width - main.PreferredSize.Width) / 2, 0), 14);
        host.Resize += (_, _) => Recenter();
        host.Controls.Add(main);
        g.Controls.Add(host);
        Recenter();
        return g;
    }

    private GroupBox BuildBatch2()
    {
        var g = new GroupBox { Text = "Batch 2 Mold Count", Width = 760, Height = 205 };
        var host = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0) };
        var main = new TableLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 5,
            RowCount = 3,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        main.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 68));
        main.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 68));
        main.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92));
        main.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 68));
        main.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 68));
        for (int i = 0; i < 3; i++) main.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        b10_2 = new Button { Text = "10", Width = 56, Height = 28, Anchor = AnchorStyles.None, Margin = new Padding(2) }; b10_2.Click += (_, _) => SetBatch2(10);
        b15_2 = new Button { Text = "15", Width = 56, Height = 28, Anchor = AnchorStyles.None, Margin = new Padding(2) }; b15_2.Click += (_, _) => SetBatch2(15);
        b20_2 = new Button { Text = "20", Width = 56, Height = 28, Anchor = AnchorStyles.None, Margin = new Padding(2) }; b20_2.Click += (_, _) => SetBatch2(20);
        b30_2 = new Button { Text = "30", Width = 56, Height = 28, Anchor = AnchorStyles.None, Margin = new Padding(2) }; b30_2.Click += (_, _) => SetBatch2(30);
        var countLabel2 = new Label { Text = "Count", AutoSize = false, Width = 92, Height = 22, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Arial", 10, FontStyle.Bold), Anchor = AnchorStyles.None, Margin = new Padding(2) };
        main.Controls.Add(b10_2, 0, 0);
        main.Controls.Add(b15_2, 1, 0);
        main.Controls.Add(countLabel2, 2, 0);
        main.Controls.Add(b20_2, 3, 0);
        main.Controls.Add(b30_2, 4, 0);

        bm2 = new Button { Text = "-", Width = 56, Height = 28, Anchor = AnchorStyles.None, Margin = new Padding(2) }; bm2.Click += (_, _) => ChangeBatch2(-1);
        batch2Box = new TextBox { Text = "0", Width = 82, ReadOnly = true, TextAlign = HorizontalAlignment.Center, Height = 28, Anchor = AnchorStyles.None, Margin = new Padding(2) }; batch2Box.Click += (_, _) => OpenPad(FieldKind.Batch2);
        bp2 = new Button { Text = "+", Width = 56, Height = 28, Anchor = AnchorStyles.None, Margin = new Padding(2) }; bp2.Click += (_, _) => ChangeBatch2(1);
        main.Controls.Add(bm2, 1, 1);
        main.Controls.Add(batch2Box, 2, 1);
        main.Controls.Add(bp2, 3, 1);

        b2Big = new Label
        {
            Text = "0",
            AutoSize = false,
            Width = 82,
            Height = 36,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Arial", 24, FontStyle.Bold),
            Visible = false,
            Anchor = AnchorStyles.None,
            Margin = new Padding(2)
        };
        b2Unit = new Label
        {
            Text = "",
            AutoSize = true,
            Font = new Font("Arial", 9),
            Visible = false,
            Anchor = AnchorStyles.None,
            Margin = new Padding(2)
        };
        main.Controls.Add(b2Big, 2, 1);
        main.Controls.Add(b2Unit, 2, 1);
        b2Big.BringToFront();

        lock2 = new Button { Text = "LOCK BATCH 2", Width = 156, Height = 32, Anchor = AnchorStyles.None, Margin = new Padding(2, 10, 2, 2) };
        lock2.Click += (_, _) => LockBatch2();
        main.Controls.Add(lock2, 1, 2);
        main.SetColumnSpan(lock2, 3);

        void Recenter() => main.Location = new Point(Math.Max((host.ClientSize.Width - main.PreferredSize.Width) / 2, 0), 18);
        host.Resize += (_, _) => Recenter();
        host.Controls.Add(main);
        g.Controls.Add(host);
        Recenter();
        return g;
    }

    private GroupBox BuildBatch3()
    {
        var g = new GroupBox { Text = "Batch 3 Mold Count", Width = 760, Height = 205 };
        var host = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0) };
        var main = new TableLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 5,
            RowCount = 3,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        main.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 68));
        main.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 68));
        main.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92));
        main.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 68));
        main.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 68));
        for (int i = 0; i < 3; i++) main.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        b10_3 = new Button { Text = "10", Width = 56, Height = 28, Anchor = AnchorStyles.None, Margin = new Padding(2) }; b10_3.Click += (_, _) => SetBatch3(10);
        b15_3 = new Button { Text = "15", Width = 56, Height = 28, Anchor = AnchorStyles.None, Margin = new Padding(2) }; b15_3.Click += (_, _) => SetBatch3(15);
        b20_3 = new Button { Text = "20", Width = 56, Height = 28, Anchor = AnchorStyles.None, Margin = new Padding(2) }; b20_3.Click += (_, _) => SetBatch3(20);
        b30_3 = new Button { Text = "30", Width = 56, Height = 28, Anchor = AnchorStyles.None, Margin = new Padding(2) }; b30_3.Click += (_, _) => SetBatch3(30);
        var countLabel3 = new Label { Text = "Count", AutoSize = false, Width = 92, Height = 22, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Arial", 10, FontStyle.Bold), Anchor = AnchorStyles.None, Margin = new Padding(2) };
        main.Controls.Add(b10_3, 0, 0);
        main.Controls.Add(b15_3, 1, 0);
        main.Controls.Add(countLabel3, 2, 0);
        main.Controls.Add(b20_3, 3, 0);
        main.Controls.Add(b30_3, 4, 0);

        bm3 = new Button { Text = "-", Width = 56, Height = 28, Anchor = AnchorStyles.None, Margin = new Padding(2) }; bm3.Click += (_, _) => ChangeBatch3(-1);
        batch3Box = new TextBox { Text = "0", Width = 82, ReadOnly = true, TextAlign = HorizontalAlignment.Center, Height = 28, Anchor = AnchorStyles.None, Margin = new Padding(2) }; batch3Box.Click += (_, _) => OpenPad(FieldKind.Batch3);
        bp3 = new Button { Text = "+", Width = 56, Height = 28, Anchor = AnchorStyles.None, Margin = new Padding(2) }; bp3.Click += (_, _) => ChangeBatch3(1);
        main.Controls.Add(bm3, 1, 1);
        main.Controls.Add(batch3Box, 2, 1);
        main.Controls.Add(bp3, 3, 1);

        b3Big = new Label
        {
            Text = "0",
            AutoSize = false,
            Width = 82,
            Height = 36,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Arial", 24, FontStyle.Bold),
            Visible = false,
            Anchor = AnchorStyles.None,
            Margin = new Padding(2)
        };
        b3Unit = new Label
        {
            Text = "",
            AutoSize = true,
            Font = new Font("Arial", 9),
            Visible = false,
            Anchor = AnchorStyles.None,
            Margin = new Padding(2)
        };
        main.Controls.Add(b3Big, 2, 1);
        main.Controls.Add(b3Unit, 2, 1);
        b3Big.BringToFront();

        lock3 = new Button { Text = "LOCK BATCH 3", Width = 156, Height = 32, Anchor = AnchorStyles.None, Margin = new Padding(2, 10, 2, 2) };
        lock3.Click += (_, _) => LockBatch3();
        main.Controls.Add(lock3, 1, 2);
        main.SetColumnSpan(lock3, 3);

        void Recenter() => main.Location = new Point(Math.Max((host.ClientSize.Width - main.PreferredSize.Width) / 2, 0), 18);
        host.Resize += (_, _) => Recenter();
        host.Controls.Add(main);
        g.Controls.Add(host);
        Recenter();
        return g;
    }
    private void HookServices() { _udp.Log += m => BeginInvoke(new Action(() => { _udpLog.Add(m); RefreshComm(); })); _udp.StatusChanged += _ => BeginInvoke(new Action(RefreshComm)); _udp.CommandHandler = HandleUdp; _tcp.Log += m => BeginInvoke(new Action(() => { _tcpLog.Add(m); RefreshComm(); UpdateRobot(); })); _tcp.StatusChanged += _ => BeginInvoke(new Action(RefreshComm)); _tcp.ClientChanged += () => BeginInvoke(new Action(UpdateRobot)); _tcp.CommandHandler = HandleTcp; }
    private void LoadSettingsDefaults() { if (!File.Exists(_paths.UdpSettingsPath)) _settings.Save(_paths.UdpSettingsPath, new Dictionary<string, string> { ["LOCAL_IP"] = AppConstants.DefaultUdpIp, ["LOCAL_PORT"] = AppConstants.DefaultUdpPort.ToString(), ["REMOTE_IP"] = "127.0.0.1", ["REMOTE_PORT"] = AppConstants.DefaultUdpPort.ToString() }); if (!File.Exists(_paths.TcpSettingsPath)) _settings.Save(_paths.TcpSettingsPath, new Dictionary<string, string> { ["LOCAL_IP"] = AppConstants.DefaultTcpIp, ["LOCAL_PORT"] = AppConstants.DefaultTcpPort.ToString() }); }
    private void StartWatcher() { _watcher = new FileSystemWatcher(_paths.BaseDirectory, Path.GetFileName(_paths.StatusPath)) { NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.CreationTime, EnableRaisingEvents = true }; _watcher.Changed += (_, _) => BeginInvoke(new Action(OnStatusFileChanged)); _watcher.Created += (_, _) => BeginInvoke(new Action(OnStatusFileChanged)); }
    private void OnStatusFileChanged() { try { if (!File.Exists(_paths.StatusPath)) return; var m = File.GetLastWriteTime(_paths.StatusPath); if (_status.LastWriteTime.HasValue && m == _status.LastWriteTime.Value) return; var content = File.ReadAllText(_paths.StatusPath); if (_status.LastSerialized != null && content == _status.LastSerialized) return; var loaded = _status.Read(_paths.StatusPath); if (loaded is null) return; ApplyLoadedState(loaded); UpdateUi(false); WriteStatus(); } catch (Exception ex) { _tcpLog.Add($"[FILE WATCH ERROR] {ex.Message}"); RefreshComm(); } }
    private void ApplyLoadedState(Dictionary<string, object> loaded) { if (loaded.TryGetValue("MC2_Tray_Batches", out var v1)) _state.TrayBatches = ToInt(v1, _state.TrayBatches); if (loaded.TryGetValue("MC2_Batch1_Count", out var v2)) _state.Batch1Count = ToInt(v2, _state.Batch1Count); if (loaded.TryGetValue("MC2_Batch2_Count", out var v3)) _state.Batch2Count = ToInt(v3, _state.Batch2Count); if (loaded.TryGetValue("MC2_Batch3_Count", out var v4)) _state.Batch3Count = ToInt(v4, _state.Batch3Count); if (loaded.TryGetValue("MC2_Initial_Count", out var v5)) _state.InitialCount = ToInt(v5, _state.InitialCount); if (loaded.TryGetValue("MC2_Pallet_Count", out var v6)) _state.Picked = ToInt(v6, _state.Picked); if (loaded.TryGetValue("picked_R", out var v7)) _state.Picked = ToInt(v7, _state.Picked); if (loaded.TryGetValue("Done_Right", out var v8)) _state.Done = ToBool(v8) ? 1 : 0; if (loaded.TryGetValue("Batch1_Locked", out var v9)) _state.Batch1Locked = ToBool(v9); if (loaded.TryGetValue("Batch2_Locked", out var v10)) _state.Batch2Locked = ToBool(v10); if (loaded.TryGetValue("Batch3_Locked", out var v11)) _state.Batch3Locked = ToBool(v11); if (loaded.TryGetValue("Total_Locked", out var v12)) _state.TotalLocked = ToBool(v12); _state.TrayConfirmed = _state.Batch1Count > 0 || _state.Batch2Count > 0 || _state.Batch3Count > 0 || _state.Picked > 0 || _state.Batch1Locked || _state.Batch2Locked || _state.Batch3Locked || _state.TotalLocked; if (_state.Done == 1) UnlockCycle(true); _state.Normalize(); }
    private void TrayChanged() { if (_suppressTrayChange || _state.LockIn) return; var selected = Convert.ToInt32(trayCombo.SelectedItem ?? 1); ResetForNewTrayChoice(false); _state.TrayBatches = selected; confirmTray.Enabled = true; UpdateUi(false); }
    private void ConfirmTray() { if (_state.LockIn) return; _state.TrayConfirmed = true; _state.TrayBatches = Convert.ToInt32(trayCombo.SelectedItem ?? 1); if (_state.TrayBatches == 1) _state.Batch2Count = 0; if (_state.TrayBatches <= 2) _state.Batch3Count = 0; confirmTray.Enabled = false; UpdateUi(); WriteStatus(); }
    private void ChangeInitial(int delta) { if (!_state.TrayConfirmed || _state.Batch1Locked || _state.Batch2Locked || _state.Batch3Locked) return; _state.InitialCount = Math.Clamp(_state.InitialCount + delta, 0, AppConstants.MaxTray); _state.Normalize(); UpdateUi(); }
    private void ChangeBatch1(int delta)
    {
        if (!_state.TrayConfirmed) return;
        // allow subtraction even when locked, but prevent addition when locked
        if (delta > 0 && _state.Batch1Locked) return;
        _state.Batch1Count = Math.Clamp(_state.Batch1Count + delta, 0, _state.GetBatchLimit(1));
        _state.Normalize();
        UpdateUi();
    }
    private void ChangeBatch2(int delta)
    {
        if (!_state.TrayConfirmed || _state.TrayBatches == 1) return;
        // allow subtraction even when locked, but prevent addition when locked
        if (delta > 0 && _state.Batch2Locked) return;
        _state.Batch2Count = Math.Clamp(_state.Batch2Count + delta, 0, _state.GetBatchLimit(2));
        _state.Normalize();
        UpdateUi();
    }
    private void ChangeBatch3(int delta)
    {
        if (!_state.TrayConfirmed || _state.TrayBatches != 3) return;
        // allow subtraction even when locked, but prevent addition when locked
        if (delta > 0 && _state.Batch3Locked) return;
        _state.Batch3Count = Math.Clamp(_state.Batch3Count + delta, 0, _state.GetBatchLimit(3));
        _state.Normalize();
        UpdateUi();
    }
    private void SetBatch1(int value) { if (!_state.TrayConfirmed || _state.Batch1Locked) return; _state.Batch1Count = Math.Min(value, _state.GetBatchLimit(1)); _state.Normalize(); UpdateUi(); }
    private void SetBatch2(int value) { if (!_state.TrayConfirmed || _state.Batch2Locked || _state.TrayBatches == 1) return; _state.Batch2Count = Math.Min(value, _state.GetBatchLimit(2)); _state.Normalize(); UpdateUi(); }
    private void SetBatch3(int value) { if (!_state.TrayConfirmed || _state.Batch3Locked || _state.TrayBatches != 3) return; _state.Batch3Count = Math.Min(value, _state.GetBatchLimit(3)); _state.Normalize(); UpdateUi(); }
    private void LockBatch1() { if (!_state.TrayConfirmed || _state.Batch1Locked) return; _state.Batch1Locked = true; _state.Normalize(); UpdateUi(); WriteStatus(); }
    private void LockBatch2() { if (!_state.TrayConfirmed || _state.TrayBatches == 1 || !_state.Batch1Locked || _state.Batch2Locked) return; _state.Batch2Locked = true; UpdateUi(); WriteStatus(); }
    private void LockBatch3() { if (!_state.TrayConfirmed || _state.TrayBatches != 3 || !_state.Batch2Locked || _state.Batch3Locked) return; _state.Batch3Locked = true; UpdateUi(); WriteStatus(); }
    private void OpenPad(FieldKind kind) { bool enabled = kind switch { FieldKind.Initial => initialBox.Enabled, FieldKind.Batch1 => batch1Box.Enabled, FieldKind.Batch2 => batch2Box.Enabled, _ => batch3Box.Enabled }; if (!enabled) return; string current = kind switch { FieldKind.Initial => initialBox.Text, FieldKind.Batch1 => batch1Box.Text, FieldKind.Batch2 => batch2Box.Text, _ => batch3Box.Text }; string title = kind switch { FieldKind.Initial => "Initial", FieldKind.Batch1 => "Batch 1", FieldKind.Batch2 => "Batch 2", _ => "Batch 3" }; using var pad = new NumpadForm(title, current); if (pad.ShowDialog(this) != DialogResult.OK) return; if (!int.TryParse(pad.ValueText, out var entered) || entered <= 0) return; switch (kind) { case FieldKind.Initial: _state.InitialCount = Math.Min(entered, AppConstants.MaxTray); break; case FieldKind.Batch1: _state.Batch1Count = Math.Min(entered, _state.GetBatchLimit(1)); break; case FieldKind.Batch2: _state.Batch2Count = Math.Min(entered, _state.GetBatchLimit(2)); if (_state.Batch2Count <= 0) return; break; case FieldKind.Batch3: _state.Batch3Count = Math.Min(entered, _state.GetBatchLimit(3)); if (_state.Batch3Count <= 0) return; break; } _state.Normalize(); UpdateUi(); }
    private void UpdateUi(bool writeFile = true)
    {
        _state.Normalize();
        _suppressTrayChange = true;
        trayCombo.SelectedItem = _state.TrayBatches;
        _suppressTrayChange = false;
        initialBox.Text = _state.InitialCount.ToString();
        batch1Box.Text = _state.Batch1Count.ToString();
        batch2Box.Text = _state.Batch2Count.ToString();
        batch3Box.Text = _state.Batch3Count.ToString();
        totalLabel.Text = $"{_state.TotalTarget} Molds Total";
        visualInfoLabel.Text = $"Placed: {Math.Min(_state.Picked, _state.TotalTarget)} / {_state.TotalTarget}   Initial: {_state.InitialCount}   Capacity Left: {_state.EffectiveCapacity}";
        hideTrayButton.Text = _state.TrayHidden ? "Show Tray" : "Hide Tray";
        // fully collapse visual area when hidden so layout reflows
        if (visualGroup != null) visualGroup.Visible = !_state.TrayHidden;
        update_locked_state();
        UpdateEntryStates();
        UpdateTemplateButtons();
        UpdatePlusMinusButtons();
        UpdateLockButtons();
        UpdateBigDisplays();
        confirmTray.Enabled = !_state.TrayConfirmed;
        trayCanvas?.Invalidate();
        RecenterFlowChildren();
        if (writeFile && !_state.ApplyingExternalState) WriteStatus();
    }

    private void RecenterFlowChildren()
    {
        try
        {
            if (_mainPanel == null || _mainPanel.Parent == null) return;
            // toggle visibility of visual group to free space entirely when hidden
            if (visualGroup != null) visualGroup.Visible = !_state.TrayHidden;

            // compute centered location
            var parent = _mainPanel.Parent as Panel; // root panel with AutoScroll
            if (parent == null) return;
            // ensure autosize is respected
            _mainPanel.PerformLayout();
            // limit main panel width so it can trigger scrolling when needed
            _mainPanel.MaximumSize = new Size(Math.Max(0, parent.ClientSize.Width - 48), 0);
            var newX = Math.Max(0, (parent.ClientSize.Width - _mainPanel.Width) / 2) + parent.AutoScrollPosition.X;
            var newY = Math.Max(0, (parent.ClientSize.Height - _mainPanel.Height) / 2) + parent.AutoScrollPosition.Y;
            _mainPanel.Location = new Point(newX, newY);
            // keep the persistent hide button in the top-right of the parent
            if (hideTrayButton != null)
            {
                hideTrayButton.Location = new Point(parent.ClientSize.Width - hideTrayButton.Width - 24 + parent.AutoScrollPosition.X, 18 + parent.AutoScrollPosition.Y);
                hideTrayButton.BringToFront();
            }
        }
        catch { }
    }

    private void update_locked_state() { if (!_state.TrayConfirmed) { _state.LockIn = false; _state.TotalLocked = false; statusLabel.Text = "🔴 UNLOCKED - CONFIRM TRAY"; return; } bool totalLocked = _state.TrayBatches switch { 1 => _state.Batch1Locked, 2 => _state.Batch1Locked && _state.Batch2Locked, _ => _state.Batch1Locked && _state.Batch2Locked && _state.Batch3Locked }; _state.LockIn = totalLocked; _state.TotalLocked = totalLocked; statusLabel.Text = totalLocked ? "🟡 LOCKED - WAITING ROBOT" : "🟢 READY - SELECT / LOCK BATCHES"; }
    private void UpdateEntryStates() { if (!_state.TrayConfirmed) { initialBox.Enabled = batch1Box.Enabled = batch2Box.Enabled = batch3Box.Enabled = false; return; } initialBox.Enabled = !_state.Batch1Locked && !_state.Batch2Locked && !_state.Batch3Locked; batch1Box.Enabled = !_state.Batch1Locked; batch2Box.Enabled = _state.TrayBatches >= 2 && !_state.Batch2Locked; batch3Box.Enabled = _state.TrayBatches == 3 && !_state.Batch3Locked; batch2Group.Visible = _state.TrayBatches >= 2; batch3Group.Visible = _state.TrayBatches == 3; }
    private void UpdateTemplateButtons()
    {
        if (!_state.TrayConfirmed)
        {
            minusInitial.Enabled = plusInitial.Enabled = b10_1.Enabled = b15_1.Enabled = b20_1.Enabled = b30_1.Enabled = b10_2.Enabled = b15_2.Enabled = b20_2.Enabled = b30_2.Enabled = b10_3.Enabled = b15_3.Enabled = b20_3.Enabled = b30_3.Enabled = false;
            return;
        }

        minusInitial.Enabled = _state.InitialCount > 0 && !_state.Batch1Locked && !_state.Batch2Locked && !_state.Batch3Locked;
        plusInitial.Enabled = _state.InitialCount < AppConstants.MaxTray && !_state.Batch1Locked && !_state.Batch2Locked && !_state.Batch3Locked;
        b10_1.Enabled = !_state.Batch1Locked && _state.GetBatchLimit(1) >= 10;
        b15_1.Enabled = !_state.Batch1Locked && _state.GetBatchLimit(1) >= 15;
        b20_1.Enabled = !_state.Batch1Locked && _state.GetBatchLimit(1) >= 20;
        b30_1.Enabled = !_state.Batch1Locked && _state.GetBatchLimit(1) >= 30;
        b10_2.Enabled = _state.TrayBatches >= 2 && !_state.Batch2Locked && _state.GetBatchLimit(2) >= 10;
        b15_2.Enabled = _state.TrayBatches >= 2 && !_state.Batch2Locked && _state.GetBatchLimit(2) >= 15;
        b20_2.Enabled = _state.TrayBatches >= 2 && !_state.Batch2Locked && _state.GetBatchLimit(2) >= 20;
        b30_2.Enabled = _state.TrayBatches >= 2 && !_state.Batch2Locked && _state.GetBatchLimit(2) >= 30;
        b10_3.Enabled = _state.TrayBatches == 3 && !_state.Batch3Locked && _state.GetBatchLimit(3) >= 10;
        b15_3.Enabled = _state.TrayBatches == 3 && !_state.Batch3Locked && _state.GetBatchLimit(3) >= 15;
        b20_3.Enabled = _state.TrayBatches == 3 && !_state.Batch3Locked && _state.GetBatchLimit(3) >= 20;
        b30_3.Enabled = _state.TrayBatches == 3 && !_state.Batch3Locked && _state.GetBatchLimit(3) >= 30;
    }

    private void UpdatePlusMinusButtons()
    {
        if (!_state.TrayConfirmed)
        {
            bm1.Enabled = bp1.Enabled = bm2.Enabled = bp2.Enabled = bm3.Enabled = bp3.Enabled = false;
            return;
        }

        // '-' should always be allowed when count > 0, even if the batch is locked
        bm1.Enabled = _state.Batch1Count > 0;
        bm2.Enabled = _state.TrayBatches >= 2 && _state.Batch2Count > 0;
        bm3.Enabled = _state.TrayBatches == 3 && _state.Batch3Count > 0;

        // '+' allowed only when not locked and under limit
        bp1.Enabled = !_state.Batch1Locked && _state.Batch1Count < _state.GetBatchLimit(1);
        bp2.Enabled = _state.TrayBatches >= 2 && !_state.Batch2Locked && _state.Batch2Count < _state.GetBatchLimit(2);
        bp3.Enabled = _state.TrayBatches == 3 && !_state.Batch3Locked && _state.Batch3Count < _state.GetBatchLimit(3);
    }
    private void UpdateLockButtons() { if (!_state.TrayConfirmed) { lock1.Text = "LOCK BATCH 1"; lock2.Text = "LOCK BATCH 2"; lock3.Text = "LOCK BATCH 3"; lock1.Enabled = lock2.Enabled = lock3.Enabled = false; return; } lock1.Text = _state.Batch1Locked ? "BATCH 1 LOCKED" : "LOCK BATCH 1"; lock1.Enabled = !_state.Batch1Locked; if (_state.TrayBatches == 1) { lock2.Text = "LOCK BATCH 2"; lock2.Enabled = false; lock3.Text = "LOCK BATCH 3"; lock3.Enabled = false; return; } if (!_state.Batch1Locked) { lock2.Text = "LOCK B1 FIRST"; lock2.Enabled = false; } else if (_state.Batch2Locked) { lock2.Text = "BATCH 2 LOCKED"; lock2.Enabled = false; } else { lock2.Text = "LOCK BATCH 2"; lock2.Enabled = true; } if (_state.TrayBatches != 3) { lock3.Text = "LOCK BATCH 3"; lock3.Enabled = false; return; } if (!_state.Batch2Locked) { lock3.Text = "LOCK B2 FIRST"; lock3.Enabled = false; } else if (_state.Batch3Locked) { lock3.Text = "BATCH 3 LOCKED"; lock3.Enabled = false; } else { lock3.Text = "LOCK BATCH 3"; lock3.Enabled = true; } }
    private void UpdateBigDisplays() { b1Big.Text = _state.Batch1Count.ToString(); b2Big.Text = _state.Batch2Count.ToString(); b3Big.Text = _state.Batch3Count.ToString(); b1Big.Visible = _state.Batch1Locked; batch1Box.Visible = !_state.Batch1Locked; b1Unit.Text = _state.Batch1Locked ? "Molds" : ""; bool showB2 = _state.TrayBatches >= 2 && _state.Batch2Locked; b2Big.Visible = showB2; batch2Box.Visible = !showB2; b2Unit.Text = showB2 ? "Molds" : ""; bool showB3 = _state.TrayBatches == 3 && _state.Batch3Locked; b3Big.Visible = showB3; batch3Box.Visible = !showB3; b3Unit.Text = showB3 ? "Molds" : ""; }
    private void ResetForNewTrayChoice(bool writeFile = true) { _state.TrayConfirmed = false; _state.Batch1Locked = false; _state.Batch2Locked = false; _state.Batch3Locked = false; _state.LockIn = false; _state.InitialCount = 0; _state.Batch1Count = 0; _state.Batch2Count = 0; _state.Batch3Count = 0; _state.Picked = 0; _state.Done = 0; _state.TotalLocked = false; UpdateUi(writeFile); }
    private void UnlockCycle(bool externalTrigger = false) { var prev = _state.ApplyingExternalState; if (externalTrigger) _state.ApplyingExternalState = true; _state.LockIn = false; _state.TrayConfirmed = false; _state.Batch1Locked = false; _state.Batch2Locked = false; _state.Batch3Locked = false; _state.Done = 0; _state.CurrentCount = 0; _state.PalletCount = 0; _state.Picked = 0; _state.TotalLocked = false; _state.InitialCount = 0; _state.Batch1Count = 0; _state.Batch2Count = 0; _state.Batch3Count = 0; confirmTray.Enabled = true; UpdateUi(false); statusLabel.Text = "🟢 DONE - READY"; WriteStatus(); _state.ApplyingExternalState = externalTrigger ? prev : false; }
    private void WriteStatus() => _status.Write(_paths.StatusPath, _state);
    private void TrayCanvas_Paint(object? sender, PaintEventArgs e)
    {
        if (_state.TrayHidden) return; var g = e.Graphics; var placedTotal = Math.Max(0, Math.Min(_state.TotalTarget, _state.Picked)); int cols = 5, cellW = 52, cellH = 24, padX = 10, padY = 10; int initial = _state.InitialCount, batch1 = _state.Batch1Count, batch2 = _state.Batch2Count, batch3 = _state.Batch3Count; if (_state.TrayBatches == 3) { int batch1Effective = initial + batch1, batch1End = batch1Effective, batch2Start = batch2 > 0 ? _state.GetSegmentSpan(batch1Effective) : batch1End, batch2End = batch2Start + batch2, batch3Start = batch3 > 0 ? batch2Start + _state.GetSegmentSpan(batch2) : batch2End, batch3End = batch3Start + batch3, spacer1Start = batch1End, spacer1End = batch2Start, spacer2Start = batch2End, spacer2End = batch3Start, placedB1 = Math.Min(placedTotal, batch1), placedB2 = Math.Min(Math.Max(placedTotal - batch1, 0), batch2), placedB3 = Math.Min(Math.Max(placedTotal - batch1 - batch2, 0), batch3); for (int idx = 0; idx < AppConstants.MaxTray; idx++) { int row = idx / cols, col = idx % cols; var rect = new Rectangle(padX + col * cellW, padY + row * cellH, 34, 14); Color fill = Color.LightGray, outline = Color.DimGray; if (idx < initial) fill = Color.CornflowerBlue; else if (idx >= initial && idx < batch1End) fill = (idx - initial) < placedB1 ? Color.FromArgb(136, 201, 127) : Color.FromArgb(240, 215, 106); else if (batch2 > 0 && idx >= spacer1Start && idx < spacer1End) { fill = Color.White; outline = Color.DarkGray; } else if (batch2 > 0 && idx >= batch2Start && idx < batch2End) fill = (idx - batch2Start) < placedB2 ? Color.FromArgb(136, 201, 127) : Color.FromArgb(240, 215, 106); else if (batch3 > 0 && idx >= spacer2Start && idx < spacer2End) { fill = Color.White; outline = Color.DarkGray; } else if (batch3 > 0 && idx >= batch3Start && idx < batch3End) fill = (idx - batch3Start) < placedB3 ? Color.FromArgb(136, 201, 127) : Color.FromArgb(240, 215, 106); using var b = new SolidBrush(fill); using var p = new Pen(outline); g.FillRectangle(b, rect); g.DrawRectangle(p, rect); } } else { int batch1Start = initial, batch1End = batch1Start + batch1, spacer = _state.TrayBatches == 2 && batch2 > 0 && (batch1 + batch2) < AppConstants.MaxTray ? 1 : 0, batch2Start = batch1End + spacer, batch2End = batch2Start + batch2, placedB1 = Math.Min(placedTotal, batch1), placedB2 = Math.Min(Math.Max(placedTotal - batch1, 0), batch2); for (int idx = 0; idx < AppConstants.MaxTray; idx++) { int row = idx / cols, col = idx % cols; var rect = new Rectangle(padX + col * cellW, padY + row * cellH, 34, 14); Color fill = Color.LightGray, outline = Color.DimGray; if (idx < initial) fill = Color.CornflowerBlue; else if (idx >= batch1Start && idx < batch1End) fill = (idx - batch1Start) < placedB1 ? Color.FromArgb(136, 201, 127) : Color.FromArgb(240, 215, 106); else if (_state.TrayBatches == 2 && spacer == 1 && idx == batch1End) { fill = Color.White; outline = Color.DarkGray; } else if (_state.TrayBatches == 2 && idx >= batch2Start && idx < batch2End) fill = (idx - batch2Start) < placedB2 ? Color.FromArgb(136, 201, 127) : Color.FromArgb(240, 215, 106); using var b = new SolidBrush(fill); using var p = new Pen(outline); g.FillRectangle(b, rect); g.DrawRectangle(p, rect); } }
    }
    private void OpenComm() { if (_comm != null && !_comm.IsDisposed) { RefreshComm(); _comm.BringToFront(); return; } _comm = new CommForm("MC2"); var udpMap = _settings.Load(_paths.UdpSettingsPath); var tcpMap = _settings.Load(_paths.TcpSettingsPath); _comm.UdpLocalIp.Text = udpMap.GetValueOrDefault("LOCAL_IP", AppConstants.DefaultUdpIp); _comm.UdpLocalPort.Text = udpMap.GetValueOrDefault("LOCAL_PORT", AppConstants.DefaultUdpPort.ToString()); _comm.UdpRemoteIp.Text = udpMap.GetValueOrDefault("REMOTE_IP", "127.0.0.1"); _comm.UdpRemotePort.Text = udpMap.GetValueOrDefault("REMOTE_PORT", AppConstants.DefaultUdpPort.ToString()); _comm.TcpLocalIp.Text = tcpMap.GetValueOrDefault("LOCAL_IP", AppConstants.DefaultTcpIp); _comm.TcpLocalPort.Text = tcpMap.GetValueOrDefault("LOCAL_PORT", AppConstants.DefaultTcpPort.ToString()); _comm.TcpStart.Click += (_, _) => { SaveTcpSettingsFromComm(); _tcp.Start(_comm.TcpLocalIp.Text.Trim(), ToInt(_comm.TcpLocalPort.Text, AppConstants.DefaultTcpPort)); RefreshComm(); }; _comm.TcpStop.Click += (_, _) => { _tcp.Stop(); RefreshComm(); }; _comm.TcpSave.Click += (_, _) => SaveTcpSettingsFromComm(); _comm.UdpStart.Click += (_, _) => { SaveUdpSettingsFromComm(); _udp.Start(_comm.UdpLocalIp.Text.Trim(), ToInt(_comm.UdpLocalPort.Text, AppConstants.DefaultUdpPort)); RefreshComm(); }; _comm.UdpStop.Click += (_, _) => { _udp.Stop(); RefreshComm(); }; _comm.UdpSave.Click += (_, _) => SaveUdpSettingsFromComm(); _comm.UdpSendNow.Click += async (_, _) => await SendUdpNow(); _comm.UdpSendStatus.Click += async (_, _) => { _comm.UdpSend.Text = "STATUS"; await SendUdpNow(); }; _comm.FormClosed += (_, _) => _comm = null; RefreshComm(); _comm.Show(this); }
    private void SaveUdpSettingsFromComm() { if (_comm == null) return; _settings.Save(_paths.UdpSettingsPath, new Dictionary<string, string> { ["LOCAL_IP"] = _comm.UdpLocalIp.Text.Trim(), ["LOCAL_PORT"] = _comm.UdpLocalPort.Text.Trim(), ["REMOTE_IP"] = _comm.UdpRemoteIp.Text.Trim(), ["REMOTE_PORT"] = _comm.UdpRemotePort.Text.Trim() }); }
    private void SaveTcpSettingsFromComm() { if (_comm == null) return; _settings.Save(_paths.TcpSettingsPath, new Dictionary<string, string> { ["LOCAL_IP"] = _comm.TcpLocalIp.Text.Trim(), ["LOCAL_PORT"] = _comm.TcpLocalPort.Text.Trim() }); }
    private async Task SendUdpNow() { if (_comm == null) return; try { await _udp.SendManualAsync(_comm.UdpRemoteIp.Text.Trim(), ToInt(_comm.UdpRemotePort.Text, AppConstants.DefaultUdpPort), _comm.UdpSend.Text.Trim(), m => BeginInvoke(new Action(() => { _udpLog.Add(m); RefreshComm(); }))); } catch (Exception ex) { _udpLog.Add($"[ERROR] Manual send failed: {ex.Message}"); RefreshComm(); } }
    private void RefreshComm() { if (_comm == null || _comm.IsDisposed) return; _comm.UdpStatus.Text = _udp.IsRunning ? "🟢 UDP RUNNING" : "🔴 UDP STOPPED"; _comm.TcpStatus.Text = _tcp.IsRunning ? "🟢 TCP RUNNING" : "🔴 TCP STOPPED"; _comm.TcpClient.Text = _tcp.CurrentClient != null ? $"Connected client: {_tcp.CurrentClient.Address}:{_tcp.CurrentClient.Port}" : "No robot/client connected"; _comm.UdpLog.Text = _udpLog.Text(); _comm.UdpLog.SelectionStart = _comm.UdpLog.TextLength; _comm.UdpLog.ScrollToCaret(); _comm.TcpLog.Text = _tcpLog.Text(); _comm.TcpLog.SelectionStart = _comm.TcpLog.TextLength; _comm.TcpLog.ScrollToCaret(); _comm.UdpStart.Enabled = !_udp.IsRunning; _comm.UdpStop.Enabled = _udp.IsRunning; _comm.TcpStart.Enabled = !_tcp.IsRunning; _comm.TcpStop.Enabled = _tcp.IsRunning; }
    private void UpdateRobot() { if (_tcp.CurrentClient != null) { robotLabel.Text = $"Robot Connected: {_tcp.CurrentClient.Address}"; robotLabel.ForeColor = Color.Green; robotLight.BackColor = Color.Green; } else if (_tcp.LastRobotSeen != DateTime.MinValue && (DateTime.Now - _tcp.LastRobotSeen).TotalSeconds < AppConstants.RobotDisconnectDelaySeconds) { robotLabel.Text = "Robot Reconnecting..."; robotLabel.ForeColor = Color.Orange; robotLight.BackColor = Color.Orange; } else { robotLabel.Text = "Robot Disconnected"; robotLabel.ForeColor = Color.Red; robotLight.BackColor = Color.Red; } RefreshComm(); }
    private string HandleUdp(string msg) { var text = msg.Trim(); if (string.IsNullOrWhiteSpace(text)) return "ERR Empty command"; var parts = text.Split(' ', 3, StringSplitOptions.RemoveEmptyEntries); var cmd = parts[0].ToUpperInvariant(); return cmd switch { "PING" => "PONG", "STATUS" => _state.SnapshotText(), "GET" when parts.Length >= 2 => $"{parts[1]}={GetValue(parts[1])}", "SET" when parts.Length >= 3 => SetUdpValue(parts[1], parts[2]), "DONE" => SetUdpValue("Done_Right", "1"), "UNLOCK" => BeginInvoke(new Action(() => UnlockCycle())) == null ? "OK Unlock requested" : "OK Unlock requested", _ => "ERR Unknown command" }; }
    private string SetUdpValue(string name, string raw) { if (!SetValue(name, Normalize(raw))) return "ERR Variable not found"; return $"OK {name}={GetValue(name)}"; }
    private string HandleTcp(string msg)
    {
        var up = msg.Trim().ToUpperInvariant();
        if (up == "PING") return "PONG\n";
        if (up == "STATUS")
        {
            return
                "MC2_Tray_Batches " + _state.GetUrValue("MC2_Tray_Batches") + "\n" +
                "MC2_Batch1_Count " + _state.GetUrValue("MC2_Batch1_Count") + "\n" +
                "MC2_Batch2_Count " + _state.GetUrValue("MC2_Batch2_Count") + "\n" +
                "MC2_Batch3_Count " + _state.GetUrValue("MC2_Batch3_Count") + "\n" +
                "MC2_Initial_Count " + _state.GetUrValue("MC2_Initial_Count") + "\n" +
                "MC2_Pallet_Count " + _state.GetUrValue("MC2_Pallet_Count") + "\n" +
                "MC2_Current_Count " + _state.GetUrValue("MC2_Current_Count") + "\n" +
                "MC2_Spacer1_Count " + _state.GetUrValue("MC2_Spacer1_Count") + "\n" +
                "MC2_Spacer2_Count " + _state.GetUrValue("MC2_Spacer2_Count") + "\n" +
                "Done_Right " + _state.GetUrValue("Done_Right") + "\n" +
                "Batch1_Locked " + _state.GetUrValue("Batch1_Locked") + "\n" +
                "Batch2_Locked " + _state.GetUrValue("Batch2_Locked") + "\n" +
                "Batch3_Locked " + _state.GetUrValue("Batch3_Locked") + "\n" +
                "Total_Locked " + _state.GetUrValue("Total_Locked") + "\n";
        }

        if (up.StartsWith("GET "))
        {
            var n = msg[4..].Trim();
            var v = _state.GetUrValue(n);
            return v == null ? $"{n} -1\n" : $"{n} {v}\n";
        }

        if (up.StartsWith("SET "))
        {
            var p = msg.Split(' ', 3, StringSplitOptions.RemoveEmptyEntries);
            if (p.Length != 3) return "ERR -1\n";
            if (!SetValue(p[1], Normalize(p[2]))) return "ERR -1\n";
            var v = _state.GetUrValue(p[1]);
            return v == null ? "ERR -1\n" : $"{p[1]} {v}\n";
        }

        return "ERR -1\n";
    }
    private bool SetValue(string name, object value) { switch (name) { case "MC2_Tray_Batches": _state.TrayBatches = ToInt(value, _state.TrayBatches); break; case "MC2_Batch1_Count": _state.Batch1Count = ToInt(value, _state.Batch1Count); break; case "MC2_Batch2_Count": _state.Batch2Count = ToInt(value, _state.Batch2Count); break; case "MC2_Batch3_Count": _state.Batch3Count = ToInt(value, _state.Batch3Count); break; case "MC2_Initial": case "MC2_Initial_Count": _state.InitialCount = ToInt(value, _state.InitialCount); break; case "MC2_Spacer1_Count": _state.Spacer1Count = ToInt(value, _state.Spacer1Count); break; case "MC2_Spacer2_Count": _state.Spacer2Count = ToInt(value, _state.Spacer2Count); break; case "MC2_Pallet_Count": case "picked_R": _state.Picked = ToInt(value, _state.Picked); break; case "Done_Right": _state.Done = ToBool(value) ? 1 : 0; break; case "Batch1_Locked": _state.Batch1Locked = ToBool(value); break; case "Batch2_Locked": _state.Batch2Locked = ToBool(value); break; case "Batch3_Locked": _state.Batch3Locked = ToBool(value); break; case "Total_Locked": _state.TotalLocked = ToBool(value); break; default: return false; } _state.Normalize(); if (_state.Done == 1) BeginInvoke(new Action(() => UnlockCycle(true))); else BeginInvoke(new Action(() => UpdateUi())); return true; }
    private object GetValue(string name) => name switch { "MC2_Tray_Batches" => _state.TrayBatches, "MC2_Batch1_Count" => _state.Batch1Count, "MC2_Batch2_Count" => _state.Batch2Count, "MC2_Batch3_Count" => _state.Batch3Count, "MC2_Initial" => _state.InitialCount, "MC2_Initial_Count" => _state.InitialCount, "MC2_Pallet_Count" => _state.PalletCount, "MC2_Current_Count" => _state.CurrentCount, "MC2_Spacer1_Count" => _state.Spacer1Count, "MC2_Spacer2_Count" => _state.Spacer2Count, "picked_R" => _state.Picked, "Done_Right" => _state.Done, "Batch1_Locked" => _state.Batch1Locked, "Batch2_Locked" => _state.Batch2Locked, "Batch3_Locked" => _state.Batch3Locked, "Total_Locked" => _state.TotalLocked, _ => "Variable not found" };
    private static object Normalize(string raw) { var t = raw.Trim().ToLowerInvariant(); if (t is "true" or "1" or "yes" or "on") return true; if (t is "false" or "0" or "no" or "off") return false; return int.TryParse(raw.Trim(), out var i) ? i : raw.Trim(); }
    private static bool ToBool(object v) => (v?.ToString() ?? "").Trim().ToLowerInvariant() is "true" or "1" or "yes" or "on";

    private void InitializeComponent()
    {

    }

    private static int ToInt(object v, int fallback) => int.TryParse((v?.ToString() ?? "").Trim(), out var i) ? i : fallback;
    private enum FieldKind { Initial, Batch1, Batch2, Batch3 }
}
