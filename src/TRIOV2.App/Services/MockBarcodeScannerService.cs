using System.Diagnostics;
using TRIO2026.Core.Interfaces;

namespace TRIO2026.App.Services;

/// <summary>
/// 掃描器的模擬實作（開發/測試用）。
///
/// 每次掃描等待 600 ms 後，依序回傳下列測試內容（循環）：
/// 萃取套組、兩個檢測套組、一個無法辨識的條碼，方便在模擬器走過成功與失敗情境。
/// </summary>
public class MockBarcodeScannerService : IBarcodeScannerService
{
    private static readonly string[] Samples =
    {
        "83015|LOT-E2401",
        "82032|LOT-D2402",
        "PIK3CA|LOT-D2403",
        "99999|LOT-X0000",
    };

    private int _next;

    public async Task<string?> ScanAsync(CancellationToken cancellationToken = default)
    {
        await Task.Delay(600, cancellationToken);
        var value = Samples[_next];
        _next = (_next + 1) % Samples.Length;
        Debug.WriteLine($"[MockScanner] {value}");
        return value;
    }
}
