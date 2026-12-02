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
}
