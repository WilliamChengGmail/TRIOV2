using System.Windows;
using System.Windows.Controls;
using TRIO2026.App.Controls;
using TRIO2026.App.Services;
using TRIO2026.App.ViewModels.Run;

namespace TRIO2026.App.Views.Pages;

/// <summary>
/// 實驗流程精靈頁面（IntelliPlex／Custom 共用）。
///
/// 每次從主選單進入都建立新的頁面與 ViewModel（不快取），
/// 確保上一次的實驗設定不會殘留。
/// 對話框（回首頁確認、硬體錯誤）在此處理，步驟邏輯在 ViewModel。
/// </summary>
public partial class RunWizardPage : UserControl, IRunDialogs
{
    private readonly RunWizardViewModel _viewModel;
    private readonly OverlayDialog _dialog;
    private bool _exited;

    public RunWizardPage(RunWizardViewModel viewModel,
        SessionService sessionService,
        OverlayDialog dialogOverlay, LoginOverlay loginOverlay,
        AuthService authService, TokenService tokenService,
        SystemSettingService systemSettings)
    {
        InitializeComponent();
        _viewModel = viewModel;
        _dialog = dialogOverlay;
        DataContext = _viewModel;

        UserMenu.Initialize(sessionService,
            dialogOverlay, loginOverlay, authService, tokenService, systemSettings);

        _viewModel.HomeRequested += OnHomeRequested;
        _viewModel.HardwareSwitchFailed += OnHardwareSwitchFailed;
        _viewModel.Exited += OnExited;
        _viewModel.AttachDialogs(this);

        Unloaded += OnUnloaded;
    }

    // ═══════ IRunDialogs ═══════

    public Task<bool> ConfirmAsync(string title, string message, string confirmText, string cancelText)
        => _dialog.ShowConfirmAsync(title, message, confirmText, cancelText, OverlayDialogIcon.Warning);

    public Task AlertAsync(string title, string message, string okText)
        => _dialog.ShowAsync(title, message, okText, OverlayDialogIcon.Warning);

    public Task<string?> InputTextAsync(string title, string initialText)
    {
        var tcs = new TaskCompletionSource<string?>();
        TouchKeyboard.Show(false, initialText,
            result => tcs.TrySetResult(result),
            () => tcs.TrySetResult(null),
            title);
        return tcs.Task;
    }

    /// <summary>流程結束（完成或回首頁），由 AppShell 導回主選單</summary>
    public event EventHandler? Exited;

    public void RefreshUserDisplay() => UserMenu.RefreshUserDisplay();

    private async void OnHomeRequested(object? sender, EventArgs e)
    {
        var loc = LocalizationService.Instance;
        EventLogService.Instance.LogButtonClick("RunWizard", "Home");

        // 線框圖 08 便利貼：任何頁面按 Home 都要先確認，因為會清除所有設定
        var confirmed = await _dialog.ShowConfirmAsync(
            loc["Run.HomeConfirm.Title"],
            loc["Run.HomeConfirm.Message"],
            loc["Common.Confirm"],
            loc["Common.Cancel"],
            OverlayDialogIcon.Warning);

        if (confirmed)
            await _viewModel.ExitAsync();
    }

    private async void OnHardwareSwitchFailed(object? sender, string device)
    {
        var loc = LocalizationService.Instance;
        await _dialog.ShowAsync(
            device,
            string.Format(loc["Run.HardwareFailed"], device),
            loc["Common.OK"],
            OverlayDialogIcon.Error);
    }

    private void OnExited(object? sender, EventArgs e)
    {
        _exited = true;
        Exited?.Invoke(this, EventArgs.Empty);
    }

    private async void OnUnloaded(object sender, RoutedEventArgs e)
    {
        _viewModel.HomeRequested -= OnHomeRequested;
        _viewModel.HardwareSwitchFailed -= OnHardwareSwitchFailed;
        _viewModel.Exited -= OnExited;

        // 非正常離開（例如從使用者選單登出）：仍要關閉本流程開啟的 HEPA／Cooling
        if (!_exited)
            await _viewModel.ReleaseHardwareAsync();

        _viewModel.Dispose();
    }
}
