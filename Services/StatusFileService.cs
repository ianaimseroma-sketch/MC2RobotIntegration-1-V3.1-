using MC2RobotIntegration31.Models;
namespace MC2RobotIntegration31.Services;
public sealed class StatusFileService
{
    private static readonly Dictionary<string, string> ShortToFull = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Tray_Batches"] = "MC2_Tray_Batches",
        ["Batch1_Count"] = "MC2_Batch1_Count",
        ["Batch2_Count"] = "MC2_Batch2_Count",
        ["Batch3_Count"] = "MC2_Batch3_Count",
        ["Initial_Count"] = "MC2_Initial_Count",
        ["Pallet_Count"] = "MC2_Pallet_Count",
        ["Current_Count"] = "MC2_Current_Count",
        ["Spacer1_Count"] = "MC2_Spacer1_Count",
        ["Spacer2_Count"] = "MC2_Spacer2_Count",
        ["picked_R"] = "picked_R",
        ["Done_Right"] = "Done_Right",
        ["Batch1_Locked"] = "Batch1_Locked",
        ["Batch2_Locked"] = "Batch2_Locked",
        ["Batch3_Locked"] = "Batch3_Locked",
        ["Total_Locked"] = "Total_Locked",
    };
    public string? LastSerialized { get; private set; }
    public DateTime? LastWriteTime { get; private set; }
    public void Write(string path, AppState s)
    {
        s.Normalize();
        string?[] value = [
            $"Tray_Batches:{s.TrayBatches}",
            $"Batch1_Count:{s.Batch1Count}",
            $"Batch2_Count:{s.Batch2Count}",
            $"Batch3_Count:{s.Batch3Count}",
            $"Initial_Count:{s.InitialCount}",
            $"Pallet_Count:{s.PalletCount}",
            $"Current_Count:{s.CurrentCount}",
            $"Spacer1_Count:{s.Spacer1Count}",
            $"Spacer2_Count:{s.Spacer2Count}",
            $"picked_R:{s.Picked}",
            $"Done_Right:{s.Done}",
            $"Batch1_Locked:{s.Batch1Locked}",
            $"Batch2_Locked:{s.Batch2Locked}",
            $"Batch3_Locked:{s.Batch3Locked}",
            $"Total_Locked:{s.TotalLocked}",
            string.Empty
        ];
        var text = string.Join("",
        value);
        File.WriteAllText(path, text); LastSerialized = text; LastWriteTime = File.GetLastWriteTime(path);
    }
    public Dictionary<string, object>? Read(string path)
    {
        if (!File.Exists(path)) return null;
        var loaded = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in File.ReadAllLines(path))
        {
            if (!line.Contains(':')) continue;
            var parts = line.Split(':', 2);
            var shortKey = parts[0].Trim();
            var rawValue = parts[1].Trim();
            var fullKey = ShortToFull.TryGetValue(shortKey, out var mapped) ? mapped : shortKey;
            loaded[fullKey] = ParseTyped(rawValue);
        }
        return loaded.Count == 0 ? null : loaded;
    }
    private static object ParseTyped(string raw)
    {
        var t = raw.Trim().ToLowerInvariant();
        if (t is "true" or "1" or "yes" or "on") return true;
        if (t is "false" or "0" or "no" or "off") return false;
        return int.TryParse(raw.Trim(), out var i) ? i : raw.Trim();
    }
}
