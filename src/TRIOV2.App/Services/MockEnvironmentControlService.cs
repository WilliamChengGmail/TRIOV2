using System.Diagnostics;
using TRIO2026.Core.Interfaces;

namespace TRIO2026.App.Services;

/// <summary>
/// HEPA／Cooling 環境控制的模擬實作（開發/測試用）
///
/// 只在記憶體中切換狀態並寫入事件日誌，模擬 300 ms 硬體延遲。
/// 韌體完成後以真實實作替換 App.xaml.cs 中的 DI 註冊即可。
/// </summary>
public class MockEnvironmentControlService : IEnvironmentControlService
{
    private static readonly TimeSpan SimulatedLatency = TimeSpan.FromMilliseconds(300);

    public bool IsHepaOn { get; private set; }
    public bool IsCoolingOn { get; private set; }

    public event EventHandler? StateChanged;

    public async Task<bool> SetHepaAsync(bool on)
    {
        if (IsHepaOn == on) return true;
        await Task.Delay(SimulatedLatency);
        IsHepaOn = on;
        Log("HEPA", on);
        StateChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    public async Task<bool> SetCoolingAsync(bool on)
    {
        if (IsCoolingOn == on) return true;
        await Task.Delay(SimulatedLatency);
        IsCoolingOn = on;
        Log("Cooling", on);
        StateChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    private static void Log(string device, bool on)
    {
        Debug.WriteLine($"[MockEnv] {device} → {(on ? "ON" : "OFF")}");
        EventLogService.Instance?.LogInfo("Hardware", "MockEnvironmentControl",
            TRIO2026.Core.ErrorCodes.GeneralInfo,
            $"{device} {(on ? "On" : "Off")}", "Simulated");
    }
}
