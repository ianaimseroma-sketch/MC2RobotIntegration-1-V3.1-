namespace MC2RobotIntegration31.Forms;
public sealed class NumpadForm : Form
{
    private readonly TextBox _display;
    public string ValueText => _display.Text.Trim();
    public NumpadForm(string title, string current)
    {
        Text = $"Enter {title}";
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(340, 520);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 7, Padding = new Padding(10) };
        Controls.Add(layout);
        for (int i = 0; i < 3; i++) layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3f));
        for (int i = 0; i < 7; i++) layout.RowStyles.Add(new RowStyle(SizeType.Percent, i < 2 ? 12 : 15));
        var titleLabel = new Label { Text = $"{title} Input", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Arial", 14, FontStyle.Bold) };
        layout.Controls.Add(titleLabel, 0, 0); layout.SetColumnSpan(titleLabel, 3);
        _display = new TextBox { Text = current, Dock = DockStyle.Fill, ReadOnly = true, TextAlign = HorizontalAlignment.Right, Font = new Font("Consolas", 24, FontStyle.Bold) };
        layout.Controls.Add(_display, 0, 1); layout.SetColumnSpan(_display, 3);
        string[] keys = ["7", "8", "9", "4", "5", "6", "1", "2", "3", "C", "0", "⌫"];
        int idx = 0;
        for (int r = 2; r <= 5; r++)
            for (int c = 0; c < 3; c++)
            {
                var key = keys[idx++];
                var b = new Button { Text = key, Dock = DockStyle.Fill, Font = new Font("Arial", 16, FontStyle.Bold) };
                b.Click += (_, _) => Press(key);
                layout.Controls.Add(b, c, r);
            }
        var ok = new Button { Text = "ENTER", Dock = DockStyle.Fill, Font = new Font("Arial", 16, FontStyle.Bold) };
        ok.Click += (_, _) => { DialogResult = DialogResult.OK; Close(); };
        var cancel = new Button { Text = "CANCEL", Dock = DockStyle.Fill, Font = new Font("Arial", 14) };
        cancel.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };
        layout.Controls.Add(ok, 0, 6); layout.SetColumnSpan(ok, 2); layout.Controls.Add(cancel, 2, 6); AcceptButton = ok;
    }
    private void Press(string key)
    {
        if (key == "C") { _display.Text = ""; return; }
        if (key == "⌫") { if (_display.Text.Length > 0) _display.Text = _display.Text[..^1]; return; }
        if (_display.Text == "0") _display.Text = "";
        if (_display.Text.Length >= 3) return;
        _display.Text += key;
    }
}
