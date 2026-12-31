using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using TRIO2026.App.Controls;
using TRIO2026.App.Services;
using TRIO2026.Core.Enums;

namespace TRIO2026.App.Views.Pages;

/// <summary>
/// ServiceModePage — Service 角色專用頁面（Service 維護功能後續實作）；
/// Root 登入後也沿用此頁（標題顯示 Root 維護模式，避免誤認為 Service），
/// 並顯示 Root 功能（第二階段 2A，使用者 2026-12-29 定案）：
///   - 產生 Service 初始密碼（只顯示一次，同時顯示機台 UUID）
///   - 出廠前系統自檢 → 全部通過才可「完成出廠」
///   - Root 歷程（第二階段 2B）
/// Service／Root 共用：帳號管理入口（由右上角選單移到卡片）、
/// 系統事件紀錄（含封存）、系統設定唯讀檢視（第二階段 2B）。
/// 權限一律在服務層再檢查（RootMaintenanceService 僅 Root；MaintenanceLogService 依功能檢查）。
///
/// 導航來源：Service／Root 角色登入後直接導向。
///
/// 製作者: Office of William
/// </summary>
public partial class ServiceModePage : UserControl
{
    private readonly SessionService _sessionService;
    private readonly OverlayDialog _dialog;
    private readonly RootMaintenanceService _rootService;
    private readonly MaintenanceLogService _logService;

    public ServiceModePage(SessionService sessionService,
        OverlayDialog dialogOverlay, LoginOverlay loginOverlay,
        AuthService authService, TokenService tokenService,
        SystemSettingService systemSettings, RootMaintenanceService rootService,
        MaintenanceLogService logService)
    {
        InitializeComponent();
        _sessionService = sessionService;
        _dialog = dialogOverlay;
        _rootService = rootService;
        _logService = logService;
        LogViewer.BackRequested += (_, _) => ShowHome();
        SettingsViewer.BackRequested += (_, _) => ShowHome();
        UserMenu.IsMaintenanceHome = true; // 此頁即 Service／Root 的主畫面，不顯示 HOME
        ApplyRole();

        // 初始化共用使用者選單
        UserMenu.Initialize(sessionService,
            dialogOverlay, loginOverlay, authService, tokenService, systemSettings);
    }

    /// <summary>供外部呼叫刷新使用者顯示</summary>
    public void RefreshUserDisplay()
    {
        ApplyRole();
        UserMenu.RefreshUserDisplay();
    }

    private bool IsRoot => _sessionService.CurrentRole == RoleLevel.Root;

    /// <summary>
    /// 依登入角色設定標題與功能：Root 顯示「Root 維護模式」與 Root 功能卡片，
    /// 其他顯示「Service Mode」（標題綁定語系，切換語言即時更新）
    /// </summary>
    private void ApplyRole()
    {
        var isRoot = IsRoot;
        ModeIcon.Text = isRoot ? "🛡️" : "🔧";
        ModeTitle.SetBinding(TextBlock.TextProperty, new Binding(isRoot ? "[ServiceMode.RootTitle]" : "[ServiceMode.Title]")
        {
            Source = LocalizationService.Instance
        });

        // Service 也有功能卡片（系統事件紀錄、系統設定），不再顯示「開發中」
        PlaceholderText.Visibility = Visibility.Collapsed;
        RootPanel.Visibility = isRoot ? Visibility.Visible : Visibility.Collapsed;
        var rootOnly = isRoot ? Visibility.Visible : Visibility.Collapsed;
        CardGeneratePassword.Visibility = rootOnly;
        CardSelfCheck.Visibility = rootOnly;
        CardRootHistory.Visibility = rootOnly;
        // UV 消毒僅 Service（使用者 2026-12-31 定案：Service 可執行 UV 除污，Root 不提供）
        CardUv.Visibility = isRoot ? Visibility.Collapsed : Visibility.Visible;

        // 換人登入時回到主畫面
        ShowHome();
    }

    /// <summary>回到主畫面（關閉自檢、事件紀錄、系統設定）</summary>
    private void ShowHome()
    {
        SelfCheckPanel.Visibility = Visibility.Collapsed;
        LogViewer.Visibility = Visibility.Collapsed;
        SettingsViewer.Visibility = Visibility.Collapsed;
        HomePanel.Visibility = Visibility.Visible;
        if (IsRoot) RefreshMachineInfo();
    }

    // ═══════════════════════════════════════
    // 系統事件紀錄／Root 歷程／系統設定（第二階段 2B）
    // ═══════════════════════════════════════

    private async void OnEventLogClick(object sender, RoutedEventArgs e) => await OpenLogViewerAsync(rootHistory: false);

    private async void OnRootHistoryClick(object sender, RoutedEventArgs e) => await OpenLogViewerAsync(rootHistory: true);

    private async Task OpenLogViewerAsync(bool rootHistory)
    {
        HomePanel.Visibility = Visibility.Collapsed;
        LogViewer.Visibility = Visibility.Visible;
        await LogViewer.OpenAsync(_logService, rootHistory);
    }

    /// <summary>帳號管理（Service／Root 的入口在卡片，右上角選單不再提供）</summary>
    private void OnUvClick(object sender, RoutedEventArgs e)
    {
        EventLogService.Instance.LogButtonClick("ServiceMode", "UvDecontamination");
        (Window.GetWindow(this) as AppShell)?.NavigateTo("uv");
    }

    private void OnAccountMgmtClick(object sender, RoutedEventArgs e)
    {
        EventLogService.Instance.LogButtonClick("ServiceMode", "AccountMgmt");
        (Window.GetWindow(this) as AppShell)?.NavigateTo("accountMgmt");
    }

    private async void OnSettingsClick(object sender, RoutedEventArgs e)
    {
        HomePanel.Visibility = Visibility.Collapsed;
        SettingsViewer.Visibility = Visibility.Visible;
        await SettingsViewer.OpenAsync(_logService);
    }

    private void RefreshMachineInfo()
    {
        var loc = LocalizationService.Instance;
        var uuid = _rootService.GetInstallationUuid();
        MachineUuidText.Text = string.Format(loc["RootMaint.MachineUuid"], string.IsNullOrEmpty(uuid) ? "-" : uuid);
        var completedAt = _rootService.GetFactoryCompletedAt();
        FactoryStatusText.Text = string.IsNullOrEmpty(completedAt)
            ? loc["RootMaint.FactoryNever"]
            : string.Format(loc["RootMaint.FactoryCompletedAt"], Core.Helpers.TimeDisplayHelper.ToLocalDisplay(completedAt));
    }

    // ═══════════════════════════════════════
    // 產生 Service 初始密碼
    // ═══════════════════════════════════════

    private async void OnGenerateServicePasswordClick(object sender, RoutedEventArgs e)
    {
        var loc = LocalizationService.Instance;
        var confirmed = await _dialog.ShowConfirmAsync(
            loc["RootMaint.GenerateServicePassword"], loc["RootMaint.GenerateConfirm"],
            loc["Common.Confirm"], loc["Common.Cancel"], OverlayDialogIcon.Warning);
        if (!confirmed) return;

        var (success, error, username, password) = await _rootService.GenerateServiceInitialPasswordAsync();
        if (!success || password == null)
        {
            await ShowError(error);
            return;
        }

        var uuid = _rootService.GetInstallationUuid();
        await _dialog.ShowAsync(loc["RootMaint.GeneratedTitle"],
            string.Format(loc["RootMaint.GeneratedMessage"], username, string.IsNullOrEmpty(uuid) ? "-" : uuid, password),
            loc["RootMaint.GeneratedClose"], OverlayDialogIcon.Success);
    }

    // ═══════════════════════════════════════
    // 出廠前系統自檢／完成出廠
    // ═══════════════════════════════════════

    private async void OnFactorySelfCheckClick(object sender, RoutedEventArgs e)
    {
        HomePanel.Visibility = Visibility.Collapsed;
        SelfCheckPanel.Visibility = Visibility.Visible;
        await RunSelfCheckAsync();
    }

    private async void OnRecheckClick(object sender, RoutedEventArgs e) => await RunSelfCheckAsync();

    private void OnSelfCheckBackClick(object sender, RoutedEventArgs e) => ShowHome();

    private async Task RunSelfCheckAsync()
    {
        BtnRecheck.IsEnabled = false;
        BtnCompleteFactory.IsEnabled = false;
        try
        {
            ShowCheckResults(await _rootService.RunFactorySelfCheckAsync());
        }
        finally
        {
            BtnRecheck.IsEnabled = true;
        }
    }

    private void ShowCheckResults(List<FactoryCheckItem> items)
    {
        var loc = LocalizationService.Instance;
        CheckItemsList.ItemsSource = items.Select(i => new FactoryCheckRow(
            i.Passed ? "✅" : "❌",
            loc[$"RootMaint.Check{i.Key}"],
            i.Detail)).ToList();

        var failed = items.Count(i => !i.Passed);
        var allPassed = items.Count > 0 && failed == 0;
        CheckSummaryText.Text = allPassed
            ? loc["RootMaint.AllPassed"]
            : string.Format(loc["RootMaint.SomeFailed"], failed);
        BtnCompleteFactory.IsEnabled = allPassed;
    }

    private async void OnCompleteFactoryClick(object sender, RoutedEventArgs e)
    {
        var loc = LocalizationService.Instance;
        var preview = await _rootService.GetFactoryPurgePreviewAsync();
        var confirmed = await _dialog.ShowConfirmAsync(
            loc["RootMaint.CompleteFactory"],
            string.Format(loc["RootMaint.CompleteConfirmPurge"], preview.ActiveUsers, preview.DeletedAccounts, preview.DataRecords),
            loc["Common.Confirm"], loc["Common.Cancel"], OverlayDialogIcon.Warning);
        if (!confirmed) return;

        var (success, error, cleared, checks) = await _rootService.CompleteFactoryAsync();
        if (!success)
        {
            if (checks.Count > 0) ShowCheckResults(checks); // 自檢狀態在確認期間改變
            await ShowError(error);
            return;
        }

        await _dialog.ShowAsync(loc["RootMaint.CompleteFactory"],
            string.Format(loc["RootMaint.CompleteDonePurge"], cleared.Count, preview.DataRecords),
            loc["Common.OK"], OverlayDialogIcon.Success);
        OnSelfCheckBackClick(this, new RoutedEventArgs());
    }

    private async Task ShowError(string? error)
    {
        var loc = LocalizationService.Instance;
        var msg = error switch
        {
            RootMaintenanceService.ErrorNoService => loc["RootMaint.ErrorNoService"],
            RootMaintenanceService.ErrorSelfCheckFailed => loc["RootMaint.ErrorSelfCheckFailed"],
            AccountManagementService.ErrorPermission => loc["AccountMgmt.ErrorPermission"],
            _ => error ?? "Unknown error"
        };
        await _dialog.ShowAsync("Error", msg, loc["Common.OK"], OverlayDialogIcon.Error);
    }
}

/// <summary>自檢結果列（顯示用；WPF 綁定需為 public 型別）</summary>
public sealed record FactoryCheckRow(string Icon, string Label, string? Detail)
{
    public Visibility DetailVisibility => string.IsNullOrEmpty(Detail) ? Visibility.Collapsed : Visibility.Visible;
}
