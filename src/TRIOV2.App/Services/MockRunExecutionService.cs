using System.Diagnostics;
using TRIO2026.Core.Interfaces;
using TRIO2026.Core.Models;

namespace TRIO2026.App.Services;

/// <summary>
/// 實驗執行的模擬實作（開發/測試用）。
/// 各階段預估 30:23（線框圖 15 範例），以 <see cref="SpeedFactor"/> 倍速推進，
/// 每 250 ms 回報一次進度；暫停需 2 秒才完全停住、停止需 1.5 秒（模擬儀器動作收尾）。
/// </summary>
public class MockRunExecutionService : IRunExecutionService
{
    /// <summary>模擬倍速：60 倍約 1.5 分鐘跑完 1.5 小時的流程</summary>
    public const int SpeedFactor = 60;

    private static readonly TimeSpan StageDuration = new(0, 30, 23);
    private static readonly TimeSpan Tick = TimeSpan.FromMilliseconds(250);

    private readonly object _gate = new();
    private RunStageProgress[] _stages = Array.Empty<RunStageProgress>();
    private RunExecutionState _state = RunExecutionState.Idle;
    private CancellationTokenSource? _loopCts;

    public RunProgress Current
    {
        get { lock (_gate) return Snapshot(); }
    }

    public event EventHandler<RunProgress>? ProgressChanged;

    public Task StartAsync(RunSession session)
    {
        _loopCts?.Cancel();
        lock (_gate)
        {
            _stages = Enum.GetValues<RunStage>()
                .Select((s, i) => new RunStageProgress(s, i == 0 ? RunStageState.Running : RunStageState.Pending,
                    StageDuration, StageDuration))
                .ToArray();
            _state = RunExecutionState.Running;
        }
        Log("Run Started", $"Program={session.ProgramType}, Samples={session.SelectedSampleCount}");
        Raise();

        var cts = new CancellationTokenSource();
        _loopCts = cts;
        _ = Task.Run(() => LoopAsync(cts.Token));
        return Task.CompletedTask;
    }

    public async Task PauseAsync()
    {
        lock (_gate)
        {
            if (_state != RunExecutionState.Running) return;
            _state = RunExecutionState.Pausing;
        }
        Raise();
        await Task.Delay(2000);
        lock (_gate)
        {
            if (_state != RunExecutionState.Pausing) return;
            _state = RunExecutionState.Paused;
        }
        Log("Run Paused", string.Empty);
        Raise();
    }

    public Task ResumeAsync()
    {
        lock (_gate)
        {
            if (_state != RunExecutionState.Paused) return Task.CompletedTask;
            _state = RunExecutionState.Running;
        }
        Log("Run Resumed", string.Empty);
        Raise();
        return Task.CompletedTask;
    }

    public async Task StopAsync()
    {
        lock (_gate)
        {
            if (_state is RunExecutionState.Idle or RunExecutionState.Stopped or RunExecutionState.Completed) return;
            _state = RunExecutionState.Stopping;
        }
        Raise();
        await Task.Delay(1500);
        lock (_gate)
        {
            _state = RunExecutionState.Stopped;
            for (var i = 0; i < _stages.Length; i++)
                if (_stages[i].State == RunStageState.Running)
                    _stages[i] = _stages[i] with { State = RunStageState.Stopped };
        }
        _loopCts?.Cancel();
        Log("Run Stopped", string.Empty);
        Raise();
    }

    private async Task LoopAsync(CancellationToken ct)
    {
        var step = TimeSpan.FromTicks(Tick.Ticks * SpeedFactor);
        try
        {
            while (!ct.IsCancellationRequested)
            {
                await Task.Delay(Tick, ct);
                bool completed;
                lock (_gate)
                {
                    // 暫停中、停止中仍讓目前動作收尾，但不再推進時間
                    if (_state != RunExecutionState.Running) continue;

                    var i = Array.FindIndex(_stages, s => s.State == RunStageState.Running);
                    if (i < 0) break;
                    var remaining = _stages[i].Remaining - step;
                    if (remaining <= TimeSpan.Zero)
                    {
                        _stages[i] = _stages[i] with { State = RunStageState.Done, Remaining = TimeSpan.Zero };
                        if (i + 1 < _stages.Length)
                            _stages[i + 1] = _stages[i + 1] with { State = RunStageState.Running };
                    }
                    else
                    {
                        _stages[i] = _stages[i] with { Remaining = remaining };
                    }

                    completed = _stages.All(s => s.State == RunStageState.Done);
                    if (completed) _state = RunExecutionState.Completed;
                }
                Raise();
                if (completed)
                {
                    Log("Run Completed", string.Empty);
                    break;
                }
            }
        }
        catch (OperationCanceledException)
        {
        }
    }

    private RunProgress Snapshot() => new(_state, _stages.ToArray());

    private void Raise()
    {
        RunProgress p;
        lock (_gate) p = Snapshot();
        ProgressChanged?.Invoke(this, p);
    }

    private static void Log(string title, string detail)
    {
        Debug.WriteLine($"[MockRun] {title} {detail}");
        EventLogService.Instance?.LogInfo("Run", "MockRunExecution",
            TRIO2026.Core.ErrorCodes.GeneralInfo, title, detail);
    }
}
