using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using TRIO2026.App.Services;

namespace TRIO2026.App.Controls;

/// <summary>
/// 系統事件紀錄檢視（Root 第二階段 2B；Service／Root 使用）
///
/// 兩種模式：
///   - 系統事件紀錄：依期間、帳號、等級、分類、關鍵字查詢（含封存檔）。
///   - Root 歷程（僅 Root）：只列 Root 相關紀錄，不顯示帳號篩選。
/// 權限一律由 MaintenanceLogService 在服務層再檢查。
///
/// 製作者: Office of William
/// </summary>
public partial class MaintenanceLogViewer : UserControl
{
    private MaintenanceLogService? _service;
    private bool _rootHistory;
    private bool _searching;

    /// <summary>使用者按下「返回」</summary>
    public event EventHandler? BackRequested;

    public MaintenanceLogViewer()
    {
        InitializeComponent();
    }

    /// <summary>
    /// 開啟檢視：載入篩選選項，預設最近 7 天並立即查詢
    /// </summary>
    public async Task OpenAsync(MaintenanceLogService service, bool rootHistory)
    {
        _service = service;
        _rootHistory = rootHistory;
        var loc = LocalizationService.Instance;

        TitleText.Text = loc[rootHistory ? "MaintLog.CardRootHistory" : "MaintLog.CardEventLog"];
        AccountFilter.Visibility = rootHistory ? Visibility.Collapsed : Visibility.Visible;
        TxtKeyword.Text = "";
        LogList.ItemsSource = null;
        DetailPanel.Visibility = Visibility.Collapsed;

        var accounts = new List<FilterOption> { new(loc["MaintLog.AllAccounts"], null) };
        if (!rootHistory)
        {
            accounts.AddRange((await service.GetAccountsAsync()).Select(a => new FilterOption(
                FormatAccount(a), a.UserId)));
        }
        CmbAccount.ItemsSource = accounts;
        CmbAccount.SelectedIndex = 0;

        CmbLevel.ItemsSource = new List<FilterOption>
        {
            new(loc["MaintLog.AllLevels"], null),
            new("Info", "Info"), new("Warning", "Warning"), new("Error", "Error"), new("Fatal", "Fatal")
        };
        CmbLevel.SelectedIndex = 0;

        var categories = new List<FilterOption> { new(loc["MaintLog.AllCategories"], null) };
        categories.AddRange((await service.GetCategoriesAsync()).Select(c => new FilterOption(c, c)));
        CmbCategory.ItemsSource = categories;
        CmbCategory.SelectedIndex = 0;

        SetPeriod(DateTime.Today.AddDays(-6), DateTime.Today);
        await SearchAsync();
    }

    private static string FormatAccount(LogAccountOption a)
    {
        var label = string.IsNullOrWhiteSpace(a.DisplayName) || a.DisplayName == a.Username
            ? a.Username
            : $"{a.Username} ({a.DisplayName})";
        return a.IsDeleted ? label + LocalizationService.Instance["MaintLog.DeletedTag"] : label;
    }

    // ═══════ 期間快選 ═══════

    private void SetPeriod(DateTime? from, DateTime? to)
    {
        DpFrom.SelectedDate = from;
        DpTo.SelectedDate = to;
    }

    private async void OnTodayClick(object sender, RoutedEventArgs e)
    {
        SetPeriod(DateTime.Today, DateTime.Today);
        await SearchAsync();
    }

    private async void OnLast7DaysClick(object sender, RoutedEventArgs e)
    {
        SetPeriod(DateTime.Today.AddDays(-6), DateTime.Today);
        await SearchAsync();
    }

    private async void OnLast30DaysClick(object sender, RoutedEventArgs e)
    {
        SetPeriod(DateTime.Today.AddDays(-29), DateTime.Today);
        await SearchAsync();
    }

    private async void OnAllTimeClick(object sender, RoutedEventArgs e)
    {
        SetPeriod(null, null);
        await SearchAsync();
    }

    // ═══════ 關鍵字（觸控鍵盤） ═══════

    private void OnKeywordClick(object sender, MouseButtonEventArgs e) => ShowKeyboard();

    private void OnKeywordTouch(object sender, TouchEventArgs e)
    {
        e.Handled = true;
        ShowKeyboard();
    }

    private void ShowKeyboard()
    {
        if (TouchKeyboard.Visibility == Visibility.Visible) return;
        TouchKeyboard.Show(false, TxtKeyword.Text,
            result => { TxtKeyword.Text = result.Trim(); },
            () => { },
            LocalizationService.Instance["MaintLog.Keyword"]);
    }

    // ═══════ 查詢 ═══════

    private async void OnSearchClick(object sender, RoutedEventArgs e) => await SearchAsync();

    private async Task SearchAsync()
    {
        if (_service == null || _searching) return;
        var loc = LocalizationService.Instance;

        var from = DpFrom.SelectedDate;
        var to = DpTo.SelectedDate;
        if (from != null && to != null && from > to) (from, to) = (to, from); // 起迄顛倒時自動對調
        SetPeriod(from, to);

        var query = new LogQuery
        {
            FromDate = from,
            ToDate = to,
            UserId = _rootHistory ? null : (CmbAccount.SelectedItem as FilterOption)?.Value as int?,
            Level = (CmbLevel.SelectedItem as FilterOption)?.Value as string,
            Category = (CmbCategory.SelectedItem as FilterOption)?.Value as string,
            Keyword = string.IsNullOrWhiteSpace(TxtKeyword.Text) ? null : TxtKeyword.Text
        };

        _searching = true;
        BtnSearch.IsEnabled = false;
        SummaryText.Text = loc["MaintLog.Searching"];
        WarningText.Visibility = Visibility.Collapsed;
        DetailPanel.Visibility = Visibility.Collapsed;
        try
        {
            var result = _rootHistory
                ? await _service.QueryRootHistoryAsync(query)
                : await _service.QueryAsync(query);
            ShowResult(result);
        }
        catch (Exception ex)
        {
            LogList.ItemsSource = null;
            SummaryText.Text = "";
            ShowWarning(ex.Message);
        }
        finally
        {
            _searching = false;
            BtnSearch.IsEnabled = true;
        }
    }

    private void ShowResult(LogQueryResult result)
    {
        var loc = LocalizationService.Instance;
        if (result.IsDenied)
        {
            LogList.ItemsSource = null;
            SummaryText.Text = "";
            ShowWarning(loc["AccountMgmt.ErrorPermission"]);
            return;
        }

        LogList.ItemsSource = result.Entries.Select(e => new LogRow(e)).ToList();
        if (result.Entries.Count > 0) LogList.ScrollIntoView(LogList.Items[0]);

        SummaryText.Text = result.Entries.Count == 0
            ? loc["MaintLog.NoResult"]
            : string.Format(loc["MaintLog.ResultSummary"], result.Entries.Count, result.ArchivesSearched);

        var warnings = new List<string>();
        if (result.Truncated)
            warnings.Add(string.Format(loc["MaintLog.ResultTruncated"], MaintenanceLogService.MaxResults));
        if (result.UnreadableSources.Count > 0)
            warnings.Add(string.Format(loc["MaintLog.Unreadable"], string.Join(", ", result.UnreadableSources)));
        if (warnings.Count > 0) ShowWarning(string.Join("\n", warnings));
    }

    private void ShowWarning(string text)
    {
        WarningText.Text = text;
        WarningText.Visibility = Visibility.Visible;
    }

    // ═══════ 明細 ═══════

    private void OnLogSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (LogList.SelectedItem is not LogRow row)
        {
            DetailPanel.Visibility = Visibility.Collapsed;
            return;
        }

        var ev = row.Entry;
        var sb = new StringBuilder();
        sb.AppendLine($"Time      : {ev.TimestampLocal}  (UTC {ev.Timestamp})");
        sb.AppendLine($"Level     : {ev.Level}    Code: {ev.ErrorId ?? "-"}    EventCode: {ev.EventCode ?? "-"}");
        sb.AppendLine($"Category  : {ev.Category}    Source: {ev.Source}");
        sb.AppendLine($"User      : {ev.UserName ?? "-"} (UserId {ev.UserId?.ToString() ?? "-"})");
        sb.AppendLine($"Message   : {ev.Message}");
        if (!string.IsNullOrEmpty(ev.Detail)) sb.AppendLine($"Detail    : {ev.Detail}");
        if (!string.IsNullOrEmpty(ev.ExceptionType)) sb.AppendLine($"Exception : {ev.ExceptionType}");
        if (!string.IsNullOrEmpty(ev.InnerException)) sb.AppendLine($"Inner     : {ev.InnerException}");
        if (!string.IsNullOrEmpty(ev.StackTrace)) sb.AppendLine($"StackTrace:\n{ev.StackTrace}");
        sb.Append($"Machine   : {ev.MachineName ?? "-"}    Version: {ev.AppVersion ?? "-"}    File: {ev.SourceFile}");
        DetailText.Text = sb.ToString();
        DetailPanel.Visibility = Visibility.Visible;
    }

    private void OnCloseDetailClick(object sender, RoutedEventArgs e)
    {
        LogList.SelectedItem = null;
        DetailPanel.Visibility = Visibility.Collapsed;
    }

    private void OnBackClick(object sender, RoutedEventArgs e)
    {
        TouchKeyboard.Visibility = Visibility.Collapsed;
        BackRequested?.Invoke(this, EventArgs.Empty);
    }
}

/// <summary>下拉選項（顯示文字＋篩選值；null 代表全部）</summary>
public sealed record FilterOption(string Label, object? Value);

/// <summary>事件列（顯示用；WPF 綁定需為 public 型別）</summary>
public sealed class LogRow
{
    public LogRow(LogEntry entry) => Entry = entry;

    public LogEntry Entry { get; }
    public string Time => Entry.TimestampLocal;
    public string Level => Entry.Level;
    public string Code => Entry.ErrorId ?? "";
    public string Category => Entry.Category;
    public string User => Entry.UserName ?? "";
    public string Message => Entry.Message;
}
