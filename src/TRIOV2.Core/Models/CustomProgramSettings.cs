namespace TRIO2026.Core.Models;

/// <summary>
/// Custom program 可儲存的設定（18 便利貼：僅儲存 Custom assay assignment、PCR setup）。
///
/// 以 JSON 存在 SavedProgram.SettingsJson。欄位由 19 PCR plate setup、20 Custom assay、
/// 21 PCR plate layout 實作時陸續加入；新增欄位時維持向下相容（舊 JSON 缺欄位即用預設值）。
/// </summary>
public class CustomProgramSettings
{
    /// <summary>格式版本，日後欄位有不相容變更時用來轉換</summary>
    public int SchemaVersion { get; set; } = 1;

    /// <summary>19 PCR plate setup</summary>
    public PcrPlateSetup PcrSetup { get; set; } = new();
}

/// <summary>PCR 盤排列方式（19 Load）</summary>
public enum PcrLoadMode
{
    /// <summary>21 依方向自動排列</summary>
    AutoFill,

    /// <summary>23／24 手動點選位置</summary>
    Manual
}

/// <summary>
/// 19 PCR plate setup。
/// 線框圖 19：先確認要做 Custom PCR，再輸入 PC、NC、Sample、Mastermix 數量並選擇自動或手動排列；
/// 不做 Custom PCR 可直接 Next。
/// </summary>
public class PcrPlateSetup
{
    public const int MinSamples = 1;
    public const int MaxSamples = RunSession.SamplePositionCount;
    public const int MaxControls = 8;
    public const int MinMastermixes = 1;
    public const int MaxMastermixes = 4;

    /// <summary>是否做 Custom PCR Reaction</summary>
    public bool CustomPcrEnabled { get; set; } = true;

    public int PositiveControls { get; set; } = 1;
    public int NegativeControls { get; set; } = 1;
    public int Samples { get; set; } = 1;

    /// <summary>每個樣本使用的 Mastermix 數</summary>
    public int MastermixesPerSample { get; set; } = 1;

    public PcrLoadMode LoadMode { get; set; } = PcrLoadMode.AutoFill;
}

/// <summary>
/// 19 的孔位容量計算（19 便利貼：需計算 96 孔盤扣除 diluent 需要的 24 格可否排得進去）。
///
/// 暫定：每個 Mastermix 各需要一組 Sample + PC + NC 的孔位，
/// 需要孔數 = Mastermix 數 × (Sample + PC + NC)，可用孔數 = 96 − 24 = 72。
/// </summary>
public static class PcrPlateCapacity
{
    public const int PlateWells = 96;
    public const int DiluentWells = 24;
    public const int AvailableWells = PlateWells - DiluentWells;

    public static int RequiredWells(PcrPlateSetup s)
        => s.MastermixesPerSample * (s.Samples + s.PositiveControls + s.NegativeControls);

    public static bool Fits(PcrPlateSetup s) => RequiredWells(s) <= AvailableWells;
}
