using System.Diagnostics;
using TRIO2026.Core.Enums;
using TRIO2026.Core.Interfaces;

namespace TRIO2026.App.Services;

/// <summary>
/// 平台檢查的模擬實作（開發/測試用）。每站等待 500 ms。
/// 為了能走到「未放置 → Rescan」的流程，每次程式啟動後第一次檢查 PCR 盤時回報未放置，
/// 之後都回報已放置。
/// </summary>
public class MockDeckInspectionService : IDeckInspectionService
{
    private bool _pcrPlateReported;

    public async Task<StationCheckResult> CheckPlacementAsync(DeckStation station, CancellationToken cancellationToken = default)
    {
        await Task.Delay(500, cancellationToken);

        var result = station == DeckStation.PcrPlate && !_pcrPlateReported
            ? new StationCheckResult(station, false)
            : new StationCheckResult(station, true);

        if (station == DeckStation.PcrPlate) _pcrPlateReported = true;

        Debug.WriteLine($"[MockDeckInspection] {station}: {(result.IsPlaced ? "placed" : "missing")}");
        EventLogService.Instance?.LogInfo("Hardware", "DeckInspection", TRIO2026.Core.ErrorCodes.GeneralInfo,
            "Placement Check", $"{station}={(result.IsPlaced ? "Placed" : "Missing")}");
        return result;
    }
}
