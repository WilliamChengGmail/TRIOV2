using System.Collections.ObjectModel;
using TRIO2026.App.Helpers;
using TRIO2026.App.Services;
using TRIO2026.Core.Models;

namespace TRIO2026.App.ViewModels.Run;

/// <summary>
/// 09 擺放提示（IntelliPlex／Custom 共用），含 10～10.5 逐項提示。
///
/// 線框圖 09：顯示所有區塊；按 Next 一步接著一步跳出放置提示（10、10.1…10.5）；
/// 直接按 Skip 進入 11 程式資訊。
/// 逐項提示期間由底部列的 Back／Next 切換上一項／下一項，X 回到總覽；
/// 最後一項（10.5 PCR Plate）按 Next 才離開本步驟。
///
/// 平台區塊位置與 10.4 試劑排列規則為暫定，待正式機構圖與規則確認後替換。
/// </summary>
public sealed class PlacementHintStepViewModel : RunStepViewModel
{
    /// <summary>10.4 試劑架：3 行（直）× 6 孔</summary>
    public const int RackColumns = 3;
    public const int RackRows = 6;

    private readonly LocalizationService _loc = LocalizationService.Instance;
    private readonly List<PlacementHint> _hints = new();
    private int _hintIndex = -1;

    public PlacementHintStepViewModel(RunSession session)
        : base(session, "09", "Run.Step.PlacementHint")
    {
        CloseHintCommand = new RelayCommand(_ => ShowHint(-1));
        SelectZoneCommand = new RelayCommand(p =>
        {
            if (p is DeckZoneViewModel z) ShowHint(_hints.FindIndex(h => h.Zone == z.Zone));
        });
    }

    // ═══════ 平台區塊 ═══════

    /// <summary>平台總覽的區塊（上排 4 格、下排 2 格）</summary>
    public ObservableCollection<DeckZoneViewModel> TopZones { get; } = new();
    public ObservableCollection<DeckZoneViewModel> BottomZones { get; } = new();

    // ═══════ 逐項提示 ═══════

    /// <summary>是否正在顯示 10.x 逐項提示（false 為 09 總覽）</summary>
    public bool IsHintOpen => _hintIndex >= 0;

    public PlacementHint? CurrentHint => IsHintOpen ? _hints[_hintIndex] : null;

    /// <summary>提示編號與進度，例如「10.2　3 / 6」</summary>
    public string HintProgressText => CurrentHint is { } h
        ? $"{h.Code}   {_hintIndex + 1} / {_hints.Count}"
        : string.Empty;

    /// <summary>10.4 PCR 試劑架（依行排列，每行 6 孔）</summary>
    public ObservableCollection<RackColumnViewModel> RackColumnsList { get; } = new();

    public RelayCommand CloseHintCommand { get; }
    public RelayCommand SelectZoneCommand { get; }

    // ═══════ 導覽 ═══════

    public override string? SkipTextKey => IsHintOpen ? null : "Run.Skip";

    public override void OnEntered()
    {
        // 套組、樣本數與 PCR plate 可能在前面步驟改過，每次進入重建
        BuildHints();
        BuildRack();
        // 從 11 返回時停在最後一項，方便確認；從 08 進入則顯示總覽
        ShowHint(_hintIndex >= 0 ? _hints.Count - 1 : -1);
    }

    public override Task<bool> OnNextAsync()
    {
        if (_hintIndex < _hints.Count - 1)
        {
            ShowHint(_hintIndex + 1);
            return Task.FromResult(false);
        }
        return Task.FromResult(true);
    }

    public override Task<bool> OnBackAsync()
    {
        if (IsHintOpen)
        {
            ShowHint(_hintIndex - 1);
            return Task.FromResult(false);
        }
        return Task.FromResult(true);
    }

    public override Task<bool> OnSkipAsync()
    {
        _hintIndex = -1;
        return Task.FromResult(true);
    }

    private void ShowHint(int index)
    {
        _hintIndex = Math.Clamp(index, -1, _hints.Count - 1);
        var zone = CurrentHint?.Zone;
        foreach (var z in TopZones.Concat(BottomZones))
            z.IsActive = zone is null || z.Zone == zone;

        OnPropertyChanged(nameof(IsHintOpen));
        OnPropertyChanged(nameof(CurrentHint));
        OnPropertyChanged(nameof(HintProgressText));
        OnPropertyChanged(nameof(SkipTextKey));
        RaiseNavigationStateChanged();
    }

    // ═══════ 建立提示內容 ═══════

    private void BuildHints()
    {
        _hints.Clear();
        var count = Session.SelectedSampleCount;
        var extraction = Session.ExtractionKit?.Kit;

        _hints.Add(new PlacementHint("10", DeckZone.ExtractionStrip,
            _loc["Run.Hint.Zone.ExtractionStrip"],
            string.Format(_loc["Run.Hint.ExtractionStrip"], count)));

        _hints.Add(new PlacementHint("10.1", DeckZone.ExtractionReagent,
            extraction?.DisplayName ?? _loc["Run.Hint.Zone.ExtractionReagent"],
            _loc["Run.Hint.OddOrder"]));

        _hints.Add(new PlacementHint("10.2", DeckZone.Quantitation,
            _loc["Run.Hint.Zone.Quantitation"],
            _loc["Run.Hint.Quantitation"]));

        _hints.Add(new PlacementHint("10.3", DeckZone.Tips,
            _loc["Run.Hint.Zone.Tips"],
            _loc["Run.Hint.Tips"]));

        _hints.Add(new PlacementHint("10.4", DeckZone.PcrReagents,
            _loc["Run.Hint.Zone.PcrReagents"],
            _loc["Run.Hint.PcrReagents"], ShowRack: true));

        _hints.Add(new PlacementHint("10.5", DeckZone.PcrPlate,
            _loc["Run.Hint.Zone.PcrPlate"],
            string.IsNullOrEmpty(Session.PcrPlateId)
                ? _loc["Run.Hint.PcrPlate"]
                : string.Format(_loc["Run.Hint.PcrPlateId"], Session.PcrPlateId)));

        TopZones.Clear();
        BottomZones.Clear();
        foreach (var h in _hints)
        {
            var z = new DeckZoneViewModel(h.Zone, h.Title, h.Code);
            if (h.Zone is DeckZone.PcrReagents or DeckZone.PcrPlate) BottomZones.Add(z);
            else TopZones.Add(z);
        }
    }

    /// <summary>
    /// 10.4 試劑排列（暫定，線框圖便利貼 24）：
    /// 從第一行開始依數量排列 Mastermix、NC、PC（與加樣順序相同），
    /// 每個偵測套組一組；沒有偵測套組時（Custom）以一組顯示。
    /// </summary>
    private void BuildRack()
    {
        var kits = Math.Max(1, Session.DetectionKits.Count);
        var labels = new List<string>();
        for (var i = 1; i <= kits; i++) labels.Add(kits > 1 ? $"Mastermix {i}" : "Mastermix");
        for (var i = 1; i <= kits; i++) labels.Add(kits > 1 ? $"NC {i}" : "NC");
        for (var i = 1; i <= kits; i++) labels.Add(kits > 1 ? $"PC {i}" : "PC");

        RackColumnsList.Clear();
        for (var c = 0; c < RackColumns; c++)
        {
            var col = new RackColumnViewModel(string.Format(_loc["Run.Hint.Column"], c + 1));
            for (var r = 0; r < RackRows; r++)
            {
                var idx = c * RackRows + r;
                col.Wells.Add(new RackWellViewModel(idx < labels.Count ? labels[idx] : null));
            }
            RackColumnsList.Add(col);
        }
    }
}

/// <summary>平台上的放置區塊</summary>
public enum DeckZone { ExtractionStrip, ExtractionReagent, Quantitation, Tips, PcrReagents, PcrPlate }

/// <summary>單一放置提示（10～10.5）</summary>
public sealed record PlacementHint(string Code, DeckZone Zone, string Title, string Detail, bool ShowRack = false);

/// <summary>平台總覽上的一個區塊；IsActive=false 時淡化</summary>
public sealed class DeckZoneViewModel : ViewModelBase
{
    private bool _isActive = true;

    public DeckZoneViewModel(DeckZone zone, string title, string code)
    {
        Zone = zone;
        Title = title;
        Code = code;
    }

    public DeckZone Zone { get; }
    public string Title { get; }
    public string Code { get; }

    public bool IsActive
    {
        get => _isActive;
        set => SetProperty(ref _isActive, value);
    }
}

/// <summary>10.4 試劑架的一行</summary>
public sealed class RackColumnViewModel
{
    public RackColumnViewModel(string title) => Title = title;
    public string Title { get; }
    public List<RackWellViewModel> Wells { get; } = new();
}

/// <summary>10.4 試劑架的一孔；Label 為 null 代表空孔</summary>
public sealed record RackWellViewModel(string? Label)
{
    public bool IsUsed => Label is not null;
}
