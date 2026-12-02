namespace TRIO2026.Core.Entities;

/// <summary>
/// 已儲存的 Custom program — 對應 main.db 的 SavedProgram 表
///
/// 線框圖 18 便利貼：
///   Custom program 可以儲存最多 4 個
///   1. 僅儲存 Custom assay assignment、PCR setup
///   2. Sample entry 資訊不會儲存，每次都要重新輸入
///   3. 若選已儲存的 program，後續頁面會自動帶出已儲存的設定，使用者依然需要確認
///
/// 設定內容以 JSON 存在 SettingsJson（對應 CustomProgramSettings），
/// 19～21 新增欄位時不需要再改資料表。
/// </summary>
public class SavedProgram
{
    /// <summary>可儲存的程式數（18 便利貼：最多 4 個；線框圖畫面為 6 格，以便利貼為準）</summary>
    public const int MaxSlots = 4;

    public int Id { get; set; }

    /// <summary>程式槽位 1～MaxSlots（唯一）</summary>
    public int Slot { get; set; }

    /// <summary>顯示名稱</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>CustomProgramSettings 的 JSON</summary>
    public string SettingsJson { get; set; } = "{}";

    // ── 稽核 ──
    public string CreatedAt { get; set; } = string.Empty;
    public string CreatedBy { get; set; } = string.Empty;
    public string? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
}
