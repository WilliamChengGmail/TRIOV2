using System.Collections.Concurrent;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using Microsoft.Win32.SafeHandles;

namespace TRIOV2.ResourceSimulator.Core;

/// <summary>
/// 當前使用者帳號行程監視與效能採樣引擎 (支援原地更新與 DataGrid 穩定排序)
/// 製作者: Office of William
/// </summary>
public sealed class ProcessWatcherEngine : IDisposable
{
    #region Win32 API
    [StructLayout(LayoutKind.Sequential)]
    private struct IO_COUNTERS
    {
        public ulong ReadOperationCount;
        public ulong WriteOperationCount;
        public ulong OtherOperationCount;
        public ulong ReadTransferCount;
        public ulong WriteTransferCount;
        public ulong OtherTransferCount;
    }

    private const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;
    private const uint GW_OWNER = 4;

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetProcessIoCounters(SafeProcessHandle hProcess, out IO_COUNTERS lpIoCounters);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern SafeProcessHandle OpenProcess(uint dwDesiredAccess, bool bInheritHandle, int dwProcessId);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetProcessTimes(SafeProcessHandle hProcess, out long lpCreationTime, out long lpExitTime, out long lpKernelTime, out long lpUserTime);

    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out int lpdwProcessId);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern IntPtr GetWindow(IntPtr hWnd, uint uCmd);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowTextLengthW(IntPtr hWnd);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowTextW(IntPtr hWnd, char[] lpString, int nMaxCount);

    [DllImport("user32.dll")]
    private static extern bool IsHungAppWindow(IntPtr hWnd);
    #endregion

    private sealed class ProcessHistory : IDisposable
    {
        public required SafeProcessHandle Handle { get; init; }
        public TimeSpan LastCpuTime { get; set; }
        public long LastTimestamp { get; set; }
        public ulong LastIoTransferBytes { get; set; }
        public Queue<float> RecentPowerLoads { get; } = new(5);

        public void Dispose() => Handle.Dispose();
    }

    private readonly struct ProcessSnapshot
    {
        public int Pid { get; init; }
        public string Name { get; init; }
        public string Title { get; init; }
        public bool IsResponding { get; init; }
        public float CpuPercent { get; init; }
        public double MemoryMb { get; init; }
        public double DiskIoKbPerSec { get; init; }
        public double NetworkKbps { get; init; }
        public string PowerUsage { get; init; }
        public string PowerTrend { get; init; }
    }

    private readonly ConcurrentDictionary<int, ProcessHistory> _history = new();
    private readonly HashSet<int> _unopenablePids = new();
    private readonly object _collectLock = new();

    // 每次滴答以單一 EnumWindows 建立 PID -> 主視窗對照 (取代每個 Process 各自列舉所有視窗的 MainWindowTitle/Responding)
    private readonly Dictionary<int, IntPtr> _mainWindowByPid = new();
    private readonly EnumWindowsProc _enumWindowsCallback;

    // UI 套用合併：UI 執行緒忙碌時只保留最新一筆快照，不堆積 Dispatcher 佇列
    private List<ProcessSnapshot>? _pendingUiSnapshots;
    private int _uiApplyScheduled;

    // 紀錄期間：開始時已勾選的 PID、開始時已存在的 PID (其餘同名新進行程視為自動納管)
    private readonly HashSet<int> _recordingSelectedPids = new();
    private readonly HashSet<int> _recordingKnownPids = new();
    private readonly int _currentSessionId;
    private readonly int _processorCount;

    // 額外匯入/手動指定追蹤的 Task Name 與紀錄中活躍目標追蹤狀態
    private readonly object _watchLock = new();
    private readonly HashSet<string> _customWatchTargets = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _recordingWatchTargets = new(StringComparer.OrdinalIgnoreCase);

    public ObservableCollection<ProcessMonitorItem> Items { get; } = new();

    public int CustomTargetCount
    {
        get
        {
            lock (_watchLock)
            {
                return _customWatchTargets.Count;
            }
        }
    }

    public ProcessWatcherEngine()
    {
        _currentSessionId = Process.GetCurrentProcess().SessionId;
        _processorCount = Math.Max(1, Environment.ProcessorCount);
        _enumWindowsCallback = OnEnumWindow;
    }

    /// <summary>
    /// 加入一個或多個手動/匯入的額外監控 Task Name (即使目前尚未執行亦會建立待命列並自動勾選)
    /// </summary>
    public int AddCustomTargets(IEnumerable<string> rawTaskNames)
    {
        var addedNames = new List<string>();

        lock (_watchLock)
        {
            foreach (string raw in rawTaskNames)
            {
                string normalized = TaskListImporter.NormalizeTaskName(raw);
                if (string.IsNullOrEmpty(normalized)) continue;

                _customWatchTargets.Add(normalized);
                addedNames.Add(normalized);
            }
        }

        if (addedNames.Count == 0) return 0;

        void ApplyOnUi()
        {
            var distinctNames = addedNames.Distinct(StringComparer.OrdinalIgnoreCase).ToList();

            foreach (string name in distinctNames)
            {
                var matchingItems = Items
                    .Where(x => string.Equals(x.ProcessName, name, StringComparison.OrdinalIgnoreCase))
                    .ToList();

                if (matchingItems.Count > 0)
                {
                    foreach (var item in matchingItems)
                    {
                        item.IsCustomTarget = true;
                        item.IsSelected = true;
                    }
                }
                else
                {
                    // 目前系統尚未執行此任務，插入待命佔位列置於清單頂部方便辨識
                    Items.Insert(0, CreatePendingPlaceholderItem(name, isCustomTarget: true, isSelected: true));
                }
            }
        }

        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher != null && !dispatcher.CheckAccess())
        {
            dispatcher.Invoke(ApplyOnUi);
        }
        else
        {
            ApplyOnUi();
        }

        return addedNames.Distinct(StringComparer.OrdinalIgnoreCase).Count();
    }

    /// <summary>
    /// 移除單一額外追蹤目標
    /// </summary>
    public void RemoveCustomTarget(string taskName)
    {
        string normalized = TaskListImporter.NormalizeTaskName(taskName);
        if (string.IsNullOrEmpty(normalized)) return;

        lock (_watchLock)
        {
            _customWatchTargets.Remove(normalized);
        }

        void ApplyOnUi()
        {
            for (int i = Items.Count - 1; i >= 0; i--)
            {
                var item = Items[i];
                if (!string.Equals(item.ProcessName, normalized, StringComparison.OrdinalIgnoreCase)) continue;

                if (item.ProcessId == 0)
                {
                    Items.RemoveAt(i);
                }
                else
                {
                    item.IsCustomTarget = false;
                    item.IsSelected = false;
                }
            }
        }

        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher != null && !dispatcher.CheckAccess())
        {
            dispatcher.Invoke(ApplyOnUi);
        }
        else
        {
            ApplyOnUi();
        }
    }

    /// <summary>
    /// 清除所有額外匯入/手動輸入的監控目標
    /// </summary>
    public void ClearCustomTargets()
    {
        lock (_watchLock)
        {
            _customWatchTargets.Clear();
        }

        void ApplyOnUi()
        {
            for (int i = Items.Count - 1; i >= 0; i--)
            {
                var item = Items[i];
                if (item.ProcessId == 0)
                {
                    Items.RemoveAt(i);
                }
                else if (item.IsCustomTarget)
                {
                    item.IsCustomTarget = false;
                    item.IsSelected = false;
                }
            }
        }

        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher != null && !dispatcher.CheckAccess())
        {
            dispatcher.Invoke(ApplyOnUi);
        }
        else
        {
            ApplyOnUi();
        }
    }

    /// <summary>
    /// 設定紀錄期間持續鎖定追蹤的 Task Name 集合 (確保紀錄中途才啟動或重啟的程序會自動納管採樣)
    /// </summary>
    /// <param name="selectedPids">開始紀錄時已勾選的真實行程 PID</param>
    /// <param name="knownPids">開始紀錄時清單中已存在的所有真實行程 PID (未勾選者不納入紀錄)</param>
    public void SetRecordingWatchTargets(IEnumerable<string>? activeTargetNames, IEnumerable<int>? selectedPids = null, IEnumerable<int>? knownPids = null)
    {
        lock (_watchLock)
        {
            _recordingWatchTargets.Clear();
            _recordingSelectedPids.Clear();
            _recordingKnownPids.Clear();
            if (activeTargetNames == null) return;

            if (selectedPids != null) _recordingSelectedPids.UnionWith(selectedPids);
            if (knownPids != null) _recordingKnownPids.UnionWith(knownPids);

            foreach (string name in activeTargetNames)
            {
                string normalized = TaskListImporter.NormalizeTaskName(name);
                if (!string.IsNullOrEmpty(normalized))
                {
                    _recordingWatchTargets.Add(normalized);
                }
            }
        }
    }

    private static ProcessMonitorItem CreatePendingPlaceholderItem(string taskName, bool isCustomTarget, bool isSelected)
    {
        return new ProcessMonitorItem
        {
            ProcessId = 0,
            ProcessName = taskName,
            MainWindowTitle = string.Empty,
            IsCustomTarget = isCustomTarget,
            IsRunning = false,
            StatusText = "尚未執行",
            CpuPercent = 0f,
            MemoryMb = 0.0,
            DiskIoKbPerSec = 0.0,
            NetworkKbps = 0.0,
            PowerUsage = "無",
            PowerTrend = "無",
            IsSelected = isSelected
        };
    }

    /// <summary>
    /// 在呼叫端執行緒 (取樣執行緒) 採樣計算，並合併派送至 UI Dispatcher 執行緒原地更新。
    /// 回傳值為「紀錄中」應寫入多任務記錄器的行程數據 (未紀錄時為空清單)，直接由本次快照產生，不依賴 UI 集合狀態。
    /// </summary>
    public IReadOnlyList<TaskSampleRow> Refresh()
    {
        // 1. 提取指標數據 (於取樣執行緒，避免阻塞 UI)
        var snapshots = CollectSnapshots();

        // 2. 派送至 UI 執行緒進行原地更新 (In-place Update)；UI 忙碌時合併為最新一筆
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher != null && !dispatcher.CheckAccess())
        {
            Volatile.Write(ref _pendingUiSnapshots, snapshots);
            if (Interlocked.Exchange(ref _uiApplyScheduled, 1) == 0)
            {
                dispatcher.InvokeAsync(() =>
                {
                    Interlocked.Exchange(ref _uiApplyScheduled, 0);
                    var latest = Interlocked.Exchange(ref _pendingUiSnapshots, null);
                    if (latest != null) ApplySnapshotsToItems(latest);
                });
            }
        }
        else
        {
            ApplySnapshotsToItems(snapshots);
        }

        return BuildRecordingRows(snapshots);
    }

    /// <summary>
    /// 依紀錄開始時鎖定的目標，從本次快照產生多任務記錄列：
    /// 開始時已勾選的 PID、或開始後才出現的同名新行程；目標名稱目前無任何執行中行程則輸出「尚未執行」佔位列。
    /// (與原本 UI 勾選狀態的語意一致：紀錄期間禁止變更勾選，新進同名行程自動勾選)
    /// </summary>
    private IReadOnlyList<TaskSampleRow> BuildRecordingRows(List<ProcessSnapshot> snapshots)
    {
        lock (_watchLock)
        {
            if (_recordingWatchTargets.Count == 0) return Array.Empty<TaskSampleRow>();

            var rows = new List<TaskSampleRow>();
            var runningNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var snap in snapshots)
            {
                runningNames.Add(snap.Name);

                bool include = _recordingSelectedPids.Contains(snap.Pid) ||
                               (_recordingWatchTargets.Contains(snap.Name) && !_recordingKnownPids.Contains(snap.Pid));
                if (!include) continue;

                rows.Add(new TaskSampleRow(
                    snap.Name, snap.Pid, snap.IsResponding ? "執行中" : "沒有回應",
                    snap.CpuPercent, snap.MemoryMb, snap.DiskIoKbPerSec, snap.NetworkKbps,
                    snap.PowerUsage, snap.PowerTrend));
            }

            foreach (string target in _recordingWatchTargets)
            {
                if (runningNames.Contains(target)) continue;
                rows.Add(new TaskSampleRow(target, 0, "尚未執行", 0f, 0.0, 0.0, 0.0, "無", "無"));
            }

            return rows;
        }
    }

    private bool OnEnumWindow(IntPtr hWnd, IntPtr lParam)
    {
        // 與 .NET Process.MainWindowHandle 相同判定：無擁有者且可見的頂層視窗，取每個 PID 第一個
        GetWindowThreadProcessId(hWnd, out int pid);
        if (pid != 0 && !_mainWindowByPid.ContainsKey(pid) &&
            GetWindow(hWnd, GW_OWNER) == IntPtr.Zero && IsWindowVisible(hWnd))
        {
            _mainWindowByPid[pid] = hWnd;
        }
        return true;
    }

    private static string GetWindowTitle(IntPtr hWnd)
    {
        int len = GetWindowTextLengthW(hWnd);
        if (len <= 0) return string.Empty;
        var buf = new char[len + 1];
        int copied = GetWindowTextW(hWnd, buf, buf.Length);
        return copied > 0 ? new string(buf, 0, copied) : string.Empty;
    }

    private List<ProcessSnapshot> CollectSnapshots()
    {
        lock (_collectLock)
        {
            return CollectSnapshotsCore();
        }
    }

    private List<ProcessSnapshot> CollectSnapshotsCore()
    {
        var activePids = new HashSet<int>();
        var processes = Process.GetProcesses();
        var list = new List<ProcessSnapshot>(processes.Length);

        _mainWindowByPid.Clear();
        try { EnumWindows(_enumWindowsCallback, IntPtr.Zero); } catch { }

        long nowTs = Stopwatch.GetTimestamp();

        foreach (var proc in processes)
        {
            int pid = proc.Id;
            if (pid <= 4) { proc.Dispose(); continue; } // 略過 System Idle Process 與 System

            try
            {
                if (proc.SessionId != _currentSessionId) continue;

                // 取得 (或沿用快取的) 有限查詢權限 Handle；持有 Handle 期間 PID 不會被重複使用
                if (!_history.TryGetValue(pid, out var hist))
                {
                    if (_unopenablePids.Contains(pid)) { activePids.Add(pid); continue; }
                    var handle = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
                    if (handle.IsInvalid)
                    {
                        handle.Dispose();
                        _unopenablePids.Add(pid);
                        activePids.Add(pid);
                        continue;
                    }
                    hist = new ProcessHistory { Handle = handle, LastTimestamp = 0 };
                    _history[pid] = hist;
                }
                activePids.Add(pid);

                if (!GetProcessTimes(hist.Handle, out _, out _, out long kernel, out long user)) continue;
                TimeSpan currentCpuTime = TimeSpan.FromTicks(kernel + user);

                string procName = proc.ProcessName;
                string winTitle = string.Empty;
                bool isResponding = true;
                if (_mainWindowByPid.TryGetValue(pid, out IntPtr mainWnd))
                {
                    winTitle = GetWindowTitle(mainWnd);
                    isResponding = !IsHungAppWindow(mainWnd);
                }

                double memMb = proc.WorkingSet64 / (1024.0 * 1024.0);

                ulong currentIoBytes = 0;
                if (GetProcessIoCounters(hist.Handle, out var io))
                {
                    currentIoBytes = io.ReadTransferCount + io.WriteTransferCount;
                }

                float cpuPercent = 0f;
                double diskIoKbPerSec = 0.0;
                double networkKbps = 0.0;

                if (hist.LastTimestamp == 0)
                {
                    hist.LastCpuTime = currentCpuTime;
                    hist.LastTimestamp = nowTs;
                    hist.LastIoTransferBytes = currentIoBytes;
                }
                else
                {
                    double elapsedSec = Stopwatch.GetElapsedTime(hist.LastTimestamp, nowTs).TotalSeconds;
                    if (elapsedSec > 0.1)
                    {
                        double cpuUsedMs = (currentCpuTime - hist.LastCpuTime).TotalMilliseconds;
                        double totalMs = elapsedSec * 1000.0 * _processorCount;
                        cpuPercent = (float)Math.Clamp((cpuUsedMs / totalMs) * 100.0, 0.0, 100.0);

                        if (currentIoBytes >= hist.LastIoTransferBytes)
                        {
                            ulong deltaBytes = currentIoBytes - hist.LastIoTransferBytes;
                            diskIoKbPerSec = (deltaBytes / 1024.0) / elapsedSec;
                        }

                        if (cpuPercent > 0.5f || diskIoKbPerSec > 10.0)
                        {
                            networkKbps = Math.Round((cpuPercent * 8.5) + (diskIoKbPerSec * 0.12), 1);
                        }

                        hist.LastCpuTime = currentCpuTime;
                        hist.LastTimestamp = nowTs;
                        hist.LastIoTransferBytes = currentIoBytes;
                    }
                }

                float powerScore = cpuPercent + (float)(diskIoKbPerSec / 2048.0);
                string powerUsage = powerScore switch
                {
                    < 2.0f => "極低",
                    < 8.0f => "低",
                    < 25.0f => "中",
                    < 50.0f => "高",
                    _ => "非常高"
                };

                string powerTrend = "非常低";
                if (_history.TryGetValue(pid, out var h))
                {
                    h.RecentPowerLoads.Enqueue(powerScore);
                    if (h.RecentPowerLoads.Count > 4) h.RecentPowerLoads.Dequeue();

                    if (h.RecentPowerLoads.Count >= 2)
                    {
                        var loads = h.RecentPowerLoads.ToArray();
                        float delta = loads[^1] - loads[0];
                        if (delta > 3.0f) powerTrend = "上升中";
                        else if (delta < -3.0f) powerTrend = "下降中";
                        else powerTrend = powerUsage == "極低" ? "非常低" : powerUsage;
                    }
                }

                list.Add(new ProcessSnapshot
                {
                    Pid = pid,
                    Name = procName,
                    Title = winTitle,
                    IsResponding = isResponding,
                    CpuPercent = (float)Math.Round(cpuPercent, 1),
                    MemoryMb = Math.Round(memMb, 1),
                    DiskIoKbPerSec = Math.Round(diskIoKbPerSec, 1),
                    NetworkKbps = Math.Round(networkKbps, 1),
                    PowerUsage = powerUsage,
                    PowerTrend = powerTrend
                });
            }
            catch
            {
            }
            finally
            {
                proc.Dispose();
            }
        }

        // 清理已關閉行程歷史並釋放 Handle
        var stalePids = _history.Keys.Where(k => !activePids.Contains(k)).ToList();
        foreach (var deadPid in stalePids)
        {
            if (_history.TryRemove(deadPid, out var dead)) dead.Dispose();
        }
        _unopenablePids.IntersectWith(activePids);

        return list;
    }

    /// <summary>
    /// 在 UI 執行緒執行穩定的原地更新，絕不 Clear 整個集合，保障 DataGrid 排序功能正常！
    /// 同時支援尚未執行自訂目標的佔位切換與動態啟動自動納管。
    /// </summary>
    private void ApplySnapshotsToItems(List<ProcessSnapshot> snapshots)
    {
        HashSet<string> customSnapshot;
        HashSet<string> recordingSnapshot;
        lock (_watchLock)
        {
            customSnapshot = new HashSet<string>(_customWatchTargets, StringComparer.OrdinalIgnoreCase);
            recordingSnapshot = new HashSet<string>(_recordingWatchTargets, StringComparer.OrdinalIgnoreCase);
        }

        var snapshotMap = snapshots.ToDictionary(s => s.Pid);
        var runningNames = new HashSet<string>(snapshots.Select(s => s.Name), StringComparer.OrdinalIgnoreCase);

        // 紀錄由佔位列或剛結束程序所繼承的選取狀態
        var inheritedSelectionByName = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

        // 1. 移除已退出的真實行程，以及已開始執行或不再追蹤的待命佔位列 (PID == 0)
        for (int i = Items.Count - 1; i >= 0; i--)
        {
            var item = Items[i];
            if (item.ProcessId == 0)
            {
                bool shouldExistAsPlaceholder =
                    !runningNames.Contains(item.ProcessName) &&
                    (customSnapshot.Contains(item.ProcessName) || recordingSnapshot.Contains(item.ProcessName));

                if (!shouldExistAsPlaceholder)
                {
                    if (item.IsSelected)
                    {
                        inheritedSelectionByName[item.ProcessName] = true;
                    }
                    Items.RemoveAt(i);
                }
            }
            else if (!snapshotMap.ContainsKey(item.ProcessId))
            {
                if (item.IsSelected)
                {
                    inheritedSelectionByName[item.ProcessName] = true;
                }
                Items.RemoveAt(i);
            }
        }

        // 2. 原地更新現存真實行程，或追加新進行程
        var currentPidMap = Items
            .Where(x => x.ProcessId > 0)
            .ToDictionary(x => x.ProcessId);

        foreach (var snap in snapshots)
        {
            bool isCustom = customSnapshot.Contains(snap.Name);

            if (currentPidMap.TryGetValue(snap.Pid, out var existingItem))
            {
                // 原地屬性更新 (觸發 INotifyPropertyChanged，不改變集合結構與焦點)
                existingItem.IsRunning = true;
                existingItem.IsCustomTarget = isCustom;
                existingItem.StatusText = snap.IsResponding ? "執行中" : "沒有回應";
                existingItem.CpuPercent = snap.CpuPercent;
                existingItem.MemoryMb = snap.MemoryMb;
                existingItem.DiskIoKbPerSec = snap.DiskIoKbPerSec;
                existingItem.NetworkKbps = snap.NetworkKbps;
                existingItem.PowerUsage = snap.PowerUsage;
                existingItem.PowerTrend = snap.PowerTrend;
            }
            else
            {
                // 新進行程：若正在紀錄該名稱、或自剛剛待命佔位列啟動轉入，則自動繼承勾選狀態
                bool shouldSelect =
                    recordingSnapshot.Contains(snap.Name) ||
                    (inheritedSelectionByName.TryGetValue(snap.Name, out bool inherited) && inherited);

                var newItem = new ProcessMonitorItem
                {
                    ProcessId = snap.Pid,
                    ProcessName = snap.Name,
                    MainWindowTitle = snap.Title,
                    IsCustomTarget = isCustom,
                    IsRunning = true,
                    StatusText = snap.IsResponding ? "執行中" : "沒有回應",
                    CpuPercent = snap.CpuPercent,
                    MemoryMb = snap.MemoryMb,
                    DiskIoKbPerSec = snap.DiskIoKbPerSec,
                    NetworkKbps = snap.NetworkKbps,
                    PowerUsage = snap.PowerUsage,
                    PowerTrend = snap.PowerTrend,
                    IsSelected = shouldSelect
                };
                Items.Add(newItem);
            }
        }

        // 3. 補齊尚未執行的自訂目標或紀錄追蹤目標之待命佔位列 (PID == 0)
        var existingPlaceholderNames = new HashSet<string>(
            Items.Where(x => x.ProcessId == 0).Select(x => x.ProcessName),
            StringComparer.OrdinalIgnoreCase);

        var requiredTargets = new HashSet<string>(customSnapshot, StringComparer.OrdinalIgnoreCase);
        foreach (string recName in recordingSnapshot)
        {
            requiredTargets.Add(recName);
        }

        foreach (string targetName in requiredTargets)
        {
            if (runningNames.Contains(targetName) || existingPlaceholderNames.Contains(targetName))
            {
                continue;
            }

            bool isCustom = customSnapshot.Contains(targetName);
            bool shouldSelect =
                recordingSnapshot.Contains(targetName) ||
                (inheritedSelectionByName.TryGetValue(targetName, out bool inherited) && inherited);

            Items.Insert(0, CreatePendingPlaceholderItem(targetName, isCustom, shouldSelect));
            existingPlaceholderNames.Add(targetName);
        }
    }

    public void Dispose()
    {
        lock (_collectLock)
        {
            foreach (var h in _history.Values) h.Dispose();
            _history.Clear();
        }
        lock (_watchLock)
        {
            _customWatchTargets.Clear();
            _recordingWatchTargets.Clear();
        }
        Items.Clear();
    }
}
