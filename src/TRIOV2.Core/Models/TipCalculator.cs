namespace TRIO2026.Core.Models;

/// <summary>
/// 計算本次實驗需要的濾芯吸頭數（線框圖 14：系統須自行計算 tip 是否足夠）。
///
/// 暫定公式（待正式流程腳本確認）：
///   每個樣本 4 支（萃取、溶出轉移、定量、PCR 加樣）
///   每個檢測套組 3 支（Mastermix、NC、PC 分注）
///   定量標準品 4 支
/// </summary>
public static class TipCalculator
{
    public const int TipsPerSample = 4;
    public const int TipsPerDetectionKit = 3;
    public const int QuantificationStandardTips = 4;

    public static int RequiredTips(RunSession session)
        => session.SelectedSampleCount * TipsPerSample
           + session.DetectionKits.Count * TipsPerDetectionKit
           + QuantificationStandardTips;
}
