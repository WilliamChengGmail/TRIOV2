namespace TRIO2026.Core.Models;

/// <summary>
/// 套組目錄與 QR code 解析。
///
/// ⚠️ 暫定資料：正式套組清單與 QR code 格式尚未提供。
///   - 83015／83026-1／830B1／82032 取自 docs/report_samples 的實際報表；
///   - ESR1／PIK3CA／NRAS 取自 ref_doc 線框圖 05、11，產品編碼待確認；
///   - QR code 暫定格式為「產品編碼|批號」（也接受只有產品編碼）。
/// 拿到正式資料後只需修改本檔（或改為從資料庫載入），畫面與流程不需變動。
/// </summary>
public static class KitCatalog
{
    public static IReadOnlyList<KitDefinition> All { get; } = new List<KitDefinition>
    {
        // ── 萃取套組 ──
        new("83015", "FFPE DNA/RNA", KitType.Extraction, ElutionVolumeUl: 60),
        new("83026-1", "DBS gDNA", KitType.Extraction, ElutionVolumeUl: 50),
        new("830B1", "Sepsis", KitType.Extraction, RequiresHepa: true,
            ExtractionSampleVolume: "2 mL", ElutionVolumeUl: 40),

        // ── 檢測套組（PCR → 自動開啟 Cooling） ──
        new("82032", "Lung Cancer Panel-DNA", KitType.Detection, RequiresCooling: true),
        // 產品編碼待確認：暫以基因名稱當編碼，顯示為「ESR1 Mutation Kit」
        new("ESR1", "Mutation Kit", KitType.Detection, RequiresCooling: true),
        new("PIK3CA", "Mutation Kit", KitType.Detection, RequiresCooling: true),
        new("NRAS", "Mutation Kit", KitType.Detection, RequiresCooling: true),
    };

    public static IEnumerable<KitDefinition> OfType(KitType type) => All.Where(k => k.Type == type);

    public static KitDefinition? FindByCode(string productCode) =>
        All.FirstOrDefault(k => string.Equals(k.ProductCode, productCode.Trim(), StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// 解析套組 QR code。
    /// 暫定格式：「產品編碼|批號」，分隔字元也接受 ; 或 ,；可只有產品編碼。
    /// </summary>
    /// <returns>找不到對應套組時 Kit 為 null</returns>
    public static (KitDefinition? Kit, string? LotNo) ParseQr(string raw)
    {
        var parts = raw.Trim().Split(new[] { '|', ';', ',' }, 2, StringSplitOptions.TrimEntries);
        var kit = parts.Length > 0 ? FindByCode(parts[0]) : null;
        var lot = parts.Length > 1 && parts[1].Length > 0 ? parts[1] : null;
        return (kit, lot);
    }
}
