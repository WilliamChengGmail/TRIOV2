using System.Diagnostics;
using System.Runtime.InteropServices;

namespace TRIOV2.ResourceSimulator.Core;

/// <summary>
/// 系統效能即時採樣快照
/// </summary>
public record SystemPerformanceSnapshot(
    DateTime Timestamp,
    float TotalCpuPercent,
    float SimulatorCpuPercent,
    float RemainingCpuPercent,
    float TotalMemoryGb,
    float UsedMemoryGb,
    float AvailableMemoryGb,
    float MemoryUsagePercent,
    float SimulatorMemoryMb
);

/// <summary>
/// 系統效能採樣器 (精準 1Hz 採樣，使用 Win32 原生 API，CPU 開銷趨近於 0)
/// 取樣於專屬執行緒執行，每次滴答對齊牆鐘每秒的 .500 時刻 (遠離秒邊界，避免秒數截斷後出現重複/跳號)，
/// 並以「排程時間點」作為樣本時間戳記；若單次處理逾時跨秒，立即於當秒補取一次 (不會批次補發累積的滴答)。
/// 製作者: Office of William
/// </summary>
public sealed class SystemPerformanceSampler : IDisposable
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct MEMORYSTATUSEX
    {
        public uint dwLength;
        public uint dwMemoryLoad;
        public ulong ullTotalPhys;
        public ulong ullAvailPhys;
        public ulong ullTotalPageFile;
        public ulong ullAvailPageFile;
        public ulong ullTotalVirtual;
        public ulong ullAvailVirtual;
        public ulong ullAvailExtendedVirtual;

        public static MEMORYSTATUSEX Create()
        {
            return new MEMORYSTATUSEX { dwLength = (uint)Marshal.SizeOf<MEMORYSTATUSEX>() };
        }
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetSystemTimes(out long lpIdleTime, out long lpKernelTime, out long lpUserTime);

    private readonly PerformanceRingBuffer _cpuHistory = new(60);
    private readonly PerformanceRingBuffer _memoryHistory = new(60);

    private long _lastIdleTime;
    private long _lastKernelTime;
    private long _lastUserTime;

    private readonly Process _currentProcess;
    private TimeSpan _lastProcessCpuTime;
    private readonly Stopwatch _processStopwatch = new();
    private readonly int _processorCount;

    private static readonly TimeSpan TickPhase = TimeSpan.FromMilliseconds(500);

    private readonly Thread _samplingThread;
    private readonly ManualResetEventSlim _stopEvent = new(false);
    private readonly object _syncLock = new();

    public event Action<SystemPerformanceSnapshot>? SnapshotUpdated;

    public PerformanceRingBuffer CpuHistory => _cpuHistory;
    public PerformanceRingBuffer MemoryHistory => _memoryHistory;

    public SystemPerformanceSampler()
    {
        _currentProcess = Process.GetCurrentProcess();
        _processorCount = Environment.ProcessorCount;

        // 初始化第一次時間基準
        GetSystemTimes(out _lastIdleTime, out _lastKernelTime, out _lastUserTime);
        _lastProcessCpuTime = _currentProcess.TotalProcessorTime;
        _processStopwatch.Start();

        // 建立專屬 1Hz 取樣執行緒 (不受執行緒集區飢餓、UI 或磁碟 I/O 影響)
        _samplingThread = new Thread(SamplingLoop)
        {
            IsBackground = true,
            Name = "PerfSampler-1Hz",
            Priority = ThreadPriority.AboveNormal
        };
        _samplingThread.Start();
    }

    /// <summary>
    /// 計算下一個「整秒 + TickPhase」的排程時間點 (本地時間)，必定晚於 now。
    /// </summary>
    internal static DateTime NextTickAfter(DateTime now)
    {
        DateTime candidate = new DateTime(now.Ticks - (now.Ticks % TimeSpan.TicksPerSecond), now.Kind) + TickPhase;
        while (candidate <= now) candidate = candidate.AddSeconds(1);
        return candidate;
    }

    private void SamplingLoop()
    {
        // 首次取樣至少間隔約 1 秒，讓 CPU 差值計算有足夠基準
        DateTime next = NextTickAfter(DateTime.Now.AddMilliseconds(900));

        while (true)
        {
            TimeSpan wait = next - DateTime.Now;
            if (wait > TimeSpan.Zero && _stopEvent.Wait(wait)) return;
            if (_stopEvent.IsSet) return;

            // Sleep 解析度約 15.6ms，可能略早醒來；補足剩餘的毫秒
            while (DateTime.Now < next)
            {
                Thread.Sleep(1);
            }

            DateTime stamp = next;
            OnSampleTick(stamp);

            // 正常情況：下一個整秒 + TickPhase。
            // 若本次處理逾時 (例如被短暫阻塞) 已跨入下一秒，該秒尚未取樣 → 立即補取樣並以實際時間標記，
            // 不重複、不批次補發；只有連續阻塞超過一整秒才會留下真實的空檔。
            DateTime now = DateTime.Now;
            long stampSecond = stamp.Ticks / TimeSpan.TicksPerSecond;
            long nowSecond = now.Ticks / TimeSpan.TicksPerSecond;
            next = nowSecond > stampSecond
                ? now
                : new DateTime((nowSecond + 1) * TimeSpan.TicksPerSecond, now.Kind) + TickPhase;
        }
    }

    private void OnSampleTick(DateTime scheduledTime)
    {
        lock (_syncLock)
        {
            var snapshot = CaptureSnapshot(scheduledTime);
            _cpuHistory.Enqueue(snapshot.TotalCpuPercent);
            _memoryHistory.Enqueue(snapshot.MemoryUsagePercent);

            try
            {
                SnapshotUpdated?.Invoke(snapshot);
            }
            catch
            {
                // 忽略 UI 派送例外
            }
        }
    }

    public SystemPerformanceSnapshot CaptureSnapshot(DateTime? timestamp = null)
    {
        // 1. 計算全系統 CPU 佔用率 (Task Manager 精準算式)
        float totalCpu = 0f;
        if (GetSystemTimes(out long idleTime, out long kernelTime, out long userTime))
        {
            long deltaIdle = idleTime - _lastIdleTime;
            long deltaKernel = kernelTime - _lastKernelTime;
            long deltaUser = userTime - _lastUserTime;

            long sysTotal = deltaKernel + deltaUser;
            if (sysTotal > 0)
            {
                totalCpu = Math.Clamp((float)(sysTotal - deltaIdle) * 100f / sysTotal, 0f, 100f);
            }

            _lastIdleTime = idleTime;
            _lastKernelTime = kernelTime;
            _lastUserTime = userTime;
        }

        // 2. 計算本模擬器行程 CPU 佔用率
        _currentProcess.Refresh();
        TimeSpan currentProcessCpuTime = _currentProcess.TotalProcessorTime;
        double elapsedSeconds = _processStopwatch.Elapsed.TotalSeconds;
        _processStopwatch.Restart();

        float simulatorCpu = 0f;
        if (elapsedSeconds > 0.05)
        {
            double cpuUsedSeconds = (currentProcessCpuTime - _lastProcessCpuTime).TotalSeconds;
            simulatorCpu = Math.Clamp((float)(cpuUsedSeconds / (elapsedSeconds * _processorCount) * 100.0), 0f, 100f);
            _lastProcessCpuTime = currentProcessCpuTime;
        }

        float remainingCpu = Math.Max(0f, 100f - totalCpu);

        // 3. 採樣實體記憶體狀態 (Win32 GlobalMemoryStatusEx)
        float totalMemGb = 16f;
        float usedMemGb = 8f;
        float availMemGb = 8f;
        float memUsagePercent = 50f;

        var memStatus = MEMORYSTATUSEX.Create();
        if (GlobalMemoryStatusEx(ref memStatus))
        {
            totalMemGb = (float)(memStatus.ullTotalPhys / (1024.0 * 1024.0 * 1024.0));
            availMemGb = (float)(memStatus.ullAvailPhys / (1024.0 * 1024.0 * 1024.0));
            usedMemGb = totalMemGb - availMemGb;
            memUsagePercent = (float)memStatus.dwMemoryLoad;
        }

        float simulatorMemoryMb = (float)(_currentProcess.WorkingSet64 / (1024.0 * 1024.0));

        return new SystemPerformanceSnapshot(
            Timestamp: timestamp ?? DateTime.Now,
            TotalCpuPercent: (float)Math.Round(totalCpu, 1),
            SimulatorCpuPercent: (float)Math.Round(simulatorCpu, 1),
            RemainingCpuPercent: (float)Math.Round(remainingCpu, 1),
            TotalMemoryGb: (float)Math.Round(totalMemGb, 1),
            UsedMemoryGb: (float)Math.Round(usedMemGb, 1),
            AvailableMemoryGb: (float)Math.Round(availMemGb, 1),
            MemoryUsagePercent: (float)Math.Round(memUsagePercent, 1),
            SimulatorMemoryMb: (float)Math.Round(simulatorMemoryMb, 1)
        );
    }

    public void Dispose()
    {
        _stopEvent.Set();
        _samplingThread.Join(TimeSpan.FromSeconds(3));
        _currentProcess.Dispose();
        _stopEvent.Dispose();
    }
}

