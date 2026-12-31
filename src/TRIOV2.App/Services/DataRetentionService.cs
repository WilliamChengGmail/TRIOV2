using System.Globalization;
using System.IO;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TRIO2026.Core;
using TRIO2026.Core.Interfaces;
using TRIO2026.Core.Security;
using TRIO2026.Data.Contexts;
using TRIO2026.Data.Extensions;

namespace TRIO2026.App.Services;

/// <summary>
/// 實驗 Data 保存期限：90 天自動刪除（SRS FR-DATA-001／002／004／005、§13）
///
/// 規則（使用者 2026-12-31 定案）：
///   - 起算日：TestRecord.StartTime 的本地日期；「產生日期 + 91 天」當天起刪除
///     （例：1/1 產生 → 保留到 4/1，4/2 起刪除）。
///   - 永久保存：安裝初始 Admin（main.db User.IsInstallationAdmin = 1）執行的實驗不刪；
///     依帳號判斷，不論日後角色轉移、降級或帳號刪除。
///   - StartTime 無法解析的紀錄不刪，寫入 WRN-1008。
///   - 實體刪除：明確刪除 SampleResult、ReportSnapshot 再刪 TestRecord（不依賴 FK 連動），
///     報告檔只刪 App 資料夾內的檔案（外部位置如 USB 不動），完成後 VACUUM，不留可復原的殘頁。
///   - 刪除紀錄：每批（最多 500 筆）寫入 INF-1007，含 RunId 清單與刪除基準日。
///   - 時機：App 啟動時一次；執行中每小時檢查，日期變更才再執行。實驗進行中跳過，下次再處理。
///
/// 製作者: Office of William
/// </summary>
public class DataRetentionService : IDisposable
{
    /// <summary>每批刪除筆數上限</summary>
    public const int BatchSize = 500;

    private static readonly string[] StartTimeFormats =
    {
        "yyyy-MM-ddTHH:mm:ss", "yyyy-MM-ddTHH:mm:ss.FFFFFFF", "yyyy-MM-dd HH:mm:ss",
        "yyyy-MM-dd HH:mm:ss.FFFFFFF", "yyyy/MM/dd HH:mm:ss", "yyyy-MM-dd", "yyyy/MM/dd",
    };

    private static readonly string[] ZonedFormats =
    {
        "yyyy-MM-ddTHH:mm:ssK", "yyyy-MM-ddTHH:mm:ss.FFFFFFFK",
    };

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IRunExecutionService _runExecution;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly string _appRoot;
    private Timer? _timer;
    private DateTime? _lastCompletedDate;

    public DataRetentionService(IServiceScopeFactory scopeFactory, IRunExecutionService runExecution)
        : this(scopeFactory, runExecution, DefaultAppRoot)
    {
    }

    /// <param name="appRoot">App 資料夾；報告檔只有位於此資料夾內才會一併刪除</param>
    public DataRetentionService(IServiceScopeFactory scopeFactory, IRunExecutionService runExecution, string appRoot)
    {
        _scopeFactory = scopeFactory;
        _runExecution = runExecution;
        _appRoot = Path.GetFullPath(appRoot);
    }

    // ═══════════════════════════════════════
    // 日期規則
    // ═══════════════════════════════════════

    /// <summary>解析 StartTime 為本地日期時間；無法解析回傳 null</summary>
    public static DateTime? ParseStartTime(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var s = value.Trim();
        if (DateTime.TryParseExact(s, StartTimeFormats, CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeLocal, out var local))
            return local;
        // 帶時區（Z 或 +08:00）的 ISO 字串轉為本地時間
        if (DateTimeOffset.TryParseExact(s, ZonedFormats, CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var dto))
            return dto.LocalDateTime;
        return null;
    }

    /// <summary>刪除日：產生日期 + (保存天數 + 1) 天</summary>
    public static DateTime GetDeleteDate(DateTime startTime)
        => startTime.Date.AddDays(SecurityPolicy.DataRetentionDays + 1);

    /// <summary>指定日期當天是否已到刪除日</summary>
    public static bool IsExpired(DateTime startTime, DateTime today)
        => today.Date >= GetDeleteDate(startTime);

    // ═══════════════════════════════════════
    // 排程
    // ═══════════════════════════════════════

    /// <summary>啟動每小時檢查；當天已完成就不再執行</summary>
    public void StartSchedule()
    {
        _timer ??= new Timer(_ => _ = RunIfDueAsync(), null, TimeSpan.FromHours(1), TimeSpan.FromHours(1));
    }

    /// <summary>當天尚未完成才執行（排程呼叫）</summary>
    public async Task RunIfDueAsync()
    {
        if (_lastCompletedDate == DateTime.Now.Date) return;
        try { await RunAsync(); }
        catch (Exception ex) { Console.WriteLine($"[DataRetention] 排程執行失敗: {ex.Message}"); }
    }

    // ═══════════════════════════════════════
    // 執行
    // ═══════════════════════════════════════

    /// <summary>執行一次保存期限檢查與刪除</summary>
    /// <param name="now">基準時間（本地）；預設為現在，測試可指定</param>
    public async Task<DataRetentionResult> RunAsync(DateTime? now = null)
    {
        var today = (now ?? DateTime.Now).Date;
        var result = new DataRetentionResult { Today = today };

        if (!await _gate.WaitAsync(0))
        {
            result.SkippedReason = "already running";
            return result;
        }
        try
        {
            if (IsRunInProgress())
            {
                result.SkippedReason = "run in progress";
                Console.WriteLine("[DataRetention] 實驗進行中，跳過本次檢查");
                return result;
            }

            using var scope = _scopeFactory.CreateScope();
            var mainDb = scope.ServiceProvider.GetRequiredService<AppMainDbContext>();
            var dataDb = scope.ServiceProvider.GetRequiredService<DataDbContext>();

            // 永久保存的帳號：讀不到就整批中止（無法確認保護對象時不刪任何資料）
            var protectedIds = await mainDb.Users.AsNoTracking()
                .Where(u => u.IsInstallationAdmin == 1)
                .Select(u => u.Id)
                .ToListAsync();
            result.ProtectedUserIds = protectedIds;

            var rows = await dataDb.TestRecords.AsNoTracking()
                .Select(r => new { r.Id, r.RunId, r.StartTime, r.OperatorUserId })
                .ToListAsync();

            var expired = new List<(int Id, string RunId)>();
            foreach (var r in rows)
            {
                if (r.OperatorUserId is int uid && protectedIds.Contains(uid))
                {
                    result.ProtectedCount++;
                    continue;
                }
                var start = ParseStartTime(r.StartTime);
                if (start == null)
                {
                    result.Unparseable.Add(r.RunId);
                    continue;
                }
                if (IsExpired(start.Value, today)) expired.Add((r.Id, r.RunId));
            }

            if (result.Unparseable.Count > 0)
            {
                EventLogService.Instance?.LogWarning("Data", nameof(DataRetentionService),
                    ErrorCodes.DataRetentionUnparseable,
                    $"Data retention skipped {result.Unparseable.Count} record(s): StartTime unparseable",
                    $"RunIds={string.Join(";", result.Unparseable)}");
            }

            var cutoff = today.AddDays(-(SecurityPolicy.DataRetentionDays + 1));
            foreach (var chunk in expired.Chunk(BatchSize))
            {
                var files = await DeleteTestRecordsAsync(dataDb, chunk.Select(c => c.Id).ToList());
                foreach (var path in files)
                {
                    if (TryDeleteOwnedFile(_appRoot, path)) result.FilesDeleted++;
                    else result.FilesKept++;
                }

                result.DeletedRunIds.AddRange(chunk.Select(c => c.RunId));
                EventLogService.Instance?.LogInfo("Data", nameof(DataRetentionService),
                    ErrorCodes.DataRetentionDeleted,
                    $"Data retention deleted {chunk.Length} record(s) older than {SecurityPolicy.DataRetentionDays} days",
                    $"Today={today:yyyy-MM-dd}, DeleteIfStartBefore={cutoff.AddDays(1):yyyy-MM-dd}, " +
                    $"RunIds={string.Join(";", chunk.Select(c => c.RunId))}");
            }

            if (result.DeletedRunIds.Count > 0)
            {
                // 清除已刪除資料殘留的資料頁（FR-DATA-005 不可由一般 UI 復原）
                dataDb.Database.CloseConnection();
                await dataDb.Database.ExecuteSqlRawAsync("VACUUM");
                Console.WriteLine($"[DataRetention] 已刪除 {result.DeletedRunIds.Count} 筆過期 Data");
            }

            _lastCompletedDate = today;
            result.Completed = true;
            return result;
        }
        catch (Exception ex)
        {
            result.Error = ex.Message;
            EventLogService.Instance?.LogWarning("Data", nameof(DataRetentionService),
                ErrorCodes.DataRetentionFailed, "Data retention failed", DescribeException(ex));
            Console.WriteLine($"[DataRetention] 失敗: {ex.Message}");
            return result;
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>
    /// 實體刪除指定的 TestRecord 與其 SampleResult、ReportSnapshot（單一交易，不依賴 FK 連動）。
    /// 回傳被刪除報告所記錄的檔案路徑（非空白），由呼叫端決定是否刪除檔案。
    /// 共用於保存期限刪除與完成出廠。呼叫端負責分批（建議每批不超過 <see cref="BatchSize"/>）。
    /// </summary>
    public static async Task<List<string>> DeleteTestRecordsAsync(DataDbContext dataDb, IReadOnlyCollection<int> ids)
    {
        if (ids.Count == 0) return new();
        var files = await dataDb.ReportSnapshots.AsNoTracking()
            .Where(s => ids.Contains(s.TestRecordId))
            .Select(s => new { s.ExcelFilePath, s.PdfFilePath })
            .ToListAsync();

        await using (var tx = await dataDb.Database.BeginTransactionAsync())
        {
            await dataDb.SampleResults.Where(s => ids.Contains(s.TestRecordId)).ExecuteDeleteAsync();
            await dataDb.ReportSnapshots.Where(s => ids.Contains(s.TestRecordId)).ExecuteDeleteAsync();
            await dataDb.TestRecords.Where(r => ids.Contains(r.Id)).ExecuteDeleteAsync();
            await tx.CommitAsync();
        }

        return files.SelectMany(f => new[] { f.ExcelFilePath, f.PdfFilePath })
            .Where(f => !string.IsNullOrWhiteSpace(f))
            .Select(f => f!)
            .ToList();
    }

    /// <summary>App 資料夾（data.db 所在 Database 資料夾的上一層）；報告檔只有位於此資料夾內才會刪除</summary>
    public static string DefaultAppRoot
        => Path.GetDirectoryName(Path.GetDirectoryName(DatabaseInitializer.GetDatabasePath("data.db"))!)!;

    private bool IsRunInProgress()
        => _runExecution.Current.State is not (RunExecutionState.Idle
            or RunExecutionState.Completed or RunExecutionState.Stopped);

    /// <summary>刪除位於 App 資料夾內的報告檔；外部位置或不存在回傳 false</summary>
    public static bool TryDeleteOwnedFile(string appRoot, string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return false;
        try
        {
            appRoot = Path.GetFullPath(appRoot);
            var full = Path.GetFullPath(Path.IsPathRooted(path) ? path : Path.Combine(appRoot, path));
            var root = appRoot.EndsWith(Path.DirectorySeparatorChar) ? appRoot : appRoot + Path.DirectorySeparatorChar;
            if (!full.StartsWith(root, StringComparison.OrdinalIgnoreCase) || !File.Exists(full)) return false;
            File.Delete(full);
            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[DataRetention] 報告檔刪除失敗 {path}: {ex.Message}");
            return false;
        }
    }

    private static string DescribeException(Exception ex)
    {
        var parts = new List<string>();
        for (Exception? current = ex; current != null; current = current.InnerException)
        {
            var code = current is SqliteException sqlite ? $" (SqliteErrorCode={sqlite.SqliteErrorCode})" : "";
            parts.Add($"{current.GetType().Name}: {current.Message}{code}");
        }
        return string.Join(" → ", parts);
    }

    public void Dispose()
    {
        _timer?.Dispose();
        _gate.Dispose();
    }
}

/// <summary>一次保存期限檢查的結果</summary>
public sealed class DataRetentionResult
{
    public DateTime Today { get; init; }
    public bool Completed { get; set; }
    public string? SkippedReason { get; set; }
    public string? Error { get; set; }
    public List<int> ProtectedUserIds { get; set; } = new();
    public int ProtectedCount { get; set; }
    public List<string> DeletedRunIds { get; } = new();
    public List<string> Unparseable { get; } = new();
    public int FilesDeleted { get; set; }
    public int FilesKept { get; set; }
}
