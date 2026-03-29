namespace MC2RobotIntegration31.Models;
public sealed class AppState
{
    public int TrayBatches { get; set; } = 1;
    public int Batch1Count { get; set; }
    public int Batch2Count { get; set; }
    public int Batch3Count { get; set; }
    public int InitialCount { get; set; }
    public int Initial { get => InitialCount; set => InitialCount = value; }
    public int PalletCount { get; set; }
    public int CurrentCount { get; set; }
    public int Spacer1Count { get; set; }
    public int Spacer2Count { get; set; }
    public int Picked { get; set; }
    public int Done { get; set; }
    public bool Batch1Locked { get; set; }
    public bool Batch2Locked { get; set; }
    public bool Batch3Locked { get; set; }
    public bool TotalLocked { get; set; }
    public bool TrayConfirmed { get; set; }
    public bool LockIn { get; set; }
    public bool ApplyingExternalState { get; set; }
    public bool TrayHidden { get; set; }
    public int EffectiveCapacity => AppConstants.MaxTray - Math.Clamp(InitialCount, 0, AppConstants.MaxTray);
    public int TotalTarget => Batch1Count + Batch2Count + Batch3Count;
    public int GetSegmentSpan(int countValue) => countValue > 5 ? 10 : 5;
    public int GetBatchLimit(int batchNo)
    {
        int remaining = EffectiveCapacity;
        if (TrayBatches == 3)
        {
            if (batchNo == 1) return Math.Max(0, Math.Min(10 - InitialCount, remaining));
            if (batchNo == 2) { remaining -= Batch1Count; return Math.Max(0, Math.Min(10, remaining)); }
            if (batchNo == 3) { remaining -= (Batch1Count + Batch2Count); return Math.Max(0, Math.Min(10, remaining)); }
            return 0;
        }
        if (batchNo == 1) return remaining;
        if (batchNo == 2) { remaining -= Batch1Count; return Math.Max(0, remaining); }
        if (batchNo == 3) { remaining -= (Batch1Count + Batch2Count); return Math.Max(0, remaining); }
        return 0;
    }
    public void Normalize()
    {
        if (TrayBatches is not (1 or 2 or 3)) TrayBatches = 1;
        InitialCount = Math.Clamp(InitialCount, 0, AppConstants.MaxTray);
        if (TrayBatches == 3)
        {
            Batch1Count = Math.Clamp(Batch1Count, 0, GetBatchLimit(1));
            Batch2Count = Math.Clamp(Batch2Count, 0, GetBatchLimit(2));
            Batch3Count = Math.Clamp(Batch3Count, 0, GetBatchLimit(3));
        }
        else
        {
            Batch1Count = Math.Clamp(Batch1Count, 0, EffectiveCapacity);
            Batch2Count = Math.Clamp(Batch2Count, 0, Math.Max(0, EffectiveCapacity - Batch1Count));
            Batch3Count = 0; Batch3Locked = false;
            if (TrayBatches == 1) { Batch2Count = 0; Batch2Locked = false; }
        }
        Picked = Math.Max(0, Picked);
        PalletCount = Picked;
        Done = Done != 0 ? 1 : 0;
        CurrentCount = Math.Max(0, Batch1Count + Batch2Count - PalletCount);
        RecomputeSpacers();
    }
    public void RecomputeSpacers()
    {
        Spacer1Count = 0; Spacer2Count = 0;
        if (TrayBatches == 3)
        {
            int batch1Effective = InitialCount + Batch1Count;
            int batch1End = batch1Effective;
            int batch2Start = Batch2Count > 0 ? GetSegmentSpan(batch1Effective) : batch1End;
            int batch2End = batch2Start + Batch2Count;
            int batch3Start = Batch3Count > 0 ? batch2Start + GetSegmentSpan(Batch2Count) : batch2End;
            Spacer1Count = Math.Max(0, batch2Start - batch1End);
            Spacer2Count = Math.Max(0, batch3Start - batch2End);
        }
        else if (TrayBatches == 2)
        {
            Spacer1Count = (Batch2Count > 0 && (Batch1Count + Batch2Count) < EffectiveCapacity) ? 1 : 0;
        }
    }
    public string SnapshotText()
    {
        Normalize();
        return "MC2_Tray_Batches=" + TrayBatches + ";MC2_Batch1_Count=" + Batch1Count + ";MC2_Batch2_Count=" + Batch2Count + ";MC2_Batch3_Count=" + Batch3Count + ";MC2_Initial_Count=" + InitialCount + ";MC2_Pallet_Count=" + PalletCount + ";MC2_Current_Count=" + CurrentCount + ";MC2_Spacer1_Count=" + Spacer1Count + ";MC2_Spacer2_Count=" + Spacer2Count + ";picked_R=" + Picked + ";Done_Right=" + Done + ";Batch1_Locked=" + Batch1Locked + ";Batch2_Locked=" + Batch2Locked + ";Batch3_Locked=" + Batch3Locked + ";Total_Locked=" + TotalLocked;
    }
    public int? GetUrValue(string key) => key switch
    {
        "MC2_Tray_Batches" => TrayBatches,
        "MC2_Batch1_Count" => Batch1Count,
        "MC2_Batch2_Count" => Batch2Count,
        "MC2_Batch3_Count" => Batch3Count,
        "MC2_Initial" => InitialCount,
        "MC2_Initial_Count" => InitialCount,
        "MC2_Pallet_Count" => PalletCount,
        "MC2_Current_Count" => CurrentCount,
        "MC2_Spacer1_Count" => Spacer1Count,
        "MC2_Spacer2_Count" => Spacer2Count,
        "picked_R" => Picked,
        "Done_Right" => Done,
        "Batch1_Locked" => Batch1Locked ? 1 : 0,
        "Batch2_Locked" => Batch2Locked ? 1 : 0,
        "Batch3_Locked" => Batch3Locked ? 1 : 0,
        "Total_Locked" => TotalLocked ? 1 : 0,
        _ => null,
    };
}
