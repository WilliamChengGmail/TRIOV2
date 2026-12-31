using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;
using TRIO2026.App.Services;

namespace TRIO2026.App.Controls;

/// <summary>
/// 變更顯示名稱 Overlay — 右上角選單（User、Admin、Service；Root 不提供。使用者 2026-12-31 定案）
///
/// 顯示名稱屬於個人使用，只能改自己的；登入仍使用帳號名稱（Username）。
/// 按「儲存」由服務層檢查並寫入（空白、超過長度、與目前相同會顯示錯誤，不關閉視窗）。
///
/// 使用方式：
///   var result = await overlay.ShowAsync(currentDisplayName, () => accountService);
///   if (result.IsChanged) { ... result.NewDisplayName ... }
/// </summary>
public partial class ChangeDisplayNameOverlay : UserControl
{
    private TaskCompletionSource<ChangeDisplayNameResult>? _tcs;
    private Func<AccountManagementService>? _serviceFactory;
    private string? _current;

    public ChangeDisplayNameOverlay()
    {
        InitializeComponent();
    }

    /// <summary>顯示變更顯示名稱 Overlay</summary>
    /// <param name="currentDisplayName">目前的顯示名稱（預先填入輸入框）</param>
    /// <param name="serviceFactory">取得帳號服務（每次儲存時取得，避免沿用舊的 DbContext）</param>
    public Task<ChangeDisplayNameResult> ShowAsync(string? currentDisplayName, Func<AccountManagementService> serviceFactory)
    {
        var loc = LocalizationService.Instance;
        _serviceFactory = serviceFactory;
        _current = currentDisplayName;

        TitleText.Text = loc["UserMenu.ChangeDisplayName"];
        CurrentLabel.Text = loc["DisplayName.Current"];
        NewLabel.Text = loc["DisplayName.New"];
        NoticeText.Text = loc["DisplayName.Notice"];
        SaveButton.Content = loc["DisplayName.Save"];
        CancelButton.Content = loc["Common.Cancel"];

        CurrentNameText.Text = string.IsNullOrEmpty(currentDisplayName) ? "-" : currentDisplayName;
        NewNameBox.Text = currentDisplayName ?? "";
        ErrorText.Visibility = Visibility.Collapsed;
        SaveButton.IsEnabled = true;

        _tcs = new TaskCompletionSource<ChangeDisplayNameResult>();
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

    /// <summary>錯誤碼 → 顯示文字</summary>
    public static string MapError(string? error)
    {
        var loc = LocalizationService.Instance;
        return error switch
        {
            AccountManagementService.ErrorDisplayNameEmpty => loc["DisplayName.ErrorEmpty"],
            AccountManagementService.ErrorDisplayNameInvalid =>
                string.Format(loc["DisplayName.ErrorInvalid"], AccountManagementService.DisplayNameMaxLength),
            AccountManagementService.ErrorDisplayNameSame => loc["DisplayName.ErrorSame"],
            AccountManagementService.ErrorPermission => loc["AccountMgmt.ErrorPermission"],
            _ => error ?? "Unknown error"
        };
    }

    private async void OnSaveClick(object sender, RoutedEventArgs e)
    {
        if (_serviceFactory == null) return;
        var newName = NewNameBox.Text?.Trim() ?? "";

        // 先在畫面檢查，避免不必要的寫入
        var precheck = AccountManagementService.ValidateDisplayName(newName, _current);
        if (precheck != null)
        {
            ShowError(MapError(precheck));
            return;
        }

        SaveButton.IsEnabled = false;
        try
        {
            var (success, error, _) = await _serviceFactory().ChangeOwnDisplayNameAsync(newName);
            if (!success)
            {
                ShowError(MapError(error));
                return;
            }
        }
        catch (Exception ex)
        {
            EventLogService.Instance?.LogException("AccountMgmt", nameof(ChangeDisplayNameOverlay), ex);
            ShowError(ex.Message);
            return;
        }
        finally
        {
            SaveButton.IsEnabled = true;
        }

        Hide(new ChangeDisplayNameResult(true, newName));
    }

    private void OnCancelClick(object sender, RoutedEventArgs e)
    {
        EventLogService.Instance?.LogButtonClick("ChangeDisplayNameOverlay", "Cancel");
        Hide(ChangeDisplayNameResult.Cancelled);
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

    private void Hide(ChangeDisplayNameResult result)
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

/// <summary>變更顯示名稱結果</summary>
public record ChangeDisplayNameResult(bool IsChanged, string? NewDisplayName = null)
{
    public static ChangeDisplayNameResult Cancelled => new(false);
}
