using System.Collections.ObjectModel;
using TRIO2026.App.Helpers;
using TRIO2026.App.Services;
using TRIO2026.Core.Entities;
using TRIO2026.Core.Interfaces;
using TRIO2026.Core.Models;

namespace TRIO2026.App.ViewModels.Run;

/// <summary>
/// 18 已儲存程式清單（Custom 第一步）。
///
/// 線框圖 18：Saved Program List，Back／Next。
/// 便利貼：最多 4 個；只存 Custom assay assignment 與 PCR setup；
/// 選已儲存的程式，後續頁面自動帶出設定，使用者仍需確認。
///
/// 點選有內容的槽位選取（再點一次取消）；空槽不可選。
/// 未選取直接按 Next 代表建立新程式。
/// 儲存（14.2～14.4）在 14 Start 之後進行，不在本頁。
/// </summary>
public sealed class SavedProgramsStepViewModel : RunStepViewModel
{
    private readonly ISavedProgramStore _store;
    private readonly LocalizationService _loc = LocalizationService.Instance;
    private bool _isLoading;
    private string _errorText = string.Empty;

    public SavedProgramsStepViewModel(RunSession session, ISavedProgramStore store)
        : base(session, "18", "Run.Step.SavedPrograms")
    {
        _store = store;
        SelectCommand = new RelayCommand(p => { if (p is SavedProgramSlotViewModel s) Select(s); });
    }

    /// <summary>槽位 1～MaxSlots（含空槽）</summary>
    public ObservableCollection<SavedProgramSlotViewModel> Slots { get; } = new();

    public RelayCommand SelectCommand { get; }

    public bool IsLoading
    {
        get => _isLoading;
        private set
        {
            if (SetProperty(ref _isLoading, value)) RaiseNavigationStateChanged();
        }
    }

    public string ErrorText
    {
        get => _errorText;
        private set
        {
            if (SetProperty(ref _errorText, value)) OnPropertyChanged(nameof(HasError));
        }
    }

    public bool HasError => ErrorText.Length > 0;

    /// <summary>下方提示：已選取的程式或「將建立新程式」</summary>
    public string SelectionText => Slots.FirstOrDefault(s => s.IsSelected) is { } sel
        ? string.Format(_loc["Run.Saved.Selected"], sel.Name)
        : _loc["Run.Saved.NewProgram"];

    // ═══════ 導覽 ═══════

    public override bool CanGoNext => !IsLoading;

    public override void OnEntered() => _ = LoadAsync();

    public override Task<bool> OnNextAsync()
    {
        var sel = Slots.FirstOrDefault(s => s.IsSelected);
        if (sel?.Program is { } p)
        {
            Session.SavedProgramSlot = p.Slot;
            Session.SavedProgramName = p.Name;
            Session.CustomSettings = p.Settings;
        }
        else
        {
            Session.SavedProgramSlot = null;
            Session.SavedProgramName = null;
            Session.CustomSettings = new CustomProgramSettings();
        }

        EventLogService.Instance?.LogInfo("Run", "SavedPrograms", TRIO2026.Core.ErrorCodes.GeneralInfo,
            "Custom Program Selected", sel?.Program is { } q ? $"Slot={q.Slot}, Name={q.Name}" : "New");
        return Task.FromResult(true);
    }

    // ═══════ 載入與選取 ═══════

    private async Task LoadAsync()
    {
        IsLoading = true;
        ErrorText = string.Empty;
        IReadOnlyList<SavedProgramInfo> programs = Array.Empty<SavedProgramInfo>();

        try
        {
            programs = await _store.GetAllAsync();
        }
        catch (Exception ex)
        {
            EventLogService.Instance?.LogException("Run", "SavedPrograms", ex);
            ErrorText = _loc["Run.Saved.LoadFailed"];
        }

        Slots.Clear();
        for (var slot = 1; slot <= SavedProgram.MaxSlots; slot++)
        {
            var program = programs.FirstOrDefault(p => p.Slot == slot);
            Slots.Add(new SavedProgramSlotViewModel(slot, program)
            {
                // 從 19 返回時保留先前的選取
                IsSelected = program is not null && Session.SavedProgramSlot == slot,
            });
        }

        IsLoading = false;
        OnPropertyChanged(nameof(SelectionText));
    }

    private void Select(SavedProgramSlotViewModel slot)
    {
        if (slot.IsEmpty) return;
        var select = !slot.IsSelected;
        foreach (var s in Slots) s.IsSelected = false;
        slot.IsSelected = select;
        OnPropertyChanged(nameof(SelectionText));
    }
}

/// <summary>18 的一個程式槽位</summary>
public sealed class SavedProgramSlotViewModel : ViewModelBase
{
    private bool _isSelected;

    public SavedProgramSlotViewModel(int slot, SavedProgramInfo? program)
    {
        Slot = slot;
        Program = program;
    }

    public int Slot { get; }
    public SavedProgramInfo? Program { get; }

    public bool IsEmpty => Program is null;

    /// <summary>程式名稱；空槽顯示「Saved Program n（空）」</summary>
    public string Name => Program?.Name
        ?? string.Format(LocalizationService.Instance["Run.Saved.Empty"], Slot);

    public string SavedAtText => Program is { SavedAt.Length: > 0 } p
        ? string.Format(LocalizationService.Instance["Run.Saved.SavedAt"], p.SavedAt)
        : string.Empty;

    public string SlotText => string.Format(LocalizationService.Instance["Run.Saved.Slot"], Slot);

    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }
}
