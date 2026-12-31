using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using TRIO2026.App.Controls;
using TRIO2026.App.Services;
using TRIO2026.App.Views;
using TRIO2026.Core;
using TRIO2026.Core.Entities;
using TRIO2026.Core.Enums;

namespace TRIO2026.App.Views.Pages;

/// <summary>
/// 帳號管理頁面 — Admin 專用
/// 
/// 佈局：左右二段式
///   - 左側：帳號列表 + 新增按鈕
///   - 右側：操作面板 / 詳細資料面板（二選一切換）
/// 
/// 所有操作透過 AccountManagementService 執行，
/// 所有文字透過 LocalizationService 讀取。
/// 
/// 製作者: Office of William
/// </summary>
public partial class AccountManagementPage : UserControl
{
    private readonly SessionService _sessionService;
    private readonly AuthService _authService;
    private readonly TokenService _tokenService;
    private readonly SystemSettingService _systemSettings;
    private readonly AccountManagementService _accountService;
    private readonly PasswordPolicyService _policyService;

    private User? _selectedUser;
    private List<User> _userList = new();
    private List<DeletedAccountInfo> _deletedList = new();

    public AccountManagementPage(
        SessionService sessionService,
        AuthService authService,
        TokenService tokenService,
        SystemSettingService systemSettings,
        AccountManagementService accountService,
        PasswordPolicyService policyService)
    {
        InitializeComponent();

        _sessionService = sessionService;
        _authService = authService;
        _tokenService = tokenService;
        _systemSettings = systemSettings;
        _accountService = accountService;
        _policyService = policyService;

        // 初始化子元件
        UserMenu.Initialize(sessionService, DialogOverlay, LoginOverlayHost,
            authService, tokenService, systemSettings,
            ChangePasswordOverlayHost, policyService);

        ChangePasswordOverlayHost.Initialize(authService, policyService);

        var operatorUsername = sessionService.CurrentUser?.Username ?? "SYSTEM";
        CreateAccountOverlayHost.Initialize(accountService, operatorUsername);
        RenameAccountOverlayHost.Initialize(accountService);

        Loaded += (_, _) => ApplyLocalization();
    }

    /// <summary>頁面導航到時刷新</summary>
    public void RefreshUserDisplay()
    {
        UserMenu.RefreshUserDisplay();
        ApplyLocalization();

        // 新增帳號：Admin、Service、Root（一律建立 User；使用者 2026-12-29 定案）
        BtnAddAccount.Visibility = _sessionService.CurrentRole is RoleLevel.Admin or RoleLevel.Service or RoleLevel.Root
            ? Visibility.Visible : Visibility.Collapsed;

        // Service／Root 從主畫面卡片進入，以左上角「返回」回主畫面（右上角選單沒有 HOME）
        BtnBackHome.Visibility = _sessionService.CurrentRole is RoleLevel.Service or RoleLevel.Root
            ? Visibility.Visible : Visibility.Collapsed;

        _ = LoadUsersAsync();
    }

    /// <summary>返回 Service／Root 主畫面</summary>
    private void OnBackHomeClick(object sender, RoutedEventArgs e)
    {
        EventLogService.Instance.LogButtonClick("AccountMgmt", "BackHome");
        (Window.GetWindow(this) as AppShell)?.NavigateTo("service");
    }

    // ═══════════════════════════════════════
    // 多語系
    // ═══════════════════════════════════════

    private void ApplyLocalization()
    {
        var loc = LocalizationService.Instance;
        PageTitle.Text = loc["AccountMgmt.Title"];
        SelectPromptText.Text = loc["AccountMgmt.SelectPrompt"];

        // 動態取得 BtnAddText（在 ControlTemplate 中）
        if (BtnAddAccount.Template?.FindName("BtnAddText", BtnAddAccount) is TextBlock addText)
            addText.Text = loc["AccountMgmt.AddAccount"];
    }

    // ═══════════════════════════════════════
    // 資料載入
    // ═══════════════════════════════════════

    private async Task LoadUsersAsync()
    {
        try
        {
            _userList = await _accountService.GetAllManagedUsersAsync();
        }
        catch (UnauthorizedAccessException)
        {
            _userList = new List<User>(); // 服務層拒絕（已寫入稽核 Log）
        }

        var loc = LocalizationService.Instance;
        var displayList = _userList.Select(u => new UserListItem
        {
            Id = u.Id,
            DisplayLabel = u.DisplayName ?? u.Username,
            SubLabel = $"@{u.Username} · {GetRoleName(u.RoleLevel, loc)}",
            StatusIcon = GetStatusIcon(u),
            StatusColor = GetStatusBrush(u)
        }).ToList();

        UserListPanel.ItemsSource = displayList;

        await LoadDeletedAccountsAsync();
    }

    /// <summary>
    /// 已刪除帳號：僅 Service、Root 顯示（Admin 看不到。使用者 2026-12-31 定案），唯讀、依刪除時間新到舊
    /// </summary>
    private async Task LoadDeletedAccountsAsync()
    {
        var canSee = _sessionService.CurrentRole is RoleLevel.Service or RoleLevel.Root;
        _deletedList = canSee ? await _accountService.GetDeletedAccountsAsync() : new();

        var loc = LocalizationService.Instance;
        DeletedListPanel.ItemsSource = _deletedList.Select(d => new UserListItem
        {
            Id = d.User.Id,
            DisplayLabel = d.User.DisplayName ?? d.User.Username,
            SubLabel = $"@{d.User.Username} · {GetRoleName(d.User.RoleLevel, loc)} · "
                + string.Format(loc["AccountMgmt.DeletedAtShort"],
                    string.IsNullOrEmpty(d.User.DeletedAt) ? "-" : FormatIso8601(d.User.DeletedAt)),
        }).ToList();

        var visibility = _deletedList.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        DeletedHeader.Visibility = visibility;
        DeletedListPanel.Visibility = visibility;
    }

    /// <summary>已刪除帳號：只顯示唯讀明細（沒有任何操作）</summary>
    private void OnDeletedItemClick(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || btn.Tag is not int userId) return;
        var info = _deletedList.FirstOrDefault(d => d.User.Id == userId);
        if (info == null) return;

        _selectedUser = null;
        var loc = LocalizationService.Instance;
        var u = info.User;
        string Time(string? iso) => string.IsNullOrEmpty(iso) ? "-" : FormatIso8601(iso);

        string data;
        if (info.DataRecordCount == 0)
            data = loc["AccountMgmt.DataRecordsNone"];
        else
        {
            var latest = DataRetentionService.ParseStartTime(info.LatestStartTime);
            data = string.Format(loc["AccountMgmt.DataRecordsValue"], info.DataRecordCount,
                latest?.ToString("yyyy/MM/dd") ?? info.LatestStartTime ?? "-");
        }
        if (info.IsPermanent) data += "\n" + loc["AccountMgmt.DataPermanentNote"];

        DetailsItemsPanel.ItemsSource = new List<DetailItem>
        {
            new(loc["AccountMgmt.DetailStatus"], loc["AccountMgmt.StatusDeleted"]),
            new(loc["AccountMgmt.DetailUsername"], u.Username),
            new(loc["AccountMgmt.DetailDisplayName"], u.DisplayName ?? "-"),
            new(loc["AccountMgmt.DetailRole"], GetRoleName(u.RoleLevel, loc)),
            new(loc["AccountMgmt.DetailAccountUid"], u.AccountUid ?? "-"),
            new(loc["AccountMgmt.DetailCreated"], Time(u.CreatedAt)),
            new(loc["AccountMgmt.DetailCreatedBy"], u.CreatedBy ?? "-"),
            new(loc["AccountMgmt.DetailDeletedAt"], Time(u.DeletedAt)),
            new(loc["AccountMgmt.DetailDeletedBy"], u.DeletedBy ?? "-"),
            new(loc["AccountMgmt.DetailDataRecords"], data),
        };

        EventLogService.Instance?.LogButtonClick("AccountMgmt", $"ViewDeletedAccount:{u.Username}#{u.Id}");
        BtnBackToOps.Visibility = Visibility.Collapsed;
        OperationsPanel.Visibility = Visibility.Collapsed;
        EmptyPrompt.Visibility = Visibility.Collapsed;
        DetailsPanel.Visibility = Visibility.Visible;
    }

    private static string GetRoleName(int roleLevel, LocalizationService loc) => roleLevel switch
    {
        1 => loc["AccountMgmt.RoleOperator"],
        2 => loc["AccountMgmt.RoleService"],
        3 => loc["AccountMgmt.RoleAdmin"],
        _ => $"Level {roleLevel}"
    };

    private static string GetStatusIcon(User u)
    {
        if (u.IsActive == 0) return "⛔";
        if (!string.IsNullOrEmpty(u.LockedUntil)) return "🔒";
        return "✅";
    }

    private static Brush GetStatusBrush(User u)
    {
        if (u.IsActive == 0) return new SolidColorBrush(Color.FromRgb(0xEF, 0x53, 0x50));
        if (!string.IsNullOrEmpty(u.LockedUntil)) return new SolidColorBrush(Color.FromRgb(0xFF, 0xB7, 0x4D));
        return new SolidColorBrush(Color.FromRgb(0x4C, 0xAF, 0x50));
    }

    // ═══════════════════════════════════════
    // 帳號選擇
    // ═══════════════════════════════════════

    private void OnUserItemClick(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || btn.Tag is not int userId) return;

        _selectedUser = _userList.FirstOrDefault(u => u.Id == userId);
        if (_selectedUser == null) return;

        ShowOperationsPanel();
    }

    private void ShowOperationsPanel()
    {
        if (_selectedUser == null) return;

        var loc = LocalizationService.Instance;

        EmptyPrompt.Visibility = Visibility.Collapsed;
        DetailsPanel.Visibility = Visibility.Collapsed;
        OperationsPanel.Visibility = Visibility.Visible;

        SelectedUserName.Text = _selectedUser.DisplayName ?? _selectedUser.Username;
        SelectedUserRole.Text = $"@{_selectedUser.Username} · {GetRoleName(_selectedUser.RoleLevel, loc)}"
            + (_selectedUser.AdminTransferRequestedAt != null ? $" · 👑 {loc["AccountMgmt.TransferPendingTag"]}" : "")
            // 安裝初始 Admin：供 Service／Root 辨識（同名的新帳號不會有此標記）
            + (_selectedUser.IsInstallationAdmin == 1 && _sessionService.CurrentRole is RoleLevel.Service or RoleLevel.Root
                ? $" · {loc["AccountMgmt.InstallationAdminTag"]}" : "");

        // 動態產生操作按鈕
        BuildActionButtons();
    }

    private void BuildActionButtons()
    {
        ActionButtonsPanel.Children.Clear();
        if (_selectedUser == null) return;

        var loc = LocalizationService.Instance;
        var currentUser = _sessionService.CurrentUser;
        var isSelf = currentUser?.Id == _selectedUser.Id;
        var isService = _selectedUser.RoleLevel == 2;

        // Guest 特殊帳號：僅可檢視，不可修改/刪除
        var isGuestAccount = string.Equals(_selectedUser.Username, "guest", StringComparison.OrdinalIgnoreCase)
                          || string.Equals(_selectedUser.Username, "local_operator", StringComparison.OrdinalIgnoreCase);

        // 檢視詳細資料
        AddActionButton("📋", loc["AccountMgmt.ViewDetails"], OnViewDetailsClick);

        if (isGuestAccount) return; // Guest/local_operator：僅可檢視

        // Service（使用者 2026-12-28、12-29 定案）：重設他人密碼（不含 Root；自己用「變更密碼」）、
        // 立即指定 Admin（停權、鎖定、非 Active 帳號不可選取；從未登入過的帳號按下後提示不可指定）、
        // 刪除 User／Admin（含目前的 Admin；不可刪除 Service、Root）
        if (currentUser?.RoleLevel == (int)RoleLevel.Service)
        {
            if (!isSelf && AccountManagementService.CanServiceResetPasswordOf(_selectedUser))
                AddActionButton("🔑", loc["AccountMgmt.ResetPassword"], OnResetPasswordClick);
            if (AccountManagementService.IsSelectableTransferTarget(_selectedUser, DateTime.UtcNow))
                AddActionButton("👑", loc["AccountMgmt.AssignAdmin"], OnAssignAdminByServiceClick, "#FFB74D");
            if (!isSelf && AccountManagementService.CanServiceDelete(_selectedUser))
                AddActionButton("🗑️", loc["AccountMgmt.Delete"], OnDeleteClick, "#EF5350");
            return;
        }

        // Root（使用者 2026-12-28 定案）：管理系統中所有帳號（Root 本身不在清單中）。
        // 與 Admin 相同的解鎖、重設密碼、刪除（Service 帳號不可刪除），
        // 另可設定 Service 密碼、變更帳號名稱、立即指定 Admin；不使用登出後轉移。
        // 不提供停用／啟用（使用者 2026-12-31 定案：只能刪除）。
        if (currentUser?.RoleLevel == (int)RoleLevel.Root)
        {
            if (!string.IsNullOrEmpty(_selectedUser.LockedUntil))
                AddActionButton("🔓", loc["AccountMgmt.Unlock"], OnUnlockClick, "#4FC3F7");
            AddActionButton("🔑", loc["AccountMgmt.ResetPassword"], OnResetPasswordClick);
            if (AccountManagementService.CanRootRenameOf(_selectedUser))
                AddActionButton("✏️", loc["AccountMgmt.ChangeUsername"], OnChangeUsernameClick, "#FFB74D");
            if (AccountManagementService.IsSelectableTransferTarget(_selectedUser, DateTime.UtcNow))
                AddActionButton("👑", loc["AccountMgmt.AssignAdmin"], OnAssignAdminByServiceClick, "#FFB74D");
            if (!isService)
                AddActionButton("🗑️", loc["AccountMgmt.Delete"], OnDeleteClick, "#EF5350");
            return;
        }

        // 不提供停用／啟用（使用者 2026-12-31 定案：只能刪除；既有停用帳號維持停用、可刪除）

        // 解鎖：帳號因登入失敗被鎖定時，Admin 可立即解鎖（SRS TBD-011）；不提供手動鎖定
        if (!isSelf && !string.IsNullOrEmpty(_selectedUser.LockedUntil))
            AddActionButton("🔓", loc["AccountMgmt.Unlock"], OnUnlockClick, "#4FC3F7");

        // 重設密碼
        if (!isSelf && !isService)
            AddActionButton("🔑", loc["AccountMgmt.ResetPassword"], OnResetPasswordClick);

        // 刪除
        if (!isSelf && !isService)
            AddActionButton("🗑️", loc["AccountMgmt.Delete"], OnDeleteClick, "#EF5350");

        // Admin 轉移（SRS FR-ADM）：僅 Admin 可指定，於自己正常登出後接任。
        // 停權、鎖定中、非 Active 的帳號不可被選取（不顯示指定按鈕）。
        if (!isSelf && currentUser?.RoleLevel == 3)
        {
            if (_selectedUser.AdminTransferRequestedAt != null)
                AddActionButton("↩️", loc["AccountMgmt.CancelTransfer"], OnCancelTransferClick, "#FFB74D");
            else if (AccountManagementService.IsSelectableTransferTarget(_selectedUser, DateTime.UtcNow))
                AddActionButton("👑", loc["AccountMgmt.TransferAdmin"], OnTransferAdminClick, "#FFB74D");
        }
    }

    private async void OnTransferAdminClick(object sender, RoutedEventArgs e)
    {
        if (_selectedUser == null) return;
        var loc = LocalizationService.Instance;
        var target = _selectedUser;
        var targetName = target.DisplayName ?? target.Username;

        var message = string.Format(loc["AccountMgmt.TransferConfirmMessage"], targetName);
        var existing = await _accountService.GetPendingAdminTransferTargetAsync();
        if (existing != null && existing.Id != target.Id)
            message += "\n\n" + string.Format(loc["AccountMgmt.TransferReplaceNote"],
                existing.DisplayName ?? existing.Username);

        var confirmed = await DialogOverlay.ShowConfirmAsync(
            loc["AccountMgmt.TransferConfirmTitle"], message,
            loc["Common.Confirm"], loc["Common.Cancel"],
            OverlayDialogIcon.Warning);
        if (!confirmed) return;

        var (success, error, replaced) = await _accountService.RequestAdminTransferAsync(target.Id);
        if (success)
        {
            EventLogService.Instance?.LogAccountMgmt(ErrorCodes.AdminTransferRequested,
                "Admin Transfer Requested",
                $"Target={target.Username}, By={_sessionService.CurrentUser?.Username}"
                + (replaced != null ? $", Replaced={replaced}" : ""));

            await DialogOverlay.ShowAsync(loc["AccountMgmt.TransferConfirmTitle"],
                string.Format(loc["AccountMgmt.TransferRequested"], targetName),
                loc["Common.OK"], OverlayDialogIcon.Success);

            await LoadUsersAsync();
            ShowSelectPrompt();
        }
        else
        {
            await ShowOperationError(error);
        }
    }

    /// <summary>
    /// Service 立即指定 Admin：先顯示確認視窗說明「確認後立即生效、現任 Admin 改為 User」，
    /// 使用者確認後才變更（使用者 2026-12-28 定案）。
    /// </summary>
    private async void OnAssignAdminByServiceClick(object sender, RoutedEventArgs e)
    {
        if (_selectedUser == null) return;
        var loc = LocalizationService.Instance;
        var target = _selectedUser;
        var targetName = target.DisplayName ?? target.Username;

        // 從未登入過的帳號不可設為 Admin：確認前先提示（服務層亦會拒絕）
        if (!AccountManagementService.HasLoggedIn(target))
        {
            await ShowOperationError(AccountManagementService.ErrorNeverLoggedIn);
            return;
        }

        var currentAdmins = _userList
            .Where(u => u.RoleLevel == (int)RoleLevel.Admin && u.Id != target.Id)
            .Select(u => u.DisplayName ?? u.Username)
            .ToList();

        var message = string.Format(loc["AccountMgmt.AssignAdminConfirm"], targetName);
        if (currentAdmins.Count > 0)
            message += "\n\n" + string.Format(loc["AccountMgmt.AssignAdminReplaceNote"],
                string.Join("、", currentAdmins));

        var confirmed = await DialogOverlay.ShowConfirmAsync(
            loc["AccountMgmt.AssignAdmin"], message,
            loc["Common.Confirm"], loc["Common.Cancel"],
            OverlayDialogIcon.Warning);
        if (!confirmed) return;

        var (success, error, formerAdmins) = await _accountService.AssignAdminByServiceAsync(target.Id);
        if (success)
        {
            EventLogService.Instance?.LogAccountMgmt(ErrorCodes.AdminAssignedByService,
                "Admin Assigned By Service",
                $"NewAdmin={target.Username}, FormerAdmins={string.Join("/", formerAdmins)}, By={_sessionService.CurrentUser?.Username}");

            await DialogOverlay.ShowAsync(loc["AccountMgmt.AssignAdmin"],
                string.Format(loc["AccountMgmt.AssignAdminDone"], targetName),
                loc["Common.OK"], OverlayDialogIcon.Success);

            await LoadUsersAsync();
            ShowSelectPrompt();
        }
        else
        {
            await ShowOperationError(error);
        }
    }

    private async void OnCancelTransferClick(object sender, RoutedEventArgs e)
    {
        if (_selectedUser == null) return;
        var loc = LocalizationService.Instance;
        var target = _selectedUser;

        var (success, error) = await _accountService.CancelAdminTransferAsync();
        if (success)
        {
            EventLogService.Instance?.LogAccountMgmt(ErrorCodes.AdminTransferCancelled,
                "Admin Transfer Cancelled",
                $"Target={target.Username}, By={_sessionService.CurrentUser?.Username}");

            await DialogOverlay.ShowAsync(loc["AccountMgmt.TransferConfirmTitle"],
                loc["AccountMgmt.TransferCancelled"], loc["Common.OK"], OverlayDialogIcon.Success);

            await LoadUsersAsync();
            ShowSelectPrompt();
        }
        else
        {
            await ShowOperationError(error);
        }
    }

    private void AddActionButton(string icon, string text, RoutedEventHandler click,
        string fgColor = "#F0F4F8")
    {
        var btn = new Button { Cursor = System.Windows.Input.Cursors.Hand, Margin = new Thickness(0, 0, 12, 12) };
        btn.Click += click;

        var template = new ControlTemplate(typeof(Button));
        var bdFactory = new FrameworkElementFactory(typeof(Border), "Bd");
        bdFactory.SetValue(Border.BackgroundProperty, new SolidColorBrush(Color.FromRgb(0x1A, 0x2D, 0x47)));
        bdFactory.SetValue(Border.CornerRadiusProperty, new CornerRadius(8));
        bdFactory.SetValue(Border.PaddingProperty, new Thickness(16, 10, 16, 10));
        bdFactory.SetValue(Border.MinHeightProperty, 64.0);
        bdFactory.SetValue(Border.BorderBrushProperty, new SolidColorBrush(Color.FromRgb(0x2A, 0x3D, 0x5E)));
        bdFactory.SetValue(Border.BorderThicknessProperty, new Thickness(1));

        var spFactory = new FrameworkElementFactory(typeof(StackPanel));
        spFactory.SetValue(StackPanel.OrientationProperty, Orientation.Horizontal);

        var iconFactory = new FrameworkElementFactory(typeof(TextBlock));
        iconFactory.SetValue(TextBlock.TextProperty, icon);
        iconFactory.SetValue(TextBlock.FontSizeProperty, 22.0);
        iconFactory.SetValue(TextBlock.MarginProperty, new Thickness(0, 0, 8, 0));
        iconFactory.SetValue(TextBlock.VerticalAlignmentProperty, VerticalAlignment.Center);
        // 按鈕底色固定深藍，圖示也用固定淺色（否則淺色主題下會繼承成黑色）
        iconFactory.SetValue(TextBlock.ForegroundProperty, new SolidColorBrush(Color.FromRgb(0xCF, 0xD8, 0xDC)));
        spFactory.AppendChild(iconFactory);

        var textFactory = new FrameworkElementFactory(typeof(TextBlock));
        textFactory.SetValue(TextBlock.TextProperty, text);
        textFactory.SetValue(TextBlock.FontSizeProperty, 20.0);
        textFactory.SetValue(TextBlock.VerticalAlignmentProperty, VerticalAlignment.Center);

        var brush = (SolidColorBrush)new BrushConverter().ConvertFrom(fgColor)!;
        textFactory.SetValue(TextBlock.ForegroundProperty, brush);
        spFactory.AppendChild(textFactory);

        bdFactory.AppendChild(spFactory);
        template.VisualTree = bdFactory;

        // Pressed trigger
        var trigger = new Trigger { Property = Button.IsPressedProperty, Value = true };
        trigger.Setters.Add(new Setter(Border.BackgroundProperty,
            new SolidColorBrush(Color.FromRgb(0x2A, 0x40, 0x60)), "Bd"));
        template.Triggers.Add(trigger);

        btn.Template = template;
        ActionButtonsPanel.Children.Add(btn);
    }

    // ═══════════════════════════════════════
    // 操作事件
    // ═══════════════════════════════════════

    /// <summary>暫時密碼對話框內容：說明 + 有效分鐘數（SRS FR-PWD-003）+ 密碼</summary>
    private static string BuildTempPasswordMessage(string tempPassword)
    {
        var loc = LocalizationService.Instance;
        var validity = string.Format(loc["AccountMgmt.TempPasswordValidity"],
            TRIO2026.Core.Security.SecurityPolicy.TemporaryPasswordValidMinutes);
        return $"{loc["AccountMgmt.TempPasswordNote"]}\n{validity}\n\n🔐  {tempPassword}";
    }

    private async void OnAddAccountClick(object sender, RoutedEventArgs e)
    {
        EventLogService.Instance?.LogButtonClick("AccountMgmt", "AddAccount");

        var result = await CreateAccountOverlayHost.ShowAsync();
        if (result.IsCreated && result.TempPassword != null)
        {
            var loc = LocalizationService.Instance;

            // 顯示臨時密碼
            await DialogOverlay.ShowAsync(
                loc["AccountMgmt.TempPasswordTitle"],
                BuildTempPasswordMessage(result.TempPassword),
                loc["AccountMgmt.TempPasswordCopied"],
                OverlayDialogIcon.Success);

            await LoadUsersAsync();
        }
    }

    private async void OnUnlockClick(object sender, RoutedEventArgs e)
    {
        if (_selectedUser == null) return;
        var loc = LocalizationService.Instance;

        var operatorName = _sessionService.CurrentUser?.Username ?? "SYSTEM";
        var (success, error) = await _accountService.UnlockUserAsync(_selectedUser.Id, operatorName);

        if (success)
        {
            EventLogService.Instance?.LogAccountMgmt(ErrorCodes.AccountUnlocked,
                "Account Unlocked",
                $"Username={_selectedUser.Username}, By={operatorName}");

            await DialogOverlay.ShowAsync(loc["AccountMgmt.Unlock"],
                loc["AccountMgmt.SuccessUnlocked"], loc["Common.OK"], OverlayDialogIcon.Success);

            await LoadUsersAsync();
            ShowSelectPrompt();
        }
        else
        {
            await ShowOperationError(error);
        }
    }

    private async void OnResetPasswordClick(object sender, RoutedEventArgs e)
    {
        if (_selectedUser == null) return;
        var loc = LocalizationService.Instance;

        var confirmed = await DialogOverlay.ShowConfirmAsync(
            loc["AccountMgmt.ResetPassword"],
            loc["AccountMgmt.ConfirmResetPassword"],
            loc["Common.Confirm"], loc["Common.Cancel"],
            OverlayDialogIcon.Warning);
        if (!confirmed) return;

        var operatorName = _sessionService.CurrentUser?.Username ?? "SYSTEM";
        var (success, error, tempPassword) = await _accountService.ResetPasswordAsync(
            _selectedUser.Id, operatorName);

        if (success && tempPassword != null)
        {
            EventLogService.Instance?.LogAccountMgmt(ErrorCodes.PasswordReset,
                "Password Reset",
                $"Username={_selectedUser.Username}, By={operatorName}");

            await DialogOverlay.ShowAsync(
                loc["AccountMgmt.TempPasswordTitle"],
                BuildTempPasswordMessage(tempPassword),
                loc["AccountMgmt.TempPasswordCopied"],
                OverlayDialogIcon.Success);

            await LoadUsersAsync();
        }
        else
        {
            await ShowOperationError(error);
        }
    }

    /// <summary>
    /// Root 變更帳號名稱（使用者 2026-12-28 定案：需有嚴謹的防誤操作措施）：
    ///   1. Overlay 顯示目前名稱，新名稱輸入兩次且一致，並由服務層預先檢查
    ///   2. 最終確認視窗列出「舊名稱 → 新名稱」與影響說明
    ///   3. 服務層再比對目前名稱（防止畫面資料過期）後才寫入，並記錄 INF-8014
    /// </summary>
    private async void OnChangeUsernameClick(object sender, RoutedEventArgs e)
    {
        if (_selectedUser == null) return;
        var loc = LocalizationService.Instance;
        var target = _selectedUser;
        EventLogService.Instance?.LogButtonClick("AccountMgmt", "ChangeUsername");

        var input = await RenameAccountOverlayHost.ShowAsync(target);
        if (input.IsCancelled || input.NewUsername == null) return;

        var message = string.Format(loc["AccountMgmt.ChangeUsernameConfirm"], target.Username, input.NewUsername);
        if (target.RoleLevel == (int)RoleLevel.Service)
            message += "\n\n" + loc["AccountMgmt.ChangeUsernameServiceNote"];

        var confirmed = await DialogOverlay.ShowConfirmAsync(
            loc["AccountMgmt.ChangeUsername"], message,
            loc["Common.Confirm"], loc["Common.Cancel"],
            OverlayDialogIcon.Warning);
        if (!confirmed) return;

        var (success, error) = await _accountService.ChangeUsernameAsync(
            target.Id, target.Username, input.NewUsername);
        if (success)
        {
            EventLogService.Instance?.LogAccountMgmt(ErrorCodes.UsernameChanged,
                "Username Changed",
                $"UserId={target.Id}, Old={target.Username}, New={input.NewUsername}, By={_sessionService.CurrentUser?.Username}");

            await DialogOverlay.ShowAsync(loc["AccountMgmt.ChangeUsername"],
                string.Format(loc["AccountMgmt.ChangeUsernameDone"], input.NewUsername),
                loc["Common.OK"], OverlayDialogIcon.Success);

            await LoadUsersAsync();
            ShowSelectPrompt();
        }
        else
        {
            await ShowOperationError(error);
        }
    }

    private async void OnDeleteClick(object sender, RoutedEventArgs e)
    {
        if (_selectedUser == null) return;
        var loc = LocalizationService.Instance;

        // 刪除待接任 Admin：提示轉移將取消；Service／Root 刪除目前的 Admin：提示將暫時沒有 Admin
        var message = loc["AccountMgmt.ConfirmDelete"];
        if (_selectedUser.AdminTransferRequestedAt != null)
            message += "\n\n" + loc["AccountMgmt.DeletePendingAdminNote"];
        if (_selectedUser.RoleLevel == (int)RoleLevel.Admin
            && _sessionService.CurrentRole is RoleLevel.Service or RoleLevel.Root)
            message += "\n\n" + loc["AccountMgmt.DeleteAdminNote"];

        var confirmed = await DialogOverlay.ShowConfirmAsync(
            loc["AccountMgmt.Delete"],
            message,
            loc["Common.Confirm"], loc["Common.Cancel"],
            OverlayDialogIcon.Error);
        if (!confirmed) return;

        var operatorName = _sessionService.CurrentUser?.Username ?? "SYSTEM";
        var (success, error) = await _accountService.DeleteUserAsync(_selectedUser.Id, operatorName);

        if (success)
        {
            EventLogService.Instance?.LogAccountMgmt(ErrorCodes.AccountDeleted,
                "Account Deleted (Soft)",
                $"Username={_selectedUser.Username}, UserId={_selectedUser.Id}, AccountUid={_selectedUser.AccountUid}, "
                + $"Role={_selectedUser.RoleLevel}, By={operatorName}"
                + (_selectedUser.AdminTransferRequestedAt != null ? ", AdminTransferCancelled=true" : ""));

            await DialogOverlay.ShowAsync(loc["AccountMgmt.Delete"],
                loc["AccountMgmt.SuccessDeleted"], loc["Common.OK"], OverlayDialogIcon.Success);

            await LoadUsersAsync();
            ShowSelectPrompt();
        }
        else
        {
            await ShowOperationError(error);
        }
    }

    // ═══════════════════════════════════════
    // 詳細資料
    // ═══════════════════════════════════════

    private void OnViewDetailsClick(object sender, RoutedEventArgs e)
    {
        if (_selectedUser == null) return;

        var loc = LocalizationService.Instance;

        // 每個欄位用 (fieldKey, label, value) 三元組定義
        var allFields = new List<(string Key, string Label, string Value)>
        {
            ("Username",        loc["AccountMgmt.DetailUsername"],         _selectedUser.Username),
            ("DisplayName",     loc["AccountMgmt.DetailDisplayName"],     _selectedUser.DisplayName ?? "-"),
            ("Role",            loc["AccountMgmt.DetailRole"],            GetRoleName(_selectedUser.RoleLevel, loc)),
            ("Status",          loc["AccountMgmt.DetailStatus"],          GetStatusText(_selectedUser, loc)),
            ("EmployeeId",      loc["AccountMgmt.DetailEmployeeId"],      _selectedUser.EmployeeId ?? loc["AccountMgmt.None"]),
            ("Department",      loc["AccountMgmt.DetailDepartment"],      _selectedUser.Department ?? loc["AccountMgmt.None"]),
            ("Email",           loc["AccountMgmt.DetailEmail"],           _selectedUser.Email ?? loc["AccountMgmt.None"]),
            ("LastLogin",       loc["AccountMgmt.DetailLastLogin"],
                string.IsNullOrEmpty(_selectedUser.LastLoginAt)
                    ? loc["AccountMgmt.None"]
                    : FormatIso8601(_selectedUser.LastLoginAt)),
            ("PasswordChanged", loc["AccountMgmt.DetailPasswordChanged"],
                string.IsNullOrEmpty(_selectedUser.PasswordChangedAt)
                    ? loc["AccountMgmt.None"]
                    : FormatIso8601(_selectedUser.PasswordChangedAt)),
            ("ForceChange",     loc["AccountMgmt.DetailForceChange"],
                _selectedUser.ForcePasswordChange == 1 ? $"⚠️ {loc["Common.Yes"]}" : loc["Common.No"]),
            ("LockedUntil",     loc["AccountMgmt.DetailLockedUntil"],
                string.IsNullOrEmpty(_selectedUser.LockedUntil)
                    ? loc["AccountMgmt.NotLocked"]
                    : FormatIso8601(_selectedUser.LockedUntil)),
            ("FailedCount",     loc["AccountMgmt.DetailFailedCount"],     _selectedUser.FailedLoginCount.ToString()),
            ("Created",         loc["AccountMgmt.DetailCreated"],
                string.IsNullOrEmpty(_selectedUser.CreatedAt) ? "-" : FormatIso8601(_selectedUser.CreatedAt)),
            ("CreatedBy",       loc["AccountMgmt.DetailCreatedBy"],       _selectedUser.CreatedBy ?? "-"),
            ("Notes",           loc["AccountMgmt.DetailNotes"],           _selectedUser.Notes ?? loc["AccountMgmt.None"]),
        };

        // 從 DB 讀取要顯示的欄位（可透過 SystemSetting 設定）
        var visibleKeys = _systemSettings.UserDetailVisibleFields;

        var details = allFields
            .Where(f => visibleKeys.Contains(f.Key))
            .Select(f => new DetailItem(f.Label, f.Value))
            .ToList();

        DetailsItemsPanel.ItemsSource = details;

        BtnBackToOps.Visibility = Visibility.Visible;
        OperationsPanel.Visibility = Visibility.Collapsed;
        EmptyPrompt.Visibility = Visibility.Collapsed;
        DetailsPanel.Visibility = Visibility.Visible;
    }

    private void OnBackToOpsClick(object sender, RoutedEventArgs e)
    {
        DetailsPanel.Visibility = Visibility.Collapsed;
        ShowOperationsPanel();
    }

    // ═══════════════════════════════════════
    // 輔助方法
    // ═══════════════════════════════════════

    private void ShowSelectPrompt()
    {
        _selectedUser = null;
        OperationsPanel.Visibility = Visibility.Collapsed;
        DetailsPanel.Visibility = Visibility.Collapsed;
        EmptyPrompt.Visibility = Visibility.Visible;
    }

    private static string GetStatusText(User u, LocalizationService loc)
    {
        if (u.IsActive == 0) return loc["AccountMgmt.StatusDisabled"];
        if (!string.IsNullOrEmpty(u.LockedUntil)) return loc["AccountMgmt.StatusLocked"];
        return loc["AccountMgmt.StatusActive"];
    }

    private static string FormatIso8601(string iso)
        => Core.Helpers.TimeDisplayHelper.ToLocalDisplay(iso);

    private async Task ShowOperationError(string? error)
    {
        var loc = LocalizationService.Instance;
        var msg = error switch
        {
            "ERROR_SELF" => loc["AccountMgmt.ErrorSelf"],
            "ERROR_LAST_ADMIN" => loc["AccountMgmt.ErrorLastAdmin"],
            AccountManagementService.ErrorTransferTarget => loc["AccountMgmt.ErrorTransferTarget"],
            AccountManagementService.ErrorNeverLoggedIn => loc["AccountMgmt.ErrorNeverLoggedIn"],
            "ERROR_SERVICE_DELETE" => loc["AccountMgmt.ErrorServiceDelete"],
            "ERROR_SYSTEM_ACCOUNT" => loc["AccountMgmt.ErrorSystemAccount"],
            AccountManagementService.ErrorPermission => loc["AccountMgmt.ErrorPermission"],
            _ => RenameAccountOverlay.MapError(error) ?? error ?? "Unknown error"
        };

        // 系統帳號守衛觸發時額外記錄 log
        if (error == "ERROR_SYSTEM_ACCOUNT")
        {
            EventLogService.Instance?.LogWarning("AccountMgmt", "AccountManagementPage",
                ErrorCodes.SystemAccountGuard,
                "System Account Guard Triggered",
                $"TargetUser={_selectedUser?.Username}, Operator={_sessionService.CurrentUser?.Username}");
        }

        await DialogOverlay.ShowAsync("Error", msg, loc["Common.OK"], OverlayDialogIcon.Error);
    }
}

// ═══════════════════════════════════════
// 顯示用資料模型
// ═══════════════════════════════════════

/// <summary>帳號列表項目</summary>
public class UserListItem
{
    public int Id { get; set; }
    public string DisplayLabel { get; set; } = "";
    public string SubLabel { get; set; } = "";
    public string StatusIcon { get; set; } = "";
    public Brush StatusColor { get; set; } = Brushes.Gray;
}

/// <summary>詳細資料欄位</summary>
public record DetailItem(string Label, string Value);
