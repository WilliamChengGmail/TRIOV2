using TRIO2026.Core.Models;

namespace TRIO2026.Core.Interfaces;

/// <summary>
/// 實驗執行（線框圖 15）：依序執行 Extraction → Quantification → PCR Setup，
/// 即時回報各階段剩餘時間與總剩餘時間，可暫停／繼續／停止。
/// 目前只有模擬實作，實際流程腳本與韌體指令待規格確認。
/// </summary>
public interface IRunExecutionService
{
    /// <summary>目前進度（尚未開始時為 Idle）</summary>
    RunProgress Current { get; }

    /// <summary>進度更新（可能來自背景執行緒）</summary>
    event EventHandler<RunProgress>? ProgressChanged;

    /// <summary>開始一次新的實驗（前一次的進度會被清除）</summary>
    Task StartAsync(RunSession session);

    /// <summary>暫停：要等儀器動作完全停住才進入 Paused（15.1）</summary>
    Task PauseAsync();

    /// <summary>從暫停繼續</summary>
    Task ResumeAsync();

    /// <summary>停止實驗（不可繼續）</summary>
    Task StopAsync();
}

/// <summary>執行階段（線框圖 15 的三個流程）</summary>
public enum RunStage { Extraction, Quantification, PcrSetup }

/// <summary>單一階段狀態</summary>
public enum RunStageState { Pending, Running, Done, Stopped }

/// <summary>整體執行狀態</summary>
public enum RunExecutionState { Idle, Running, Pausing, Paused, Stopping, Stopped, Completed }

/// <summary>單一階段進度</summary>
public sealed record RunStageProgress(RunStage Stage, RunStageState State, TimeSpan Estimated, TimeSpan Remaining);

/// <summary>整體進度快照</summary>
public sealed record RunProgress(RunExecutionState State, IReadOnlyList<RunStageProgress> Stages)
{
    public static RunProgress Idle { get; } = new(RunExecutionState.Idle, Array.Empty<RunStageProgress>());

    public TimeSpan TotalEstimated => Stages.Aggregate(TimeSpan.Zero, (t, s) => t + s.Estimated);

    /// <summary>總剩餘時間（停止後的階段不計）</summary>
    public TimeSpan TotalRemaining => Stages
        .Where(s => s.State is RunStageState.Pending or RunStageState.Running)
        .Aggregate(TimeSpan.Zero, (t, s) => t + s.Remaining);

    public bool IsFinished => State is RunExecutionState.Completed or RunExecutionState.Stopped;
}
