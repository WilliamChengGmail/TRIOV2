using System.IO;
using System.Text.RegularExpressions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TRIO2026.Core.Entities;
using TRIO2026.Data.Contexts;
using TRIO2026.Data.Extensions;

namespace TRIO2026.App.Services;

/// <summary>
/// 維護用 Log 與系統設定檢視服務（Root 第二階段 2B；SRS FR-ROOT-005、FR-ROOT-006）
///
/// 功能：
///   - 系統事件紀錄查詢（Service／Root）：依期間、帳號、等級、分類、關鍵字篩選，
///     同時搜尋 active 的 system_event.db 與封存檔 system_event_{期間}.db
///     （Database/ 與 Database_Backup/ 兩處）。封存檔一律唯讀開啟，讀不到的檔案略過並回報。
///   - Root 歷程查詢（僅 Root）：Root 帳號的登入、登出、維護操作，以及以 Root 帳號名稱嘗試登入的紀錄。
///   - 系統設定唯讀檢視（Service／Root）：列出 system_config.db 的 SystemSetting，不提供修改。
///
/// 規則：
///   - Service 看不到 Root 的歷程（Root 稽核紀錄只給 Root 看），帳號清單也不列 Root。
///   - 實驗 Data 不在這裡處理；事件紀錄屬系統層級資訊，Service／Root 可查看。
///   - 每次最多回傳 MaxResults 筆（新到舊），超過時回報 Truncated，請使用者縮小範圍。
///
/// 製作者: Office of William
/// </summary>
public class MaintenanceLogService
{
    private readonly AppMainDbContext _db;
    private readonly AccessControlService _access;
    private readonly IServiceProvider _serviceProvider;

    /// <summary>單次查詢最多回傳筆數</summary>
    public const int MaxResults = 500;

    /// <summary>active 事件 DB 檔名</summary>
    public const string ActiveSourceName = "system_event.db";

    /// <summary>值需遮蔽的設定鍵（防禦性處理；目前設定表沒有密碼類資料）</summary>
    private static readonly string[] SensitiveKeyWords = { "password", "secret", "token", "hash", "credential" };

    private static readonly Regex ArchiveNamePattern = new(@"^system_event_.+\.db$", RegexOptions.IgnoreCase);

    public MaintenanceLogService(AppMainDbContext db, AccessControlService access, IServiceProvider serviceProvider)
    {
        _db = db;
        _access = access;
        _serviceProvider = serviceProvider;
    }

    // ═══════════════════════════════════════
    // 帳號清單（篩選用）
    // ═══════════════════════════════════════

    /// <summary>
    /// 篩選用的帳號清單（含已刪除帳號，方便追查）。Service 不列 Root；非 Service／Root 回傳空清單。
    /// </summary>
    public async Task<List<LogAccountOption>> GetAccountsAsync()
    {
        if (!_access.IsMaintenanceRole) return new();
        _db.ChangeTracker.Clear();
        var isRoot = _access.IsRoot;
        var users = await _db.Users.AsNoTracking()
            .Where(u => isRoot || u.RoleLevel != 4)
            .OrderBy(u => u.IsDeleted).ThenBy(u => u.Username)
            .Select(u => new { u.Id, u.Username, u.DisplayName, u.IsDeleted, u.RoleLevel })
            .ToListAsync();
        return users.Select(u => new LogAccountOption(u.Id, u.Username, u.DisplayName, u.IsDeleted == 1, u.RoleLevel)).ToList();
    }

    // ═══════════════════════════════════════
    // 事件查詢
    // ═══════════════════════════════════════

    /// <summary>系統事件紀錄查詢（Service／Root）</summary>
    public Task<LogQueryResult> QueryAsync(LogQuery query)
    {
        if (!_access.TryDemandMaintenanceRole("QueryEventLog", out _))
            return Task.FromResult(LogQueryResult.Denied);
        return RunQueryAsync(query, rootHistory: false);
    }

    /// <summary>Root 歷程查詢（僅 Root）：忽略帳號篩選，只列 Root 相關紀錄</summary>
    public Task<LogQueryResult> QueryRootHistoryAsync(LogQuery query)
    {
        if (!_access.TryDemandRoot("QueryRootHistory", out _))
            return Task.FromResult(LogQueryResult.Denied);
        return RunQueryAsync(query, rootHistory: true);
    }

    private async Task<LogQueryResult> RunQueryAsync(LogQuery query, bool rootHistory)
    {
        _db.ChangeTracker.Clear();
        var roots = await _db.Users.AsNoTracking()
            .Where(u => u.RoleLevel == 4)
            .Select(u => new { u.Id, u.Username })
            .ToListAsync();
        var rootIds = roots.Select(r => r.Id).ToList();
        var rootNames = roots.Select(r => r.Username).ToList();

        var sql = BuildSql(query, rootHistory, excludeRoot: !rootHistory && !_access.IsRoot,
            rootIds, rootNames, out var parameters);

        var entries = new List<LogEntry>();
        var unreadable = new List<string>();
        var archivesSearched = 0;

        foreach (var (path, label) in GetSources())
        {
            var isActive = label == ActiveSourceName;
            try
            {
                entries.AddRange(await ReadSourceAsync(path, label, sql, parameters));
                if (!isActive) archivesSearched++;
            }
            catch (Exception ex)
            {
                unreadable.Add(label);
                Console.WriteLine($"[MaintenanceLog] 無法讀取 {label}: {ex.Message}");
            }
        }

        // 封存與清理之間若中斷，同一事件可能同時存在 active 與封存檔，依內容去除重複
        var merged = entries
            .GroupBy(e => (e.Timestamp, e.Source, e.Message, e.UserId))
            .Select(g => g.First())
            .OrderByDescending(e => e.Timestamp, StringComparer.Ordinal)
            .ToList();

        var truncated = merged.Count > MaxResults;
        return new LogQueryResult(false, merged.Take(MaxResults).ToList(), truncated, archivesSearched, unreadable);
    }

    /// <summary>
    /// 組出各來源共用的 SELECT。時間以 Timestamp（ISO8601 UTC）比較：期間依本機日期換算成 UTC，
    /// 結束日含當天整天。每個來源取 MaxResults + 1 筆，合併後才能判斷是否超過上限。
    /// </summary>
    private static string BuildSql(LogQuery query, bool rootHistory, bool excludeRoot,
        List<int> rootIds, List<string> rootNames, out List<(string Name, object Value)> parameters)
    {
        parameters = new();
        var where = new List<string>();

        if (query.FromDate is DateTime from)
        {
            where.Add("Timestamp >= $from");
            parameters.Add(("$from", ToUtcIso(from.Date)));
        }
        if (query.ToDate is DateTime to)
        {
            where.Add("Timestamp < $to");
            parameters.Add(("$to", ToUtcIso(to.Date.AddDays(1))));
        }
        if (!string.IsNullOrEmpty(query.Level))
        {
            where.Add("Level = $level");
            parameters.Add(("$level", query.Level));
        }
        if (!string.IsNullOrEmpty(query.Category))
        {
            where.Add("Category = $category");
            parameters.Add(("$category", query.Category));
        }
        if (!string.IsNullOrWhiteSpace(query.Keyword))
        {
            where.Add("(Message LIKE $kw ESCAPE '\\' OR Detail LIKE $kw ESCAPE '\\' OR ErrorId LIKE $kw ESCAPE '\\' "
                      + "OR EventCode LIKE $kw ESCAPE '\\' OR Source LIKE $kw ESCAPE '\\' OR UserName LIKE $kw ESCAPE '\\')");
            parameters.Add(("$kw", "%" + EscapeLike(query.Keyword.Trim()) + "%"));
        }

        // Root 相關：Root 執行的事件，或以 Root 帳號名稱嘗試登入（登入失敗時 UserId 為空，名稱在 Detail）
        var rootCondition = BuildRootCondition(rootIds, rootNames, parameters);

        if (rootHistory)
        {
            where.Add(rootCondition ?? "0");
        }
        else
        {
            if (query.UserId is int userId)
            {
                where.Add("UserId = $userId");
                parameters.Add(("$userId", userId));
            }
            if (excludeRoot && rootCondition != null)
                where.Add($"NOT {rootCondition}");
        }

        var whereSql = where.Count == 0 ? "" : " WHERE " + string.Join(" AND ", where);
        return "SELECT Timestamp, TimestampLocal, Level, Category, Source, ErrorId, EventCode, Message, Detail, "
               + "ExceptionType, StackTrace, InnerException, UserId, UserName, MachineName, AppVersion "
               + $"FROM SystemEvent{whereSql} ORDER BY Timestamp DESC LIMIT {MaxResults + 1}";
    }

    private static string? BuildRootCondition(List<int> rootIds, List<string> rootNames,
        List<(string Name, object Value)> parameters)
    {
        var parts = new List<string>();
        if (rootIds.Count > 0)
            parts.Add($"UserId IN ({string.Join(",", rootIds)})");
        for (var i = 0; i < rootNames.Count; i++)
        {
            parts.Add($"(Detail = $rn{i} OR Detail LIKE $rnp{i} ESCAPE '\\')");
            parameters.Add(($"$rn{i}", $"Username={rootNames[i]}"));
            parameters.Add(($"$rnp{i}", $"Username={EscapeLike(rootNames[i])},%"));
        }
        // UserId、Detail 可能為 NULL：以 COALESCE 收斂成 0／1，避免 NOT NULL 把一般事件也排除
        return parts.Count == 0 ? null : "COALESCE(" + string.Join(" OR ", parts) + ", 0)";
    }

    private static string ToUtcIso(DateTime localDate)
        => new DateTimeOffset(DateTime.SpecifyKind(localDate, DateTimeKind.Local)).ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ss");

    private static string EscapeLike(string s)
        => s.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");

    private static async Task<List<LogEntry>> ReadSourceAsync(string path, string label, string sql,
        List<(string Name, object Value)> parameters)
    {
        var list = new List<LogEntry>();
        await using var conn = new SqliteConnection($"Data Source={path};Mode=ReadOnly");
        await conn.OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        foreach (var (name, value) in parameters)
            cmd.Parameters.AddWithValue(name, value);

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(new LogEntry(
                Timestamp: GetString(reader, 0) ?? "",
                TimestampLocal: GetString(reader, 1) ?? "",
                Level: GetString(reader, 2) ?? "",
                Category: GetString(reader, 3) ?? "",
                Source: GetString(reader, 4) ?? "",
                ErrorId: GetString(reader, 5),
                EventCode: GetString(reader, 6),
                Message: GetString(reader, 7) ?? "",
                Detail: GetString(reader, 8),
                ExceptionType: GetString(reader, 9),
                StackTrace: GetString(reader, 10),
                InnerException: GetString(reader, 11),
                UserId: reader.IsDBNull(12) ? null : reader.GetInt32(12),
                UserName: GetString(reader, 13),
                MachineName: GetString(reader, 14),
                AppVersion: GetString(reader, 15),
                SourceFile: label));
        }
        return list;
    }

    private static string? GetString(SqliteDataReader reader, int i) => reader.IsDBNull(i) ? null : reader.GetString(i);

    /// <summary>
    /// 事件來源：active DB 與封存檔（Database/、Database_Backup/）。同名檔案只取一份（Database/ 優先）。
    /// </summary>
    private static List<(string Path, string Label)> GetSources()
    {
        var sources = new List<(string, string)>();
        var activePath = DatabaseInitializer.GetDatabasePath(ActiveSourceName);
        if (File.Exists(activePath)) sources.Add((activePath, ActiveSourceName));

        var dbDir = Path.GetDirectoryName(activePath);
        if (string.IsNullOrEmpty(dbDir)) return sources;
        var parent = Path.GetDirectoryName(dbDir);
        var dirs = new List<string> { dbDir };
        if (!string.IsNullOrEmpty(parent)) dirs.Add(Path.Combine(parent, "Database_Backup"));

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ActiveSourceName };
        foreach (var dir in dirs.Where(Directory.Exists))
        {
            foreach (var file in Directory.GetFiles(dir, "system_event_*.db").OrderByDescending(f => f, StringComparer.OrdinalIgnoreCase))
            {
                var name = Path.GetFileName(file);
                if (!ArchiveNamePattern.IsMatch(name) || !seen.Add(name)) continue;
                sources.Add((file, name));
            }
        }
        return sources;
    }

    /// <summary>分類清單（篩選用；取自 active DB，失敗時回傳空清單）</summary>
    public async Task<List<string>> GetCategoriesAsync()
    {
        if (!_access.IsMaintenanceRole) return new();
        var result = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        var activePath = DatabaseInitializer.GetDatabasePath(ActiveSourceName);
        try
        {
            await using var conn = new SqliteConnection($"Data Source={activePath};Mode=ReadOnly");
            await conn.OpenAsync();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT DISTINCT Category FROM SystemEvent WHERE Category IS NOT NULL AND Category <> ''";
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync()) result.Add(reader.GetString(0));
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[MaintenanceLog] 讀取分類失敗: {ex.Message}");
        }
        return result.ToList();
    }

    // ═══════════════════════════════════════
    // 系統設定（唯讀）
    // ═══════════════════════════════════════

    /// <summary>系統設定唯讀清單（Service／Root）；依分類、鍵排序。無權限時回傳 null</summary>
    public async Task<List<SettingRow>?> GetSystemSettingsAsync()
    {
        if (!_access.TryDemandMaintenanceRole("ViewSystemSettings", out _)) return null;

        using var scope = _serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SystemConfigDbContext>();
        var settings = await db.SystemSettings.AsNoTracking()
            .OrderBy(s => s.Category).ThenBy(s => s.Key)
            .ToListAsync();
        return settings.Select(s => new SettingRow(
            s.Category, s.Key,
            IsSensitive(s.Key) ? "******" : s.Value,
            s.Description,
            s.IsReadOnly == 1)).ToList();
    }

    internal static bool IsSensitive(string key)
        => SensitiveKeyWords.Any(w => key.Contains(w, StringComparison.OrdinalIgnoreCase));
}

/// <summary>事件查詢條件；日期為本機日期（結束日含當天）</summary>
public sealed class LogQuery
{
    public DateTime? FromDate { get; init; }
    public DateTime? ToDate { get; init; }
    public int? UserId { get; init; }
    public string? Level { get; init; }
    public string? Category { get; init; }
    public string? Keyword { get; init; }
}

/// <summary>篩選用帳號</summary>
public sealed record LogAccountOption(int UserId, string Username, string? DisplayName, bool IsDeleted, int RoleLevel);

/// <summary>一筆事件（顯示用）</summary>
public sealed record LogEntry(
    string Timestamp, string TimestampLocal, string Level, string Category, string Source,
    string? ErrorId, string? EventCode, string Message, string? Detail,
    string? ExceptionType, string? StackTrace, string? InnerException,
    int? UserId, string? UserName, string? MachineName, string? AppVersion, string SourceFile);

/// <summary>查詢結果</summary>
public sealed record LogQueryResult(
    bool IsDenied, List<LogEntry> Entries, bool Truncated, int ArchivesSearched, List<string> UnreadableSources)
{
    public static LogQueryResult Denied { get; } = new(true, new(), false, 0, new());
}

/// <summary>一筆系統設定（唯讀顯示用）</summary>
public sealed record SettingRow(string Category, string Key, string Value, string? Description, bool IsReadOnly);
