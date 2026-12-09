using System.Collections.ObjectModel;
using System.Windows.Input;
using TRIO2026.App.Helpers;
using TRIO2026.App.Services;
using TRIO2026.Core;
using TRIO2026.Core.Interfaces;
using TRIO2026.Core.Models;

namespace TRIO2026.App.ViewModels.Run;

/// <summary>
/// 06 樣本登錄（含 06.1 返回警告、07 單一樣本視窗、07.1 取消選取警告）。
///
/// 線框圖 06 便利貼：
///   1. PCR plate ID 可掃描或清空（點輸入框開啟小鍵盤）
///   3. Manual scan 開啟時，點試劑條進入 Sample entry（07）
///   4. Manual scan 預設關閉
///   5. 有 Sample／Elution ID 時在試劑條顯示 S／E 標記
///   6. Manual scan 關閉時，點試劑條直接加入樣本，不產生 sample ID
///   7. Custom 可選數量受 19 PCR setup 的 sample 數限制（RunSession.MaxSampleCount）
///   8. Elution tube 必須以掃描輸入
///   9. 點 ID 輸入框跳出小鍵盤，按 Enter 帶回輸入框
/// </summary>
public sealed class SampleEntryStepViewModel : RunStepViewModel
{
    private readonly IBarcodeScannerService _scanner;
    private readonly LocalizationService _loc = LocalizationService.Instance;

    private bool _isManualScan;
    private bool _isScanning;
    private string? _statusMessage;
    private bool _statusIsError;

    // 07 視窗編輯中的暫存值（按「確定」才寫回）
    private SampleSlotViewModel? _editingSlot;
    private string? _editSampleId;
    private string? _editElutionId;
    private string? _editorError;

    public SampleEntryStepViewModel(RunSession session, IBarcodeScannerService scanner)
        : base(session, "06", "Run.Step.SampleEntry")
    {
        _scanner = scanner;
        foreach (var sample in session.Samples)
            Slots.Add(new SampleSlotViewModel(sample, OnSlotTapped));

        // 06 主畫面
        EditPlateIdCommand = new AsyncRelayCommand(_ => EditPlateIdAsync(), _ => !_isScanning);
        ScanPlateIdCommand = new AsyncRelayCommand(_ => ScanPlateIdAsync(), _ => !_isScanning);
        ClearPlateIdCommand = new RelayCommand(_ => PcrPlateId = null, _ => !string.IsNullOrEmpty(PcrPlateId));
        ToggleManualScanCommand = new RelayCommand(_ => IsManualScan = !IsManualScan);

        // 07 視窗
        EditSampleIdCommand = new AsyncRelayCommand(_ => EditSampleIdAsync(), _ => !_isScanning);
        ScanSampleIdCommand = new AsyncRelayCommand(_ => ScanIntoEditorAsync(ScanTarget.SampleId), _ => !_isScanning);
        ScanElutionIdCommand = new AsyncRelayCommand(_ => ScanIntoEditorAsync(ScanTarget.ElutionTube), _ => !_isScanning);
        ClearSampleIdCommand = new RelayCommand(_ => EditSampleId = null);
        ClearElutionIdCommand = new RelayCommand(_ => EditElutionId = null);
        SubmitEditorCommand = new RelayCommand(_ => SubmitEditor(), _ => !_isScanning);
        CancelEditorCommand = new RelayCommand(_ => CloseEditor());
        RemoveSampleCommand = new AsyncRelayCommand(_ => RemoveEditingSampleAsync(), _ => !_isScanning);
    }

    // ═══════ 06 主畫面 ═══════

    /// <summary>24 個試劑條（1–24）</summary>
    public ObservableCollection<SampleSlotViewModel> Slots { get; } = new();

    public string? PcrPlateId
    {
        get => Session.PcrPlateId;
        set
        {
            var v = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
            if (Session.PcrPlateId == v) return;
            Session.PcrPlateId = v;
            OnPropertyChanged();
            CommandManager.InvalidateRequerySuggested();
        }
    }

    /// <summary>Manual scan 開關（預設關閉）</summary>
    public bool IsManualScan
    {
        get => _isManualScan;
        set
        {
            if (SetProperty(ref _isManualScan, value))
            {
                OnPropertyChanged(nameof(HintText));
                StatusMessage = null;
            }
        }
    }

    public bool IsScanning
    {
        get => _isScanning;
        private set
        {
            if (SetProperty(ref _isScanning, value))
                CommandManager.InvalidateRequerySuggested();
        }
    }

    /// <summary>試劑條上方的操作說明（依 Manual scan 狀態切換）</summary>
    public string HintText => IsManualScan
        ? _loc["Run.Sample.HintManual"]
        : _loc["Run.Sample.HintQuick"];

    /// <summary>「已選 n / 24」</summary>
    public string SelectedCountText =>
        string.Format(_loc["Run.Sample.SelectedCount"], Session.SelectedSampleCount, Session.MaxSampleCount);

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

    public ICommand EditPlateIdCommand { get; }
    public ICommand ScanPlateIdCommand { get; }
    public ICommand ClearPlateIdCommand { get; }
    public ICommand ToggleManualScanCommand { get; }

    public override bool CanGoNext => Session.SelectedSampleCount > 0 && !IsEditorOpen;

    public override void OnEntered()
    {
        // 上次離開前的錯誤訊息（例如超過 19 設定的樣本上限）不再適用
        StatusMessage = null;
        foreach (var slot in Slots) slot.Refresh();
        OnPropertyChanged(nameof(PcrPlateId));
        OnPropertyChanged(nameof(HintText));
        RefreshCount();
    }

    /// <summary>06.1：返回會清除所有樣本資料，有資料時先確認</summary>
    public override async Task<bool> OnBackAsync()
    {
        if (Session.SelectedSampleCount == 0 && string.IsNullOrEmpty(Session.PcrPlateId))
            return true;
        if (Dialogs == null) return true;

        var ok = await Dialogs.ConfirmAsync(
            _loc["Run.Sample.BackWarning.Title"], _loc["Run.Sample.BackWarning.Message"],
            _loc["Common.Confirm"], _loc["Common.Cancel"]);
        if (!ok) return false;

        CloseEditor();
        Session.ClearSamples();
        OnEntered();
        return true;
    }

    private async Task EditPlateIdAsync()
    {
        if (Dialogs == null) return;
        var text = await Dialogs.InputTextAsync(_loc["Run.Sample.PcrPlateId"], PcrPlateId ?? "");
        if (text != null) PcrPlateId = text;
    }

    private async Task ScanPlateIdAsync()
    {
        var value = await ScanAsync(ScanTarget.PcrPlate);
        if (value != null) PcrPlateId = value;
    }

    // ═══════ 點選試劑條 ═══════

    private async void OnSlotTapped(SampleSlotViewModel slot)
    {
        StatusMessage = null;

        if (IsManualScan)
        {
            if (!slot.IsSelected && IsAtMax()) return;
            OpenEditor(slot);
            return;
        }

        if (slot.IsSelected)
        {
            await DeselectAsync(slot);
            return;
        }

        if (IsAtMax()) return;
        slot.Select(null, null);
        RefreshCount();
    }

    private bool IsAtMax()
    {
        if (Session.SelectedSampleCount < Session.MaxSampleCount) return false;
        ShowError(string.Format(_loc["Run.Sample.MaxReached"], Session.MaxSampleCount));
        return true;
    }

    /// <summary>07.1：取消選取會清除已掃描的 ID，有 ID 時先確認</summary>
    private async Task<bool> DeselectAsync(SampleSlotViewModel slot)
    {
        if (slot.HasAnyId && Dialogs != null)
        {
            var ok = await Dialogs.ConfirmAsync(
                _loc["Run.Sample.DeselectWarning.Title"], _loc["Run.Sample.DeselectWarning.Message"],
                _loc["Common.Confirm"], _loc["Common.Cancel"]);
            if (!ok) return false;
        }

        slot.Deselect();
        RefreshCount();
        return true;
    }

    private void RefreshCount()
    {
        OnPropertyChanged(nameof(SelectedCountText));
        RaiseNavigationStateChanged();
    }

    // ═══════ 07 單一樣本視窗 ═══════

    public bool IsEditorOpen => _editingSlot != null;

    public string EditorTitle => _editingSlot == null
        ? string.Empty
        : string.Format(_loc["Run.Sample.EditorTitle"], _editingSlot.Position);

    /// <summary>已選取的樣本才顯示「移除樣本」</summary>
    public bool CanRemoveEditing => _editingSlot?.IsSelected == true;

    public string? EditSampleId
    {
        get => _editSampleId;
        set
        {
            if (SetProperty(ref _editSampleId, string.IsNullOrWhiteSpace(value) ? null : value.Trim()))
                EditorError = null;
        }
    }

    public string? EditElutionId
    {
        get => _editElutionId;
        set
        {
            if (SetProperty(ref _editElutionId, string.IsNullOrWhiteSpace(value) ? null : value.Trim()))
                EditorError = null;
        }
    }

    public string? EditorError
    {
        get => _editorError;
        private set => SetProperty(ref _editorError, value);
    }

    public ICommand EditSampleIdCommand { get; }
    public ICommand ScanSampleIdCommand { get; }
    public ICommand ScanElutionIdCommand { get; }
    public ICommand ClearSampleIdCommand { get; }
    public ICommand ClearElutionIdCommand { get; }
    public ICommand SubmitEditorCommand { get; }
    public ICommand CancelEditorCommand { get; }
    public ICommand RemoveSampleCommand { get; }

    private void OpenEditor(SampleSlotViewModel slot)
    {
        _editingSlot = slot;
        _editSampleId = slot.SampleId;
        _editElutionId = slot.ElutionTubeId;
        EditorError = null;
        RaiseEditorChanged();
    }

    private void CloseEditor()
    {
        if (_editingSlot == null) return;
        _editingSlot = null;
        RaiseEditorChanged();
    }

    private void RaiseEditorChanged()
    {
        OnPropertyChanged(nameof(IsEditorOpen));
        OnPropertyChanged(nameof(EditorTitle));
        OnPropertyChanged(nameof(CanRemoveEditing));
        OnPropertyChanged(nameof(EditSampleId));
        OnPropertyChanged(nameof(EditElutionId));
        RaiseNavigationStateChanged();
    }

    private async Task EditSampleIdAsync()
    {
        if (Dialogs == null) return;
        var text = await Dialogs.InputTextAsync(_loc["Run.Sample.SampleId"], EditSampleId ?? "");
        if (text != null) EditSampleId = text;
    }

    private async Task ScanIntoEditorAsync(ScanTarget target)
    {
        var value = await ScanAsync(target);
        if (value == null) return;
        if (target == ScanTarget.SampleId) EditSampleId = value;
        else EditElutionId = value;
    }

    private void SubmitEditor()
    {
        var slot = _editingSlot;
        if (slot == null) return;

        // 同一盤內 Sample ID／Elution ID 不可重複
        var others = Slots.Where(s => s != slot && s.IsSelected).ToList();
        if (EditSampleId != null && others.Any(s => string.Equals(s.SampleId, EditSampleId, StringComparison.OrdinalIgnoreCase)))
        {
            EditorError = string.Format(_loc["Run.Sample.DuplicateId"], EditSampleId);
            return;
        }
        if (EditElutionId != null && others.Any(s => string.Equals(s.ElutionTubeId, EditElutionId, StringComparison.OrdinalIgnoreCase)))
        {
            EditorError = string.Format(_loc["Run.Sample.DuplicateId"], EditElutionId);
            return;
        }

        slot.Select(EditSampleId, EditElutionId);
        EventLogService.Instance?.LogInfo("Run", "SampleEntryStep", ErrorCodes.GeneralInfo,
            "Sample Entered", $"Position={slot.Position}, SampleId={EditSampleId ?? "-"}, ElutionId={EditElutionId ?? "-"}");
        CloseEditor();
        RefreshCount();
    }

    private async Task RemoveEditingSampleAsync()
    {
        var slot = _editingSlot;
        if (slot == null) return;
        if (await DeselectAsync(slot))
            CloseEditor();
    }

    // ═══════ 掃描共用 ═══════

    private async Task<string?> ScanAsync(ScanTarget target)
    {
        IsScanning = true;
        StatusIsError = false;
        StatusMessage = _loc["Run.ScanKit.Scanning"];
        try
        {
            var value = await _scanner.ScanAsync(target);
            if (string.IsNullOrWhiteSpace(value))
            {
                ShowError(_loc["Run.ScanKit.ScanFailed"]);
                return null;
            }
            StatusMessage = null;
            return value.Trim();
        }
        catch (OperationCanceledException)
        {
            StatusMessage = null;
            return null;
        }
        finally
        {
            IsScanning = false;
        }
    }

    private void ShowError(string message)
    {
        StatusIsError = true;
        StatusMessage = message;
    }
}

/// <summary>
/// 06 單一試劑條（樣本位置）。包裝 RunSample，提供畫面顯示用的屬性。
/// </summary>
public sealed class SampleSlotViewModel : ViewModelBase
{
    private readonly RunSample _sample;

    public SampleSlotViewModel(RunSample sample, Action<SampleSlotViewModel> onTap)
    {
        _sample = sample;
        TapCommand = new RelayCommand(_ => onTap(this));
    }

    public int Position => _sample.Position;
    public bool IsSelected => _sample.IsSelected;
    public string? SampleId => _sample.SampleId;
    public string? ElutionTubeId => _sample.ElutionTubeId;
    public bool HasSampleId => !string.IsNullOrEmpty(_sample.SampleId);
    public bool HasElutionId => !string.IsNullOrEmpty(_sample.ElutionTubeId);
    public bool HasAnyId => HasSampleId || HasElutionId;
    public ICommand TapCommand { get; }

    internal void Select(string? sampleId, string? elutionId)
    {
        _sample.IsSelected = true;
        _sample.SampleId = sampleId;
        _sample.ElutionTubeId = elutionId;
        Refresh();
    }

    internal void Deselect()
    {
        _sample.IsSelected = false;
        _sample.SampleId = null;
        _sample.ElutionTubeId = null;
        Refresh();
    }

    internal void Refresh()
    {
        OnPropertyChanged(nameof(IsSelected));
        OnPropertyChanged(nameof(SampleId));
        OnPropertyChanged(nameof(ElutionTubeId));
        OnPropertyChanged(nameof(HasSampleId));
        OnPropertyChanged(nameof(HasElutionId));
    }
}
