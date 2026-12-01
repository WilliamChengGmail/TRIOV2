using System.IO;
using System.Text;
using System.Threading.Channels;

namespace TRIOV2.ResourceSimulator.Core;

/// <summary>
/// 背景 CSV 寫入器：取樣執行緒只做 O(1) 的入列，實際磁碟 I/O 由專屬背景執行緒處理。
/// 每個目標檔案於工作階段期間維持單一開啟的 StreamWriter (FileShare.Read，可邊錄邊讀)，
/// 每隔 <see cref="FlushInterval"/> 或停止時才 Flush，避免每批重新開關檔造成防毒掃描／磁碟延遲阻塞取樣。
/// </summary>
public sealed class BackgroundCsvWriter : IDisposable
{
    private static readonly TimeSpan FlushInterval = TimeSpan.FromSeconds(5);
    private static readonly Encoding Utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

    private readonly Channel<(string Path, string Text)> _channel =
        Channel.CreateUnbounded<(string, string)>(new UnboundedChannelOptions { SingleReader = true });
    private readonly Dictionary<string, StreamWriter> _writers = new(StringComparer.OrdinalIgnoreCase);
    private readonly Thread _thread;
    private readonly string _name;

    public BackgroundCsvWriter(string name)
    {
        _name = name;
        _thread = new Thread(WriterLoop)
        {
            IsBackground = true,
            Name = $"CsvWriter:{name}",
            Priority = ThreadPriority.BelowNormal
        };
        _thread.Start();
    }

    /// <summary>
    /// 將一行 (不含換行) 排入指定檔案的寫入佇列；從不阻塞。
    /// </summary>
    public void EnqueueLine(string path, string line) => _channel.Writer.TryWrite((path, line + Environment.NewLine));

    /// <summary>
    /// 將一段原始文字 (自行包含換行) 排入指定檔案的寫入佇列；從不阻塞。
    /// </summary>
    public void EnqueueText(string path, string text) => _channel.Writer.TryWrite((path, text));

    /// <summary>
    /// 停止接收新資料，等待佇列全部寫入並關閉所有檔案。
    /// </summary>
    public void Complete(TimeSpan? timeout = null)
    {
        _channel.Writer.TryComplete();
        if (!_thread.Join(timeout ?? TimeSpan.FromSeconds(30)))
        {
            System.Diagnostics.Debug.WriteLine($"[BackgroundCsvWriter:{_name}] Complete timed out; pending data may be incomplete.");
        }
    }

    public void Dispose() => Complete();

    private void WriterLoop()
    {
        var reader = _channel.Reader;
        var lastFlush = DateTime.UtcNow;
        bool dirty = false;
        Task<bool>? waitTask = null;

        try
        {
            while (true)
            {
                // 等待資料，但最多等到下一次 Flush 時間點 (同一時間只保留一個等待中的 WaitToReadAsync)
                waitTask ??= reader.WaitToReadAsync().AsTask();
                TimeSpan untilFlush = FlushInterval - (DateTime.UtcNow - lastFlush);
                if (untilFlush > TimeSpan.Zero)
                {
                    waitTask.Wait(untilFlush);
                }

                if (waitTask.IsCompleted)
                {
                    if (!waitTask.Result) break; // Channel 已完成且已讀空
                    waitTask = null;
                }

                while (reader.TryRead(out var item))
                {
                    try
                    {
                        GetWriter(item.Path).Write(item.Text);
                        dirty = true;
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"[BackgroundCsvWriter:{_name}] Write '{item.Path}' error: {ex.Message}");
                    }
                }

                if (dirty && DateTime.UtcNow - lastFlush >= FlushInterval)
                {
                    FlushAll();
                    dirty = false;
                    lastFlush = DateTime.UtcNow;
                }
                else if (!dirty)
                {
                    lastFlush = DateTime.UtcNow;
                }
            }
        }
        finally
        {
            foreach (var w in _writers.Values)
            {
                try { w.Dispose(); } catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"[BackgroundCsvWriter:{_name}] Close error: {ex.Message}"); }
            }
            _writers.Clear();
        }
    }

    private StreamWriter GetWriter(string path)
    {
        if (!_writers.TryGetValue(path, out var writer))
        {
            var fs = new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete, 64 * 1024);
            writer = new StreamWriter(fs, Utf8NoBom, 64 * 1024) { NewLine = Environment.NewLine };
            _writers[path] = writer;
        }
        return writer;
    }

    private void FlushAll()
    {
        foreach (var kv in _writers)
        {
            try { kv.Value.Flush(); }
            catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"[BackgroundCsvWriter:{_name}] Flush '{kv.Key}' error: {ex.Message}"); }
        }
    }
}
