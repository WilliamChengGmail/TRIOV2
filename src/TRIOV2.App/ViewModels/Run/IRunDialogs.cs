namespace TRIO2026.App.ViewModels.Run;

/// <summary>
/// 步驟 ViewModel 需要的對話框與輸入功能，由 RunWizardPage 實作
/// （使用共用 OverlayDialog 與 TouchKeyboardOverlay）。
/// </summary>
public interface IRunDialogs
{
    /// <summary>警告確認（確認／取消），使用者確認回傳 true</summary>
    Task<bool> ConfirmAsync(string title, string message, string confirmText, string cancelText);

    /// <summary>警告訊息（單一 OK 按鈕，例如 19.1 Insufficient well capacity）</summary>
    Task AlertAsync(string title, string message, string okText);

    /// <summary>
    /// 開啟觸控鍵盤輸入文字（接上實體鍵盤或 HID 掃描器時也可直接打字後按 Enter）。
    /// </summary>
    /// <returns>使用者確認的文字；取消時回傳 null</returns>
    Task<string?> InputTextAsync(string title, string initialText);
}
