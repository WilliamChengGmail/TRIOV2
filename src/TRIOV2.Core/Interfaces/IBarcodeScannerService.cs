namespace TRIO2026.Core.Interfaces;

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
    /// <returns>讀到的內容；逾時、取消或讀取失敗時回傳 null</returns>
    Task<string?> ScanAsync(CancellationToken cancellationToken = default);
}
