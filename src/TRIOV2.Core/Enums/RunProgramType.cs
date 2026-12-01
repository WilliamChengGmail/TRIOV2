namespace TRIO2026.Core.Enums;

/// <summary>
/// 實驗流程類型（對應 UI 線框圖 04 → 05 IntelliPlex、17 → 18 Custom）
/// </summary>
public enum RunProgramType
{
    /// <summary>IntelliPlex 套組流程：掃描 Kit QR code 後依套組決定參數</summary>
    IntelliPlex,

    /// <summary>Custom 自訂流程：使用者自訂萃取／PCR 參數，可儲存為程式</summary>
    Custom
}
