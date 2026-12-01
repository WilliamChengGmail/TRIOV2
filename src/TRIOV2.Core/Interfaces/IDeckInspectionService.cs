using TRIO2026.Core.Enums;

namespace TRIO2026.Core.Interfaces;

/// <summary>
/// 平台檢查（相機／感測器）。
///
/// 線框圖 13：先做 auto-check 檢查各站耗材有沒有放，再做液位檢查（14）。
/// 14 另需計算吸頭是否足夠。
/// 目前只有模擬實作，實際硬體介面待韌體規格確認。
/// </summary>
public interface IDeckInspectionService
{
    /// <summary>檢查單一站的耗材是否已放置（13）</summary>
    Task<StationCheckResult> CheckPlacementAsync(DeckStation station, CancellationToken cancellationToken = default);

    /// <summary>檢查單一區域的液位（14），只檢查 12 勾選的區域</summary>
    Task<LiquidLevelAreaResult> CheckLiquidLevelAsync(InspectionArea area, CancellationToken cancellationToken = default);

    /// <summary>計算平台上可用的濾芯吸頭數（14：判斷是否需要補 tip）</summary>
    Task<int> CountTipsAsync(CancellationToken cancellationToken = default);
}

/// <summary>單一站的放置檢查結果</summary>
/// <param name="Station">檢查的站</param>
/// <param name="IsPlaced">耗材是否已放置</param>
/// <param name="Detail">未放置時的補充說明（例如缺少的位置），可為 null</param>
public sealed record StationCheckResult(DeckStation Station, bool IsPlaced, string? Detail = null);

/// <summary>單一區域的液位檢查結果</summary>
/// <param name="Area">檢查區域（單一旗標）</param>
/// <param name="FailedPositions">液位不正確的位置（例如 "STD2"、"Control 1"）；空集合代表全部通過</param>
/// <param name="RemainingPcrReactions">PCR 試劑區：剩餘可做的反應數；其他區域為 null</param>
public sealed record LiquidLevelAreaResult(
    InspectionArea Area,
    IReadOnlyList<string> FailedPositions,
    int? RemainingPcrReactions = null)
{
    public bool AllPass => FailedPositions.Count == 0;
}
