using System.IO;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using TRIO2026.Core;
using TRIO2026.Core.Entities;
using TRIO2026.Data.Contexts;
using TRIO2026.Data.Extensions;

namespace TRIO2026.App.Services;

/// <summary>
/// Root 維護服務（SRS FR-ROOT-006，第二階段 2A；使用者 2026-12-29 定案範圍）
///
/// 功能（僅 Root 可執行，服務層以 AccessControlService.TryDemandRoot 檢查）：
///   - 產生 Service 初始密碼：亂數產生、只回傳一次，DB 只存 BCrypt 雜湊；
///     Service 首次登入須變更密碼。出廠初始密碼不設 5 分鐘期限（出廠到安裝之間會經過一段時間）。
///   - 出廠前系統自檢：帳號狀態、機台 UUID、種子密碼檔、資料庫完整性。
///   - 完成出廠：自檢全部通過才可執行；一般 User 帳號假刪除（資料保留），記錄出廠時間與機台 UUID。
///
/// Root 不看實驗 Data；這裡只處理帳號與系統層級資訊。
/// 所有操作寫入稽核事件（INF-8015～8017）。
///
/// 製作者: Office of William
/// </summary>
public class RootMaintenanceService
{
    private readonly AppMainDbContext _db;
    private readonly AccessControlService _access;
    private readonly SystemSettingService _settings;

    /// <summary>自檢未全部通過，不可完成出廠</summary>
    public const string ErrorSelfCheckFailed = "ERROR_SELF_CHECK_FAILED";

    /// <summary>找不到唯一的 Service 帳號</summary>
    public const string ErrorNoService = "ERROR_NO_SERVICE";

    /// <summary>Service 出廠初始密碼長度（高於一般 8 碼政策）</summary>
    public const int ServiceInitialPasswordLength = 12;

    // SystemSetting（Category = System）
    public const string SettingCategory = "System";
    public const string KeyServicePasswordGeneratedAt = "factory_service_password_generated_at";
    public const string KeyFactoryCompletedAt = "factory_completed_at";
    public const string KeyFactoryCompletedBy = "factory_completed_by";
    public const string KeyFactoryCompletedUuid = "factory_completed_uuid";

    // 自檢項目代碼（畫面以 RootMaint.Check{Key} 取得說明文字）
    public const string CheckSingleService = "SingleService";
    public const string CheckServiceInitialPassword = "ServiceInitialPassword";
    public const string CheckRootAccount = "RootAccount";
    public const string CheckActiveAdmin = "ActiveAdmin";
    public const string CheckInstallationUuid = "InstallationUuid";
    public const string CheckSeedCredentialsRemoved = "SeedCredentialsRemoved";
    public const string CheckDatabaseIntegrity = "DatabaseIntegrity";

    /// <summary>自檢會檢查的資料庫檔案</summary>
    private static readonly string[] DatabaseFiles = { "main.db", "system_config.db", "system_event.db", "data.db" };

    public RootMaintenanceService(AppMainDbContext db, AccessControlService access, SystemSettingService settings)
    {
        _db = db;
        _access = access;
        _settings = settings;
    }

    /// <summary>機台安裝 UUID（InstallationUuidService 首次啟動產生）；尚未產生時為空字串</summary>
    public string GetInstallationUuid() => _settings.GetLiveString(SettingCategory, "installation_uuid", "");

    /// <summary>上次完成出廠的時間（ISO8601 UTC），沒有則為空字串</summary>
    public string GetFactoryCompletedAt() => _settings.GetLiveString(SettingCategory, KeyFactoryCompletedAt, "");

    // ═══════════════════════════════════════
    // Service 初始密碼
    // ═══════════════════════════════════════

    /// <summary>
    /// 產生 Service 初始密碼。回傳明文只此一次（畫面顯示後即不再保存）。
    /// 同時解除鎖定、清除登入失敗次數，並要求首次登入變更密碼。
    /// </summary>
    public async Task<(bool Success, string? Error, string? Username, string? Password)>
        GenerateServiceInitialPasswordAsync()
    {
        if (!_access.TryDemandRoot(nameof(GenerateServiceInitialPasswordAsync), out var op))
            return (false, AccountManagementService.ErrorPermission, null, null);

        _db.ChangeTracker.Clear();
        var services = await _db.Users.Where(u => u.RoleLevel == 2 && u.IsDeleted == 0).ToListAsync();
        if (services.Count != 1)
            return (false, ErrorNoService, null, null);

        var svc = services[0];
        var password = AccountManagementService.GenerateRandomPassword(ServiceInitialPasswordLength);
        var utcNow = DateTime.UtcNow.ToString("O");

        svc.PasswordHash = AuthService.HashPassword(password);
        svc.ForcePasswordChange = 1;          // 首次登入須變更密碼
        svc.TempPasswordExpiresAt = null;     // 出廠初始密碼不設 5 分鐘期限
        svc.PasswordChangedAt = null;
        svc.LockedUntil = null;
        svc.FailedLoginCount = 0;
        svc.IsActive = 1;
        svc.UpdatedAt = utcNow;
        svc.UpdatedBy = op.Username;
        await _db.SaveChangesAsync();

        _settings.SetLiveString(SettingCategory, KeyServicePasswordGeneratedAt, utcNow);

        EventLogService.Instance?.LogInfo("Maintenance", nameof(RootMaintenanceService),
            ErrorCodes.ServiceInitialPasswordGenerated, "Service Initial Password Generated",
            $"Service={svc.Username}, ServiceUserId={svc.Id}, Uuid={GetInstallationUuid()}, By={op.Username}");

        return (true, null, svc.Username, password);
    }

    // ═══════════════════════════════════════
    // 出廠前系統自檢
    // ═══════════════════════════════════════

    /// <summary>執行出廠前系統自檢（唯讀，不變更資料）；非 Root 回傳空清單</summary>
    public async Task<List<FactoryCheckItem>> RunFactorySelfCheckAsync()
    {
        if (!_access.TryDemandRoot(nameof(RunFactorySelfCheckAsync), out var op))
            return new();

        var items = await EvaluateAsync();

        EventLogService.Instance?.LogInfo("Maintenance", nameof(RootMaintenanceService),
            ErrorCodes.FactorySelfCheckRun, "Factory Self-Check Run",
            $"Passed={items.Count(i => i.Passed)}/{items.Count}, "
            + $"Failed={string.Join("/", items.Where(i => !i.Passed).Select(i => i.Key))}, By={op.Username}");

        return items;
    }

    private async Task<List<FactoryCheckItem>> EvaluateAsync()
    {
        _db.ChangeTracker.Clear();
        var users = await _db.Users.AsNoTracking().Where(u => u.IsDeleted == 0).ToListAsync();
        var items = new List<FactoryCheckItem>();

        // 1. Service 帳號只有一組（username service）
        var services = users.Where(u => u.RoleLevel == 2).ToList();
        items.Add(new(CheckSingleService,
            services.Count == 1 && services[0].IsActive == 1,
            string.Join(", ", services.Select(s => s.Username))));

        // 2. Service 已設定出廠初始密碼，且尚未被變更（首次登入須變更）
        var generatedAt = _settings.GetLiveString(SettingCategory, KeyServicePasswordGeneratedAt, "");
        items.Add(new(CheckServiceInitialPassword,
            services.Count == 1 && !string.IsNullOrEmpty(generatedAt) && services[0].ForcePasswordChange == 1,
            generatedAt));

        // 3. Root 帳號存在且啟用
        var roots = users.Where(u => u.RoleLevel == 4).ToList();
        items.Add(new(CheckRootAccount, roots.Count == 1 && roots[0].IsActive == 1, null));

        // 4. 有一組啟用中的 Admin（出廠後交給使用者安裝使用；通常為安裝初始 Admin，
        //    回廠維修時原始 admin 可能已被刪除，故不限定為安裝初始 Admin）
        var admins = users.Where(u => u.RoleLevel == 3 && u.IsActive == 1).ToList();
        items.Add(new(CheckActiveAdmin, admins.Count == 1,
            string.Join(", ", admins.Select(a => a.IsInstallationAdmin == 1 ? $"{a.Username} (installation)" : a.Username))));

        // 5. 機台 UUID 已產生
        var uuid = GetInstallationUuid();
        items.Add(new(CheckInstallationUuid, !string.IsNullOrWhiteSpace(uuid), uuid));

        // 6. 種子密碼檔已移除（不可留下明碼檔）
        var seedFile = DatabaseInitializer.GetDatabasePath("seed_credentials.json");
        items.Add(new(CheckSeedCredentialsRemoved, !File.Exists(seedFile), null));

        // 7. 資料庫完整性（PRAGMA quick_check）
        var failures = new List<string>();
        foreach (var file in DatabaseFiles)
        {
            var result = await QuickCheckAsync(DatabaseInitializer.GetDatabasePath(file));
            if (result != "ok") failures.Add($"{file}: {result}");
        }
        items.Add(new(CheckDatabaseIntegrity, failures.Count == 0, string.Join("; ", failures)));

        return items;
    }

    private static async Task<string> QuickCheckAsync(string path)
    {
        if (!File.Exists(path)) return "missing";
        try
        {
            await using var conn = new SqliteConnection($"Data Source={path};Mode=ReadOnly");
            await conn.OpenAsync();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "PRAGMA quick_check";
            return (await cmd.ExecuteScalarAsync())?.ToString() ?? "no result";
        }
        catch (Exception ex)
        {
            return ex.Message;
        }
    }

    // ═══════════════════════════════════════
    // 完成出廠
    // ═══════════════════════════════════════

    /// <summary>完成出廠時會假刪除的帳號：未刪除的一般 User，不含 guest、local_operator、安裝初始 Admin</summary>
    private IQueryable<User> UsersToClear() => _db.Users
        .Where(u => u.IsDeleted == 0 && u.RoleLevel == 1 && u.IsInstallationAdmin == 0
                    && u.Username != "guest" && u.Username != "local_operator");

    /// <summary>預覽完成出廠時會假刪除的帳號名稱（供確認視窗顯示數量）；非 Root 回傳空清單</summary>
    public async Task<List<string>> GetUsersToClearAsync()
    {
        if (!_access.IsRoot) return new();
        _db.ChangeTracker.Clear();
        return await UsersToClear().AsNoTracking().Select(u => u.Username).ToListAsync();
    }

    /// <summary>
    /// 完成出廠：重新執行自檢，全部通過才繼續。
    /// 一般 User 帳號（不含 guest、local_operator、安裝初始 Admin；Admin 不受影響）假刪除、資料保留；
    /// 清除所有待轉移；記錄出廠時間、執行者與機台 UUID。可重複執行（例如回廠維修後再出廠）。
    /// </summary>
    public async Task<(bool Success, string? Error, List<string> ClearedUsers, List<FactoryCheckItem> Checks)>
        CompleteFactoryAsync()
    {
        if (!_access.TryDemandRoot(nameof(CompleteFactoryAsync), out var op))
            return (false, AccountManagementService.ErrorPermission, new(), new());

        var checks = await EvaluateAsync();
        if (checks.Any(c => !c.Passed))
            return (false, ErrorSelfCheckFailed, new(), checks);

        _db.ChangeTracker.Clear();
        var utcNow = DateTime.UtcNow.ToString("O");

        var toClear = await UsersToClear().ToListAsync();
        foreach (var u in toClear)
        {
            u.IsDeleted = 1;
            u.IsActive = 0;
            u.AdminTransferRequestedAt = null;
            u.DeletedAt = utcNow;
            u.DeletedBy = op.Username;
            u.UpdatedAt = utcNow;
            u.UpdatedBy = op.Username;
        }

        var pending = await _db.Users.Where(u => u.AdminTransferRequestedAt != null).ToListAsync();
        foreach (var p in pending)
            p.AdminTransferRequestedAt = null;

        await _db.SaveChangesAsync();

        var uuid = GetInstallationUuid();
        _settings.SetLiveString(SettingCategory, KeyFactoryCompletedAt, utcNow);
        _settings.SetLiveString(SettingCategory, KeyFactoryCompletedBy, op.Username);
        _settings.SetLiveString(SettingCategory, KeyFactoryCompletedUuid, uuid);

        var cleared = toClear.Select(u => u.Username).ToList();
        EventLogService.Instance?.LogInfo("Maintenance", nameof(RootMaintenanceService),
            ErrorCodes.FactoryCompleted, "Factory Completed",
            $"Uuid={uuid}, ClearedUsers={cleared.Count} ({string.Join("/", toClear.Select(u => $"{u.Username}#{u.Id}"))}), By={op.Username}");

        return (true, null, cleared, checks);
    }
}

/// <summary>出廠自檢項目結果；Detail 為補充資訊（例如帳號名稱、失敗原因），可為 null</summary>
public sealed record FactoryCheckItem(string Key, bool Passed, string? Detail);
