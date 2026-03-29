namespace MC2RobotIntegration31.Services;
public sealed class LogBuffer
{
    private readonly List<string> _lines = new();
    public void Add(string line)
    {
        _lines.Add(line);
        if (_lines.Count > 250)
            _lines.RemoveRange(0, Math.Min(80, _lines.Count));
    }
    public string Text() => string.Join(Environment.NewLine, _lines.TakeLast(80));
}
