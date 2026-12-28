using TRIO2026.Data.Extensions;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using TRIO2026.Core.Entities;
using TRIO2026.Core.Security;
using TRIO2026.Data.Contexts;
using Microsoft.EntityFrameworkCore;

namespace TRIO2026.App.Services;

/// <summary>
/// 帳號管理服務 — Admin 專用
/// 所有方法在服務層透過 AccessControlService 確認登入者可管理帳號（SRS FR-SVC-008、NFR-SEC-005），
/// 權限不足回傳 ERROR_PERMISSION（查詢則拋出 UnauthorizedAccessException）。
/// 操作者一律取自登入 Session，參數中的 operatorUsername / createdBy 僅保留相容、不作授權依據。
/// 
/// 功能：
///   - 查詢帳號列表（排除 local_operator 和已刪除帳號）
///   - 新增帳號（Operator / Admin，產生臨時密碼）
///   - 假刪除帳號（Soft Delete）
///   - 停用 / 啟用帳號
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

    /// <summary>已有其他 Active Admin（SRS FR-ADM-001）</summary>
    public const string ErrorMaxAdmins = "ERROR_MAX_ADMINS";

    /// <summary>不可指定為 Admin 接任者（非啟用中的一般 User，或為自己）</summary>
    public const string ErrorTransferTarget = "ERROR_TRANSFER_TARGET";

    public AccountManagementService(AppMainDbContext db, AccessControlService access)
    {
        _db = db;
        _access = access;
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
            .Where(u => u.IsDeleted == 0 && u.Username != "local_operator")
            .OrderByDescending(u => u.RoleLevel)
            .ThenBy(u => u.IsActive == 0 ? 1 : 0) // 停用排最後
            .ThenBy(u => u.DisplayName ?? u.Username)
            .ToListAsync();
    }

    // ═══════════════════════════════════════
    // 建立
    // ═══════════════════════════════════════

    /// <summary>
    /// 新增帳號，回傳臨時密碼明文（只呼叫一次）
    /// </summary>
    public async Task<(bool Success, string? Error, string? TempPassword)>
        CreateUserAsync(string username, string? displayName, int roleLevel, string createdBy)
    {
        if (!_access.TryDemandAccountManagement(nameof(CreateUserAsync), out var op))
            return (false, ErrorPermission, null);
        createdBy = op.Username;

        _db.ChangeTracker.Clear();

        // 驗證 username 格式（英數字 + 底線，3~20 字元）
        if (!UsernameRegex().IsMatch(username))
            return (false, "INVALID_USERNAME", null);

        // 驗證角色：僅限 Operator(1) / Admin(3)
        if (roleLevel != 1 && roleLevel != 3)
            return (false, "INVALID_ROLE", null);

        // 安全守衛：保留帳號名稱（系統特殊帳號不可透過 UI 建立）
        var reserved = new[] { "guest", "local_operator", "system", "admin" };
        if (reserved.Any(r => string.Equals(r, username, StringComparison.OrdinalIgnoreCase)))
            return (false, "RESERVED_USERNAME", null);

        // 檢查 Username 唯一性（忽略大小寫，含已刪除帳號）
        var exists = await _db.Users.WhereUsername(username).AnyAsync();
        if (exists)
            return (false, "USERNAME_EXISTS", null);

        // 帳號數量上限（SRS FR-USR-001、FR-ADM-001）
        if (roleLevel == 1 && await CountUsersAsync() >= SecurityPolicy.MaxActiveUsers)
            return (false, ErrorMaxUsers, null);
        if (roleLevel == 3 && await CountActiveAdminsAsync() >= SecurityPolicy.MaxActiveAdmins)
            return (false, ErrorMaxAdmins, null);

        // 依密碼政策產生隨機臨時密碼（8 碼英數，SRS FR-PWD-004）
        var tempPassword = GenerateRandomPassword(SecurityPolicy.PasswordMinLength);
        var utcNow = DateTime.UtcNow;
        var now = utcNow.ToString("O");

        var user = new User
        {
            Username = username,
            DisplayName = displayName ?? username,
            PasswordHash = AuthService.HashPassword(tempPassword),
            RoleLevel = roleLevel,
            IsActive = 1,
            IsDeleted = 0,
            ForcePasswordChange = 1, // 強制首次登入變更密碼
            TempPasswordExpiresAt = AuthService.NewTemporaryPasswordExpiry(utcNow), // SRS FR-PWD-003
            CreatedAt = now,
            CreatedBy = createdBy,
            UpdatedAt = now,
            UpdatedBy = createdBy,
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        return (true, null, tempPassword);
    }

    // ═══════════════════════════════════════
    // 假刪除
    // ═══════════════════════════════════════

    /// <summary>
    /// 假刪除帳號（含安全守衛）
    /// </summary>
    public async Task<(bool Success, string? Error)>
        DeleteUserAsync(int userId, string operatorUsername)
    {
        if (!_access.TryDemandAccountManagement(nameof(DeleteUserAsync), out var op))
            return (false, ErrorPermission);
        operatorUsername = op.Username;

        _db.ChangeTracker.Clear();

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId && u.IsDeleted == 0);
        if (user == null)
            return (false, "User not found.");

        // 安全守衛：不可刪除系統特殊帳號
        if (user.Username is "local_operator" or "guest")
            return (false, "ERROR_SELF");

        // 安全守衛：不可刪除自己
        if (SecurityPolicy.UsernameComparer.Equals(user.Username, operatorUsername))
            return (false, "ERROR_SELF");

        // 安全守衛：Service 帳號不可從 UI 刪除
        if (user.RoleLevel == 2)
            return (false, "ERROR_SERVICE_DELETE");

        // 安全守衛：不可刪除唯一啟用且未刪除的 Admin
        if (user.RoleLevel == 3)
        {
            var activeAdmins = await CountActiveAdminsAsync();
            if (activeAdmins <= 1)
                return (false, "ERROR_LAST_ADMIN");
        }

        // 執行假刪除（若為待接任 Admin，一併取消轉移）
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

    /// <summary>停用 / 啟用帳號</summary>
    public async Task<(bool Success, string? Error)>
        SetActiveAsync(int userId, bool active, string operatorUsername)
    {
        if (!_access.TryDemandAccountManagement(nameof(SetActiveAsync), out var op))
            return (false, ErrorPermission);
        operatorUsername = op.Username;

        _db.ChangeTracker.Clear();

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId && u.IsDeleted == 0);
        if (user == null)
            return (false, "User not found.");

        // 安全守衛：不可停用自己
        if (!active && SecurityPolicy.UsernameComparer.Equals(user.Username, operatorUsername))
            return (false, "ERROR_SELF");

        // 安全守衛：不可停用系統特殊帳號
        if (!active && user.Username is "guest" or "local_operator")
            return (false, "ERROR_SYSTEM_ACCOUNT");

        // 安全守衛：不可停用唯一啟用的 Admin
        if (!active && user.RoleLevel == 3)
        {
            var activeAdmins = await CountActiveAdminsAsync();
            if (activeAdmins <= 1)
                return (false, "ERROR_LAST_ADMIN");
        }

        // 啟用 Admin 不可使 Active Admin 超過上限（SRS FR-ADM-001）。
        // User 不需檢查：停用中的 User 本來就計入上限，啟用不會增加數量。
        if (active && user.RoleLevel == 3 && user.IsActive == 0
            && await CountActiveAdminsAsync() >= SecurityPolicy.MaxActiveAdmins)
            return (false, ErrorMaxAdmins);

        user.IsActive = active ? 1 : 0;
        if (!active)
            user.AdminTransferRequestedAt = null; // 停用的帳號不可接任 Admin
        user.UpdatedAt = DateTime.UtcNow.ToString("O");
        user.UpdatedBy = operatorUsername;
        await _db.SaveChangesAsync();

        return (true, null);
    }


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
        // Admin：既有規則；Service：可重設所有帳號密碼，但不含 Root（使用者 2026-12-28 定案）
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

        // Service 不可重設 Root 密碼：只接受 User／Service／Admin（RoleLevel 1–3），未來的 Root 角色自動排除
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
    /// Service 本身不可成為 Admin（接任資格僅限一般 User）。
    /// </summary>
    public async Task<(bool Success, string? Error, List<string> FormerAdmins)>
        AssignAdminByServiceAsync(int targetUserId)
    {
        if (!_access.TryDemandService(nameof(AssignAdminByServiceAsync), out var op))
            return (false, ErrorPermission, new());

        _db.ChangeTracker.Clear();

        var target = await _db.Users.FirstOrDefaultAsync(u => u.Id == targetUserId);
        if (!IsSelectableTransferTarget(target, DateTime.UtcNow))
            return (false, ErrorTransferTarget, new());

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

    /// <summary>
    /// Service 可否重設此帳號密碼：User／Service／Admin（RoleLevel 1–3），不含 Root 與系統內建帳號。
    /// 自己的密碼另由「變更密碼」修改。
    /// </summary>
    public static bool CanServiceResetPasswordOf(User u) =>
        u.RoleLevel is >= 1 and <= 3 && u.IsDeleted == 0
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
    // 安全守衛輔助
    // ═══════════════════════════════════════

    /// <summary>
    /// 計入上限的 User 帳號數：未刪除的 User（含停用中）。
    /// 不計系統內建的 guest／local_operator；Admin、Service 另有各自的數量規則。
    /// </summary>
    public async Task<int> CountUsersAsync()
    {
        return await _db.Users
            .CountAsync(u => u.RoleLevel == 1 && u.IsDeleted == 0
                && u.Username != "guest" && u.Username != "local_operator");
    }

    /// <summary>確認系統中啟用且未刪除的 Admin 帳號數量</summary>
    public async Task<int> CountActiveAdminsAsync()
    {
        return await _db.Users
            .CountAsync(u => u.RoleLevel == 3 && u.IsActive == 1 && u.IsDeleted == 0);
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
    private static string GenerateRandomPassword(int length)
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
