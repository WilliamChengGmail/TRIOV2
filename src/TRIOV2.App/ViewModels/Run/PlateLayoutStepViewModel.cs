using System.Collections.ObjectModel;
using TRIO2026.App.Helpers;
using TRIO2026.App.Services;
using TRIO2026.Core.Models;

namespace TRIO2026.App.ViewModels.Run;

/// <summary>
/// 21 PCR plate setup — Auto-fill（Custom）。
///
/// 線框圖 21：選擇 Sample Orientation（Vertical／Horizontal，預設 Vertical），
/// 依方向自動排列並顯示 96 孔盤配置與對應 Mastermix 顏色；Confirm 進入下一步。
/// 排列規則見 <see cref="PcrPlateLayout"/>（Control 與 Diluent 位置為暫定）。
///
/// 19 未做 Custom PCR 時不需排盤，只顯示 Diluent 區並可直接 Confirm；
/// 19 選 Manual Load 時應進 23／24 手動排列（尚未實作），暫以自動排列預覽並提示。
/// </summary>
public sealed class PlateLayoutStepViewModel : RunStepViewModel
{
    private readonly LocalizationService _loc = LocalizationService.Instance;

    public PlateLayoutStepViewModel(RunSession session)
        : base(session, "21", "Run.Step.PlateLayout")
    {
        SetOrientationCommand = new RelayCommand(p =>
        {
            Setup.Orientation = p as string == "Horizontal" ? PlateOrientation.Horizontal : PlateOrientation.Vertical;
            Rebuild();
        }, _ => IsCustomPcr);
    }

    private PcrPlateSetup Setup => Session.CustomSettings.PcrSetup;

    /// <summary>96 孔（A1～H12，依列排序）</summary>
    public ObservableCollection<PlateWellViewModel> Wells { get; } = new();

    /// <summary>Mastermix 顏色圖例</summary>
    public ObservableCollection<MastermixLegendViewModel> Legend { get; } = new();

    public IReadOnlyList<string> RowLabels { get; } = Enumerable.Range(0, PcrPlateLayout.Rows).Select(i => ((char)('A' + i)).ToString()).ToList();
    public IReadOnlyList<string> ColumnLabels { get; } = Enumerable.Range(1, PcrPlateLayout.Columns).Select(i => i.ToString()).ToList();

    public RelayCommand SetOrientationCommand { get; }

    public bool IsCustomPcr => Setup.CustomPcrEnabled;
    public bool IsManualLoad => Setup.LoadMode == PcrLoadMode.Manual;
    public bool IsHorizontal => Setup.Orientation == PlateOrientation.Horizontal;

    /// <summary>「Sample 18、NC 2、PC 2、Diluent 24」</summary>
    public string SummaryText { get; private set; } = string.Empty;

    public override string NextTextKey => "Common.Confirm";

    public override void OnEntered() => Rebuild();

    private void Rebuild()
    {
        var wells = PcrPlateLayout.AutoFill(Setup);

        Wells.Clear();
        foreach (var w in wells) Wells.Add(new PlateWellViewModel(w));

        Legend.Clear();
        if (IsCustomPcr)
            for (var m = 1; m <= Math.Max(1, Setup.MastermixesPerSample); m++)
                Legend.Add(new MastermixLegendViewModel(m));

        int Count(PlateWellKind k) => wells.Count(w => w.Kind == k);
        SummaryText = string.Format(_loc["Run.Layout.Summary"],
            Count(PlateWellKind.Sample), Count(PlateWellKind.NegativeControl),
            Count(PlateWellKind.PositiveControl), Count(PlateWellKind.Diluent));

        OnPropertyChanged(nameof(IsCustomPcr));
        OnPropertyChanged(nameof(IsManualLoad));
        OnPropertyChanged(nameof(IsHorizontal));
        OnPropertyChanged(nameof(SummaryText));
        System.Windows.Input.CommandManager.InvalidateRequerySuggested();
    }
}

/// <summary>21 的一孔</summary>
public sealed class PlateWellViewModel
{
    public PlateWellViewModel(PlateWell well) => Well = well;

    public PlateWell Well { get; }
    public PlateWellKind Kind => Well.Kind;
    public string Label => Well.Label;
    public int Mastermix => Well.Mastermix;

    /// <summary>無障礙名稱，例如「A1 S1 Mastermix 1」</summary>
    public string AccessibleName => Well.Mastermix > 0
        ? $"{Well.Name} {Well.Label} Mastermix {Well.Mastermix}"
        : $"{Well.Name} {Well.Label}".Trim();

    public bool IsControl => Kind is PlateWellKind.NegativeControl or PlateWellKind.PositiveControl;
}

/// <summary>21 的 Mastermix 圖例</summary>
/// <param name="Mastermix">Mastermix 編號（與孔的 Mastermix 同名，色塊樣式共用）</param>
public sealed record MastermixLegendViewModel(int Mastermix)
{
    public string Title => $"Mastermix {Mastermix}";
}
