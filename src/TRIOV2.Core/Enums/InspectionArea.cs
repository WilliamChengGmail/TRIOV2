namespace TRIO2026.Core.Enums;

/// <summary>
/// 液位檢查區域（線框圖 12 Deep tube setting 的 Inspection Item）。
/// 可複選；14 檢查結果依此顯示各區域的結果。
/// </summary>
[Flags]
public enum InspectionArea
{
    None = 0,

    /// <summary>定量區（STD、Working Solution 等）</summary>
    Quantification = 1,

    /// <summary>樣本架區</summary>
    SampleRack = 2,

    /// <summary>PCR 試劑區（Mastermix、Control）</summary>
    PcrReagent = 4,

    All = Quantification | SampleRack | PcrReagent
}
