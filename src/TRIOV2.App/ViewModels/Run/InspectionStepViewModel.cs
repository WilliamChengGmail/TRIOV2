using System.Collections.ObjectModel;
using TRIO2026.App.Helpers;
using TRIO2026.App.Services;
using TRIO2026.Core.Enums;
using TRIO2026.Core.Interfaces;
using TRIO2026.Core.Models;

namespace TRIO2026.App.ViewModels.Run;

/// <summary>
/// 14 檢查結果（Inspection result，IntelliPlex／Custom 共用），含 14.1 補 tip。
///
/// 線框圖 14：
///   1. 顯示 12 勾選區域的液位檢查結果（PCR 試劑區另顯示剩餘反應數）
///   2. 顯示結果後，系統自行計算 tip 是否足夠
///   3. tip 足夠：按 Start 進入下一步
///   4. tip 不足：按 Start 出現 14.1「請補滿濾芯吸頭」，補完按 Check
///      必須再執行一次 auto-check（各站放置）並重新計算 tip，通過後才進入下一步
/// 液位有不正確的位置時，按 Start 先警告確認（線框圖未定義，暫定可繼續）。
///
/// 14.2～14.4 儲存流程（Save this Program?／選擇程式槽／覆蓋確認）屬 Custom，
/// 待 18 Saved Programs 完成後再接上。
/// </summary>
public sealed class InspectionStepViewModel : RunStepViewModel
{
    private static readonly (InspectionArea Area, string TitleKey)[] AreaOrder =
    {
        (InspectionArea.Quantification, "Run.DeepTube.Quantification"),
        (InspectionArea.SampleRack, "Run.DeepTube.SampleRack"),
        (InspectionArea.PcrReagent, "Run.DeepTube.PcrReagent"),
    };

    private readonly IDeckInspectionService _inspection;
    private readonly LocalizationService _loc = LocalizationService.Instance;
    private CancellationTokenSource? _cts;
    private bool _isChecking;
    private bool _isRefillOpen;
    private bool _isRechecking;
    private bool _failureAcknowledged;
    private int? _tipsAvailable;
    private string _refillStatusText = string.Empty;

    public InspectionStepViewModel(RunSession session, IDeckInspectionService inspection)
        : base(session, "14", "Run.Step.Inspection")
    {
        _inspection = inspection;
        RecheckCommand = new AsyncRelayCommand(_ => RecheckAsync(), _ => !_isRechecking);
    }

    // ═══════ 液位結果 ═══════

    public ObservableCollection<InspectionAreaRowViewModel> Areas { get; } = new();

    /// <summary>12 未勾選任何區域：略過液位檢查</summary>
    public bool IsLiquidCheckSkipped => Session.InspectionAreas == InspectionArea.None;

    public bool HasLiquidFailure => Areas.Any(a => a.State == InspectionRowState.Fail);

    public bool IsChecking
    {
        get => _isChecking;
        private set
        {
            if (SetProperty(ref _isChecking, value)) RaiseNavigationStateChanged();
        }
    }

    // ═══════ 吸頭 ═══════

    public int TipsRequired => TipCalculator.RequiredTips(Session);

    public bool HasTipCount => _tipsAvailable.HasValue;

    public bool TipsSufficient => _tipsAvailable >= TipsRequired;

    public string TipText => _tipsAvailable is int n
        ? string.Format(_loc["Run.Inspection.Tips"], n, TipsRequired)
        : _loc["Run.Inspection.TipsCounting"];

    // ═══════ 14.1 補 tip ═══════

    public bool IsRefillOpen
    {
        get => _isRefillOpen;
        private set
        {
            if (SetProperty(ref _isRefillOpen, value)) RaiseNavigationStateChanged();
        }
    }

    public bool IsRechecking
    {
        get => _isRechecking;
        private set
        {
            if (SetProperty(ref _isRechecking, value)) RaiseNavigationStateChanged();
        }
    }

    /// <summary>14.1 重新檢查的進度或失敗原因</summary>
    public string RefillStatusText
    {
        get => _refillStatusText;
        private set => SetProperty(ref _refillStatusText, value);
    }

    public AsyncRelayCommand RecheckCommand { get; }

    // ═══════ 導覽 ═══════

    public override string NextTextKey => "Run.Start";

    public override bool CanGoNext => !IsChecking && !IsRefillOpen && HasTipCount;

    public override void OnEntered()
    {
        IsRefillOpen = false;
        _failureAcknowledged = false;
        _ = RunCheckAsync();
    }

    public override async Task<bool> OnNextAsync()
    {
        if (!CanGoNext) return false;

        if (HasLiquidFailure && !_failureAcknowledged && Dialogs is not null)
        {
            if (!await Dialogs.ConfirmAsync(
                    _loc["Run.Inspection.FailTitle"], _loc["Run.Inspection.FailMessage"],
                    _loc["Run.Start"], _loc["Common.Cancel"]))
                return false;
            _failureAcknowledged = true;
        }

        if (!TipsSufficient)
        {
            RefillStatusText = string.Empty;
            IsRefillOpen = true;
            return false;
        }

        return true;
    }

    public override Task<bool> OnBackAsync()
    {
        Cancel();
        IsRefillOpen = false;
        return Task.FromResult(true);
    }

    public override void Cleanup() => Cancel();

    // ═══════ 檢查 ═══════

    private async Task RunCheckAsync()
    {
        Cancel();
        var cts = new CancellationTokenSource();
        _cts = cts;

        Areas.Clear();
        foreach (var (area, key) in AreaOrder)
            if (Session.InspectionAreas.HasFlag(area))
                Areas.Add(new InspectionAreaRowViewModel(area, _loc[key]));

        _tipsAvailable = null;
        IsChecking = true;
        RaiseResults();

        try
        {
            foreach (var row in Areas)
            {
                row.State = InspectionRowState.Checking;
                row.Apply(await _inspection.CheckLiquidLevelAsync(row.Area, cts.Token));
                RaiseResults();
            }
            _tipsAvailable = await _inspection.CountTipsAsync(cts.Token);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception ex)
        {
            EventLogService.Instance?.LogException("Run", "Inspection", ex);
            foreach (var row in Areas.Where(r => r.State == InspectionRowState.Checking))
                row.MarkError();
        }
        finally
        {
            if (_cts == cts)
            {
                IsChecking = false;
                RaiseResults();
            }
        }
    }

    /// <summary>
    /// 14.1 Check：重新執行 auto-check（各站放置）並重新計算 tip；
    /// 全部通過即關閉提示並前往下一步。
    /// </summary>
    private async Task RecheckAsync()
    {
        Cancel();
        var cts = new CancellationTokenSource();
        _cts = cts;
        IsRechecking = true;

        try
        {
            var stations = Enum.GetValues<DeckStation>();
            var missing = new List<DeckStation>();
            for (var i = 0; i < stations.Length; i++)
            {
                RefillStatusText = string.Format(_loc["Run.AutoCheck.Checking"], i, stations.Length);
                var r = await _inspection.CheckPlacementAsync(stations[i], cts.Token);
                if (!r.IsPlaced) missing.Add(stations[i]);
            }

            RefillStatusText = _loc["Run.Inspection.TipsCounting"];
            _tipsAvailable = await _inspection.CountTipsAsync(cts.Token);
            RaiseResults();

            if (missing.Count > 0)
            {
                RefillStatusText = string.Format(_loc["Run.AutoCheck.Missing"], missing.Count);
                return;
            }
            if (!TipsSufficient)
            {
                RefillStatusText = _loc["Run.Inspection.StillShort"];
                return;
            }

            RefillStatusText = string.Empty;
            IsRefillOpen = false;
            IsRechecking = false;
            RequestNext();
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            EventLogService.Instance?.LogException("Run", "Inspection", ex);
            RefillStatusText = _loc["Run.Inspection.CheckError"];
        }
        finally
        {
            if (_cts == cts) IsRechecking = false;
        }
    }

    private void Cancel()
    {
        _cts?.Cancel();
        _cts = null;
        IsChecking = false;
        IsRechecking = false;
    }

    private void RaiseResults()
    {
        OnPropertyChanged(nameof(IsLiquidCheckSkipped));
        OnPropertyChanged(nameof(HasLiquidFailure));
        OnPropertyChanged(nameof(HasTipCount));
        OnPropertyChanged(nameof(TipsSufficient));
        OnPropertyChanged(nameof(TipsRequired));
        OnPropertyChanged(nameof(TipText));
        RaiseNavigationStateChanged();
    }
}

/// <summary>液位結果列狀態</summary>
public enum InspectionRowState { Pending, Checking, Pass, Fail }

/// <summary>14 的一個檢查區域結果</summary>
public sealed class InspectionAreaRowViewModel : ViewModelBase
{
    private InspectionRowState _state;
    private string _resultText;
    private string? _remainingText;

    public InspectionAreaRowViewModel(InspectionArea area, string title)
    {
        Area = area;
        Title = title;
        _resultText = LocalizationService.Instance["Run.AutoCheck.State.Pending"];
    }

    public InspectionArea Area { get; }
    public string Title { get; }

    public InspectionRowState State
    {
        get => _state;
        set
        {
            if (!SetProperty(ref _state, value)) return;
            if (value == InspectionRowState.Checking)
                ResultText = LocalizationService.Instance["Run.AutoCheck.State.Checking"];
        }
    }

    /// <summary>「全部通過」或「不正確：STD2」</summary>
    public string ResultText
    {
        get => _resultText;
        private set => SetProperty(ref _resultText, value);
    }

    /// <summary>PCR 試劑區：剩餘反應數文字；其他區域為 null</summary>
    public string? RemainingText
    {
        get => _remainingText;
        private set
        {
            if (SetProperty(ref _remainingText, value)) OnPropertyChanged(nameof(HasRemaining));
        }
    }

    public bool HasRemaining => RemainingText is not null;

    internal void Apply(LiquidLevelAreaResult result)
    {
        var loc = LocalizationService.Instance;
        ResultText = result.AllPass
            ? loc["Run.Inspection.AllPass"]
            : string.Format(loc["Run.Inspection.Incorrect"], string.Join("、", result.FailedPositions));
        RemainingText = result.RemainingPcrReactions is int n
            ? string.Format(loc["Run.Inspection.RemainingRxn"], n)
            : null;
        State = result.AllPass ? InspectionRowState.Pass : InspectionRowState.Fail;
    }

    internal void MarkError()
    {
        ResultText = LocalizationService.Instance["Run.Inspection.CheckError"];
        State = InspectionRowState.Fail;
    }
}
