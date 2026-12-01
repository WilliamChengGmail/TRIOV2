using System.Collections.ObjectModel;
using TRIO2026.App.Helpers;
using TRIO2026.App.Services;
using TRIO2026.Core.Enums;
using TRIO2026.Core.Interfaces;
using TRIO2026.Core.Models;

namespace TRIO2026.App.ViewModels.Run;

/// <summary>
/// 13 各站自動檢查（Auto-Check for Each Station，IntelliPlex／Custom 共用）。
///
/// 線框圖 13：檢查耗材有無放置（之後 14 再顯示液位檢查結果）。
/// 進入本步驟即自動依序檢查各站；有站未放置時 Next 停用，
/// 使用者放好後按底部列中間的 Rescan 重新檢查全部站。
/// 從 14 返回時也會重新檢查（14 便利貼：補 tip 後必須再執行一次 auto-check）。
/// </summary>
public sealed class AutoCheckStepViewModel : RunStepViewModel
{
    private static readonly DeckStation[] StationOrder =
    {
        DeckStation.ExtractionStrip, DeckStation.ExtractionReagent, DeckStation.Quantitation,
        DeckStation.Tips, DeckStation.PcrReagents, DeckStation.PcrPlate,
    };

    private readonly IDeckInspectionService _inspection;
    private readonly LocalizationService _loc = LocalizationService.Instance;
    private CancellationTokenSource? _cts;
    private bool _isChecking;

    public AutoCheckStepViewModel(RunSession session, IDeckInspectionService inspection)
        : base(session, "13", "Run.Step.AutoCheck")
    {
        _inspection = inspection;
    }

    /// <summary>各站檢查狀態（3 × 2 顯示）</summary>
    public ObservableCollection<StationStatusViewModel> Stations { get; } = new();

    public bool IsChecking
    {
        get => _isChecking;
        private set
        {
            if (SetProperty(ref _isChecking, value)) RaiseNavigationStateChanged();
        }
    }

    public bool AllPlaced => Stations.Count > 0 && Stations.All(s => s.State == StationCheckState.Placed);

    public bool HasMissing => Stations.Any(s => s.State == StationCheckState.Missing);

    /// <summary>上方狀態列文字：檢查中進度／全部已放置／未放置站數</summary>
    public string SummaryText
    {
        get
        {
            if (IsChecking)
            {
                var done = Stations.Count(s => s.State is StationCheckState.Placed or StationCheckState.Missing);
                return string.Format(_loc["Run.AutoCheck.Checking"], done, Stations.Count);
            }
            if (HasMissing)
                return string.Format(_loc["Run.AutoCheck.Missing"], Stations.Count(s => s.State == StationCheckState.Missing));
            return AllPlaced ? _loc["Run.AutoCheck.AllPlaced"] : string.Empty;
        }
    }

    // ═══════ 導覽 ═══════

    public override bool CanGoNext => !IsChecking && AllPlaced;

    public override string? MiddleActionTextKey => "Run.Rescan";

    public override bool CanMiddleAction => !IsChecking;

    public override void OnEntered()
    {
        BuildStations();
        _ = RunCheckAsync();
    }

    public override Task<bool> OnMiddleActionAsync()
    {
        _ = RunCheckAsync();
        return Task.FromResult(false);
    }

    public override Task<bool> OnBackAsync()
    {
        Cancel();
        return Task.FromResult(true);
    }

    public override void Cleanup() => Cancel();

    // ═══════ 檢查 ═══════

    private void BuildStations()
    {
        Stations.Clear();
        foreach (var st in StationOrder)
            Stations.Add(new StationStatusViewModel(st, TitleOf(st)));
    }

    private string TitleOf(DeckStation station) => station switch
    {
        DeckStation.ExtractionStrip => _loc["Run.Hint.Zone.ExtractionStrip"],
        DeckStation.ExtractionReagent => Session.ExtractionKit?.Kit.DisplayName ?? _loc["Run.Hint.Zone.ExtractionReagent"],
        DeckStation.Quantitation => _loc["Run.Hint.Zone.Quantitation"],
        DeckStation.Tips => _loc["Run.Hint.Zone.Tips"],
        DeckStation.PcrReagents => _loc["Run.Hint.Zone.PcrReagents"],
        _ => _loc["Run.Hint.Zone.PcrPlate"],
    };

    private async Task RunCheckAsync()
    {
        Cancel();
        var cts = new CancellationTokenSource();
        _cts = cts;

        foreach (var s in Stations) s.State = StationCheckState.Pending;
        IsChecking = true;
        RaiseSummary();

        try
        {
            foreach (var s in Stations)
            {
                s.State = StationCheckState.Checking;
                var result = await _inspection.CheckPlacementAsync(s.Station, cts.Token);
                s.State = result.IsPlaced ? StationCheckState.Placed : StationCheckState.Missing;
                RaiseSummary();
            }
        }
        catch (OperationCanceledException)
        {
            // 離開步驟或重新檢查：結果作廢
            return;
        }
        catch (Exception ex)
        {
            // 硬體錯誤：未完成的站標為未放置，讓使用者可重新檢查
            EventLogService.Instance?.LogWarning("Run", "AutoCheck", TRIO2026.Core.ErrorCodes.GeneralInfo,
                "Placement Check Failed", ex.Message);
            foreach (var s in Stations.Where(x => x.State is StationCheckState.Pending or StationCheckState.Checking))
                s.State = StationCheckState.Missing;
        }
        finally
        {
            if (_cts == cts)
            {
                IsChecking = false;
                RaiseSummary();
            }
        }
    }

    private void Cancel()
    {
        _cts?.Cancel();
        _cts = null;
        IsChecking = false;
    }

    private void RaiseSummary()
    {
        OnPropertyChanged(nameof(SummaryText));
        OnPropertyChanged(nameof(AllPlaced));
        OnPropertyChanged(nameof(HasMissing));
        RaiseNavigationStateChanged();
    }
}

/// <summary>單站檢查狀態</summary>
public enum StationCheckState { Pending, Checking, Placed, Missing }

/// <summary>13 的一個站</summary>
public sealed class StationStatusViewModel : ViewModelBase
{
    private StationCheckState _state;

    public StationStatusViewModel(DeckStation station, string title)
    {
        Station = station;
        Title = title;
    }

    public DeckStation Station { get; }
    public string Title { get; }

    public StationCheckState State
    {
        get => _state;
        set
        {
            if (SetProperty(ref _state, value)) OnPropertyChanged(nameof(StateText));
        }
    }

    public string StateText => State switch
    {
        StationCheckState.Checking => LocalizationService.Instance["Run.AutoCheck.State.Checking"],
        StationCheckState.Placed => LocalizationService.Instance["Run.AutoCheck.State.Placed"],
        StationCheckState.Missing => LocalizationService.Instance["Run.AutoCheck.State.Missing"],
        _ => LocalizationService.Instance["Run.AutoCheck.State.Pending"],
    };
}
