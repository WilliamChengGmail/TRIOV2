using System.Collections.ObjectModel;
using System.Windows;
using TRIO2026.App.Helpers;
using TRIO2026.App.Services;
using TRIO2026.Core.Interfaces;
using TRIO2026.Core.Models;

namespace TRIO2026.App.ViewModels.Run;

/// <summary>
/// 15 執行中（IntelliPlex／Custom 共用），含 15.1 暫停等待與 15.2 完成。
///
/// 線框圖 15：
///   1. 即時顯示各個流程（Extraction／Quantification／PCR Setup）的時間以及剩餘總時間
///   2. Cooling 以及 HEPA 開啟中提示（執行中不可從步驟列切換）
/// 15.1：按 Pause 後顯示「等待儀器動作完全暫停」，暫停後 Pause 變為 Resume
/// 15.2：Process Completed!，按 Done 回主畫面並關閉 Cooling／HEPA（由 Wizard.ExitAsync 處理）
/// 底部列：中間為 Pause／Resume，右側為 Stop（結束後變為 Done）。
/// </summary>
public sealed class RunningStepViewModel : RunStepViewModel
{
    private readonly IRunExecutionService _execution;
    private readonly IEnvironmentControlService _environment;
    private readonly LocalizationService _loc = LocalizationService.Instance;
    private RunProgress _progress = RunProgress.Idle;
    private bool _pauseNoticeDismissed;

    public RunningStepViewModel(RunSession session, IRunExecutionService execution, IEnvironmentControlService environment)
        : base(session, "15", "Run.Step.Running")
    {
        _execution = execution;
        _environment = environment;
        _execution.ProgressChanged += OnProgressChanged;
        _environment.StateChanged += OnEnvironmentChanged;
        DismissPauseNoticeCommand = new RelayCommand(_ =>
        {
            _pauseNoticeDismissed = true;
            OnPropertyChanged(nameof(ShowPauseNotice));
        });
        DoneCommand = new RelayCommand(_ => RequestNext());
    }

    // ═══════ 進度 ═══════

    public ObservableCollection<RunStageRowViewModel> Stages { get; } = new();

    public RunExecutionState State => _progress.State;

    public string TotalRemainingText => FormatTime(_progress.TotalRemaining);

    /// <summary>總進度 0～1（剩餘時間進度條）</summary>
    public double ProgressValue => _progress.TotalEstimated > TimeSpan.Zero
        ? 1 - _progress.TotalRemaining.TotalSeconds / _progress.TotalEstimated.TotalSeconds
        : 0;

    public bool IsPaused => State == RunExecutionState.Paused;

    /// <summary>15.1：等待儀器完全暫停（可按 X 先關閉提示）</summary>
    public bool ShowPauseNotice => State == RunExecutionState.Pausing && !_pauseNoticeDismissed;

    public bool IsStopping => State == RunExecutionState.Stopping;

    /// <summary>15.2：結束（完成或停止）</summary>
    public bool IsFinished => _progress.IsFinished;

    public string FinishedText => State == RunExecutionState.Completed
        ? _loc["Run.Running.Completed"]
        : _loc["Run.Running.Stopped"];

    public string StatusText => State switch
    {
        RunExecutionState.Pausing => _loc["Run.Running.Pausing"],
        RunExecutionState.Paused => _loc["Run.Running.Paused"],
        RunExecutionState.Stopping => _loc["Run.Running.Stopping"],
        _ => string.Empty,
    };

    public bool IsCoolingOn => _environment.IsCoolingOn;
    public bool IsHepaOn => _environment.IsHepaOn;

    public RelayCommand DismissPauseNoticeCommand { get; }
    public RelayCommand DoneCommand { get; }

    // ═══════ 導覽 ═══════

    public override bool CanGoBack => false;
    public override bool CanGoHome => false;
    public override bool CanToggleEnvironment => false;

    public override string NextTextKey => IsFinished ? "Run.Done" : "Run.Stop";

    public override bool CanGoNext => State is RunExecutionState.Running or RunExecutionState.Paused
        || IsFinished;

    public override string? MiddleActionTextKey => State switch
    {
        RunExecutionState.Paused => "Run.Resume",
        RunExecutionState.Running or RunExecutionState.Pausing => "Run.Pause",
        _ => null,
    };

    public override bool CanMiddleAction => State is RunExecutionState.Running or RunExecutionState.Paused;

    public override void OnEntered()
    {
        // 進入 15 即開始執行（14 按 Start）
        if (_progress.State == RunExecutionState.Idle || _progress.IsFinished)
            _ = _execution.StartAsync(Session);
    }

    public override async Task<bool> OnMiddleActionAsync()
    {
        if (State == RunExecutionState.Paused)
        {
            await _execution.ResumeAsync();
        }
        else if (State == RunExecutionState.Running)
        {
            _pauseNoticeDismissed = false;
            await _execution.PauseAsync();
        }
        return false;
    }

    public override async Task<bool> OnNextAsync()
    {
        if (IsFinished) return true;

        if (Dialogs is not null && !await Dialogs.ConfirmAsync(
                _loc["Run.Running.StopTitle"], _loc["Run.Running.StopMessage"],
                _loc["Run.Stop"], _loc["Common.Cancel"]))
            return false;

        await _execution.StopAsync();
        return false;
    }

    public override void Cleanup()
    {
        _execution.ProgressChanged -= OnProgressChanged;
        _environment.StateChanged -= OnEnvironmentChanged;
    }

    // ═══════ 更新 ═══════

    private void OnProgressChanged(object? sender, RunProgress p)
        => Application.Current?.Dispatcher.BeginInvoke(() => Apply(p));

    private void Apply(RunProgress p)
    {
        var stateChanged = p.State != _progress.State;
        _progress = p;

        if (Stages.Count != p.Stages.Count)
        {
            Stages.Clear();
            foreach (var s in p.Stages) Stages.Add(new RunStageRowViewModel(s.Stage));
        }
        for (var i = 0; i < p.Stages.Count; i++) Stages[i].Apply(p.Stages[i]);

        OnPropertyChanged(nameof(TotalRemainingText));
        OnPropertyChanged(nameof(ProgressValue));

        if (!stateChanged) return;
        OnPropertyChanged(nameof(State));
        OnPropertyChanged(nameof(IsPaused));
        OnPropertyChanged(nameof(ShowPauseNotice));
        OnPropertyChanged(nameof(IsStopping));
        OnPropertyChanged(nameof(IsFinished));
        OnPropertyChanged(nameof(FinishedText));
        OnPropertyChanged(nameof(StatusText));
        RaiseNavigationStateChanged();
    }

    private void OnEnvironmentChanged(object? sender, EventArgs e)
        => Application.Current?.Dispatcher.BeginInvoke(() =>
        {
            OnPropertyChanged(nameof(IsCoolingOn));
            OnPropertyChanged(nameof(IsHepaOn));
        });

    internal static string FormatTime(TimeSpan t)
        => t.TotalHours >= 1 ? $"{(int)t.TotalHours}:{t.Minutes:00}:{t.Seconds:00}" : $"{t.Minutes:00}:{t.Seconds:00}";
}

/// <summary>15 的一個執行階段</summary>
public sealed class RunStageRowViewModel : ViewModelBase
{
    private RunStageState _state;
    private string _timeText = string.Empty;

    public RunStageRowViewModel(RunStage stage)
    {
        Stage = stage;
        Title = LocalizationService.Instance[$"Run.Running.Stage.{stage}"];
    }

    public RunStage Stage { get; }
    public string Title { get; }

    public RunStageState State
    {
        get => _state;
        private set => SetProperty(ref _state, value);
    }

    /// <summary>剩餘時間（mm:ss）；完成顯示「完成」</summary>
    public string TimeText
    {
        get => _timeText;
        private set => SetProperty(ref _timeText, value);
    }

    internal void Apply(RunStageProgress p)
    {
        State = p.State;
        TimeText = p.State switch
        {
            RunStageState.Done => LocalizationService.Instance["Run.Running.StageDone"],
            RunStageState.Stopped => LocalizationService.Instance["Run.Running.StageStopped"],
            _ => RunningStepViewModel.FormatTime(p.Remaining),
        };
    }
}
