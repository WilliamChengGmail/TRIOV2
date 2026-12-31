using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using TRIO2026.App.Services;
using TRIO2026.App.Views;
using TRIO2026.Core.Enums;

namespace TRIO2026.App.Controls;

/// <summary>
/// 共用使用者選單控制元件
/// 
/// 用法：在頁面根 Grid 末尾加入，設定 Grid.RowSpan 覆蓋全頁。
///   <controls:UserMenuControl x:Name="UserMenu" Grid.RowSpan="3"/>
/// 
/// 在頁面 code-behind 呼叫 Initialize() 傳入所需服務。
/// 
/// 功能：
///   - 右上角使用者圖示（始終可見）
///   - 點擊後顯示選單 Overlay（HOME / 語系 / 登出）
///   - 10 秒無操作自動關閉
///   - Overlay 阻擋背景互動
///   - 點擊外部關閉
/// 
/// 適用於所有非 MenuPage 的頁面。
/// </summary>
public partial class UserMenuControl : UserControl
{
    private SessionService? _sessionService;

    private SystemSettingService? _systemSettings;
    private OverlayDialog? _dialogOverlay;
    private LoginOverlay? _loginOverlay;
    private AuthService? _authService;
    private TokenService? _tokenService;
    private ChangePasswordOverlay? _changePasswordOverlay;
    private PasswordPolicyService? _policyService;

    /// <summary>自動關閉計時器</summary>
    private readonly DispatcherTimer _autoCloseTimer;

    /// <summary>語系切換完成後觸發（供父頁面訂閱以重繪 code-behind 文字）</summary>
    public event EventHandler? LanguageChanged;

    /// <summary>
    /// 所在頁首是否為固定深色底（主選單、帳號管理）。
    /// 為 true 時，使用者名稱與角色改用固定淺色字，不隨主題變色，避免淺色主題下深字配深底看不見。
    /// </summary>
    public static readonly DependencyProperty OnDarkHeaderProperty =
        DependencyProperty.Register(nameof(OnDarkHeader), typeof(bool),
            typeof(UserMenuControl), new PropertyMetadata(false, OnDarkHeaderChanged));

    public bool OnDarkHeader
    {
        get => (bool)GetValue(OnDarkHeaderProperty);
        set => SetValue(OnDarkHeaderProperty, value);
    }

    private static void OnDarkHeaderChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not UserMenuControl c) return;
        if ((bool)e.NewValue)
        {
            c.UserNameText.Foreground = new SolidColorBrush(Color.FromRgb(0xF0, 0xF4, 0xF8));
            c.UserRoleText.Foreground = new SolidColorBrush(Color.FromRgb(0xB0, 0xBE, 0xC5));
        }
        else
        {
            c.UserNameText.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimaryBrush");
            c.UserRoleText.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondaryBrush");
        }
    }

    /// <summary>
    /// 使用者圖示是否可點擊（UV 運行時設為 false）
    /// </summary>
    public bool IsUserIconEnabled
    {
        get => UserIconPanel.IsEnabled;
        set
        {
            UserIconPanel.IsEnabled = value;
            UserIconPanel.Opacity = value ? 1.0 : 0.4;
        }
    }

    /// <summary>
    /// HOME 按鈕是否啟用（倒數期間可由外部設為 false）
    /// </summary>
    public bool IsHomeEnabled
    {
        get => BtnHome.IsEnabled;
        set => BtnHome.IsEnabled = value;
    }

    /// <summary>
    /// 是否顯示 HOME 按鈕（MenuPage 設為 false）
    /// </summary>
    public static readonly DependencyProperty ShowHomeButtonProperty =
        DependencyProperty.Register(nameof(ShowHomeButton), typeof(bool),
            typeof(UserMenuControl), new PropertyMetadata(true, OnShowHomeButtonChanged));

    public bool ShowHomeButton
    {
        get => (bool)GetValue(ShowHomeButtonProperty);
        set => SetValue(ShowHomeButtonProperty, value);
    }

    /// <summary>
    /// 此選單位於 Service／Root 登入後的主畫面（ServiceModePage）。
    /// 登入模式下的 Service／Root 在主畫面不顯示 HOME，其他頁面（例如帳號管理）顯示 HOME 回主畫面。
    /// </summary>
    public bool IsMaintenanceHome { get; set; }

    private static void OnShowHomeButtonChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is UserMenuControl ctrl)
        {
            ctrl.BtnHome.Visibility = (bool)e.NewValue ? Visibility.Visible : Visibility.Collapsed;
            ctrl.HomeSeparator.Visibility = (bool)e.NewValue ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    public UserMenuControl()
    {
        InitializeComponent();

        // 預設 10 秒，Initialize() 時會從 DB 覆寫
        _autoCloseTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(10) };
        _autoCloseTimer.Tick += (_, _) => CloseAllOverlays();
    }

    /// <summary>
    /// 初始化 — 傳入所需服務（由父頁面 code-behind 呼叫）
    /// </summary>
    public void Initialize(
        SessionService sessionService,
        OverlayDialog dialogOverlay,
        LoginOverlay loginOverlay,
        AuthService authService,
        TokenService tokenService,
        SystemSettingService? systemSettings = null,
        ChangePasswordOverlay? changePasswordOverlay = null,
        PasswordPolicyService? policyService = null)
    {
        _sessionService = sessionService;
        _dialogOverlay = dialogOverlay;
        _loginOverlay = loginOverlay;
        _authService = authService;
        _tokenService = tokenService;
        _systemSettings = systemSettings;
        _changePasswordOverlay = changePasswordOverlay;
        _policyService = policyService;

        // 初始化 ChangePasswordOverlay 服務
        if (_changePasswordOverlay != null && _authService != null && _policyService != null)
            _changePasswordOverlay.Initialize(_authService, _policyService);

        // 從 DB 讀取自動關閉秒數
        if (_systemSettings != null)
        {
            var seconds = _systemSettings.UserMenuAutoCloseSeconds;
            _autoCloseTimer.Interval = TimeSpan.FromSeconds(seconds);
        }

        // 從 DB 讀取多語系開關
        var multiLangEnabled = _systemSettings?.MultiLanguageEnabled ?? true;
        BtnSwitchLanguage.Visibility = multiLangEnabled ? Visibility.Visible : Visibility.Collapsed;
        LangSeparator.Visibility = multiLangEnabled ? Visibility.Visible : Visibility.Collapsed;

        RefreshUserDisplay();
    }

    /// <summary>更新使用者顯示名稱與角色</summary>
    public void RefreshUserDisplay()
    {
        if (_sessionService?.CurrentUser != null)
        {
            var user = _sessionService.CurrentUser;
            var loc = LocalizationService.Instance;
            UserNameText.Text = user.DisplayName ?? user.Username;

            // 顯示角色等級
            UserRoleText.Visibility = Visibility.Visible;
            var roleName = user.RoleLevel switch { 1 => "Operator", 2 => "Service", 3 => "Admin", 4 => "Root", _ => $"Level {user.RoleLevel}" };
            UserRoleText.Text = $"{roleName} (Level {user.RoleLevel})";

            // 登出按鈕文字恢復為「登出」
            BtnLogout.Tag = loc["UserMenu.Logout"];

            // 變更密碼：登入模式顯示；Root 密碼固定在 DB、由另外的維護管道變更，不顯示
            var canChangePassword = _sessionService.CurrentRole != RoleLevel.Root;
            BtnChangePassword.Visibility = canChangePassword ? Visibility.Visible : Visibility.Collapsed;
            ChangePasswordSeparator.Visibility = canChangePassword ? Visibility.Visible : Visibility.Collapsed;

            // 變更顯示名稱：User、Admin、Service；Root 不提供（直接從 DB 更改。使用者 2026-12-31 定案）
            var canChangeDisplayName = _sessionService.CurrentRole is RoleLevel.Operator or RoleLevel.Admin or RoleLevel.Service;
            BtnChangeDisplayName.Visibility = canChangeDisplayName ? Visibility.Visible : Visibility.Collapsed;
            ChangeDisplayNameSeparator.Visibility = canChangeDisplayName ? Visibility.Visible : Visibility.Collapsed;

            // 帳號管理：選單只給 Admin。Service／Root 的入口在主畫面的卡片
            // （使用者 2026-12-29 定案；Service 只能設定非 Service 帳號密碼、立即指定 Admin）
            var isMaintenanceRole = _sessionService.CurrentRole is RoleLevel.Service or RoleLevel.Root;
            var canOpenAccountMgmt = _sessionService.CurrentRole is RoleLevel.Admin;
            BtnAccountMgmt.Visibility = canOpenAccountMgmt ? Visibility.Visible : Visibility.Collapsed;
            AccountMgmtSeparator.Visibility = canOpenAccountMgmt ? Visibility.Visible : Visibility.Collapsed;

            // Home 按鈕：ShowHomeButton=False 時隱藏；Service／Root 一律不顯示
            // （功能都從主畫面卡片進入，各頁面以左上角「返回」回主畫面；使用者 2026-12-29 定案）
            if (!ShowHomeButton || isMaintenanceRole)
            {
                BtnHome.Visibility = Visibility.Collapsed;
                HomeSeparator.Visibility = Visibility.Collapsed;
            }
            else
            {
                BtnHome.Visibility = Visibility.Visible;
                HomeSeparator.Visibility = Visibility.Visible;
            }
        }
    }

    // ═══════════════════════════════════════
    // Overlay 控制
    // ═══════════════════════════════════════

    private void ShowOverlay(Grid overlay)
    {
        overlay.Visibility = Visibility.Visible;

        // 即時從 DB 讀取秒數；0 = 不自動關閉
        var seconds = _systemSettings?.UserMenuAutoCloseSeconds ?? 10;
        if (seconds > 0)
        {
            _autoCloseTimer.Interval = TimeSpan.FromSeconds(seconds);
            ResetAutoCloseTimer();
        }
        else
        {
            _autoCloseTimer.Stop();
        }
    }

    private void CloseAllOverlays()
    {
        UserMenuOverlay.Visibility = Visibility.Collapsed;
        LanguageOverlay.Visibility = Visibility.Collapsed;
        _autoCloseTimer.Stop();
    }

    private void ResetAutoCloseTimer()
    {
        // 0 = 不自動關閉，不啟動 timer
        var seconds = _systemSettings?.UserMenuAutoCloseSeconds ?? 10;
        if (seconds <= 0) return;

        _autoCloseTimer.Stop();
        _autoCloseTimer.Start();
    }

    // ═══════════════════════════════════════
    // XAML 事件處理
    // ═══════════════════════════════════════

    private void OnUserIconClick(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;

        // 即時從 DB 讀取多語系開關，控制語系按鈕可見性
        var multiLangEnabled = _systemSettings?.MultiLanguageEnabled ?? true;
        BtnSwitchLanguage.Visibility = multiLangEnabled ? Visibility.Visible : Visibility.Collapsed;
        LangSeparator.Visibility = multiLangEnabled ? Visibility.Visible : Visibility.Collapsed;

        ShowOverlay(UserMenuOverlay);
        EventLogService.Instance.LogMenuAction("Open");
    }

    private void OnOverlayClick(object sender, MouseButtonEventArgs e)
    {
        CloseAllOverlays();
        e.Handled = true;
    }

    private void OnMenuPanelClick(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;
        ResetAutoCloseTimer();
    }

    /// <summary>Overlay 範圍內偵測到滑鼠移動 → 重置自動關閉計時器</summary>
    private void OnOverlayMouseMove(object sender, MouseEventArgs e)
    {
        ResetAutoCloseTimer();
    }

    /// <summary>HOME — 返回主畫面（根據角色導向不同頁面）</summary>
    private void OnHomeClick(object sender, RoutedEventArgs e)
    {
        CloseAllOverlays();
        EventLogService.Instance.LogButtonClick("UserMenu", "Home");
        var shell = Window.GetWindow(this) as AppShell;
        if (shell == null) return;

        // Service／Root 的主畫面是 ServiceModePage（實際上這兩個角色的選單不顯示 HOME），其他角色 → MenuPage
        shell.NavigateTo(_sessionService?.CurrentRole is RoleLevel.Service or RoleLevel.Root ? "service" : "menu");
    }

    /// <summary>變更密碼</summary>
    private async void OnChangePasswordClick(object sender, RoutedEventArgs e)
    {
        CloseAllOverlays();
        EventLogService.Instance.LogButtonClick("UserMenu", "ChangePassword");

        if (_sessionService?.CurrentUser == null) return;

        var shell = Window.GetWindow(this) as AppShell;
        if (shell == null) return;

        var user = _sessionService.CurrentUser;
        var success = await shell.ShowChangePasswordAsync(user.Id, user.RoleLevel);

        if (success && _dialogOverlay != null)
        {
            var loc = LocalizationService.Instance;
            await _dialogOverlay.ShowAsync(
                loc["PasswordUI.SuccessTitle"],
                loc["PasswordUI.SuccessMessage"],
                loc["Common.OK"],
                OverlayDialogIcon.Success);
        }
    }

    /// <summary>變更自己的顯示名稱</summary>
    private async void OnChangeDisplayNameClick(object sender, RoutedEventArgs e)
    {
        CloseAllOverlays();
        EventLogService.Instance.LogButtonClick("UserMenu", "ChangeDisplayName");

        if (_sessionService?.CurrentUser == null) return;
        if (Window.GetWindow(this) is not AppShell shell) return;

        var newName = await shell.ShowChangeDisplayNameAsync();
        if (newName == null) return;

        RefreshUserDisplay();
        if (_dialogOverlay != null)
        {
            var loc = LocalizationService.Instance;
            await _dialogOverlay.ShowAsync(loc["UserMenu.ChangeDisplayName"],
                string.Format(loc["DisplayName.Success"], newName),
                loc["Common.OK"], OverlayDialogIcon.Success);
        }
    }

    /// <summary>帳號管理 — 導向 AccountManagementPage</summary>
    private void OnAccountMgmtClick(object sender, RoutedEventArgs e)
    {
        CloseAllOverlays();
        EventLogService.Instance.LogButtonClick("UserMenu", "AccountMgmt");

        var shell = Window.GetWindow(this) as AppShell;
        shell?.NavigateTo("accountMgmt");
    }

    /// <summary>切換語系按鈕</summary>
    private void OnSwitchLanguageClick(object sender, RoutedEventArgs e)
    {
        UserMenuOverlay.Visibility = Visibility.Collapsed;
        ShowOverlay(LanguageOverlay);
    }

    /// <summary>語系選擇</summary>
    private async void OnLangSelected(object sender, RoutedEventArgs e)
    {
        CloseAllOverlays();
        if (sender is Button btn && btn.Tag is string langCode)
        {
            EventLogService.Instance.LogButtonClick("UserMenu", "Language", $"LangCode={langCode}");
            
            if (_sessionService?.CurrentUser != null && _authService != null)
            {
                // 登入模式：將語系偏好寫入帳號設定
                await _authService.UpdateLanguagePreferenceAsync(_sessionService.CurrentUser.Id, langCode);
                _sessionService.CurrentUser.LanguagePreference = langCode; // 同步記憶體

                // 同步更新 LastUserLanguage（供 App 重啟時使用）
                if (_systemSettings != null)
                    _systemSettings.LastUserLanguage = langCode;
            }
            else if (_systemSettings != null)
            {
                // 尚未登入：寫入系統預設語系
                _systemSettings.DefaultLanguage = langCode;
            }

            await LocalizationService.Instance.SwitchLanguageAsync(langCode);

            // 語系切換後更新手動設定的 UI 文字（如 BtnLogout.Tag）
            RefreshUserDisplay();

            // 通知父頁面重繪 code-behind 產生的文字
            LanguageChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>登出/關閉</summary>
    private async void OnLogoutOrCloseClick(object sender, RoutedEventArgs e)
    {
        CloseAllOverlays();

        if (_dialogOverlay == null) return;

        var shell = Window.GetWindow(this) as AppShell;
        if (shell == null) return;

        var loc = LocalizationService.Instance;

        var currentUser = _sessionService?.CurrentUser;
        var roleLevel = currentUser?.RoleLevel ?? 0;

        if (roleLevel > 1)
        {
            // Service／Root 登出前：系統缺少 Admin 時先提醒（之後的登出確認仍可取消）
            await shell.WarnIfNoActiveAdminBeforeServiceLogoutAsync();

            // Admin 有待轉移時，登出確認一併說明（SRS FR-ADM：正常登出後由系統轉移）
            var logoutMessage = loc["UserMenu.LogoutConfirmMessage"];
            var pendingTarget = await shell.GetPendingAdminTransferTargetNameAsync();
            if (pendingTarget != null)
                logoutMessage += "\n\n" + string.Format(loc["UserMenu.LogoutAdminTransferNote"], pendingTarget);

            var choice = await _dialogOverlay.ShowTripleAsync(
                loc["UserMenu.LogoutConfirmTitle"],
                logoutMessage,
                loc["UserMenu.Logout"],
                loc["UserMenu.LogoutAndClose"],
                loc["Common.Cancel"],
                OverlayDialogIcon.Warning);

            switch (choice)
            {
                case 0:
                {
                    EventLogService.Instance.LogAuth("Logout",
                        _sessionService?.CurrentUser?.Username, true);
                    var transfer = await shell.ApplyAdminTransferOnNormalLogoutAsync();
                    await shell.ApplyLoginScreenLanguageAsync();
                    _sessionService?.ClearSession();
                    shell.NavigateTo("login");
                    await shell.ShowAdminTransferOutcomeAsync(transfer);
                    break;
                }
                case 1:
                    EventLogService.Instance.LogAuth("Logout",
                        _sessionService?.CurrentUser?.Username, true, "WithAppClose");
                    await shell.ApplyAdminTransferOnNormalLogoutAsync();
                    _sessionService?.ClearSession();
                    Application.Current.Shutdown();
                    break;
            }
        }
        else
        {
            var confirmed = await _dialogOverlay.ShowConfirmAsync(
                loc["UserMenu.LogoutConfirmTitle"],
                loc["UserMenu.LogoutConfirmMessage"],
                loc["UserMenu.Logout"],
                loc["Common.Cancel"],
                OverlayDialogIcon.Warning);
            if (confirmed)
            {
                EventLogService.Instance.LogAuth("Logout",
                    _sessionService?.CurrentUser?.Username, true);
                await shell.ApplyLoginScreenLanguageAsync();
                _sessionService?.ClearSession();
                shell.NavigateTo("login");
            }
        }
    
    }

    private async Task VerifyAndClose()
    {
        if (_loginOverlay == null || _authService == null || _dialogOverlay == null) return;

        var loc = LocalizationService.Instance;

        while (true)
        {
            var loginResult = await _loginOverlay.ShowAsync(
                loc["UserMenu.AuthTitle"],
                loc["UserMenu.AuthMessage"]);

            if (loginResult.IsCancelled) return;

            var (authResult, user, _) = await _authService.LoginAsync(
                loginResult.Username, loginResult.Password);

            if (authResult != Core.Enums.AuthResult.Success)
            {
                var errorMsg = authResult switch
                {
                    Core.Enums.AuthResult.UserNotFound => loc["Login.UserNotFound"],
                    Core.Enums.AuthResult.WrongPassword => loc["Login.WrongPassword"],
                    Core.Enums.AuthResult.AccountDisabled => loc["Login.AccountDisabled"],
                    Core.Enums.AuthResult.AccountLocked => loc["Login.AccountLocked"],
                    Core.Enums.AuthResult.TemporaryPasswordExpired => loc["Login.TempPasswordExpired"],
                    _ => loc["Login.AuthFailed"]
                };
                _loginOverlay.ShowError(errorMsg);
                continue;
            }

            if (user!.RoleLevel >= 2)
            {
                Application.Current.Shutdown();
            }
            else
            {
                await _dialogOverlay.ShowAsync(
                    loc["UserMenu.InsufficientPermission"],
                    loc["UserMenu.InsufficientPermissionMessage"],
                    loc["Common.OK"],
                    OverlayDialogIcon.Error);
            }
            return;
        }
    }
}
