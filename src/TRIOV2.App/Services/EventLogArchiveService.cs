using System.Globalization;
using System.IO;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using TRIO2026.Core;
using TRIO2026.Core.Entities;
using TRIO2026.Data.Contexts;
using TRIO2026.Data.Extensions;

namespace TRIO2026.App.Services;

/// <summary>
/// 事件日誌歸檔服務 — 自動歸檔 + 備份搬移
///
/// 流程（App 啟動時 CheckAndArchiveAsync）：
///   1. 找出 active 的 system_event.db 中，早於「目前期間」的所有事件，
///      依 archive_interval（monthly／weekly／quarterly）逐期補做封存，不只上一期
///      （App 一段時間沒開也不會漏掉月份）。
///   2. 每一期：先寫入暫存檔 system_event_{期間}.tmp → 驗證筆數與來源相同 →
///      切回單一檔案模式（合併 WAL）並關閉連線 → 改名為 system_event_{期間}.db。
///      因此「封存檔存在」一定代表封存完整；中斷時只會留下暫存檔，下次啟動清除後重做。
///   3. 驗證通過才從 active 刪除該期事件（只刪已封存的 Id），全部完成後 VACUUM。
///   4. 封存檔建表與 active 共用 DatabaseInitializer.EnsureEventLogSchemaAsync，
///      並附 EventCodeDefinition 對照表（方便獨立分析）。
///   5. 備份搬移：依 backup_schedule_days，將封存檔搬到 Database_Backup/；
///      搬移前先合併 WAL，若仍有 -wal／-shm 一併搬移，不留下孤立檔案。
///
/// 2026-12-29 修正（使用者要求追查）：舊版封存檔缺少 EventCodeDefinition 表而失敗、
/// 失敗留下的空殼檔下次被當成已完成、只封存上一期、搬移時漏掉 -wal／-shm。
///
/// 製作者: Office of William
/// </summary>
public class EventLogArchiveService
{
    private readonly SystemSettingService _settings;

    /// <summary>暫存檔副檔名（不符合 system_event_*.db，Log 檢視與備份搬移都不會讀到）</summary>
    public const string TempExtension = ".tmp";

    public EventLogArchiveService(IServiceProvider serviceProvider, SystemSettingService settings)
    {
        _settings = settings;
    }

    private static string DatabaseDir => Path.GetDirectoryName(DatabaseInitializer.GetDatabasePath("system_event.db"))!;
    private static string ActivePath => DatabaseInitializer.GetDatabasePath("system_event.db");
    private static string BackupDir => Path.Combine(Path.GetDirectoryName(DatabaseDir)!, "Database_Backup");

    /// <summary>
    /// 啟動檢查 — 補做所有未封存的期間，再判斷是否需要備份搬移
    /// </summary>
    public async Task<ArchiveRunResult> CheckAndArchiveAsync()
    {
        Console.WriteLine("[EventLogArchive] 開始檢查歸檔狀態...");
        var result = new ArchiveRunResult();

        try
        {
            var interval = _settings.ArchiveInterval;
            var current = GetPeriod(DateTime.Now, interval);
            CleanupTempFiles();

            var oldest = await GetOldestTimestampBeforeAsync(ToUtcKey(current.Start));
            if (oldest == null)
            {
                Console.WriteLine($"[EventLogArchive] 沒有早於 {current.Label} 的事件，無需歸檔");
            }
            else
            {
                var period = GetPeriod(oldest.Value.LocalDateTime, interval);
                while (period.Start < current.Start)
                {
                    try
                    {
                        var count = await ArchivePeriodAsync(period);
                        if (count > 0) result.Archived.Add((period.Label, count));
                    }
                    catch (Exception ex)
                    {
                        result.Failed.Add(period.Label);
                        Console.WriteLine($"[EventLogArchive] ❌ 期間 {period.Label} 歸檔失敗: {ex.Message}");
                        EventLogService.Instance?.LogException("System", "EventLogArchive", ex,
                            ErrorCodes.EventLogWriteFailure, $"事件日誌歸檔失敗: {period.Label}（事件仍保留在 active DB）");
                    }
                    period = GetPeriod(period.End, interval);
                }

                if (result.Archived.Count > 0)
                    await VacuumActiveAsync();
            }

            if (result.Failed.Count == 0)
                _settings.SetLiveString("EventLog", "last_archive_date", DateTime.Now.ToString("yyyy-MM-dd"));

            result.MovedToBackup = await CheckAndBackupAsync();
        }
        catch (Exception ex)
        {
            result.Failed.Add("*");
            Console.WriteLine($"[EventLogArchive] ❌ 歸檔失敗: {ex.Message}");
            EventLogService.Instance?.LogException("System", "EventLogArchive", ex,
                ErrorCodes.EventLogWriteFailure, "歸檔程序失敗");
        }

        return result;
    }

    // ═══════════════════════════════════════
    // 期間計算
    // ═══════════════════════════════════════

    /// <summary>
    /// 取得包含指定本機時間的期間：Start 含、End 不含。
    /// monthly → yyyyMM；quarterly → 季首月 yyyyMM_Q；weekly → 週一日期 yyyyMMdd_week
    /// </summary>
    public static ArchivePeriod GetPeriod(DateTime local, string interval)
    {
        var d = local.Date;
        switch (interval)
        {
            case "weekly":
                var monday = d.AddDays(-(((int)d.DayOfWeek + 6) % 7));
                return new ArchivePeriod(monday, monday.AddDays(7), $"{monday:yyyyMMdd}_week");
            case "quarterly":
                var q = new DateTime(d.Year, (d.Month - 1) / 3 * 3 + 1, 1);
                return new ArchivePeriod(q, q.AddMonths(3), $"{q:yyyyMM}_Q");
            default:
                var m = new DateTime(d.Year, d.Month, 1);
                return new ArchivePeriod(m, m.AddMonths(1), $"{m:yyyyMM}");
        }
    }

    /// <summary>本機時間 → 與 Timestamp（ISO8601 UTC）可直接比較的字串</summary>
    private static string ToUtcKey(DateTime local)
        => new DateTimeOffset(DateTime.SpecifyKind(local, DateTimeKind.Local)).ToUniversalTime()
            .ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture);

    private static async Task<DateTimeOffset?> GetOldestTimestampBeforeAsync(string beforeKey)
    {
        if (!File.Exists(ActivePath)) return null;
        await using var conn = new SqliteConnection($"Data Source={ActivePath}");
        await conn.OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT MIN(Timestamp) FROM SystemEvent WHERE Timestamp < $before";
        cmd.Parameters.AddWithValue("$before", beforeKey);
        var value = await cmd.ExecuteScalarAsync() as string;
        return DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var ts)
            ? ts : null;
    }

    // ═══════════════════════════════════════
    // 封存單一期間
    // ═══════════════════════════════════════

    private static EventLogDbContext OpenActive()
        => new(new DbContextOptionsBuilder<EventLogDbContext>().UseSqlite($"Data Source={ActivePath}").Options);

    /// <summary>
    /// 封存一個期間，回傳封存筆數（沒有事件時為 0）。任何一步失敗都不會刪除 active 的事件。
    /// </summary>
    private static async Task<int> ArchivePeriodAsync(ArchivePeriod period)
    {
        var startKey = ToUtcKey(period.Start);
        var endKey = ToUtcKey(period.End);

        // 1. 讀取待歸檔事件與對照表
        List<SystemEvent> events;
        List<EventCodeDefinition> defs;
        using (var db = OpenActive())
        {
            events = await db.SystemEvents.AsNoTracking()
                .Where(e => string.Compare(e.Timestamp, startKey) >= 0 && string.Compare(e.Timestamp, endKey) < 0)
                .OrderBy(e => e.Id)
                .ToListAsync();
            defs = await db.EventCodeDefinitions.AsNoTracking().ToListAsync();
        }

        if (events.Count == 0)
        {
            Console.WriteLine($"[EventLogArchive] 期間 {period.Label} 無事件");
            return 0;
        }

        // 2. 寫入暫存檔並驗證
        var finalPath = GetAvailableArchivePath(period.Label);
        var tempPath = Path.ChangeExtension(finalPath, TempExtension);
        DeleteWithSidecars(tempPath);
        try
        {
            var options = new DbContextOptionsBuilder<EventLogDbContext>()
                .UseSqlite($"Data Source={tempPath};Pooling=False")
                .Options;
            using (var archiveDb = new EventLogDbContext(options))
            {
                await DatabaseInitializer.EnsureEventLogSchemaAsync(archiveDb);

                archiveDb.EventCodeDefinitions.AddRange(defs.Select(d => new EventCodeDefinition
                {
                    Code = d.Code,
                    Category = d.Category,
                    Severity = d.Severity,
                    Title = d.Title,
                    Description = d.Description,
                    Resolution = d.Resolution,
                    UserMessageKey = d.UserMessageKey,
                    UserMessageFallback = d.UserMessageFallback
                }));
                archiveDb.SystemEvents.AddRange(events.Select(e => new SystemEvent
                {
                    Timestamp = e.Timestamp,
                    TimestampLocal = e.TimestampLocal,
                    CorrelationId = e.CorrelationId,
                    ErrorId = e.ErrorId,
                    Level = e.Level,
                    Category = e.Category,
                    Source = e.Source,
                    EventCode = e.EventCode,
                    Message = e.Message,
                    Detail = e.Detail,
                    ExceptionType = e.ExceptionType,
                    StackTrace = e.StackTrace,
                    InnerException = e.InnerException,
                    UserId = e.UserId,
                    UserName = e.UserName,
                    SessionId = e.SessionId,
                    Tags = e.Tags,
                    MachineName = e.MachineName,
                    AppVersion = e.AppVersion
                }));
                await archiveDb.SaveChangesAsync();

                var written = await archiveDb.SystemEvents.CountAsync();
                if (written != events.Count)
                    throw new InvalidOperationException($"封存筆數不符：來源 {events.Count}、封存檔 {written}");

                // 單一檔案模式：合併 WAL，改名或搬移時不會遺漏 -wal／-shm
                await archiveDb.Database.ExecuteSqlRawAsync("PRAGMA journal_mode = DELETE;");
            }

            File.Move(tempPath, finalPath);
        }
        catch
        {
            DeleteWithSidecars(tempPath);
            throw;
        }

        // 3. 驗證通過，才從 active 刪除已封存的事件
        var ids = events.Select(e => e.Id).ToList();
        int deleted = 0;
        using (var db = OpenActive())
        {
            foreach (var chunk in ids.Chunk(500))
                deleted += await db.SystemEvents.Where(e => chunk.Contains(e.Id)).ExecuteDeleteAsync();
        }

        Console.WriteLine($"[EventLogArchive] ✅ {period.Label}: 已封存 {events.Count} 筆 → {Path.GetFileName(finalPath)}（active 刪除 {deleted} 筆）");
        EventLogService.Instance?.LogInfo("System", "EventLogArchive", null,
            $"事件日誌歸檔完成: {period.Label}", $"Count={events.Count}, File={Path.GetFileName(finalPath)}");
        return events.Count;
    }

    /// <summary>
    /// 封存檔路徑：Database/ 或 Database_Backup/ 已有同名檔時（例如同一期間在封存後又出現事件），
    /// 改用 _2、_3… 避免覆蓋既有封存
    /// </summary>
    private static string GetAvailableArchivePath(string label)
    {
        for (var n = 1; ; n++)
        {
            var name = n == 1 ? $"system_event_{label}.db" : $"system_event_{label}_{n}.db";
            if (!File.Exists(Path.Combine(DatabaseDir, name)) && !File.Exists(Path.Combine(BackupDir, name)))
                return Path.Combine(DatabaseDir, name);
        }
    }

    private static async Task VacuumActiveAsync()
    {
        using var db = OpenActive();
        await db.Database.ExecuteSqlRawAsync("VACUUM;");
    }

    /// <summary>清除上次中斷留下的暫存檔</summary>
    private static void CleanupTempFiles()
    {
        foreach (var tmp in Directory.GetFiles(DatabaseDir, "system_event_*" + TempExtension))
        {
            Console.WriteLine($"[EventLogArchive] 清除中斷留下的暫存檔: {Path.GetFileName(tmp)}");
            DeleteWithSidecars(tmp);
        }
    }

    private static void DeleteWithSidecars(string path)
    {
        foreach (var f in new[] { path, path + "-wal", path + "-shm", path + "-journal" })
            if (File.Exists(f)) File.Delete(f);
    }

    // ═══════════════════════════════════════
    // 備份搬移
    // ═══════════════════════════════════════

    /// <summary>
    /// 檢查並執行備份搬移（封存檔 → Database_Backup/），回傳搬移檔案數
    /// </summary>
    private async Task<int> CheckAndBackupAsync()
    {
        var lastBackup = _settings.LastBackupDate;
        var scheduleDays = _settings.BackupScheduleDays;
        var now = DateTime.Now.Date;

        if (lastBackup != null && (now - lastBackup.Value).TotalDays < scheduleDays)
        {
            Console.WriteLine($"[EventLogArchive] 備份搬移：距上次 {(now - lastBackup.Value).TotalDays:F0} 天，" +
                              $"排程 {scheduleDays} 天，尚未到期");
            return 0;
        }

        var archiveFiles = Directory.GetFiles(DatabaseDir, "system_event_*.db")
            .Where(f => f.EndsWith(".db", StringComparison.OrdinalIgnoreCase)
                        && !Path.GetFileName(f).Equals("system_event.db", StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (archiveFiles.Count == 0)
        {
            Console.WriteLine("[EventLogArchive] 無歸檔檔案需要搬移");
            return 0;
        }

        Directory.CreateDirectory(BackupDir);
        SqliteConnection.ClearAllPools();

        var movedCount = 0;
        foreach (var file in archiveFiles)
        {
            var destPath = Path.Combine(BackupDir, Path.GetFileName(file));
            if (File.Exists(destPath))
            {
                Console.WriteLine($"[EventLogArchive] 備份已存在，跳過: {Path.GetFileName(file)}");
                continue;
            }

            try
            {
                await MergeWalAsync(file);
                File.Move(file, destPath);
                foreach (var ext in new[] { "-wal", "-shm" })
                    if (File.Exists(file + ext)) File.Move(file + ext, destPath + ext, true);
                movedCount++;
                Console.WriteLine($"[EventLogArchive] 已搬移: {Path.GetFileName(file)} → Database_Backup/");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[EventLogArchive] 搬移失敗 {Path.GetFileName(file)}: {ex.Message}");
                EventLogService.Instance?.LogException("System", "EventLogArchive", ex,
                    ErrorCodes.EventLogWriteFailure, $"封存檔搬移失敗: {Path.GetFileName(file)}");
            }
        }

        if (movedCount > 0)
        {
            _settings.SetLiveString("EventLog", "last_backup_date", now.ToString("yyyy-MM-dd"));
            Console.WriteLine($"[EventLogArchive] ✅ 備份搬移完成: {movedCount} 個檔案");
            EventLogService.Instance?.LogInfo("System", "EventLogArchive",
                null, $"備份搬移完成: {movedCount} 個歸檔檔案已搬移至 Database_Backup/");
        }
        return movedCount;
    }

    /// <summary>有 -wal 時先合併回主檔並切回單一檔案模式</summary>
    private static async Task MergeWalAsync(string file)
    {
        if (!File.Exists(file + "-wal")) return;
        await using (var conn = new SqliteConnection($"Data Source={file};Pooling=False"))
        {
            await conn.OpenAsync();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "PRAGMA wal_checkpoint(TRUNCATE); PRAGMA journal_mode = DELETE;";
            await cmd.ExecuteNonQueryAsync();
        }
    }
}

/// <summary>封存期間（Start 含、End 不含，本機時間）</summary>
public sealed record ArchivePeriod(DateTime Start, DateTime End, string Label);

/// <summary>一次啟動檢查的結果（供測試與診斷）</summary>
public sealed class ArchiveRunResult
{
    public List<(string Label, int Count)> Archived { get; } = new();
    public List<string> Failed { get; } = new();
    public int MovedToBackup { get; set; }
}
