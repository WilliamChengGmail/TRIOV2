namespace TRIO2026.Core.Interfaces;

/// <summary>
/// 機台環境控制介面：HEPA 過濾與 Cooling 冷卻
///
/// 線框圖規則：
///   - 選到 Sepsis 套組自動開啟 HEPA，直到流程結束
///   - 選到 PCR 自動開啟 Cooling，直到流程結束
///   - 流程完成（15.2 Done）或回首頁時關閉兩者
///
/// 目前由 MockEnvironmentControlService 模擬，待韌體完成後替換實作並注入。
/// </summary>
public interface IEnvironmentControlService
{
    /// <summary>HEPA 是否運轉中</summary>
    bool IsHepaOn { get; }

    /// <summary>Cooling 是否運轉中</summary>
    bool IsCoolingOn { get; }

    /// <summary>開啟或關閉 HEPA</summary>
    /// <returns>true=硬體已切換成功</returns>
    Task<bool> SetHepaAsync(bool on);

    /// <summary>開啟或關閉 Cooling</summary>
    /// <returns>true=硬體已切換成功</returns>
    Task<bool> SetCoolingAsync(bool on);

    /// <summary>HEPA 或 Cooling 狀態改變（可能由硬體端觸發，非 UI 執行緒）</summary>
    event EventHandler? StateChanged;
}
