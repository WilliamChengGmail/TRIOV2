using TRIO2026.App.Helpers;
using TRIO2026.App.Services;
using TRIO2026.Core.Enums;
using TRIO2026.Core.Models;

namespace TRIO2026.App.ViewModels.Run;

/// <summary>
/// 12 液位檢查設定（Deep tube setting，IntelliPlex／Custom 共用）。
///
/// 線框圖 12：選擇需要液位檢查的區域（Quantification／Sample Rack／PCR Reagent，可複選）。
/// 選擇直接寫回 RunSession.InspectionAreas；按 Check 進入 13 各站自動檢查。
/// 全部不選代表略過液位檢查（13 仍會檢查耗材有無放置）。
/// </summary>
public sealed class DeepTubeStepViewModel : RunStepViewModel
{
    public DeepTubeStepViewModel(RunSession session)
        : base(session, "12", "Run.Step.DeepTube")
    {
        Areas = new[]
        {
            new InspectionAreaOptionViewModel(this, InspectionArea.Quantification, "Run.DeepTube.Quantification"),
            new InspectionAreaOptionViewModel(this, InspectionArea.SampleRack, "Run.DeepTube.SampleRack"),
            new InspectionAreaOptionViewModel(this, InspectionArea.PcrReagent, "Run.DeepTube.PcrReagent"),
        };
        ToggleCommand = new RelayCommand(p => { if (p is InspectionAreaOptionViewModel o) Toggle(o.Area); });
    }

    public override string NextTextKey => "Run.Check";

    public IReadOnlyList<InspectionAreaOptionViewModel> Areas { get; }

    public RelayCommand ToggleCommand { get; }

    /// <summary>全部未勾選時顯示「將略過液位檢查」提示</summary>
    public bool IsNoneSelected => Session.InspectionAreas == InspectionArea.None;

    internal bool IsSelected(InspectionArea area) => Session.InspectionAreas.HasFlag(area);

    private void Toggle(InspectionArea area)
    {
        Session.InspectionAreas ^= area;
        foreach (var a in Areas) a.Refresh();
        OnPropertyChanged(nameof(IsNoneSelected));
    }

    public override void OnEntered()
    {
        foreach (var a in Areas) a.Refresh(includeTitle: true);
        OnPropertyChanged(nameof(IsNoneSelected));
    }
}

/// <summary>12 的一個檢查區域選項</summary>
public sealed class InspectionAreaOptionViewModel : ViewModelBase
{
    private readonly DeepTubeStepViewModel _owner;

    public InspectionAreaOptionViewModel(DeepTubeStepViewModel owner, InspectionArea area, string titleKey)
    {
        _owner = owner;
        Area = area;
        TitleKey = titleKey;
    }

    public InspectionArea Area { get; }

    public string TitleKey { get; }

    /// <summary>顯示名稱</summary>
    public string Title => LocalizationService.Instance[TitleKey];

    public bool IsSelected => _owner.IsSelected(Area);

    internal void Refresh(bool includeTitle = false)
    {
        OnPropertyChanged(nameof(IsSelected));
        if (includeTitle) OnPropertyChanged(nameof(Title));
    }
}
