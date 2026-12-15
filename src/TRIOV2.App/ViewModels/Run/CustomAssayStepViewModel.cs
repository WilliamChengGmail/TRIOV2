using System.Windows;
using TRIO2026.App.Helpers;
using TRIO2026.App.Services;
using TRIO2026.Core.Interfaces;
using TRIO2026.Core.Models;

namespace TRIO2026.App.ViewModels.Run;

/// <summary>
/// 20 Custom assay assignment（Custom），含 20.1 Insufficient elution sample volume。
///
/// 線框圖 20：
///   1. 掃描或下拉選擇萃取流程（IntelliPrep Extraction Kit）
///   2. 選擇 BR／HS 定量流程以及體積（2 µL／5 µL）
///   3. 根據流程帶出樣本體積資訊；做 Custom PCR 時輸入核酸量、PCR 樣本體積、Mastermix 體積
///   邏輯：
///   1. 選到 Sepsis 預設開啟 HEPA
///   2. Broad Range 與 High Sensitive 僅能二選一
///   3. 19 確定做 Custom PCR，PCR 欄位才開啟，Cooling 預設開啟
///   4. 檢查體積是否足夠，不足時顯示 20.1
/// 設定寫入 RunSession.CustomSettings.Assay（可儲存的程式內容），萃取套組另寫入 Session.ExtractionKit。
/// 底部列中間按鈕為 Scan。
/// </summary>
public sealed class CustomAssayStepViewModel : RunStepViewModel
{
    private readonly IEnvironmentControlService _environment;
    private readonly IBarcodeScannerService _scanner;
    private readonly LocalizationService _loc = LocalizationService.Instance;
    private bool _isScanning;
    private bool _isEnvBusy;
    private bool _hepaAutoOn;
    private bool _coolingAutoDone;
    private string? _statusMessage;
    private bool _statusIsError;

    public CustomAssayStepViewModel(RunSession session, IEnvironmentControlService environment, IBarcodeScannerService scanner)
        : base(session, "20", "Run.Step.CustomAssay")
    {
        _environment = environment;
        _scanner = scanner;
        _environment.StateChanged += OnEnvironmentChanged;

        ExtractionKits = KitCatalog.OfType(KitType.Extraction)
            .Select(k => new AssayKitOptionViewModel(k))
            .ToList();

        NucleicAcidInput = new CounterViewModel("Run.Assay.NucleicAcidInput",
            CustomAssaySettings.MinNucleicAcidNg, CustomAssaySettings.MaxNucleicAcidNg, OnPcrChanged, step: 1, unit: "ng");
        PcrSampleVolume = new CounterViewModel("Run.Assay.PcrSampleVolume",
            CustomAssaySettings.MinPcrSampleVolumeUl, CustomAssaySettings.MaxPcrSampleVolumeUl, OnPcrChanged, step: 1, unit: "µL");
        MastermixVolume = new CounterViewModel("Run.Assay.MastermixVolume",
            CustomAssaySettings.MinMastermixVolumeUl, CustomAssaySettings.MaxMastermixVolumeUl, OnPcrChanged, step: 1, unit: "µL");

        SelectKitCommand = new AsyncRelayCommand(async p =>
        {
            if (p is AssayKitOptionViewModel o) await SelectKitAsync(o.Kit, lotNo: null, fromScan: false);
        }, _ => !_isScanning);
        SetQuantModeCommand = new RelayCommand(p =>
        {
            Assay.QuantificationMode = p as string == "HS" ? QuantificationMode.HighSensitivity : QuantificationMode.BroadRange;
            RaiseQuant();
        });
        SetQuantVolumeCommand = new RelayCommand(p =>
        {
            if (int.TryParse(p as string, out var v) && CustomAssaySettings.QuantificationVolumes.Contains(v))
            {
                Assay.QuantificationVolumeUl = v;
                RaiseQuant();
            }
        });
        ToggleNanoDropCommand = new RelayCommand(_ =>
        {
            Assay.NanoDropEnabled = !Assay.NanoDropEnabled;
            OnPropertyChanged(nameof(IsNanoDropEnabled));
            RaiseVolume();
        });
        ToggleHepaCommand = new AsyncRelayCommand(_ => ToggleEnvAsync(hepa: true), _ => !_isEnvBusy);
        ToggleCoolingCommand = new AsyncRelayCommand(_ => ToggleEnvAsync(hepa: false), _ => !_isEnvBusy);
    }

    private CustomAssaySettings Assay => Session.CustomSettings.Assay;
    private PcrPlateSetup Pcr => Session.CustomSettings.PcrSetup;

    // ═══════ 萃取套組 ═══════

    public IReadOnlyList<AssayKitOptionViewModel> ExtractionKits { get; }

    public KitDefinition? SelectedKit => Session.ExtractionKit?.Kit;

    public string LotText => Session.ExtractionKit?.LotNo is { Length: > 0 } lot
        ? string.Format(_loc["Run.ScanKit.Lot"], lot)
        : string.Empty;

    public string ExtractionSampleVolumeText => SelectedKit?.ExtractionSampleVolume ?? "N/A";

    public string ElutionVolumeText => SelectedKit?.ElutionVolumeUl is int v ? $"{v} µL" : "N/A";

    public string? StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    public bool StatusIsError
    {
        get => _statusIsError;
        private set => SetProperty(ref _statusIsError, value);
    }

    // ═══════ 定量與 NanoDrop ═══════

    public bool IsHighSensitivity => Assay.QuantificationMode == QuantificationMode.HighSensitivity;
    public bool IsVolume5 => Assay.QuantificationVolumeUl == 5;
    public bool IsNanoDropEnabled => Assay.NanoDropEnabled;

    // ═══════ PCR ═══════

    /// <summary>19 確定做 Custom PCR 時 PCR 欄位才開啟</summary>
    public bool IsCustomPcr => Pcr.CustomPcrEnabled;

    public CounterViewModel NucleicAcidInput { get; }
    public CounterViewModel PcrSampleVolume { get; }
    public CounterViewModel MastermixVolume { get; }

    // ═══════ 環境 ═══════

    public bool IsHepaOn => _environment.IsHepaOn;
    public bool IsCoolingOn => _environment.IsCoolingOn;

    // ═══════ 體積檢查 ═══════

    public int RequiredElutionUl => ElutionVolumeCheck.RequiredUl(Assay, Pcr);

    public bool IsVolumeSufficient => ElutionVolumeCheck.IsSufficient(Assay, Pcr, SelectedKit?.ElutionVolumeUl);

    /// <summary>「每個樣本需要溶出液 9 µL／套組溶出 60 µL」</summary>
    public string VolumeCheckText => SelectedKit?.ElutionVolumeUl is int available
        ? string.Format(_loc["Run.Assay.VolumeCheck"], RequiredElutionUl, available)
        : string.Format(_loc["Run.Assay.VolumeRequired"], RequiredElutionUl);

    // ═══════ 指令 ═══════

    public AsyncRelayCommand SelectKitCommand { get; }
    /// <summary>參數 "BR"／"HS"</summary>
    public RelayCommand SetQuantModeCommand { get; }
    /// <summary>參數 "2"／"5"</summary>
    public RelayCommand SetQuantVolumeCommand { get; }
    public RelayCommand ToggleNanoDropCommand { get; }
    public AsyncRelayCommand ToggleHepaCommand { get; }
    public AsyncRelayCommand ToggleCoolingCommand { get; }

    // ═══════ 導覽 ═══════

    public override bool CanGoNext => SelectedKit is not null && !_isScanning;

    public override string? MiddleActionTextKey => "Run.ScanKit.Scan";

    public override bool CanMiddleAction => !_isScanning;

    public override async void OnEntered()
    {
        // 18 選了已儲存程式時帶入其萃取套組（批號需重新掃描），使用者仍需確認
        if (Session.ExtractionKit is null && Assay.ExtractionKitCode is { } code && KitCatalog.FindByCode(code) is { } kit)
            Session.ExtractionKit = new KitSelection(kit, null);

        if (!CustomAssaySettings.QuantificationVolumes.Contains(Assay.QuantificationVolumeUl))
            Assay.QuantificationVolumeUl = CustomAssaySettings.QuantificationVolumes[0];

        NucleicAcidInput.Load(Assay.NucleicAcidInputNg);
        PcrSampleVolume.Load(Assay.PcrSampleVolumeUl);
        MastermixVolume.Load(Assay.MastermixVolumeUl);
        OnPcrChanged(); // 超出範圍的舊值以調整後的值寫回
        NucleicAcidInput.IsEnabled = PcrSampleVolume.IsEnabled = MastermixVolume.IsEnabled = IsCustomPcr;

        StatusMessage = null;
        RaiseAll();

        // 邏輯 3：做 Custom PCR 時 Cooling 預設開啟（只自動開一次，使用者關掉就不再自動開）
        if (IsCustomPcr && !_coolingAutoDone)
        {
            _coolingAutoDone = true;
            if (!_environment.IsCoolingOn && await _environment.SetCoolingAsync(true))
                Session.CoolingRequested = true;
        }

        // 邏輯 1：帶入的套組若為 Sepsis 也要開 HEPA
        await ApplyHepaRuleAsync();
    }

    public override async Task<bool> OnMiddleActionAsync()
    {
        await ScanAsync();
        return false;
    }

    public override async Task<bool> OnNextAsync()
    {
        if (SelectedKit is null) return false;

        if (!IsVolumeSufficient)
        {
            // 20.1
            if (Dialogs is not null)
                await Dialogs.AlertAsync(_loc["Run.Assay.InsufficientTitle"],
                    string.Format(_loc["Run.Assay.InsufficientMessage"], RequiredElutionUl, SelectedKit.ElutionVolumeUl ?? 0),
                    _loc["Common.OK"]);
            return false;
        }

        Assay.ExtractionKitCode = SelectedKit.ProductCode;
        return true;
    }

    public override void Cleanup() => _environment.StateChanged -= OnEnvironmentChanged;

    // ═══════ 套組選取與掃描 ═══════

    private async Task ScanAsync()
    {
        _isScanning = true;
        StatusIsError = false;
        StatusMessage = _loc["Run.ScanKit.Scanning"];
        RaiseNavigationStateChanged();
        try
        {
            var raw = await _scanner.ScanAsync(ScanTarget.Kit);
            if (string.IsNullOrWhiteSpace(raw))
            {
                ShowError(_loc["Run.ScanKit.ScanFailed"]);
                return;
            }

            var (kit, lot) = KitCatalog.ParseQr(raw);
            if (kit is null)
            {
                ShowError(string.Format(_loc["Run.ScanKit.UnknownCode"], raw.Trim()));
                return;
            }
            if (kit.Type != KitType.Extraction)
            {
                ShowError(string.Format(_loc["Run.Assay.NotExtractionKit"], kit.DisplayName));
                return;
            }

            await SelectKitAsync(kit, lot, fromScan: true);
        }
        catch (Exception ex)
        {
            EventLogService.Instance?.LogException("Run", "CustomAssay", ex);
            ShowError(_loc["Run.ScanKit.ScanFailed"]);
        }
        finally
        {
            _isScanning = false;
            RaiseNavigationStateChanged();
            System.Windows.Input.CommandManager.InvalidateRequerySuggested();
        }
    }

    private async Task SelectKitAsync(KitDefinition kit, string? lotNo, bool fromScan)
    {
        // 手動點同一個套組時保留已掃描的批號
        if (!fromScan && Session.ExtractionKit?.Kit == kit) lotNo = Session.ExtractionKit.LotNo;

        Session.ExtractionKit = new KitSelection(kit, lotNo);
        Assay.ExtractionKitCode = kit.ProductCode;
        StatusIsError = false;
        StatusMessage = fromScan ? string.Format(_loc["Run.ScanKit.Scanned"], kit.DisplayName) : null;
        RaiseKit();
        await ApplyHepaRuleAsync();
    }

    private void ShowError(string message)
    {
        StatusIsError = true;
        StatusMessage = message;
    }

    /// <summary>邏輯 1：Sepsis 預設開啟 HEPA；改選其他套組時關掉本步驟自動開的 HEPA</summary>
    private async Task ApplyHepaRuleAsync()
    {
        var needHepa = SelectedKit?.RequiresHepa == true;
        if (needHepa && !_environment.IsHepaOn)
        {
            if (await _environment.SetHepaAsync(true)) _hepaAutoOn = true;
        }
        else if (!needHepa && _hepaAutoOn && _environment.IsHepaOn)
        {
            if (await _environment.SetHepaAsync(false)) _hepaAutoOn = false;
        }
        Session.HepaRequested = _environment.IsHepaOn;
    }

    private async Task ToggleEnvAsync(bool hepa)
    {
        _isEnvBusy = true;
        try
        {
            if (hepa)
            {
                _hepaAutoOn = false; // 使用者手動切換後不再自動關
                if (await _environment.SetHepaAsync(!_environment.IsHepaOn))
                    Session.HepaRequested = _environment.IsHepaOn;
            }
            else
            {
                if (await _environment.SetCoolingAsync(!_environment.IsCoolingOn))
                    Session.CoolingRequested = _environment.IsCoolingOn;
            }
        }
        finally
        {
            _isEnvBusy = false;
            RaiseEnvironment();
            System.Windows.Input.CommandManager.InvalidateRequerySuggested();
        }
    }

    // ═══════ 通知 ═══════

    private void OnPcrChanged()
    {
        Assay.NucleicAcidInputNg = NucleicAcidInput.Value;
        Assay.PcrSampleVolumeUl = PcrSampleVolume.Value;
        Assay.MastermixVolumeUl = MastermixVolume.Value;
        RaiseVolume();
    }

    private void OnEnvironmentChanged(object? sender, EventArgs e)
        => Application.Current?.Dispatcher.BeginInvoke(RaiseEnvironment);

    private void RaiseEnvironment()
    {
        OnPropertyChanged(nameof(IsHepaOn));
        OnPropertyChanged(nameof(IsCoolingOn));
    }

    private void RaiseKit()
    {
        foreach (var k in ExtractionKits) k.IsSelected = k.Kit == SelectedKit;
        OnPropertyChanged(nameof(SelectedKit));
        OnPropertyChanged(nameof(LotText));
        OnPropertyChanged(nameof(ExtractionSampleVolumeText));
        OnPropertyChanged(nameof(ElutionVolumeText));
        RaiseVolume();
        RaiseNavigationStateChanged();
    }

    private void RaiseQuant()
    {
        OnPropertyChanged(nameof(IsHighSensitivity));
        OnPropertyChanged(nameof(IsVolume5));
        RaiseVolume();
    }

    private void RaiseVolume()
    {
        OnPropertyChanged(nameof(RequiredElutionUl));
        OnPropertyChanged(nameof(IsVolumeSufficient));
        OnPropertyChanged(nameof(VolumeCheckText));
    }

    private void RaiseAll()
    {
        RaiseKit();
        RaiseQuant();
        OnPropertyChanged(nameof(IsNanoDropEnabled));
        OnPropertyChanged(nameof(IsCustomPcr));
        RaiseEnvironment();
    }
}

/// <summary>20 的萃取套組選項（下拉改為觸控卡片）</summary>
public sealed class AssayKitOptionViewModel : ViewModelBase
{
    private bool _isSelected;

    public AssayKitOptionViewModel(KitDefinition kit) => Kit = kit;

    public KitDefinition Kit { get; }
    public string Code => Kit.ProductCode;
    public string Name => Kit.Name;

    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }
}
