namespace TRIO2026.Core.Enums;

/// <summary>
/// 平台上的耗材放置站（09 擺放提示、13 各站自動檢查共用）。
/// 實際站位與機構對應待正式機構圖確認。
/// </summary>
public enum DeckStation
{
    /// <summary>萃取條（10）</summary>
    ExtractionStrip,

    /// <summary>萃取試劑（10.1，依萃取套組）</summary>
    ExtractionReagent,

    /// <summary>定量試劑與檢測管（10.2）</summary>
    Quantitation,

    /// <summary>96 濾芯吸頭（10.3）</summary>
    Tips,

    /// <summary>PCR 試劑：Mastermix、NC、PC（10.4）</summary>
    PcrReagents,

    /// <summary>PCR 盤（10.5）</summary>
    PcrPlate
}
