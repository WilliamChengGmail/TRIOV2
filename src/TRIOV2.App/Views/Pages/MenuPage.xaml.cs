using System.Windows;
using System.Windows.Controls;
using TRIO2026.App.Controls;
using TRIO2026.App.Services;
using TRIO2026.App.Views;
using TRIO2026.Core;
using TRIO2026.Core.Enums;

namespace TRIO2026.App.Views.Pages;

/// <summary>
/// MenuPage — 02 主選單頁面，5 個功能按鈕（Admin 另有「帳號管理」卡片）
/// 使用者選單由共用 UserMenuControl 處理
/// </summary>
public partial class MenuPage : UserControl
{
    private readonly SessionService _sessionService;
    private readonly OverlayDialog _dialogOverlay;
    private readonly SystemSettingService _systemSettings;

    public MenuPage(SessionService sessionService,
        OverlayDialog dialogOverlay, LoginOverlay loginOverlay,
        AuthService authService, TokenService tokenService,
        SystemSettingService systemSettings)
    {
        InitializeComponent();
        _sessionService = sessionService;
        _dialogOverlay = dialogOverlay;
        _systemSettings = systemSettings;

        // 初始化共用使用者選單
        UserMenu.Initialize(sessionService,
            dialogOverlay, loginOverlay, authService, tokenService, systemSettings);

        // 根據 Device.operation_mode 控制按鈕啟用狀態
        ApplyOperationMode();
    }

    /// <summary>
    /// 依據 DeviceOperationMode 設定決定 IntelliPlex / Custom 按鈕啟用狀態
    /// Combo       → 兩者皆啟用
    /// IntelliPlex → IntelliPlex 啟用, Custom 停用
    /// Custom      → Custom 啟用, IntelliPlex 停用
    /// </summary>
    private void ApplyOperationMode()
    {
        var mode = _systemSettings.DeviceOperationMode;
        Console.WriteLine($"[MenuPage] Device operation mode: {mode}");

        switch (mode)
        {
            case "Combo":
                BtnIntelliPlex.IsEnabled = true;
                BtnCustom.IsEnabled = true;
                break;
            case "Custom":
                BtnIntelliPlex.IsEnabled = false;
                BtnCustom.IsEnabled = true;
                break;
            case "IntelliPlex":
            default:
                BtnIntelliPlex.IsEnabled = true;
                BtnCustom.IsEnabled = false;
                break;
        }
    }

    /// <summary>供外部呼叫刷新使用者顯示</summary>
    public void RefreshUserDisplay()
    {
        UserMenu.RefreshUserDisplay();
        ApplyRoleLayout();
    }

    /// <summary>
    /// 依角色調整第二列卡片：Admin 顯示「帳號管理」卡片（UV 縮為一欄），
    /// User 不顯示（UV 橫跨兩欄）。服務層與 AppShell 導航另有權限檢查。
    /// </summary>
    private void ApplyRoleLayout()
    {
        var isAdmin = _sessionService.CurrentRole is RoleLevel.Admin;
        BtnAccountMgmt.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;
        Grid.SetColumnSpan(BtnUV, isAdmin ? 1 : 2);
    }

    // ── 功能按鈕 ──

    private void OnIntelliPlexClick(object sender, RoutedEventArgs e)
    {
        EventLogService.Instance.LogButtonClick("MenuPage", "IntelliPlex");
        var shell = Window.GetWindow(this) as AppShell;
        shell?.NavigateTo("runIntelliPlex");
    }

    private void OnCustomClick(object sender, RoutedEventArgs e)
    {
        EventLogService.Instance.LogButtonClick("MenuPage", "Custom");
        var shell = Window.GetWindow(this) as AppShell;
        shell?.NavigateTo("runCustom");
    }

    private void OnDataClick(object sender, RoutedEventArgs e)
    {
        EventLogService.Instance.LogButtonClick("MenuPage", "Data");

        var shell = Window.GetWindow(this) as AppShell;
        shell?.NavigateTo("data");
    }

    private async void OnSettingClick(object sender, RoutedEventArgs e)
    {
        EventLogService.Instance.LogButtonClick("MenuPage", "Setting");
        await _dialogOverlay.ShowAsync("Setting", "功能開發中...", "確定", OverlayDialogIcon.Info);
    }

    private void OnUVClick(object sender, RoutedEventArgs e)
    {
        EventLogService.Instance.LogButtonClick("MenuPage", "UV");
        var shell = Window.GetWindow(this) as AppShell;
        shell?.NavigateTo("uv");
    }

    private void OnAccountMgmtClick(object sender, RoutedEventArgs e)
    {
        EventLogService.Instance.LogButtonClick("MenuPage", "AccountMgmt");
        var shell = Window.GetWindow(this) as AppShell;
        shell?.NavigateTo("accountMgmt");
    }
}
