using TRIO2026.Core.Enums;

namespace TRIO2026.Core.Interfaces;

/// <summary>
/// 平台檢查（相機／感測器）。
///
/// 線框圖 13：先做 auto-check 檢查各站耗材有沒有放，再做液位檢查（14）。
/// 目前只有模擬實作，實際硬體介面待韌體規格確認。
/// </summary>
public interface IDeckInspectionService
{
    /// <summary>檢查單一站的耗材是否已放置</summary>
    Task<StationCheckResult> CheckPlacementAsync(DeckStation station, CancellationToken cancellationToken = default);
}

/// <summary>單一站的放置檢查結果</summary>
/// <param name="Station">檢查的站</param>
/// <param name="IsPlaced">耗材是否已放置</param>
/// <param name="Detail">未放置時的補充說明（例如缺少的位置），可為 null</param>
public sealed record StationCheckResult(DeckStation Station, bool IsPlaced, string? Detail = null);
