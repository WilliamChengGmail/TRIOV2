using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using TRIO2026.App.Services;
using TRIO2026.Core;

namespace TRIO2026.App.Controls;

/// <summary>
/// 新增帳號 Overlay — Admin 專用
/// 
/// 使用方式：
///   var result = await overlay.ShowAsync();
///   if (result.IsCreated) { ... result.TempPassword ... }
/// 
/// 流程：
///   1. 輸入 Username, DisplayName
///   2. 新帳號一律為 User；Admin 只能在帳號列表調整（Service 立即生效，Admin 登出後轉移）
///   3. 建立 → 顯示系統產生的臨時密碼（一次性）
/// 
/// 製作者: Office of William
/// </summary>
public partial class CreateAccountOverlay : UserControl
{
    private TaskCompletionSource<CreateAccountResult>? _tcs;
    private AccountManagementService? _accountService;
    private string? _operatorUsername;

    // 角色按鈕高亮色彩

    public CreateAccountOverlay()
    {
        InitializeComponent();
    }

    /// <summary>初始化服務依賴</summary>
    public void Initialize(AccountManagementService accountService, string operatorUsername)
    {
        _accountService = accountService;
        _operatorUsername = operatorUsername;
    }

    /// <summary>顯示新增帳號 Overlay</summary>
    public Task<CreateAccountResult> ShowAsync()
    {
        var loc = LocalizationService.Instance;

        TitleText.Text = loc["AccountMgmt.CreateTitle"];
        UsernameLabel.Text = loc["AccountMgmt.LabelUsername"];
        DisplayNameLabel.Text = loc["AccountMgmt.LabelDisplayName"];
        ServiceNotice.Text = loc["AccountMgmt.ServiceNotice"];
        InitPasswordNotice.Text = loc["AccountMgmt.InitPasswordNotice"];
        CreateButton.Content = loc["AccountMgmt.CreateButton"];
        CancelButton.Content = loc["Common.Cancel"];

        UsernameBox.Text = "";
        DisplayNameBox.Text = "";
        ErrorText.Visibility = Visibility.Collapsed;

        _tcs = new TaskCompletionSource<CreateAccountResult>();
        Visibility = Visibility.Visible;

        // 進場動畫
        var scaleAnim = new DoubleAnimation(0.85, 1.0, TimeSpan.FromMilliseconds(200))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        CardScale.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleXProperty, scaleAnim);
        CardScale.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleYProperty, scaleAnim);
        var opacityAnim = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(200));
        BeginAnimation(OpacityProperty, opacityAnim);

        Dispatcher.BeginInvoke(() => DialogCard.Focus());

        return _tcs.Task;
    }

    // ═══════════════════════════════════════
    // 建立 / 取消
    // ═══════════════════════════════════════

    private async void OnCreateClick(object sender, RoutedEventArgs e)
    {
        if (_accountService == null || _operatorUsername == null) return;

        var loc = LocalizationService.Instance;
        var username = UsernameBox.Text?.Trim() ?? "";
        var displayName = DisplayNameBox.Text?.Trim();
        if (string.IsNullOrEmpty(displayName)) displayName = null;

        var (success, error, tempPassword) = await _accountService.CreateUserAsync(
            username, displayName, _operatorUsername);

        if (success)
        {
            EventLogService.Instance?.LogAccountMgmt(ErrorCodes.AccountCreated,
                "Account Created",
                $"Username={username}, Role=1, By={_operatorUsername}");
            Hide(new CreateAccountResult(false, true, tempPassword));
        }
        else
        {
            var msg = error switch
            {
                "INVALID_USERNAME" => loc["AccountMgmt.InvalidUsername"],
                "RESERVED_USERNAME" => loc["AccountMgmt.ReservedUsername"],
                "USERNAME_EXISTS" => loc["AccountMgmt.UsernameExists"],
                AccountManagementService.ErrorMaxUsers => string.Format(
                    loc["AccountMgmt.ErrorMaxUsers"], TRIO2026.Core.Security.SecurityPolicy.MaxActiveUsers),
                AccountManagementService.ErrorPermission => loc["AccountMgmt.ErrorPermission"],
                _ => error ?? "Unknown error"
            };
            ErrorText.Text = msg;
            ErrorText.Visibility = Visibility.Visible;

            EventLogService.Instance?.LogWarning("AccountMgmt", "CreateAccountOverlay",
                null, "Account Create Failed",
                $"Username={username}, Error={error}, By={_operatorUsername}");
        }
    }

    private void OnCancelClick(object sender, RoutedEventArgs e)
    {
        EventLogService.Instance?.LogButtonClick("CreateAccountOverlay", "Cancel");
        Hide(CreateAccountResult.Cancelled);
    }

    // ═══════════════════════════════════════
    // 觸控鍵盤
    // ═══════════════════════════════════════

    private void TextBox_GotFocus(object sender, RoutedEventArgs e)
    {
        if (sender is not TextBox textBox) return;

        bool isUsername = textBox == UsernameBox;
        string initialText = textBox.Text ?? "";
        string titleKey = isUsername
            ? "TouchKeyboard.TitleAccount"
            : "AccountMgmt.LabelDisplayName";

        Dispatcher.BeginInvoke(new Action(() =>
        {
            DialogCard.Focus();
            TouchKeyboard.Show(false, initialText,
                result => { textBox.Text = result; },
                () => { });
        }));
    }

    private void Hide(CreateAccountResult result)
    {
        var fadeOut = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(150));
        fadeOut.Completed += (s, e) =>
        {
            Visibility = Visibility.Collapsed;
            _tcs?.TrySetResult(result);
        };
        BeginAnimation(OpacityProperty, fadeOut);
    }
}

/// <summary>新增帳號結果</summary>
public record CreateAccountResult(bool IsCancelled, bool IsCreated = false, string? TempPassword = null)
{
    public static CreateAccountResult Cancelled => new(true);
}
