namespace TRIO2026.Core.Interfaces;

/// <summary>掃描用途（實機掃描器可忽略；模擬器依此產生合理的測試內容）</summary>
public enum ScanTarget
{
    /// <summary>05 套組 QR code</summary>
    Kit,

    /// <summary>06 PCR 盤條碼</summary>
    PcrPlate,

    /// <summary>07 Sample ID</summary>
    SampleId,

    /// <summary>07 Elution tube ID</summary>
    ElutionTube
}

/// <summary>
/// 條碼／QR code 掃描器介面（線框圖 05 套組、06 PCR 盤 ID、07 Sample／Elution ID）。
///
/// 目前由 MockBarcodeScannerService 模擬；實機掃描器（例如 HID 鍵盤模式或序列埠）
/// 完成後替換實作並注入即可。
/// </summary>
public interface IBarcodeScannerService
{
    /// <summary>
    /// 觸發一次掃描並等待結果。
    /// </summary>
    /// <param name="target">掃描用途</param>
    /// <returns>讀到的內容；逾時、取消或讀取失敗時回傳 null</returns>
    Task<string?> ScanAsync(ScanTarget target, CancellationToken cancellationToken = default);
}
