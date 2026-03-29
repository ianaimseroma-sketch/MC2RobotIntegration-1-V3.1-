namespace MC2RobotIntegration31.Forms;
public sealed class CommForm : Form
{
    public Label TcpStatus = null!; public Label TcpClient = null!; public TextBox TcpLocalIp = null!; public TextBox TcpLocalPort = null!; public Button TcpStart = null!; public Button TcpStop = null!; public Button TcpSave = null!; public TextBox TcpLog = null!;
    public Label UdpStatus = null!; public TextBox UdpLocalIp = null!; public TextBox UdpLocalPort = null!; public TextBox UdpRemoteIp = null!; public TextBox UdpRemotePort = null!; public TextBox UdpSend = null!; public Button UdpStart = null!; public Button UdpStop = null!; public Button UdpSave = null!; public Button UdpSendNow = null!; public Button UdpSendStatus = null!; public TextBox UdpLog = null!;
    public CommForm(string prefix)
    {
        Text = "Communication Interface"; StartPosition = FormStartPosition.CenterParent; Size = new Size(900, 760);
        var outer = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(10) }; Controls.Add(outer);
        var tcp = new GroupBox { Text = "TCP Server for UR (Recommended)", Width = 840, Height = 300 }; outer.Controls.Add(tcp);
        TcpStatus = new Label { Text = "🔴 TCP STOPPED", AutoSize = true, Font = new Font("Arial", 11, FontStyle.Bold), Location = new Point(12, 28) }; TcpClient = new Label { Text = "No robot/client connected", AutoSize = true, Location = new Point(12, 56) };
        tcp.Controls.Add(TcpStatus); tcp.Controls.Add(TcpClient); tcp.Controls.Add(new Label { Text = "Local IP", AutoSize = true, Location = new Point(12, 90) }); TcpLocalIp = new TextBox { Width = 140, Location = new Point(80, 87) }; tcp.Controls.Add(TcpLocalIp); tcp.Controls.Add(new Label { Text = "Local Port", AutoSize = true, Location = new Point(240, 90) }); TcpLocalPort = new TextBox { Width = 100, Location = new Point(310, 87) }; tcp.Controls.Add(TcpLocalPort);
        TcpStart = new Button { Text = "START TCP", Width = 120, Location = new Point(15, 122) }; TcpStop = new Button { Text = "STOP TCP", Width = 120, Location = new Point(145, 122) }; TcpSave = new Button { Text = "SAVE TCP SETTINGS", Width = 155, Location = new Point(275, 122) }; tcp.Controls.Add(TcpStart); tcp.Controls.Add(TcpStop); tcp.Controls.Add(TcpSave);
        tcp.Controls.Add(new Label { Text = "UR examples: GET Total_Locked, GET MC2_Batch1_Count, SET picked_R 5, SET Done_Right 1, STATUS, PING", AutoSize = false, Width = 790, Height = 35, Location = new Point(15, 160) });
        TcpLog = new TextBox { Multiline = true, ScrollBars = ScrollBars.Vertical, ReadOnly = true, Width = 790, Height = 90, Location = new Point(15, 195) }; tcp.Controls.Add(TcpLog);
        var udp = new GroupBox { Text = "UDP Tools / Monitor", Width = 840, Height = 360 }; outer.Controls.Add(udp);
        UdpStatus = new Label { Text = "🔴 UDP STOPPED", AutoSize = true, Font = new Font("Arial", 11, FontStyle.Bold), Location = new Point(12, 28) }; udp.Controls.Add(UdpStatus);
        udp.Controls.Add(new Label { Text = "Local IP", AutoSize = true, Location = new Point(12, 68) }); UdpLocalIp = new TextBox { Width = 140, Location = new Point(80, 65) }; udp.Controls.Add(UdpLocalIp);
        udp.Controls.Add(new Label { Text = "Local Port", AutoSize = true, Location = new Point(245, 68) }); UdpLocalPort = new TextBox { Width = 100, Location = new Point(320, 65) }; udp.Controls.Add(UdpLocalPort);
        udp.Controls.Add(new Label { Text = "Remote IP", AutoSize = true, Location = new Point(12, 98) }); UdpRemoteIp = new TextBox { Width = 140, Location = new Point(80, 95) }; udp.Controls.Add(UdpRemoteIp);
        udp.Controls.Add(new Label { Text = "Remote Port", AutoSize = true, Location = new Point(245, 98) }); UdpRemotePort = new TextBox { Width = 100, Location = new Point(320, 95) }; udp.Controls.Add(UdpRemotePort);
        UdpStart = new Button { Text = "START UDP", Width = 120, Location = new Point(15, 132) }; UdpStop = new Button { Text = "STOP UDP", Width = 120, Location = new Point(145, 132) }; UdpSave = new Button { Text = "SAVE UDP SETTINGS", Width = 150, Location = new Point(275, 132) }; UdpSendStatus = new Button { Text = "SEND STATUS", Width = 120, Location = new Point(435, 132) }; udp.Controls.Add(UdpStart); udp.Controls.Add(UdpStop); udp.Controls.Add(UdpSave); udp.Controls.Add(UdpSendStatus);
        UdpSend = new TextBox { Text = "PING", Width = 650, Location = new Point(15, 172) }; UdpSendNow = new Button { Text = "SEND", Width = 120, Location = new Point(675, 170) }; udp.Controls.Add(UdpSend); udp.Controls.Add(UdpSendNow);
        udp.Controls.Add(new Label { Text = "Supported inbound UDP commands: PING, STATUS, GET <name>, SET <name> <value>, DONE, UNLOCK", AutoSize = false, Width = 790, Height = 35, Location = new Point(15, 205) });
        UdpLog = new TextBox { Multiline = true, ScrollBars = ScrollBars.Vertical, ReadOnly = true, Width = 790, Height = 100, Location = new Point(15, 240) }; udp.Controls.Add(UdpLog);
    }
}
