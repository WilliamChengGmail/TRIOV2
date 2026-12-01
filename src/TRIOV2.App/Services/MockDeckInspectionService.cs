using System.Diagnostics;
using TRIO2026.Core.Enums;
using TRIO2026.Core.Interfaces;

namespace TRIO2026.App.Services;

/// <summary>
/// 平台檢查的模擬實作（開發/測試用）。
/// 為了能走到各種錯誤處理流程，每次程式啟動後：
///   - 13：第一次檢查 PCR 盤回報未放置（走 Rescan），之後都已放置
///   - 14：各區第一次液位檢查回報定量區 STD2、PCR 試劑區 Control 1 不正確，之後全部通過；
///         PCR 試劑區剩餘 23 次反應（線框圖 14 範例）
///   - 14：第一次計算吸頭回報 20 支（不足，走 14.1 補 tip），之後 96 支
/// </summary>
public class MockDeckInspectionService : IDeckInspectionService
{
    private bool _pcrPlateReported;
    private readonly HashSet<InspectionArea> _liquidReported = new();
    private bool _tipShortageReported;

    public async Task<StationCheckResult> CheckPlacementAsync(DeckStation station, CancellationToken cancellationToken = default)
    {
        await Task.Delay(500, cancellationToken);

        var result = station == DeckStation.PcrPlate && !_pcrPlateReported
            ? new StationCheckResult(station, false)
            : new StationCheckResult(station, true);

        if (station == DeckStation.PcrPlate) _pcrPlateReported = true;

        Log("Placement Check", $"{station}={(result.IsPlaced ? "Placed" : "Missing")}");
        return result;
    }

    public async Task<LiquidLevelAreaResult> CheckLiquidLevelAsync(InspectionArea area, CancellationToken cancellationToken = default)
    {
        await Task.Delay(700, cancellationToken);

        var fail = _liquidReported.Add(area);
        LiquidLevelAreaResult result = area switch
        {
            InspectionArea.Quantification => new(area, fail ? new[] { "STD2" } : Array.Empty<string>()),
            InspectionArea.PcrReagent => new(area, fail ? new[] { "Control 1" } : Array.Empty<string>(), 23),
            _ => new(area, Array.Empty<string>()),
        };

        Log("Liquid Level Check", $"{area}={(result.AllPass ? "Pass" : string.Join(",", result.FailedPositions))}");
        return result;
    }

    public async Task<int> CountTipsAsync(CancellationToken cancellationToken = default)
    {
        await Task.Delay(500, cancellationToken);
        var count = _tipShortageReported ? 96 : 20;
        _tipShortageReported = true;
        Log("Tip Count", count.ToString());
        return count;
    }

    private static void Log(string title, string detail)
    {
        Debug.WriteLine($"[MockDeckInspection] {title}: {detail}");
        EventLogService.Instance?.LogInfo("Hardware", "MockDeckInspection",
            TRIO2026.Core.ErrorCodes.GeneralInfo, title, detail);
    }
}
