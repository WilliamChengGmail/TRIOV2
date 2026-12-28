using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;
using TRIO2026.App.Services;
using TRIO2026.Core.Entities;

namespace TRIO2026.App.Controls;

/// <summary>
/// 變更帳號名稱 Overlay — Root 專用（使用者 2026-12-28 定案）
///
/// 防止誤操作：
///   1. 顯示目前帳號名稱（唯讀），新名稱須輸入兩次且一致
///   2. 按「下一步」先由服務層預先檢查（格式、保留名稱、重複、不可改的帳號）
///   3. 通過後回傳新名稱，由呼叫端再顯示最終確認視窗，確認後才寫入
///
/// 使用方式：
///   var result = await overlay.ShowAsync(targetUser);
///   if (!result.IsCancelled) { ... result.NewUsername ... }
/// </summary>
public partial class RenameAccountOverlay : UserControl
{
    private TaskCompletionSource<RenameAccountResult>? _tcs;
    private AccountManagementService? _accountService;
    private User? _target;

    public RenameAccountOverlay()
    {
        InitializeComponent();
    }

    /// <summary>初始化服務依賴</summary>
    public void Initialize(AccountManagementService accountService)
    {
        _accountService = accountService;
    }

    /// <summary>顯示變更帳號名稱 Overlay</summary>
    public Task<RenameAccountResult> ShowAsync(User target)
    {
        var loc = LocalizationService.Instance;
        _target = target;

        TitleText.Text = loc["AccountMgmt.ChangeUsername"];
        CurrentLabel.Text = loc["AccountMgmt.ChangeUsernameCurrent"];
        NewLabel.Text = loc["AccountMgmt.ChangeUsernameNew"];
        RepeatLabel.Text = loc["AccountMgmt.ChangeUsernameRepeat"];
        NextButton.Content = loc["AccountMgmt.ChangeUsernameNext"];
        CancelButton.Content = loc["Common.Cancel"];

        var name = target.DisplayName is { Length: > 0 } dn && dn != target.Username
            ? $"{target.Username}（{dn}）" : target.Username;
        CurrentUsernameText.Text = name;

        NoticeText.Text = target.RoleLevel == 2
            ? loc["AccountMgmt.ChangeUsernameNotice"] + "\n" + loc["AccountMgmt.ChangeUsernameServiceNote"]
            : loc["AccountMgmt.ChangeUsernameNotice"];

        NewUsernameBox.Text = "";
        RepeatUsernameBox.Text = "";
        ErrorText.Visibility = Visibility.Collapsed;
        NextButton.IsEnabled = true;

        _tcs = new TaskCompletionSource<RenameAccountResult>();
        Visibility = Visibility.Visible;

        var scaleAnim = new DoubleAnimation(0.85, 1.0, TimeSpan.FromMilliseconds(200))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        CardScale.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleXProperty, scaleAnim);
        CardScale.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleYProperty, scaleAnim);
        BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(200)));

        Dispatcher.BeginInvoke(() => DialogCard.Focus());
        return _tcs.Task;
    }

    /// <summary>變更帳號名稱相關錯誤碼 → 顯示文字（頁面與 Overlay 共用）</summary>
    public static string? MapError(string? error)
    {
        var loc = LocalizationService.Instance;
        return error switch
        {
            "INVALID_USERNAME" => loc["AccountMgmt.InvalidUsername"],
            "RESERVED_USERNAME" => loc["AccountMgmt.ReservedUsername"],
            "USERNAME_EXISTS" => loc["AccountMgmt.UsernameExists"],
            AccountManagementService.ErrorSameUsername => loc["AccountMgmt.ChangeUsernameSame"],
            AccountManagementService.ErrorRenameTarget => loc["AccountMgmt.ErrorRenameTarget"],
            AccountManagementService.ErrorTargetChanged => loc["AccountMgmt.ErrorTargetChanged"],
            AccountManagementService.ErrorPermission => loc["AccountMgmt.ErrorPermission"],
            _ => null
        };
    }

    private async void OnNextClick(object sender, RoutedEventArgs e)
    {
        if (_accountService == null || _target == null) return;
        var loc = LocalizationService.Instance;

        var newName = NewUsernameBox.Text?.Trim() ?? "";
        var repeat = RepeatUsernameBox.Text?.Trim() ?? "";

        // 兩次輸入必須完全一致（大小寫也須相同）
        if (!string.Equals(newName, repeat, StringComparison.Ordinal))
        {
            ShowError(loc["AccountMgmt.ChangeUsernameMismatch"]);
            return;
        }

        NextButton.IsEnabled = false;
        try
        {
            var error = await _accountService.CheckUsernameChangeAsync(_target.Id, newName);
            if (error != null)
            {
                ShowError(MapError(error) ?? error);
                return;
            }
        }
        finally
        {
            NextButton.IsEnabled = true;
        }

        Hide(new RenameAccountResult(false, newName));
    }

    private void OnCancelClick(object sender, RoutedEventArgs e)
    {
        EventLogService.Instance?.LogButtonClick("RenameAccountOverlay", "Cancel");
        Hide(RenameAccountResult.Cancelled);
    }

    private void ShowError(string message)
    {
        ErrorText.Text = message;
        ErrorText.Visibility = Visibility.Visible;
    }

    private void TextBox_GotFocus(object sender, RoutedEventArgs e)
    {
        if (sender is not TextBox textBox) return;
        var initialText = textBox.Text ?? "";
        Dispatcher.BeginInvoke(new Action(() =>
        {
            DialogCard.Focus();
            TouchKeyboard.Show(false, initialText,
                result => { textBox.Text = result; },
                () => { });
        }));
    }

    private void Hide(RenameAccountResult result)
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

/// <summary>變更帳號名稱結果（通過預先檢查的新名稱）</summary>
public record RenameAccountResult(bool IsCancelled, string? NewUsername = null)
{
    public static RenameAccountResult Cancelled => new(true);
}
