using TRIO2026.App.Helpers;
using TRIO2026.Core.Models;

namespace TRIO2026.App.ViewModels.Run;

/// <summary>
/// 實驗流程中單一步驟的基底 ViewModel。
///
/// 每個步驟對應線框圖的一個畫面編號（Code，例如 "05"），
/// 由 RunWizardPage 依步驟型別套用 DataTemplate 顯示對應的 View。
/// </summary>
public abstract class RunStepViewModel : ViewModelBase
{
    protected RunStepViewModel(RunSession session, string code, string titleKey)
    {
        Session = session;
        Code = code;
        TitleKey = titleKey;
    }

    /// <summary>本次實驗的暫存資料</summary>
    public RunSession Session { get; }

    /// <summary>線框圖畫面編號（例如 "05"、"07.2"）</summary>
    public string Code { get; }

    /// <summary>步驟標題的多語系鍵值（例如 "Run.Step.ScanKit"）</summary>
    public string TitleKey { get; }

    /// <summary>「下一步」按鈕文字的多語系鍵值（最後一步可改為 Start 等）</summary>
    public virtual string NextTextKey => "Common.Next";

    /// <summary>
    /// 底部列中間按鈕的文字多語系鍵值；null 表示不顯示
    /// （例如 09 Skip 直接到 11、13 Rescan 重新檢查）。
    /// </summary>
    public virtual string? MiddleActionTextKey => null;

    /// <summary>中間按鈕目前是否可按（例如檢查進行中停用 Rescan）</summary>
    public virtual bool CanMiddleAction => true;

    /// <summary>
    /// 按下中間按鈕時呼叫。回傳 true 代表前往下一步（Skip），
    /// false 代表留在本步驟（Rescan 等步驟內動作）。
    /// </summary>
    public virtual Task<bool> OnMiddleActionAsync() => Task.FromResult(true);

    /// <summary>是否顯示「上一步」按鈕（執行中步驟不允許返回）</summary>
    public virtual bool CanGoBack => true;

    /// <summary>目前資料是否足以前往下一步（用於停用 Next 按鈕）</summary>
    public virtual bool CanGoNext => true;

    /// <summary>是否允許從步驟列切換 HEPA／Cooling（執行中鎖定，只顯示狀態）</summary>
    public virtual bool CanToggleEnvironment => true;

    /// <summary>是否顯示「回首頁」按鈕（執行中步驟改由 Stop 結束）</summary>
    public virtual bool CanGoHome => true;

    /// <summary>
    /// 按下 Next 時呼叫，可在此驗證或彈出警告。
    /// 回傳 false 代表留在本步驟。
    /// </summary>
    public virtual Task<bool> OnNextAsync() => Task.FromResult(true);

    /// <summary>
    /// 按下 Back 時呼叫（例如 06.1：返回會清除樣本資料，需先確認）。
    /// 回傳 false 代表留在本步驟。
    /// </summary>
    public virtual Task<bool> OnBackAsync() => Task.FromResult(true);

    /// <summary>對話框與觸控鍵盤（由 RunWizardPage 提供，View 載入前為 null）</summary>
    public IRunDialogs? Dialogs { get; internal set; }

    /// <summary>進入本步驟時呼叫（含從後面步驟返回）</summary>
    public virtual void OnEntered() { }

    /// <summary>流程結束時呼叫，取消對硬體服務等長生命週期物件的事件訂閱</summary>
    public virtual void Cleanup() { }

    /// <summary>通知 Wizard 重新評估 CanGoNext 等狀態</summary>
    protected void RaiseNavigationStateChanged()
    {
        OnPropertyChanged(nameof(CanGoNext));
        OnPropertyChanged(nameof(CanGoBack));
        OnPropertyChanged(nameof(CanGoHome));
        NavigationStateChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>步驟的導覽狀態改變</summary>
    public event EventHandler? NavigationStateChanged;

    /// <summary>
    /// 步驟內動作完成後要求前往下一步（等同按 Next，仍會呼叫 OnNextAsync 驗證）。
    /// 例如 14.1 補 tip 後重新檢查通過，直接進入下一步。
    /// </summary>
    protected void RequestNext() => NextRequested?.Invoke(this, EventArgs.Empty);

    /// <summary>步驟要求前往下一步（由 Wizard 處理）</summary>
    public event EventHandler? NextRequested;
}

/// <summary>
/// 尚未實作畫面的步驟：顯示編號與「開發中」，讓整條流程可以先串起來走。
/// </summary>
public sealed class PlaceholderStepViewModel : RunStepViewModel
{
    public PlaceholderStepViewModel(RunSession session, string code, string titleKey,
        string? nextTextKey = null, bool canGoBack = true, bool canGoHome = true)
        : base(session, code, titleKey)
    {
        _nextTextKey = nextTextKey;
        _canGoBack = canGoBack;
        _canGoHome = canGoHome;
    }

    private readonly string? _nextTextKey;
    private readonly bool _canGoBack;
    private readonly bool _canGoHome;

    public override string NextTextKey => _nextTextKey ?? base.NextTextKey;
    public override bool CanGoBack => _canGoBack;
    public override bool CanGoHome => _canGoHome;
}
