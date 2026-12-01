namespace TRIO2026.Core.Models;

/// <summary>套組類型（線框圖 05：IntelliPrep Extraction Kit／IntelliPlex Detection Kit）</summary>
public enum KitType
{
    /// <summary>萃取套組（每次實驗選 1 個）</summary>
    Extraction,

    /// <summary>檢測套組（PCR，每次實驗最多 2 個）</summary>
    Detection
}

/// <summary>
/// 套組定義（產品編碼、名稱、對機台的需求）。
/// </summary>
/// <param name="ProductCode">產品編碼，也是 QR code 內用來辨識套組的值</param>
/// <param name="Name">產品名稱</param>
/// <param name="Type">萃取或檢測</param>
/// <param name="RequiresHepa">選到時自動開啟 HEPA（線框圖 05：Sepsis）</param>
/// <param name="RequiresCooling">選到時自動開啟 Cooling（線框圖 05：PCR）</param>
/// <param name="ExtractionSampleVolume">萃取樣本體積（顯示用，例如 "2 mL"；null 表示 N/A）</param>
/// <param name="ElutionVolumeUl">溶出體積 µL（null 表示 N/A）</param>
public record KitDefinition(
    string ProductCode,
    string Name,
    KitType Type,
    bool RequiresHepa = false,
    bool RequiresCooling = false,
    string? ExtractionSampleVolume = null,
    int? ElutionVolumeUl = null)
{
    /// <summary>顯示名稱，與報表一致：「83015 FFPE DNA」</summary>
    public string DisplayName => $"{ProductCode} {Name}";
}

/// <summary>
/// 一次實驗選定的套組與批號（批號來自 QR code；從清單手動選取時為 null）。
/// </summary>
public class KitSelection
{
    public KitSelection(KitDefinition kit, string? lotNo)
    {
        Kit = kit;
        LotNo = lotNo;
    }

    public KitDefinition Kit { get; }
    public string? LotNo { get; set; }
}
