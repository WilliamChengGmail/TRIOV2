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

    /// <summary>20 Custom assay assignment</summary>
    public CustomAssaySettings Assay { get; set; } = new();
}

/// <summary>
/// 20 Custom assay assignment。
/// 線框圖 20：選擇萃取流程（掃描或下拉）、BR／HS 定量與體積、NanoDrop；
/// 做 Custom PCR（19）時另輸入核酸量、PCR 樣本體積與 Mastermix 體積。
/// PCR 欄位的範圍與預設值為暫定，待正式規格確認。
/// </summary>
public class CustomAssaySettings
{
    public const int MinNucleicAcidNg = 1;
    public const int MaxNucleicAcidNg = 200;
    public const int MinPcrSampleVolumeUl = 1;
    public const int MaxPcrSampleVolumeUl = 20;
    public const int MinMastermixVolumeUl = 5;
    public const int MaxMastermixVolumeUl = 50;

    /// <summary>每個樣本可選的定量體積 µL（線框圖 20：2 µL／5 µL）</summary>
    public static IReadOnlyList<int> QuantificationVolumes { get; } = new[] { 2, 5 };

    /// <summary>NanoDrop 每次量測用量 µL（暫定）</summary>
    public const int NanoDropVolumeUl = 2;

    /// <summary>萃取套組產品編碼（只存編碼；批號每次由掃描帶入）</summary>
    public string? ExtractionKitCode { get; set; }

    /// <summary>定量方式：Broad Range／High Sensitivity 二選一</summary>
    public QuantificationMode QuantificationMode { get; set; } = QuantificationMode.BroadRange;

    /// <summary>每個樣本的定量體積 µL（2 或 5）</summary>
    public int QuantificationVolumeUl { get; set; } = 2;

    /// <summary>是否做 NanoDrop 量測</summary>
    public bool NanoDropEnabled { get; set; }

    // ── PCR（19 確定做 Custom PCR 時才使用） ──

    /// <summary>Total nucleic acid input（ng）</summary>
    public int NucleicAcidInputNg { get; set; } = 10;

    /// <summary>每個反應的 PCR 樣本體積 µL</summary>
    public int PcrSampleVolumeUl { get; set; } = 5;

    /// <summary>每個反應的 Mastermix 體積 µL</summary>
    public int MastermixVolumeUl { get; set; } = 15;
}

/// <summary>
/// 20 的溶出液體積檢查（20 便利貼邏輯 4：檢查體積是否足夠，不足顯示 20.1）。
///
/// 暫定：每個樣本需要的溶出液 = 定量體積 + NanoDrop 用量（有勾選時）
///   + Custom PCR 時 PCR 樣本體積 × 每個樣本的 Mastermix 數；
/// 需 ≤ 萃取套組的溶出體積。套組未定義溶出體積時不檢查。
/// </summary>
public static class ElutionVolumeCheck
{
    public static int RequiredUl(CustomAssaySettings assay, PcrPlateSetup pcr)
        => assay.QuantificationVolumeUl
           + (assay.NanoDropEnabled ? CustomAssaySettings.NanoDropVolumeUl : 0)
           + (pcr.CustomPcrEnabled ? assay.PcrSampleVolumeUl * pcr.MastermixesPerSample : 0);

    public static bool IsSufficient(CustomAssaySettings assay, PcrPlateSetup pcr, int? elutionVolumeUl)
        => elutionVolumeUl is not int available || RequiredUl(assay, pcr) <= available;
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

    /// <summary>21 Auto-fill 的樣本排列方向（預設 Vertical）</summary>
    public PlateOrientation Orientation { get; set; } = PlateOrientation.Vertical;
}

/// <summary>21 樣本排列方向</summary>
public enum PlateOrientation
{
    /// <summary>縱向：A1→H1→A2…（逐行往下）</summary>
    Vertical,

    /// <summary>橫向：A1→A12→B1…（逐列往右）</summary>
    Horizontal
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
