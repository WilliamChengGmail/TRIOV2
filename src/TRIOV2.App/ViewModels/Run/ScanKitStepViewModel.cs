using System.Collections.ObjectModel;
using System.Windows.Input;
using TRIO2026.App.Helpers;
using TRIO2026.App.Services;
using TRIO2026.Core;
using TRIO2026.Core.Interfaces;
using TRIO2026.Core.Models;

namespace TRIO2026.App.ViewModels.Run;

/// <summary>
/// 05 掃描套組 QR code。
///
/// 線框圖規則：
///   1. 可以掃描，也可以直接從清單選取流程
///   2. 最多 1 個萃取套組、2 個檢測套組
///   3. 選到 Sepsis 自動開啟 HEPA 至流程結束
///   4. 選到 PCR（檢測套組）自動開啟 Cooling 至流程結束
///
/// 自動開啟的設備若之後不再需要（例如取消選取 Sepsis），會自動關閉；
/// 使用者手動開啟的設備不會被本步驟關閉。
/// </summary>
public sealed class ScanKitStepViewModel : RunStepViewModel
{
    private readonly IEnvironmentControlService _environment;
    private readonly IBarcodeScannerService _scanner;
    private readonly LocalizationService _loc = LocalizationService.Instance;

    private bool _isScanning;
    private string? _statusMessage;
    private bool _statusIsError;
    private bool _hepaAutoOn;
    private bool _coolingAutoOn;

    public ScanKitStepViewModel(RunSession session,
        IEnvironmentControlService environment, IBarcodeScannerService scanner)
        : base(session, "05", "Run.Step.ScanKit")
    {
        _environment = environment;
        _scanner = scanner;

        foreach (var kit in KitCatalog.OfType(KitType.Extraction))
            ExtractionOptions.Add(new KitOptionViewModel(kit, ToggleOption));
        foreach (var kit in KitCatalog.OfType(KitType.Detection))
            DetectionOptions.Add(new KitOptionViewModel(kit, ToggleOption));

        ScanCommand = new AsyncRelayCommand(_ => ScanAsync(), _ => !_isScanning);
    }

    // ═══════ 綁定屬性 ═══════

    public ObservableCollection<KitOptionViewModel> ExtractionOptions { get; } = new();
    public ObservableCollection<KitOptionViewModel> DetectionOptions { get; } = new();

    public ICommand ScanCommand { get; }

    public bool IsScanning
    {
        get => _isScanning;
        private set => SetProperty(ref _isScanning, value);
    }

    /// <summary>掃描結果或錯誤訊息（顯示在掃描鈕旁）</summary>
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

    /// <summary>檢測套組區標題旁的「已選 n / 2」</summary>
    public string DetectionCountText =>
        string.Format(_loc["Run.ScanKit.DetectionCount"], Session.DetectionKits.Count, RunSession.MaxDetectionKits);

    /// <summary>需要萃取套組 1 個、檢測套組至少 1 個</summary>
    public override bool CanGoNext => Session.ExtractionKit != null && Session.DetectionKits.Count > 0;

    // ═══════ 掃描 ═══════

    private async Task ScanAsync()
    {
        IsScanning = true;
        StatusIsError = false;
        StatusMessage = _loc["Run.ScanKit.Scanning"];
        try
        {
            var raw = await _scanner.ScanAsync(ScanTarget.Kit);
            if (string.IsNullOrWhiteSpace(raw))
            {
                ShowError(_loc["Run.ScanKit.ScanFailed"]);
                return;
            }

            var (kit, lot) = KitCatalog.ParseQr(raw);
            if (kit == null)
            {
                ShowError(string.Format(_loc["Run.ScanKit.UnknownCode"], raw.Trim()));
                EventLogService.Instance?.LogWarning("Run", "ScanKitStep", ErrorCodes.GeneralInfo,
                    "Unknown Kit QR Code", $"Raw={raw.Trim()}");
                return;
            }

            var option = FindOption(kit);
            if (option == null) return;

            if (kit.Type == KitType.Detection && !option.IsSelected
                && Session.DetectionKits.Count >= RunSession.MaxDetectionKits)
            {
                ShowError(_loc["Run.ScanKit.DetectionFull"]);
                return;
            }

            // 掃描一律視為「選取」：已選取的套組只更新批號
            Select(option, lot);
            StatusIsError = false;
            StatusMessage = string.Format(_loc["Run.ScanKit.Scanned"], kit.DisplayName);
            EventLogService.Instance?.LogInfo("Run", "ScanKitStep", ErrorCodes.GeneralInfo,
                "Kit Scanned", $"Kit={kit.ProductCode}, Lot={lot ?? "N/A"}");
        }
        catch (OperationCanceledException)
        {
            StatusMessage = null;
        }
        finally
        {
            IsScanning = false;
            CommandManager.InvalidateRequerySuggested();
        }
    }

    private void ShowError(string message)
    {
        StatusIsError = true;
        StatusMessage = message;
    }

    // ═══════ 選取 ═══════

    /// <summary>點選卡片：未選取 → 選取；已選取 → 取消</summary>
    private void ToggleOption(KitOptionViewModel option)
    {
        if (option.IsSelected)
        {
            Deselect(option);
            StatusMessage = null;
            return;
        }

        if (option.Kit.Type == KitType.Detection && Session.DetectionKits.Count >= RunSession.MaxDetectionKits)
        {
            ShowError(_loc["Run.ScanKit.DetectionFull"]);
            return;
        }

        Select(option, lotNo: null);
        StatusMessage = null;
    }

    private void Select(KitOptionViewModel option, string? lotNo)
    {
        if (option.Kit.Type == KitType.Extraction)
        {
            // 萃取套組只能 1 個：選新的就取消舊的
            foreach (var other in ExtractionOptions.Where(o => o != option && o.IsSelected))
                other.SetSelected(false, null);

            var keepLot = option.IsSelected ? option.LotNo : null;
            Session.ExtractionKit = new KitSelection(option.Kit, lotNo ?? keepLot);
            option.SetSelected(true, Session.ExtractionKit.LotNo);
        }
        else
        {
            var existing = Session.DetectionKits.FirstOrDefault(k => k.Kit == option.Kit);
            if (existing == null)
            {
                existing = new KitSelection(option.Kit, lotNo);
                Session.DetectionKits.Add(existing);
            }
            else if (lotNo != null)
            {
                existing.LotNo = lotNo;
            }
            option.SetSelected(true, existing.LotNo);
        }

        OnSelectionChanged();
    }

    private void Deselect(KitOptionViewModel option)
    {
        if (option.Kit.Type == KitType.Extraction)
            Session.ExtractionKit = null;
        else
            Session.DetectionKits.RemoveAll(k => k.Kit == option.Kit);

        option.SetSelected(false, null);
        OnSelectionChanged();
    }

    private KitOptionViewModel? FindOption(KitDefinition kit) =>
        (kit.Type == KitType.Extraction ? ExtractionOptions : DetectionOptions)
            .FirstOrDefault(o => o.Kit == kit);

    private void OnSelectionChanged()
    {
        OnPropertyChanged(nameof(DetectionCountText));
        RaiseNavigationStateChanged();
        _ = ApplyEnvironmentRulesAsync();
    }

    // ═══════ HEPA／Cooling 自動規則 ═══════

    private async Task ApplyEnvironmentRulesAsync()
    {
        var needHepa = Session.ExtractionKit?.Kit.RequiresHepa == true;
        var needCooling = Session.DetectionKits.Any(k => k.Kit.RequiresCooling);

        if (needHepa && !_environment.IsHepaOn)
        {
            if (await _environment.SetHepaAsync(true)) _hepaAutoOn = true;
        }
        else if (!needHepa && _hepaAutoOn && _environment.IsHepaOn)
        {
            if (await _environment.SetHepaAsync(false)) _hepaAutoOn = false;
        }

        if (needCooling && !_environment.IsCoolingOn)
        {
            if (await _environment.SetCoolingAsync(true)) _coolingAutoOn = true;
        }
        else if (!needCooling && _coolingAutoOn && _environment.IsCoolingOn)
        {
            if (await _environment.SetCoolingAsync(false)) _coolingAutoOn = false;
        }

        Session.HepaRequested = _environment.IsHepaOn;
        Session.CoolingRequested = _environment.IsCoolingOn;
    }

    public override void OnEntered()
    {
        // 語系可能已切換，重新產生組合字串
        OnPropertyChanged(nameof(DetectionCountText));
    }
}

/// <summary>
/// 05 清單中的單一套組卡片。
/// </summary>
public sealed class KitOptionViewModel : ViewModelBase
{
    private bool _isSelected;
    private string? _lotNo;

    public KitOptionViewModel(KitDefinition kit, Action<KitOptionViewModel> onToggle)
    {
        Kit = kit;
        ToggleCommand = new RelayCommand(_ => onToggle(this));
    }

    public KitDefinition Kit { get; }
    public string DisplayName => Kit.DisplayName;
    public ICommand ToggleCommand { get; }

    public bool IsSelected
    {
        get => _isSelected;
        private set => SetProperty(ref _isSelected, value);
    }

    /// <summary>掃描得到的批號；手動選取時為 null</summary>
    public string? LotNo
    {
        get => _lotNo;
        private set
        {
            if (SetProperty(ref _lotNo, value))
                OnPropertyChanged(nameof(LotText));
        }
    }

    /// <summary>卡片第二行：批號或 HEPA／Cooling 提示</summary>
    public string LotText
    {
        get
        {
            var loc = LocalizationService.Instance;
            if (!string.IsNullOrEmpty(LotNo)) return string.Format(loc["Run.ScanKit.Lot"], LotNo);
            if (Kit.RequiresHepa) return loc["Run.ScanKit.AutoHepa"];
            return string.Empty;
        }
    }

    internal void SetSelected(bool selected, string? lotNo)
    {
        IsSelected = selected;
        LotNo = selected ? lotNo : null;
    }
}
