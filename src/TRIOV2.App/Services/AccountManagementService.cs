using TRIO2026.Data.Extensions;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using TRIO2026.Core.Entities;
using TRIO2026.Core.Security;
using TRIO2026.Data.Contexts;
using Microsoft.EntityFrameworkCore;

namespace TRIO2026.App.Services;

/// <summary>
/// 帳號管理服務 — Admin、Service、Root 使用（各方法的角色範圍見各自說明）
/// 所有方法在服務層透過 AccessControlService 確認登入者的角色（SRS FR-SVC-008、NFR-SEC-005），
/// 權限不足回傳 ERROR_PERMISSION（查詢則拋出 UnauthorizedAccessException）。
/// 操作者一律取自登入 Session，參數中的 operatorUsername / createdBy 僅保留相容、不作授權依據。
/// 
/// 功能：
///   - 查詢帳號列表（排除 local_operator 和已刪除帳號）
///   - 新增帳號（一律為 User，產生臨時密碼）
///   - 假刪除帳號（Soft Delete）；已刪除帳號清單僅 Service、Root 可查（GetDeletedAccountsAsync）
///   - 不提供停用／啟用（使用者 2026-12-31 定案：Admin、Service、Root 只能刪除帳號）
///   - 解鎖帳號
///   - 重設帳號密碼（產生臨時密碼）
/// 
/// 製作者: Office of William
/// </summary>
public partial class AccountManagementService
{
    private readonly AppMainDbContext _db;
    private readonly AccessControlService _access;

    /// <summary>權限不足錯誤碼</summary>
    public const string ErrorPermission = "ERROR_PERMISSION";

    /// <summary>User 帳號數已達上限（SRS FR-USR-001）</summary>
    public const string ErrorMaxUsers = "ERROR_MAX_USERS";

    /// <summary>不可指定為 Admin 接任者（非啟用中的一般 User，或為自己）</summary>
    public const string ErrorTransferTarget = "ERROR_TRANSFER_TARGET";

    /// <summary>此帳號不可變更帳號名稱（Root 自己、系統帳號、已刪除）</summary>
    public const string ErrorRenameTarget = "ERROR_RENAME_TARGET";

    /// <summary>新帳號名稱與目前相同</summary>
    public const string ErrorSameUsername = "ERROR_SAME_USERNAME";

    /// <summary>變更期間帳號名稱已被改動（畫面資料過期），需重新整理後再操作</summary>
    public const string ErrorTargetChanged = "ERROR_TARGET_CHANGED";

    /// <summary>指定 Admin 的對象從未登入過（Service／Root 立即指定時，對象須至少登入過一次）</summary>
    public const string ErrorNeverLoggedIn = "ERROR_NEVER_LOGGED_IN";

    /// <summary>
    /// 保留帳號名稱：系統特殊帳號，不可透過 UI 建立或改名為這些名稱（忽略大小寫）。
    /// admin 不是保留名稱：安裝初始的 admin 刪除後，使用者可重新建立同名帳號（使用者 2026-12-29 定案）。
    /// </summary>
    private static readonly string[] ReservedUsernames =
        { "guest", "local_operator", "system", "service", "root" };

    private static bool IsReservedUsername(string username) =>
        ReservedUsernames.Any(r => string.Equals(r, username, StringComparison.OrdinalIgnoreCase));

    private static bool IsSystemAccount(User u) =>
        string.Equals(u.Username, "guest", StringComparison.OrdinalIgnoreCase)
        || string.Equals(u.Username, "local_operator", StringComparison.OrdinalIgnoreCase);

    /// <summary>Root 帳號：不出現在帳號列表，任何人都不可從帳號管理變更（密碼由另外的維護管道變更）</summary>
    public static bool IsRootAccount(User u) => u.RoleLevel == 4;

    private readonly DataDbContext? _data;

    /// <param name="data">實驗 Data（data.db）；僅用於已刪除帳號的資料統計，未提供時統計為 0</param>
    public AccountManagementService(AppMainDbContext db, AccessControlService access, DataDbContext? data = null)
    {
        _db = db;
        _access = access;
        _data = data;
    }

    /// <summary>
    /// 已刪除帳號清單（僅 Service、Root；Admin 看不到已刪除帳號。使用者 2026-12-31 定案）。
    /// 含刪除時間、刪除者，以及該帳號在 data.db 仍保存中的實驗紀錄統計
    /// （只回傳筆數與最近一筆時間，不含實驗內容：維護角色不看實驗 Data）。
    /// 依刪除時間新到舊排序。不含 guest／local_operator。
    /// </summary>
    public async Task<List<DeletedAccountInfo>> GetDeletedAccountsAsync()
    {
        if (!_access.TryDemandMaintenanceRole(nameof(GetDeletedAccountsAsync), out _))
            return new();

        _db.ChangeTracker.Clear();
        var users = await _db.Users.AsNoTracking()
            .Where(u => u.IsDeleted == 1 && u.Username != "guest" && u.Username != "local_operator")
            .OrderByDescending(u => u.DeletedAt)
            .ThenByDescending(u => u.Id)
            .ToListAsync();
        if (users.Count == 0) return new();

        var stats = new Dictionary<int, (int Count, string? Latest)>();
        if (_data != null)
        {
            var ids = users.Select(u => u.Id).ToList();
            var rows = await _data.TestRecords.AsNoTracking()
                .Where(r => r.OperatorUserId != null && ids.Contains(r.OperatorUserId.Value))
                .GroupBy(r => r.OperatorUserId!.Value)
                .Select(g => new { UserId = g.Key, Count = g.Count(), Latest = g.Max(r => r.StartTime) })
                .ToListAsync();
            foreach (var r in rows) stats[r.UserId] = (r.Count, r.Latest);
        }

        return users.Select(u =>
        {
            stats.TryGetValue(u.Id, out var st);
            return new DeletedAccountInfo(u, st.Count, st.Latest, u.IsInstallationAdmin == 1);
        }).ToList();
    }

    // ═══════════════════════════════════════
    // 查詢
    // ═══════════════════════════════════════

    /// <summary>
    /// 取得所有非 local_operator、IsDeleted=0 的帳號清單（含停用帳號）
    /// 排序：Admin → Service → Operator，同角色按 DisplayName 排序，停用帳號排最後
    /// </summary>
    public async Task<List<User>> GetAllManagedUsersAsync()
    {
        _access.DemandAccountManagementView(nameof(GetAllManagedUsersAsync));
        _db.ChangeTracker.Clear();
        return await _db.Users
            .Where(u => u.IsDeleted == 0 && u.Username != "local_operator"
                        && u.RoleLevel != 4) // Root 不在一般列表清單中出現（SRS FR-ROOT-005）
            .OrderByDescending(u => u.RoleLevel)
            .ThenBy(u => u.IsActive == 0 ? 1 : 0) // 停用排最後
            .ThenBy(u => u.DisplayName ?? u.Username)
            .ToListAsync();
    }

    // ═══════════════════════════════════════
    // 建立
    // ═══════════════════════════════════════

    /// <summary>
    /// 新增帳號，回傳臨時密碼明文（只呼叫一次）。
    /// 新帳號一律為 User（RoleLevel 1）；Admin 只能在帳號列表調整：
    /// Service 立即生效（AssignAdminByServiceAsync），Admin 於登出後轉移（RequestAdminTransferAsync）。
    /// </summary>
    public async Task<(bool Success, string? Error, string? TempPassword)>
        CreateUserAsync(string username, string? displayName, string createdBy)
    {
        // Admin、Service、Root 可建立帳號（使用者 2026-12-29 定案）
        if (!_access.TryDemandCreateOrDeleteAccounts(nameof(CreateUserAsync), out var op))
            return (false, ErrorPermission, null);
        createdBy = op.Username;

        _db.ChangeTracker.Clear();

        // 驗證 username 格式（英數字 + 底線，3~20 字元）
        if (!UsernameRegex().IsMatch(username))
            return (false, "INVALID_USERNAME", null);

        // 安全守衛：保留帳號名稱（系統特殊帳號不可透過 UI 建立；service、root 各只有一組）
        if (IsReservedUsername(username))
            return (false, "RESERVED_USERNAME", null);

        // 檢查 Username 唯一性（忽略大小寫）：只比對未刪除帳號，已刪除帳號的名稱可重新使用；
        // 新帳號有新的 Id 與 AccountUid，與已刪除的同名帳號區隔
        var exists = await _db.Users.Where(u => u.IsDeleted == 0).WhereUsername(username).AnyAsync();
        if (exists)
            return (false, "USERNAME_EXISTS", null);

        // 帳號數量上限（SRS FR-USR-001、FR-ADM-001）
        if (await CountUsersAsync() >= SecurityPolicy.MaxActiveUsers)
            return (false, ErrorMaxUsers, null);

        // 依密碼政策產生隨機臨時密碼（8 碼英數，SRS FR-PWD-004）
        var tempPassword = GenerateRandomPassword(SecurityPolicy.PasswordMinLength);
        var utcNow = DateTime.UtcNow;
        var now = utcNow.ToString("O");

        var user = new User
        {
            Username = username,
            DisplayName = displayName ?? username,
            PasswordHash = AuthService.HashPassword(tempPassword),
            RoleLevel = 1, // 一律為 User
            IsActive = 1,
            IsDeleted = 0,
            ForcePasswordChange = 1, // 強制首次登入變更密碼
            TempPasswordExpiresAt = AuthService.NewTemporaryPasswordExpiry(utcNow), // SRS FR-PWD-003
            CreatedAt = now,
            CreatedBy = createdBy,
            UpdatedAt = now,
            UpdatedBy = createdBy,
            AccountUid = Guid.NewGuid().ToString(),
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        return (true, null, tempPassword);
    }

    // ═══════════════════════════════════════
    // 假刪除
    // ═══════════════════════════════════════

    /// <summary>
    /// 假刪除帳號（含安全守衛）。Admin、Service、Root 可刪除（使用者 2026-12-29 定案；一般 User 不可）。
    /// Service／Root 可刪除目前的 Admin（之後再從帳號列表指定新的 Admin）；Service 不可刪除 Service、Root。
    /// 刪除待接任 Admin 或 Admin 時，一併取消待轉移（登出後不會轉移）。
    /// </summary>
    public async Task<(bool Success, string? Error)>
        DeleteUserAsync(int userId, string operatorUsername)
    {
        if (!_access.TryDemandCreateOrDeleteAccounts(nameof(DeleteUserAsync), out var op))
            return (false, ErrorPermission);
        operatorUsername = op.Username;

        _db.ChangeTracker.Clear();

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId && u.IsDeleted == 0);
        if (user == null)
            return (false, "User not found.");

        // 安全守衛：不可刪除系統特殊帳號
        if (user.Username is "local_operator" or "guest")
            return (false, "ERROR_SELF");

        // 安全守衛：Root 不可從帳號管理變更
        if (IsRootAccount(user))
            return (false, ErrorPermission);

        // 安全守衛：不可刪除自己
        if (SecurityPolicy.UsernameComparer.Equals(user.Username, operatorUsername))
            return (false, "ERROR_SELF");

        // 安全守衛：Service 帳號不可從 UI 刪除
        if (user.RoleLevel == 2)
            return (false, "ERROR_SERVICE_DELETE");

        // 安全守衛：Admin 不可刪除唯一啟用的 Admin；Service／Root 可刪除目前的 Admin
        if (user.RoleLevel == 3 && !_access.IsMaintenanceRole)
        {
            var activeAdmins = await CountActiveAdminsAsync();
            if (activeAdmins <= 1)
                return (false, "ERROR_LAST_ADMIN");
        }

        // 刪除 Admin：該 Admin 先前指定的接任者不再轉移
        if (user.RoleLevel == 3)
        {
            var pending = await _db.Users.Where(u => u.AdminTransferRequestedAt != null).ToListAsync();
            foreach (var p in pending)
                p.AdminTransferRequestedAt = null;
        }

        // 執行假刪除（若為待接任 Admin，一併取消轉移：目前 Admin 登出後不會轉移）
        user.AdminTransferRequestedAt = null;
        user.IsDeleted = 1;
        user.IsActive = 0;
        user.DeletedAt = DateTime.UtcNow.ToString("O");
        user.DeletedBy = operatorUsername;
        user.UpdatedAt = DateTime.UtcNow.ToString("O");
        user.UpdatedBy = operatorUsername;
        await _db.SaveChangesAsync();

        return (true, null);
    }

    // ═══════════════════════════════════════
    // 狀態變更
    // ═══════════════════════════════════════

    /// <summary>解鎖帳號（LockedUntil = null, FailedLoginCount = 0）</summary>
    public async Task<(bool Success, string? Error)>
        UnlockUserAsync(int userId, string operatorUsername)
    {
        if (!_access.TryDemandAccountManagement(nameof(UnlockUserAsync), out var op))
            return (false, ErrorPermission);
        operatorUsername = op.Username;

        _db.ChangeTracker.Clear();

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId && u.IsDeleted == 0);
        if (user == null)
            return (false, "User not found.");

        // 安全守衛：Root 不可從帳號管理變更
        if (IsRootAccount(user))
            return (false, ErrorPermission);

        user.LockedUntil = null;
        user.FailedLoginCount = 0;
        user.UpdatedAt = DateTime.UtcNow.ToString("O");
        user.UpdatedBy = operatorUsername;
        await _db.SaveChangesAsync();

        return (true, null);
    }

    // ═══════════════════════════════════════
    // 密碼管理
    // ═══════════════════════════════════════

    /// <summary>
    /// Admin 重設指定帳號密碼，回傳臨時密碼明文（只呼叫一次）
    /// 同時設定 ForcePasswordChange=1，清除 LockedUntil / FailedLoginCount
    /// 
    /// 密碼產生規則：英數混合、長度 = SecurityPolicy.PasswordMinLength
    /// </summary>
    public async Task<(bool Success, string? Error, string? TempPassword)>
        ResetPasswordAsync(int userId, string operatorUsername)
    {
        // Admin、Root：可管理帳號者；Service：只可設定非 Service 帳號的密碼（使用者 2026-12-28 定案）
        User op;
        if (_access.IsService)
            op = _access.CurrentUser!;
        else if (!_access.TryDemandAccountManagement(nameof(ResetPasswordAsync), out op))
            return (false, ErrorPermission, null);
        operatorUsername = op.Username;

        _db.ChangeTracker.Clear();

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId && u.IsDeleted == 0);
        if (user == null)
            return (false, "User not found.", null);

        // 安全守衛：不可重設系統特殊帳號密碼
        if (user.Username is "guest" or "local_operator")
            return (false, "ERROR_SYSTEM_ACCOUNT", null);

        // 自己的密碼由「變更密碼」修改；重設自己會產生 5 分鐘期限的暫時密碼，可能把自己鎖在外面
        if (user.Id == op.Id)
            return (false, "ERROR_SELF", null);

        // Root 密碼固定在 DB，由另外的維護管道變更：任何人都不可從帳號管理重設
        if (IsRootAccount(user))
            return (false, ErrorPermission, null);

        // Service 只可設定非 Service 帳號的密碼（User／Admin）
        if (_access.IsService && !CanServiceResetPasswordOf(user))
            return (false, ErrorPermission, null);

        // 依密碼政策產生隨機臨時密碼（8 碼英數，SRS FR-PWD-004）
        var tempPassword = GenerateRandomPassword(SecurityPolicy.PasswordMinLength);

        user.PasswordHash = AuthService.HashPassword(tempPassword);
        var utcNow = DateTime.UtcNow;
        user.ForcePasswordChange = 1;
        user.TempPasswordExpiresAt = AuthService.NewTemporaryPasswordExpiry(utcNow); // SRS FR-PWD-003
        user.LockedUntil = null;
        user.FailedLoginCount = 0;
        user.PasswordChangedAt = null; // 等使用者自行更新
        user.UpdatedAt = utcNow.ToString("O");
        user.UpdatedBy = operatorUsername;
        await _db.SaveChangesAsync();

        return (true, null, tempPassword);
    }

    // ═══════════════════════════════════════
    // Admin 轉移（SRS FR-ADM：任何時刻至多一組 Admin；Admin 不可自行降級；
    // 指定的接任者與目前 Admin 皆於目前 Admin 正常登出後，由系統轉移角色）
    // ═══════════════════════════════════════

    /// <summary>
    /// 指定 User 於目前 Admin 正常登出後接任 Admin。
    /// 已有其他待轉移者時會被取代，回傳被取代者的帳號名稱。
    /// </summary>
    public async Task<(bool Success, string? Error, string? ReplacedUsername)>
        RequestAdminTransferAsync(int targetUserId)
    {
        if (!_access.TryDemandAccountManagement(nameof(RequestAdminTransferAsync), out var op))
            return (false, ErrorPermission, null);
        if (op.RoleLevel != 3)
            return (false, ErrorPermission, null);

        _db.ChangeTracker.Clear();

        var target = await _db.Users.FirstOrDefaultAsync(u => u.Id == targetUserId);
        // 停權、鎖定中、非 Active（停用／刪除）的帳號不可被指定
        if (!IsSelectableTransferTarget(target, DateTime.UtcNow) || target!.Id == op.Id)
            return (false, ErrorTransferTarget, null);

        var now = DateTime.UtcNow.ToString("O");
        var others = await _db.Users
            .Where(u => u.AdminTransferRequestedAt != null && u.Id != target.Id)
            .ToListAsync();
        foreach (var o in others)
            o.AdminTransferRequestedAt = null;

        target.AdminTransferRequestedAt = now;
        target.UpdatedAt = now;
        target.UpdatedBy = op.Username;
        await _db.SaveChangesAsync();

        return (true, null, others.FirstOrDefault()?.Username);
    }

    /// <summary>取消待轉移的 Admin 指定</summary>
    public async Task<(bool Success, string? Error)> CancelAdminTransferAsync()
    {
        if (!_access.TryDemandAccountManagement(nameof(CancelAdminTransferAsync), out _))
            return (false, ErrorPermission);

        _db.ChangeTracker.Clear();
        var pending = await _db.Users.Where(u => u.AdminTransferRequestedAt != null).ToListAsync();
        foreach (var u in pending)
            u.AdminTransferRequestedAt = null;
        await _db.SaveChangesAsync();
        return (true, null);
    }

    /// <summary>目前待接任 Admin 的帳號（沒有則為 null）</summary>
    public async Task<User?> GetPendingAdminTransferTargetAsync()
    {
        return await _db.Users.AsNoTracking()
            .Where(u => u.AdminTransferRequestedAt != null && u.IsDeleted == 0)
            .OrderByDescending(u => u.AdminTransferRequestedAt)
            .FirstOrDefaultAsync();
    }

    /// <summary>
    /// 目前 Admin 正常登出時呼叫（須在清除 Session 之前）：執行待轉移的 Admin 角色交換。
    /// 不是 Admin 登出、或沒有待轉移時不做任何事。
    /// 接任帳號已不符資格（刪除、停用、非 User）時取消轉移，原 Admin 維持不變。
    /// </summary>
    public async Task<AdminTransferOutcome> ApplyPendingAdminTransferOnLogoutAsync()
    {
        var sessionUser = _access.CurrentUser;
        if (sessionUser == null || sessionUser.RoleLevel != 3)
            return new(AdminTransferStatus.None, null, null);

        _db.ChangeTracker.Clear();

        var pending = await _db.Users.Where(u => u.AdminTransferRequestedAt != null).ToListAsync();
        if (pending.Count == 0)
            return new(AdminTransferStatus.None, sessionUser.Username, null);

        var admin = await _db.Users.FirstOrDefaultAsync(u => u.Id == sessionUser.Id);
        var target = pending.OrderByDescending(u => u.AdminTransferRequestedAt).First();
        foreach (var u in pending)
            u.AdminTransferRequestedAt = null;

        if (admin == null || admin.RoleLevel != 3 || !IsEligibleTransferTarget(target) || target.Id == admin.Id)
        {
            await _db.SaveChangesAsync();
            return new(AdminTransferStatus.Aborted, sessionUser.Username, target.Username);
        }

        var now = DateTime.UtcNow.ToString("O");
        target.RoleLevel = 3;
        target.UpdatedAt = now;
        target.UpdatedBy = "SYSTEM";
        admin.RoleLevel = 1;
        admin.UpdatedAt = now;
        admin.UpdatedBy = "SYSTEM";
        await _db.SaveChangesAsync(); // 單次 SaveChanges 即為同一交易

        return new(AdminTransferStatus.Completed, admin.Username, target.Username);
    }

    /// <summary>
    /// Service 立即指定 Admin（使用者 2026-12-28 定案：Service 介面變更 Admin 立即生效）。
    /// 接任者升為 Admin；其他所有未刪除的 Admin Role 帳號（含停用中）同時改為 User，
    /// 維持「任何時刻至多一組 Admin Role」；並清除 Admin 先前指定的待轉移。
    /// Service／Root 本身不可成為 Admin（接任資格僅限一般 User）；Service 與 Root 皆可使用。
    /// </summary>
    public async Task<(bool Success, string? Error, List<string> FormerAdmins)>
        AssignAdminByServiceAsync(int targetUserId)
    {
        if (!_access.TryDemandMaintenanceRole(nameof(AssignAdminByServiceAsync), out var op))
            return (false, ErrorPermission, new());

        _db.ChangeTracker.Clear();

        var target = await _db.Users.FirstOrDefaultAsync(u => u.Id == targetUserId);
        if (!IsSelectableTransferTarget(target, DateTime.UtcNow))
            return (false, ErrorTransferTarget, new());

        // 從未登入過的帳號（仍為建立時的暫時密碼）不可設為 Admin（使用者 2026-12-29 定案）
        if (!HasLoggedIn(target!))
            return (false, ErrorNeverLoggedIn, new());

        var now = DateTime.UtcNow.ToString("O");
        var formerAdmins = await _db.Users
            .Where(u => u.RoleLevel == 3 && u.IsDeleted == 0 && u.Id != target!.Id)
            .ToListAsync();
        foreach (var a in formerAdmins)
        {
            a.RoleLevel = 1;
            a.UpdatedAt = now;
            a.UpdatedBy = op.Username;
        }

        var pending = await _db.Users.Where(u => u.AdminTransferRequestedAt != null).ToListAsync();
        foreach (var p in pending)
            p.AdminTransferRequestedAt = null;

        target!.RoleLevel = 3;
        target.AdminTransferRequestedAt = null;
        target.UpdatedAt = now;
        target.UpdatedBy = op.Username;
        await _db.SaveChangesAsync(); // 單次 SaveChanges 即為同一交易

        return (true, null, formerAdmins.Select(a => a.Username).ToList());
    }

    /// <summary>帳號是否至少登入過一次（LastLoginAt 有值）</summary>
    public static bool HasLoggedIn(User u) => !string.IsNullOrEmpty(u.LastLoginAt);

    /// <summary>
    /// Service 可否刪除此帳號：僅 User／Admin（RoleLevel 1、3），不含 Service、Root 與系統內建帳號
    /// </summary>
    public static bool CanServiceDelete(User u) => CanServiceResetPasswordOf(u);

    /// <summary>
    /// Service 可否設定此帳號密碼：僅限非 Service 帳號，即 User／Admin（RoleLevel 1、3），
    /// 不含 Service、Root 與系統內建帳號。Service 自己的密碼由「變更密碼」修改。
    /// </summary>
    public static bool CanServiceResetPasswordOf(User u) =>
        u.RoleLevel is 1 or 3 && u.IsDeleted == 0
        && !string.Equals(u.Username, "guest", StringComparison.OrdinalIgnoreCase)
        && !string.Equals(u.Username, "local_operator", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// 可被指定為接任 Admin：符合接任資格，且目前沒有因登入失敗而鎖定。
    /// 帳號管理頁用來決定是否顯示「指定接任 Admin」按鈕。
    /// </summary>
    public static bool IsSelectableTransferTarget(User? u, DateTime utcNow) =>
        IsEligibleTransferTarget(u) && !AuthService.IsLockedNow(u!, utcNow);

    /// <summary>
    /// 接任 Admin 的基本資格：未刪除、啟用中的一般 User，且非系統內建帳號。
    /// 登出執行轉移時只檢查此項；指定後才發生的登入鎖定（15 分鐘自動解除）不取消轉移。
    /// </summary>
    private static bool IsEligibleTransferTarget(User? u) =>
        u != null && u.IsDeleted == 0 && u.IsActive == 1 && u.RoleLevel == 1
        && !string.Equals(u.Username, "guest", StringComparison.OrdinalIgnoreCase)
        && !string.Equals(u.Username, "local_operator", StringComparison.OrdinalIgnoreCase);

    // ═══════════════════════════════════════
    // 變更帳號名稱（僅 Root；使用者 2026-12-28 定案）
    // 帳號名稱不作為資料的唯一識別碼：Data、Saved Program 等以 User Id 關聯，改名不影響既有資料。
    // Service 不可改自己的 username，由層級較高的 Root 代為調整；Root 不可改自己的 username。
    // ═══════════════════════════════════════

    /// <summary>Root 可否變更此帳號的名稱：非 Root、非系統帳號、未刪除</summary>
    public static bool CanRootRenameOf(User u) =>
        u.IsDeleted == 0 && !IsRootAccount(u) && !IsSystemAccount(u);

    /// <summary>
    /// 預先檢查變更帳號名稱（不寫入），供畫面在確認前顯示錯誤。
    /// 回傳 null 表示可變更；否則為錯誤碼。
    /// </summary>
    public async Task<string?> CheckUsernameChangeAsync(int userId, string newUsername)
    {
        if (!_access.IsRoot) return ErrorPermission;
        _db.ChangeTracker.Clear();
        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
        return await ValidateUsernameChangeAsync(user, newUsername);
    }

    /// <summary>
    /// Root 變更帳號名稱。<paramref name="expectedCurrentUsername"/> 必須與 DB 目前的名稱完全一致
    /// （大小寫也須相同），避免畫面資料過期時改到非預期的帳號。
    /// </summary>
    public async Task<(bool Success, string? Error)>
        ChangeUsernameAsync(int userId, string expectedCurrentUsername, string newUsername)
    {
        if (!_access.TryDemandRoot(nameof(ChangeUsernameAsync), out var op))
            return (false, ErrorPermission);

        _db.ChangeTracker.Clear();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (user != null && !string.Equals(user.Username, expectedCurrentUsername, StringComparison.Ordinal))
            return (false, ErrorTargetChanged);

        var error = await ValidateUsernameChangeAsync(user, newUsername);
        if (error != null)
            return (false, error);

        user!.Username = newUsername.Trim();
        user.UpdatedAt = DateTime.UtcNow.ToString("O");
        user.UpdatedBy = op.Username;
        await _db.SaveChangesAsync();
        return (true, null);
    }

    private async Task<string?> ValidateUsernameChangeAsync(User? user, string newUsername)
    {
        if (user == null || !CanRootRenameOf(user) || user.Id == _access.CurrentUser?.Id)
            return ErrorRenameTarget;

        newUsername = newUsername?.Trim() ?? "";
        if (string.Equals(user.Username, newUsername, StringComparison.Ordinal))
            return ErrorSameUsername;
        if (!UsernameRegex().IsMatch(newUsername))
            return "INVALID_USERNAME";

        // 保留名稱不可使用；唯一例外是 Service 帳號改回 service
        var restoringService = user.RoleLevel == 2
            && string.Equals(newUsername, "service", StringComparison.OrdinalIgnoreCase);
        if (IsReservedUsername(newUsername) && !restoringService)
            return "RESERVED_USERNAME";

        // 唯一性：忽略大小寫、只比對未刪除帳號（已刪除帳號的名稱可重新使用）；只改大小寫時排除自己
        var userId = user.Id;
        var exists = await _db.Users.Where(u => u.IsDeleted == 0)
            .WhereUsername(newUsername).AnyAsync(u => u.Id != userId);
        return exists ? "USERNAME_EXISTS" : null;
    }

    // ═══════════════════════════════════════
    // 安全守衛輔助
    // ═══════════════════════════════════════

    /// <summary>
    /// 計入上限的 User 帳號數：未刪除的 User 與 Admin（含停用中）。
    /// Admin 視為 User 的一部分；Service、Root 獨立在外不計入；也不計系統內建的 guest／local_operator
    /// （使用者 2026-12-31 定案）。
    /// 因此 User↔Admin 升降級（登出後轉移、Service 立即指定）不會改變總數，不會超過上限。
    /// </summary>
    public async Task<int> CountUsersAsync()
    {
        return await _db.Users
            .CountAsync(u => (u.RoleLevel == 1 || u.RoleLevel == 3) && u.IsDeleted == 0
                && u.Username != "guest" && u.Username != "local_operator");
    }

    /// <summary>確認系統中啟用且未刪除的 Admin 帳號數量</summary>
    public async Task<int> CountActiveAdminsAsync()
    {
        return await _db.Users
            .CountAsync(u => u.RoleLevel == 3 && u.IsActive == 1 && u.IsDeleted == 0);
    }

    /// <summary>顯示名稱上限（與建立帳號的輸入框一致）</summary>
    public const int DisplayNameMaxLength = 50;

    /// <summary>顯示名稱為空白</summary>
    public const string ErrorDisplayNameEmpty = "ERROR_DISPLAY_NAME_EMPTY";

    /// <summary>顯示名稱超過長度或含控制字元</summary>
    public const string ErrorDisplayNameInvalid = "ERROR_DISPLAY_NAME_INVALID";

    /// <summary>與目前的顯示名稱相同</summary>
    public const string ErrorDisplayNameSame = "ERROR_DISPLAY_NAME_SAME";

    /// <summary>檢查新的顯示名稱；通過回傳 null（只檢查格式，不檢查重複：顯示名稱可與他人相同）</summary>
    public static string? ValidateDisplayName(string? newDisplayName, string? currentDisplayName)
    {
        var name = newDisplayName?.Trim() ?? "";
        if (name.Length == 0) return ErrorDisplayNameEmpty;
        if (name.Length > DisplayNameMaxLength || name.Any(char.IsControl)) return ErrorDisplayNameInvalid;
        if (string.Equals(name, currentDisplayName, StringComparison.Ordinal)) return ErrorDisplayNameSame;
        return null;
    }

    /// <summary>
    /// 變更自己的顯示名稱（DisplayName 屬於個人使用，只能改自己的；使用者 2026-12-31 定案）。
    /// User、Admin、Service 可用；Root 不提供（直接從 DB 更改）。登入仍使用帳號名稱（Username），不受影響。
    /// 成功後同步更新 Session 中的使用者，畫面右上角立即顯示新名稱。
    /// </summary>
    public async Task<(bool Success, string? Error, string? OldDisplayName)> ChangeOwnDisplayNameAsync(string? newDisplayName)
    {
        if (!_access.TryDemandChangeOwnDisplayName(nameof(ChangeOwnDisplayNameAsync), out var op))
            return (false, ErrorPermission, null);

        _db.ChangeTracker.Clear();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == op.Id && u.IsDeleted == 0);
        if (user == null) return (false, ErrorPermission, null);

        var error = ValidateDisplayName(newDisplayName, user.DisplayName);
        if (error != null) return (false, error, null);

        var old = user.DisplayName;
        var name = newDisplayName!.Trim();
        var now = DateTime.UtcNow.ToString("O");
        user.DisplayName = name;
        user.UpdatedAt = now;
        user.UpdatedBy = op.Username;
        await _db.SaveChangesAsync();

        op.DisplayName = name; // Session 中的使用者物件
        EventLogService.Instance?.LogInfo("AccountMgmt", nameof(AccountManagementService),
            TRIO2026.Core.ErrorCodes.DisplayNameChanged, "Display Name Changed",
            $"UserId={user.Id}, Username={user.Username}, Old={old}, New={name}");
        return (true, null, old);
    }

    /// <summary>預留：更新使用者基本資料（未來版本實作）</summary>
    public Task<(bool Success, string? Error)> UpdateUserProfileAsync(
        int userId, string? displayName, string? department, string? email, string? notes)
    {
        // 暫不實作，預留擴充點
        throw new NotImplementedException("UpdateUserProfileAsync is reserved for future versions.");
    }

    // ═══════════════════════════════════════
    // 輔助方法
    // ═══════════════════════════════════════

    /// <summary>
    /// 產生指定長度的隨機密碼
    /// </summary>
    /// <param name="length">密碼長度</param>
    /// <param name="numericOnly">true=僅數字（動態鍵盤模式），false=英數混合</param>
    internal static string GenerateRandomPassword(int length)
    {
        var rng = RandomNumberGenerator.Create();
        var bytes = new byte[length];
        rng.GetBytes(bytes);

        {
            // 英數混合密碼
            const string upper = "ABCDEFGHJKLMNPQRSTUVWXYZ";  // 排除 I, O 避免混淆
            const string lower = "abcdefghjkmnpqrstuvwxyz";    // 排除 l, o 避免混淆
            const string digits = "23456789";                    // 排除 0, 1 避免混淆
            const string all = upper + lower + digits;

            var result = new char[length];

            // 確保至少包含一個大寫、小寫、數字
            result[0] = upper[bytes[0] % upper.Length];
            result[1] = lower[bytes[1] % lower.Length];
            result[2] = digits[bytes[2] % digits.Length];

            for (int i = 3; i < length; i++)
                result[i] = all[bytes[i] % all.Length];

            // Fisher-Yates shuffle
            for (int i = length - 1; i > 0; i--)
            {
                var j = bytes[i] % (i + 1);
                (result[i], result[j]) = (result[j], result[i]);
            }

            return new string(result);
        }
    }

    [GeneratedRegex(@"^[a-zA-Z0-9_]{3,20}$")]
    private static partial Regex UsernameRegex();
}

/// <summary>登出時 Admin 轉移的結果</summary>
public enum AdminTransferStatus
{
    /// <summary>沒有待轉移（或登出者不是 Admin）</summary>
    None,
    /// <summary>已完成轉移</summary>
    Completed,
    /// <summary>接任帳號已不符資格，轉移取消</summary>
    Aborted
}

/// <summary>登出時 Admin 轉移結果與相關帳號</summary>
public sealed record AdminTransferOutcome(AdminTransferStatus Status, string? AdminUsername, string? TargetUsername);

/// <summary>已刪除帳號與其保存中的實驗紀錄統計</summary>
/// <param name="User">帳號（IsDeleted = 1）</param>
/// <param name="DataRecordCount">data.db 中此帳號仍保存的實驗紀錄筆數</param>
/// <param name="LatestStartTime">最近一筆實驗的 StartTime（原始字串），無紀錄為 null</param>
/// <param name="IsPermanent">安裝初始 Admin：資料永久保存</param>
public sealed record DeletedAccountInfo(User User, int DataRecordCount, string? LatestStartTime, bool IsPermanent);
