using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using TRIO2026.App.Helpers;
using TRIO2026.App.Services;
using TRIO2026.Core.Enums;
using TRIO2026.Core.Interfaces;
using TRIO2026.Core.Models;

namespace TRIO2026.App.ViewModels.Run;

/// <summary>
/// 實驗流程精靈：管理步驟切換、HEPA／Cooling 開關與離開流程。
///
/// 一個 RunWizardViewModel 對應一次實驗設定（RunSession），
/// 離開流程後即丟棄，下次進入重新建立。
/// </summary>
public class RunWizardViewModel : ViewModelBase, IDisposable
{
    private readonly IEnvironmentControlService _environment;
    private readonly LocalizationService _loc = LocalizationService.Instance;
    private int _currentIndex;
    private bool _isHepaBusy;
    private bool _isCoolingBusy;
    private bool _isExiting;

    public RunWizardViewModel(RunProgramType programType, RunServices services)
    {
        _environment = services.Environment;
        Session = new RunSession(programType);
        Steps = RunStepCatalog.Build(Session, services);
        foreach (var step in Steps)
        {
            step.NavigationStateChanged += (_, _) => RaiseStepState();
            step.NextRequested += async (s, _) =>
            {
                if (ReferenceEquals(s, CurrentStep) && !_isExiting) await GoNextAsync();
            };
        }

        _environment.StateChanged += OnEnvironmentStateChanged;
        _loc.PropertyChanged += OnLanguageChanged;

        NextCommand = new AsyncRelayCommand(_ => GoNextAsync(), _ => CurrentStep.CanGoNext && !_isExiting);
        BackCommand = new AsyncRelayCommand(_ => GoBackAsync(), _ => CurrentStep.CanGoBack && _currentIndex > 0 && !_isExiting);
        MiddleActionCommand = new AsyncRelayCommand(_ => MiddleActionAsync(), _ => CurrentStep.MiddleActionTextKey is not null && CurrentStep.CanMiddleAction && !_isExiting);
        HomeCommand = new RelayCommand(_ => HomeRequested?.Invoke(this, EventArgs.Empty), _ => CurrentStep.CanGoHome && !_isExiting);
        ToggleHepaCommand = new AsyncRelayCommand(_ => ToggleHepaAsync(), _ => !_isHepaBusy && !_isExiting && CurrentStep.CanToggleEnvironment);
        ToggleCoolingCommand = new AsyncRelayCommand(_ => ToggleCoolingAsync(), _ => !_isCoolingBusy && !_isExiting && CurrentStep.CanToggleEnvironment);

        CurrentStep.OnEntered();
    }

    // ═══════ 狀態 ═══════

    public RunSession Session { get; }

    public IReadOnlyList<RunStepViewModel> Steps { get; }

    public RunStepViewModel CurrentStep => Steps[_currentIndex];

    /// <summary>頂部列標題：IntelliPlex Program／Custom Program</summary>
    public string ProgramTitle => Session.ProgramType == RunProgramType.Custom
        ? _loc["Run.Title.Custom"]
        : _loc["Run.Title.IntelliPlex"];

    /// <summary>步驟標題（含線框圖編號，例如「05  Scan Kit QR Code」）</summary>
    public string StepTitle => $"{CurrentStep.Code}  {_loc[CurrentStep.TitleKey]}";

    /// <summary>步驟進度（例如「步驟 1 / 10」）</summary>
    public string StepProgress => string.Format(_loc["Run.StepProgress"], _currentIndex + 1, Steps.Count);

    public string NextText => _loc[CurrentStep.NextTextKey];

    public bool ShowMiddleAction => CurrentStep.MiddleActionTextKey is not null;
    public string MiddleActionText => CurrentStep.MiddleActionTextKey is { } key ? _loc[key] : string.Empty;

    public bool ShowBack => CurrentStep.CanGoBack && _currentIndex > 0;
    public bool ShowHome => CurrentStep.CanGoHome;

    public bool IsHepaOn => _environment.IsHepaOn;
    public bool IsCoolingOn => _environment.IsCoolingOn;

    // ═══════ 指令 ═══════

    public ICommand NextCommand { get; }
    public ICommand BackCommand { get; }
    public ICommand MiddleActionCommand { get; }
    public ICommand HomeCommand { get; }
    public ICommand ToggleHepaCommand { get; }
    public ICommand ToggleCoolingCommand { get; }

    // ═══════ 事件（由 View 處理對話框與頁面切換） ═══════

    /// <summary>使用者按 Home：View 需顯示「回首頁會清除設定」確認，同意後呼叫 ExitAsync</summary>
    public event EventHandler? HomeRequested;

    /// <summary>硬體切換失敗：參數為裝置名稱（HEPA／Cooling）</summary>
    public event EventHandler<string>? HardwareSwitchFailed;

    /// <summary>流程已結束（完成或回首頁），View 應導回主選單</summary>
    public event EventHandler? Exited;

    // ═══════ 步驟切換 ═══════

    private async Task GoNextAsync()
    {
        var step = CurrentStep;
        if (!step.CanGoNext) return;
        if (!await step.OnNextAsync()) return;

        if (_currentIndex >= Steps.Count - 1)
        {
            // 15.2 Done：流程完成，關閉 HEPA／Cooling 後回主選單
            EventLogService.Instance?.LogInfo("Run", "RunWizard", TRIO2026.Core.ErrorCodes.GeneralInfo,
                "Run Wizard Completed", $"Program={Session.ProgramType}");
            await ExitAsync();
            return;
        }

        MoveTo(_currentIndex + 1);
    }

    private async Task GoBackAsync()
    {
        if (_currentIndex == 0 || !CurrentStep.CanGoBack) return;
        if (!await CurrentStep.OnBackAsync()) return;
        MoveTo(_currentIndex - 1);
    }

    private async Task MiddleActionAsync()
    {
        var step = CurrentStep;
        if (step.MiddleActionTextKey is null || !step.CanMiddleAction) return;
        if (!await step.OnMiddleActionAsync() || _currentIndex >= Steps.Count - 1) return;
        MoveTo(_currentIndex + 1);
    }

    /// <summary>由 RunWizardPage 呼叫，讓各步驟可以顯示對話框與觸控鍵盤</summary>
    public void AttachDialogs(IRunDialogs dialogs)
    {
        foreach (var step in Steps)
            step.Dialogs = dialogs;
    }

    private void MoveTo(int index)
    {
        var from = CurrentStep.Code;
        _currentIndex = index;
        EventLogService.Instance?.LogNavigation($"run:{from}", $"run:{CurrentStep.Code}");
        CurrentStep.OnEntered();
        OnPropertyChanged(nameof(CurrentStep));
        OnPropertyChanged(nameof(StepTitle));
        OnPropertyChanged(nameof(StepProgress));
        RaiseStepState();
    }

    private void RaiseStepState()
    {
        OnPropertyChanged(nameof(NextText));
        OnPropertyChanged(nameof(ShowMiddleAction));
        OnPropertyChanged(nameof(MiddleActionText));
        OnPropertyChanged(nameof(ShowBack));
        OnPropertyChanged(nameof(ShowHome));
        CommandManager.InvalidateRequerySuggested();
    }

    /// <summary>
    /// 離開流程：關閉本流程開啟的 HEPA／Cooling，丟棄設定，通知 View 回主選單。
    /// 線框圖 15.2：選到 Done 後關閉 cooling/HEPA。
    /// </summary>
    public async Task ExitAsync()
    {
        if (_isExiting) return;
        _isExiting = true;
        CommandManager.InvalidateRequerySuggested();

        await ReleaseHardwareAsync();

        Exited?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// 關閉 HEPA／Cooling 但不導頁。
    /// 用於流程被外部中斷（例如從使用者選單登出）時，避免設備持續運轉。
    /// </summary>
    public async Task ReleaseHardwareAsync()
    {
        _isExiting = true;
        if (_environment.IsHepaOn) await _environment.SetHepaAsync(false);
        if (_environment.IsCoolingOn) await _environment.SetCoolingAsync(false);
    }

    // ═══════ HEPA／Cooling ═══════

    private async Task ToggleHepaAsync()
    {
        _isHepaBusy = true;
        try
        {
            var target = !_environment.IsHepaOn;
            if (await _environment.SetHepaAsync(target))
                Session.HepaRequested = target;
            else
                HardwareSwitchFailed?.Invoke(this, "HEPA");
        }
        finally
        {
            _isHepaBusy = false;
            OnPropertyChanged(nameof(IsHepaOn));
            CommandManager.InvalidateRequerySuggested();
        }
    }

    private async Task ToggleCoolingAsync()
    {
        _isCoolingBusy = true;
        try
        {
            var target = !_environment.IsCoolingOn;
            if (await _environment.SetCoolingAsync(target))
                Session.CoolingRequested = target;
            else
                HardwareSwitchFailed?.Invoke(this, "Cooling");
        }
        finally
        {
            _isCoolingBusy = false;
            OnPropertyChanged(nameof(IsCoolingOn));
            CommandManager.InvalidateRequerySuggested();
        }
    }

    private void OnEnvironmentStateChanged(object? sender, EventArgs e)
    {
        // 硬體事件可能來自背景執行緒
        Application.Current?.Dispatcher.BeginInvoke(() =>
        {
            OnPropertyChanged(nameof(IsHepaOn));
            OnPropertyChanged(nameof(IsCoolingOn));
        });
    }

    private void OnLanguageChanged(object? sender, PropertyChangedEventArgs e)
    {
        OnPropertyChanged(nameof(ProgramTitle));
        OnPropertyChanged(nameof(StepTitle));
        OnPropertyChanged(nameof(StepProgress));
        OnPropertyChanged(nameof(NextText));
        OnPropertyChanged(nameof(MiddleActionText));
    }

    public void Dispose()
    {
        _environment.StateChanged -= OnEnvironmentStateChanged;
        _loc.PropertyChanged -= OnLanguageChanged;
        foreach (var step in Steps)
            step.Cleanup();
    }
}
