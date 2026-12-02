using TRIO2026.Core.Enums;

namespace TRIO2026.Core.Models;

/// <summary>
/// 一次實驗設定的暫存資料，從 05（IntelliPlex）或 18（Custom）開始建立，
/// 一路帶到 15 執行；執行時再寫入 data.db 的 TestRecord / SampleResult。
///
/// 回首頁或流程結束時整個丟棄（線框圖 08：回首頁會清除所有設定）。
/// </summary>
public class RunSession
{
    /// <summary>機台樣本位置數（06 的 24 條試劑條）</summary>
    public const int SamplePositionCount = 24;

    /// <summary>IntelliPlex 最多可選的檢測套組數（05 便利貼）</summary>
    public const int MaxDetectionKits = 2;

    public RunSession(RunProgramType programType)
    {
        ProgramType = programType;
        CreatedAt = DateTime.Now;
        for (int i = 1; i <= SamplePositionCount; i++)
            Samples.Add(new RunSample(i));
    }

    /// <summary>流程類型</summary>
    public RunProgramType ProgramType { get; }

    /// <summary>建立時間</summary>
    public DateTime CreatedAt { get; }

    // ── 18 已儲存程式（Custom） ──

    /// <summary>從 18 選取的已儲存程式槽位；null 代表建立新程式</summary>
    public int? SavedProgramSlot { get; set; }

    /// <summary>選取的已儲存程式名稱（顯示用）</summary>
    public string? SavedProgramName { get; set; }

    /// <summary>
    /// Custom 設定（19～21 編輯）。選取已儲存程式時以其內容帶入，
    /// 使用者在各頁仍需確認（18 便利貼第 3 點）。
    /// </summary>
    public CustomProgramSettings CustomSettings { get; set; } = new();

    // ── 05 套組 ──

    /// <summary>萃取套組（例如 83015 FFPE DNA/RNA）與批號</summary>
    public KitSelection? ExtractionKit { get; set; }

    /// <summary>檢測套組與批號（IntelliPlex 最多 2 個，依選取順序對應報表 Kit 1／Kit 2）</summary>
    public List<KitSelection> DetectionKits { get; } = new();

    // ── 環境控制（依套組自動開啟，使用者可在標題列切換） ──

    public bool HepaRequested { get; set; }
    public bool CoolingRequested { get; set; }

    // ── 06 樣本登錄 ──

    /// <summary>PCR 盤 ID</summary>
    public string? PcrPlateId { get; set; }

    /// <summary>24 個樣本位置（Position 1–24）</summary>
    public List<RunSample> Samples { get; } = new();

    /// <summary>已選取的樣本數</summary>
    public int SelectedSampleCount => Samples.Count(s => s.IsSelected);

    /// <summary>
    /// 本次最多可選的樣本數。IntelliPlex 為 24；
    /// Custom 由 19 PCR plate setup 的 Samples 數量決定（線框圖 06 便利貼第 7 點）。
    /// </summary>
    public int MaxSampleCount { get; set; } = SamplePositionCount;

    // ── 12 液位檢查設定 ──

    /// <summary>需要液位檢查的區域（預設全選）</summary>
    public InspectionArea InspectionAreas { get; set; } = InspectionArea.All;

    /// <summary>清除所有樣本與 PCR 盤 ID（06.1 返回上一步時）</summary>
    public void ClearSamples()
    {
        PcrPlateId = null;
        foreach (var s in Samples)
        {
            s.IsSelected = false;
            s.SampleId = null;
            s.ElutionTubeId = null;
        }
    }
}

/// <summary>
/// 單一樣本位置（06／07）
/// </summary>
public class RunSample
{
    public RunSample(int position) => Position = position;

    /// <summary>樣本位置 1–24</summary>
    public int Position { get; }

    /// <summary>是否已加入本次實驗</summary>
    public bool IsSelected { get; set; }

    /// <summary>Sample ID（掃描或手動輸入，可為空）</summary>
    public string? SampleId { get; set; }

    /// <summary>Elution tube ID（必須掃描輸入）</summary>
    public string? ElutionTubeId { get; set; }
}
