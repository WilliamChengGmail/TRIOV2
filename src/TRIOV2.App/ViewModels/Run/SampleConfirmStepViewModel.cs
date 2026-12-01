using System.Collections.ObjectModel;
using System.Windows.Input;
using TRIO2026.App.Helpers;
using TRIO2026.App.Services;
using TRIO2026.Core.Models;

namespace TRIO2026.App.ViewModels.Run;

/// <summary>
/// 07.2 樣本 ID 確認（含 07.3 單一樣本詳細視窗）。
///
/// 線框圖 07.2：列出 PCR plate ID 與已選樣本的 Sample ID／Elution tube ID，按 Confirm 繼續。
/// 線框圖 07 便利貼：若要完整顯示 Sample ID 與 Elution ID，點該列進入 07.3。
/// 之後的分支（IntelliPlex → 08、Custom Auto-fill → 21、Custom Manual → 23）由 RunStepCatalog 決定。
/// </summary>
public sealed class SampleConfirmStepViewModel : RunStepViewModel
{
    private readonly LocalizationService _loc = LocalizationService.Instance;
    private SampleConfirmRowViewModel? _detailRow;

    public SampleConfirmStepViewModel(RunSession session)
        : base(session, "07.2", "Run.Step.SampleConfirm")
    {
        CloseDetailCommand = new RelayCommand(_ => DetailRow = null);
    }

    /// <summary>已選樣本（依位置排序）</summary>
    public ObservableCollection<SampleConfirmRowViewModel> Rows { get; } = new();

    public string PcrPlateIdText => string.IsNullOrEmpty(Session.PcrPlateId) ? "N/A" : Session.PcrPlateId;

    public string SampleCountText =>
        string.Format(_loc["Run.Confirm.SampleCount"], Rows.Count);

    /// <summary>07.3 目前顯示的樣本；null 表示視窗關閉</summary>
    public SampleConfirmRowViewModel? DetailRow
    {
        get => _detailRow;
        private set
        {
            if (SetProperty(ref _detailRow, value))
            {
                OnPropertyChanged(nameof(IsDetailOpen));
                RaiseNavigationStateChanged();
            }
        }
    }

    public bool IsDetailOpen => _detailRow != null;

    public ICommand CloseDetailCommand { get; }

    public override string NextTextKey => "Common.Confirm";

    public override bool CanGoNext => Rows.Count > 0 && !IsDetailOpen;

    public override void OnEntered()
    {
        // 每次進入都依 06 的最新內容重建
        Rows.Clear();
        foreach (var sample in Session.Samples.Where(s => s.IsSelected).OrderBy(s => s.Position))
            Rows.Add(new SampleConfirmRowViewModel(sample, row => DetailRow = row));

        DetailRow = null;
        OnPropertyChanged(nameof(PcrPlateIdText));
        OnPropertyChanged(nameof(SampleCountText));
        RaiseNavigationStateChanged();
    }
}

/// <summary>07.2 表格中的一列</summary>
public sealed class SampleConfirmRowViewModel
{
    public SampleConfirmRowViewModel(RunSample sample, Action<SampleConfirmRowViewModel> onTap)
    {
        Position = sample.Position;
        SampleId = string.IsNullOrEmpty(sample.SampleId) ? "N/A" : sample.SampleId;
        ElutionTubeId = string.IsNullOrEmpty(sample.ElutionTubeId) ? "N/A" : sample.ElutionTubeId;
        HasSampleId = !string.IsNullOrEmpty(sample.SampleId);
        HasElutionId = !string.IsNullOrEmpty(sample.ElutionTubeId);
        TapCommand = new RelayCommand(_ => onTap(this));
    }

    public int Position { get; }
    public string SampleId { get; }
    public string ElutionTubeId { get; }
    public bool HasSampleId { get; }
    public bool HasElutionId { get; }
    public ICommand TapCommand { get; }

    public string DetailTitle => string.Format(LocalizationService.Instance["Run.Sample.EditorTitle"], Position);
}
