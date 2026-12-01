using System.Diagnostics;
using TRIO2026.Core.Interfaces;

namespace TRIO2026.App.Services;

/// <summary>
/// 掃描器的模擬實作（開發/測試用）。每次掃描等待 600 ms 後回傳測試內容：
///   - Kit：依序回傳萃取套組、兩個檢測套組、一個無法辨識的條碼（循環）
///   - PcrPlate：PCR + 6 位數
///   - SampleId：S-0001、S-0002…
///   - ElutionTube：TR-100001、TR-100002…
/// </summary>
public class MockBarcodeScannerService : IBarcodeScannerService
{
    private static readonly string[] KitSamples =
    {
        "83015|LOT-E2401",
        "82032|LOT-D2402",
        "PIK3CA|LOT-D2403",
        "99999|LOT-X0000",
    };

    private int _nextKit;
    private int _nextSample;
    private int _nextElution;
    private readonly Random _random = new();

    public async Task<string?> ScanAsync(ScanTarget target, CancellationToken cancellationToken = default)
    {
        await Task.Delay(600, cancellationToken);

        string value;
        switch (target)
        {
            case ScanTarget.Kit:
                value = KitSamples[_nextKit];
                _nextKit = (_nextKit + 1) % KitSamples.Length;
                break;
            case ScanTarget.PcrPlate:
                value = $"PCR{_random.Next(100000, 999999)}";
                break;
            case ScanTarget.SampleId:
                value = $"S-{++_nextSample:0000}";
                break;
            default:
                value = $"TR-{100000 + ++_nextElution}";
                break;
        }

        Debug.WriteLine($"[MockScanner] {target}: {value}");
        return value;
    }
}
