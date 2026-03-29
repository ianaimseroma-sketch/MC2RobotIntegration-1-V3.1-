namespace MC2RobotIntegration31.Services;
public sealed class SettingsService
{
    public Dictionary<string, string> Load(string path)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (!File.Exists(path)) return map;
        foreach (var line in File.ReadAllLines(path))
        {
            if (!line.Contains('=')) continue;
            var parts = line.Split('=', 2);
            map[parts[0].Trim()] = parts[1].Trim();
        }
        return map;
    }

    public void Save(string path, IDictionary<string, string> values)
    {
        File.WriteAllLines(path, values.Select(kvp => $"{kvp.Key}={kvp.Value}"));
    }
}
