using System.Windows.Controls;
using System.Windows.Data;
using TRIO2026.App.Controls;
using TRIO2026.App.Services;
using TRIO2026.Core.Enums;

namespace TRIO2026.App.Views.Pages;

/// <summary>
/// ServiceModePage — Service 角色專用頁面（placeholder，功能後續實作）；
/// Root 登入後也沿用此頁（標題顯示 Root 維護模式，避免誤認為 Service）
/// 
/// 導航來源：
///   - 免登入模式：UserMenu 的 Service Mode 按鈕 → LoginOverlay 驗證成功
///   - 登入模式：Service/Admin 角色登入後直接導向
/// 
/// 製作者: Office of William
/// </summary>
public partial class ServiceModePage : UserControl
{
    private readonly SessionService _sessionService;

    public ServiceModePage(SessionService sessionService,
        OverlayDialog dialogOverlay, LoginOverlay loginOverlay,
        AuthService authService, TokenService tokenService,
        SystemSettingService systemSettings)
    {
        InitializeComponent();
        _sessionService = sessionService;
        UserMenu.IsMaintenanceHome = true; // 此頁即 Service／Root 的主畫面，不顯示 HOME
        ApplyRoleTitle();

        // 初始化共用使用者選單
        UserMenu.Initialize(sessionService,
            dialogOverlay, loginOverlay, authService, tokenService, systemSettings);
    }

    /// <summary>供外部呼叫刷新使用者顯示</summary>
    public void RefreshUserDisplay()
    {
        ApplyRoleTitle();
        UserMenu.RefreshUserDisplay();
    }

    /// <summary>依登入角色設定標題：Root 顯示「Root 維護模式」，其他顯示「Service Mode」（綁定語系，切換語言即時更新）</summary>
    private void ApplyRoleTitle()
    {
        var isRoot = !_sessionService.IsGuestMode && _sessionService.CurrentRole == RoleLevel.Root;
        ModeIcon.Text = isRoot ? "🛡️" : "🔧";
        ModeTitle.SetBinding(TextBlock.TextProperty, new Binding(isRoot ? "[ServiceMode.RootTitle]" : "[ServiceMode.Title]")
        {
            Source = LocalizationService.Instance
        });
    }
}
