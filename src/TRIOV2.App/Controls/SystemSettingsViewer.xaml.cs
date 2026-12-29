using System.Windows;
using System.Windows.Controls;
using TRIO2026.App.Services;

namespace TRIO2026.App.Controls;

/// <summary>
/// 系統設定唯讀檢視（Root 第二階段 2B；Service／Root 使用）
/// 只列出 system_config.db 的設定值，不提供修改；權限由 MaintenanceLogService 再檢查。
///
/// 製作者: Office of William
/// </summary>
public partial class SystemSettingsViewer : UserControl
{
    /// <summary>使用者按下「返回」</summary>
    public event EventHandler? BackRequested;

    public SystemSettingsViewer()
    {
        InitializeComponent();
    }

    public async Task OpenAsync(MaintenanceLogService service)
    {
        var loc = LocalizationService.Instance;
        SettingsList.ItemsSource = null;
        var settings = await service.GetSystemSettingsAsync();
        if (settings == null)
        {
            NoteText.Text = loc["AccountMgmt.ErrorPermission"];
            return;
        }

        NoteText.Text = string.Format(loc["MaintLog.SettingsNote"], settings.Count);
        SettingsList.ItemsSource = settings.Select(s => new SettingDisplayRow(s)).ToList();
    }

    private void OnBackClick(object sender, RoutedEventArgs e) => BackRequested?.Invoke(this, EventArgs.Empty);
}

/// <summary>設定列（顯示用）；系統自動寫入的唯讀設定在鍵名後加 🔒</summary>
public sealed class SettingDisplayRow
{
    public SettingDisplayRow(SettingRow row) => Row = row;

    public SettingRow Row { get; }
    public string Category => Row.Category;
    public string KeyLabel => Row.IsReadOnly ? $"{Row.Key} 🔒" : Row.Key;
    public string Value => Row.Value;
    public string Description => Row.Description ?? "";
}
