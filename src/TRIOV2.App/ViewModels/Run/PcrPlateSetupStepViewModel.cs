using TRIO2026.App.Helpers;
using TRIO2026.App.Services;
using TRIO2026.Core.Models;

namespace TRIO2026.App.ViewModels.Run;

/// <summary>
/// 19 PCR plate setup（Custom），含 19.1 Insufficient well capacity。
///
/// 線框圖 19：
///   1. 先確認要做 Custom PCR，則輸入 PC、NC、Sample、Mastermix 數量以及選擇自動排列或手動排列
///   2. 不做 Custom PCR 可直接 Next
///   邏輯：需計算 96 孔盤扣除 diluent 需要的 24 格可否排得進去，排不進去顯示 19.1
/// 設定寫入 RunSession.CustomSettings.PcrSetup（可儲存的程式內容）；
/// Sample 數同時限制 06 可選的樣本數（06 便利貼第 7 點）。
/// </summary>
public sealed class PcrPlateSetupStepViewModel : RunStepViewModel
{
    private readonly LocalizationService _loc = LocalizationService.Instance;

    public PcrPlateSetupStepViewModel(RunSession session)
        : base(session, "19", "Run.Step.PcrPlateSetup")
    {
        PositiveControls = new CounterViewModel("Run.Pcr.PositiveControl", 0, PcrPlateSetup.MaxControls, OnCountChanged);
        NegativeControls = new CounterViewModel("Run.Pcr.NegativeControl", 0, PcrPlateSetup.MaxControls, OnCountChanged);
        Samples = new CounterViewModel("Run.Pcr.Samples", PcrPlateSetup.MinSamples, PcrPlateSetup.MaxSamples, OnCountChanged);
        Mastermixes = new CounterViewModel("Run.Pcr.Mastermixes", PcrPlateSetup.MinMastermixes, PcrPlateSetup.MaxMastermixes, OnCountChanged);

        ToggleCustomPcrCommand = new RelayCommand(_ =>
        {
            Setup.CustomPcrEnabled = !Setup.CustomPcrEnabled;
            RaiseAll();
        });
        SetLoadModeCommand = new RelayCommand(p =>
        {
            Setup.LoadMode = p as string == "Manual" ? PcrLoadMode.Manual : PcrLoadMode.AutoFill;
            OnPropertyChanged(nameof(IsManualLoad));
        }, _ => IsCustomPcr);
    }

    private PcrPlateSetup Setup => Session.CustomSettings.PcrSetup;

    public CounterViewModel PositiveControls { get; }
    public CounterViewModel NegativeControls { get; }
    public CounterViewModel Samples { get; }
    public CounterViewModel Mastermixes { get; }

    public RelayCommand ToggleCustomPcrCommand { get; }
    /// <summary>參數 "Auto"／"Manual"</summary>
    public RelayCommand SetLoadModeCommand { get; }

    public bool IsCustomPcr => Setup.CustomPcrEnabled;

    /// <summary>Load：false = Auto Fill，true = Manual Load</summary>
    public bool IsManualLoad => Setup.LoadMode == PcrLoadMode.Manual;

    public int RequiredWells => PcrPlateCapacity.RequiredWells(Setup);

    public bool IsOverCapacity => IsCustomPcr && !PcrPlateCapacity.Fits(Setup);

    /// <summary>「需要 30 孔／可用 72 孔」</summary>
    public string CapacityText => string.Format(_loc["Run.Pcr.Capacity"], RequiredWells, PcrPlateCapacity.AvailableWells);

    // ═══════ 導覽 ═══════

    public override void OnEntered()
    {
        // 18 選了已儲存程式時帶入其設定，使用者仍需確認
        PositiveControls.Load(Setup.PositiveControls);
        NegativeControls.Load(Setup.NegativeControls);
        Samples.Load(Setup.Samples);
        Mastermixes.Load(Setup.MastermixesPerSample);
        OnCountChanged(); // 舊資料超出範圍時以調整後的值寫回
        RaiseAll();
    }

    public override async Task<bool> OnNextAsync()
    {
        if (IsOverCapacity)
        {
            // 19.1
            if (Dialogs is not null)
                await Dialogs.AlertAsync(_loc["Run.Pcr.InsufficientTitle"],
                    string.Format(_loc["Run.Pcr.InsufficientMessage"], RequiredWells, PcrPlateCapacity.AvailableWells),
                    _loc["Common.OK"]);
            return false;
        }

        var max = IsCustomPcr ? Setup.Samples : RunSession.SamplePositionCount;

        // 從後面返回改小樣本數時，已登錄的樣本超過新上限就要清除
        if (Session.SelectedSampleCount > max)
        {
            if (Dialogs is null || !await Dialogs.ConfirmAsync(
                    _loc["Run.Pcr.ClearSamplesTitle"],
                    string.Format(_loc["Run.Pcr.ClearSamplesMessage"], Session.SelectedSampleCount, max),
                    _loc["Common.Confirm"], _loc["Common.Cancel"]))
                return false;
            Session.ClearSamples();
        }

        Session.MaxSampleCount = max;
        return true;
    }

    // ═══════ 內部 ═══════

    private void OnCountChanged()
    {
        Setup.PositiveControls = PositiveControls.Value;
        Setup.NegativeControls = NegativeControls.Value;
        Setup.Samples = Samples.Value;
        Setup.MastermixesPerSample = Mastermixes.Value;
        RaiseCapacity();
    }

    private void RaiseAll()
    {
        var enabled = IsCustomPcr;
        PositiveControls.IsEnabled = NegativeControls.IsEnabled = Samples.IsEnabled = Mastermixes.IsEnabled = enabled;
        OnPropertyChanged(nameof(IsCustomPcr));
        OnPropertyChanged(nameof(IsManualLoad));
        RaiseCapacity();
        System.Windows.Input.CommandManager.InvalidateRequerySuggested();
    }

    private void RaiseCapacity()
    {
        OnPropertyChanged(nameof(RequiredWells));
        OnPropertyChanged(nameof(IsOverCapacity));
        OnPropertyChanged(nameof(CapacityText));
    }
}

/// <summary>19 的 −／+ 數量輸入</summary>
public sealed class CounterViewModel : ViewModelBase
{
    private readonly Action _changed;
    private int _value;
    private bool _isEnabled = true;

    public CounterViewModel(string titleKey, int min, int max, Action changed, int step = 1, string? unit = null)
    {
        TitleKey = titleKey;
        Min = min;
        Max = max;
        Step = step;
        Unit = unit;
        _changed = changed;
        _value = min;
        DecreaseCommand = new RelayCommand(_ => Set(Value - Step), _ => IsEnabled && Value > Min);
        IncreaseCommand = new RelayCommand(_ => Set(Value + Step), _ => IsEnabled && Value < Max);
    }

    /// <summary>每按一次增減的量</summary>
    public int Step { get; }

    /// <summary>單位（例如 "µL"、"ng"），null 表示無單位</summary>
    public string? Unit { get; }

    /// <summary>數值與單位，例如「5 µL」</summary>
    public string ValueText => Unit is null ? Value.ToString() : $"{Value} {Unit}";

    public string TitleKey { get; }
    public string Title => LocalizationService.Instance[TitleKey];
    public int Min { get; }
    public int Max { get; }

    public int Value
    {
        get => _value;
        private set
        {
            if (SetProperty(ref _value, value)) OnPropertyChanged(nameof(ValueText));
        }
    }

    public bool IsEnabled
    {
        get => _isEnabled;
        set => SetProperty(ref _isEnabled, value);
    }

    public RelayCommand DecreaseCommand { get; }
    public RelayCommand IncreaseCommand { get; }

    /// <summary>帶入已存的值（不觸發變更通知給外部）</summary>
    internal void Load(int value)
    {
        Value = Math.Clamp(value, Min, Max);
        OnPropertyChanged(nameof(Title));
    }

    private void Set(int value)
    {
        value = Math.Clamp(value, Min, Max);
        if (value == Value) return;
        Value = value;
        _changed();
    }
}
