using TRIO2026.Core;
using TRIO2026.Core.Entities;
using TRIO2026.Core.Enums;

namespace TRIO2026.App.Services;

/// <summary>
/// 服務層權限檢查（SRS FR-SVC-008、FR-USR-004、NFR-SEC-005）
///
/// 權限一律在服務層判斷，不依賴畫面是否顯示按鈕：
///   - Demand*：呼叫者角色不足時拋出 <see cref="UnauthorizedAccessException"/> 並寫入稽核 Log
///   - ScopeTestRecords / CanAccessRecord：Data 可見範圍（User 只看自己，Admin 看全部）
///
/// 角色以 <see cref="SessionService.CurrentUser"/> 為準，呼叫端傳入的帳號名稱不作為授權依據。
/// </summary>
public class AccessControlService
{
    private readonly SessionService _session;

    public AccessControlService(SessionService session)
    {
        _session = session;
    }

    /// <summary>目前登入者（未登入為 null）</summary>
    public User? CurrentUser => _session.CurrentUser;

    /// <summary>目前登入者是否為 Admin</summary>
    public bool IsAdmin => _session.IsAuthenticated && _session.CurrentRole == RoleLevel.Admin;

    /// <summary>目前登入者是否為 Service</summary>
    public bool IsService => _session.IsAuthenticated && _session.CurrentRole == RoleLevel.Service;

    /// <summary>目前登入者是否為 Root（獨立特殊帳號，不等於 Admin Role）</summary>
    public bool IsRoot => _session.IsAuthenticated && _session.CurrentRole == RoleLevel.Root;

    /// <summary>
    /// 維護角色：Service、Root。登入後進 Service Mode，不執行 IntelliPlex／Custom program，
    /// 可在帳號列表立即指定 Admin（使用者 2026-12-28 定案）。
    /// </summary>
    public bool IsMaintenanceRole => IsService || IsRoot;

    /// <summary>
    /// 可完整管理帳號（建立、刪除、停用／啟用、解鎖）的角色：Admin、Root（Root 可管理系統中所有帳號）。
    /// 登出後轉移 Admin 僅限 Admin；Service 的帳號權限另見 CanOpenAccountManagement。
    /// </summary>
    public bool CanManageAccounts => IsAdmin || IsRoot;

    /// <summary>
    /// 可進入帳號管理頁、檢視帳號清單的角色：Admin、Service、Root（使用者 2026-12-28 定案）。
    /// Service 在頁面中只能設定非 Service 帳號的密碼與立即指定 Admin。
    /// </summary>
    public bool CanOpenAccountManagement => IsAdmin || IsService || IsRoot;

    /// <summary>
    /// 可建立、刪除帳號：Admin、Service、Root（使用者 2026-12-29 定案；一般 User 不可）。
    /// 新帳號一律為 User；Service 不可刪除 Service／Root。
    /// </summary>
    public bool CanCreateOrDeleteAccounts => IsAdmin || IsService || IsRoot;

    /// <summary>
    /// 可執行 IntelliPlex／Custom program（開始實驗、儲存程式）的角色：Admin、User。
    /// Service、Root 不執行程式（SRS FR-SVC-006；使用者 2026-12-28 定案）。UV 除污不在此限（使用者 2026-12-31 定案：Service 可執行）。
    /// </summary>
    public bool CanRunPrograms => _session.IsAuthenticated
        && _session.CurrentRole is RoleLevel.Admin or RoleLevel.Operator;

    /// <summary>要求可執行程式（Admin 或 User），否則寫入稽核 Log 並拋出例外</summary>
    public User DemandRunProgram(string action)
    {
        var user = DemandAuthenticated(action);
        if (!CanRunPrograms) throw Deny(action, $"role={user.RoleLevel}");
        return user;
    }

    /// <summary>
    /// 可變更自己的顯示名稱：已登入的 User、Admin、Service；Root 不提供（直接從 DB 更改。使用者 2026-12-31 定案）
    /// </summary>
    public bool CanChangeOwnDisplayName => _session.IsAuthenticated
        && _session.CurrentRole is RoleLevel.Operator or RoleLevel.Admin or RoleLevel.Service;

    /// <summary>檢查是否可變更自己的顯示名稱；不足時寫入稽核 Log 並回傳 false</summary>
    public bool TryDemandChangeOwnDisplayName(string action, out User operatorUser)
        => TryDemand(CanChangeOwnDisplayName, action, out operatorUser);

    /// <summary>要求可進入帳號管理（Admin 或 Service），否則拋出例外</summary>
    public User DemandAccountManagementView(string action)
    {
        var user = DemandAuthenticated(action);
        if (!CanOpenAccountManagement) throw Deny(action, $"role={user.RoleLevel}");
        return user;
    }

    /// <summary>檢查登入者是否為維護角色（Service 或 Root）；不足時寫入稽核 Log 並回傳 false</summary>
    public bool TryDemandMaintenanceRole(string action, out User operatorUser)
        => TryDemand(IsMaintenanceRole, action, out operatorUser);

    /// <summary>檢查登入者是否可建立、刪除帳號；不足時寫入稽核 Log 並回傳 false</summary>
    public bool TryDemandCreateOrDeleteAccounts(string action, out User operatorUser)
        => TryDemand(CanCreateOrDeleteAccounts, action, out operatorUser);

    /// <summary>檢查登入者是否為 Root；不足時寫入稽核 Log 並回傳 false</summary>
    public bool TryDemandRoot(string action, out User operatorUser)
        => TryDemand(IsRoot, action, out operatorUser);

    private bool TryDemand(bool allowed, string action, out User operatorUser)
    {
        var user = _session.CurrentUser;
        if (user != null && allowed)
        {
            operatorUser = user;
            return true;
        }
        _ = Deny(action, user == null ? "not authenticated" : $"role={user.RoleLevel}");
        operatorUser = null!;
        return false;
    }

    /// <summary>要求已登入，否則拋出例外</summary>
    public User DemandAuthenticated(string action)
    {
        if (_session.CurrentUser is { } user) return user;
        throw Deny(action, "not authenticated");
    }

    /// <summary>要求可管理帳號，否則拋出例外；回傳登入者（作為操作者記錄）</summary>
    public User DemandAccountManagement(string action)
    {
        var user = DemandAuthenticated(action);
        if (!CanManageAccounts) throw Deny(action, $"role={user.RoleLevel}");
        return user;
    }

    /// <summary>
    /// 檢查是否可管理帳號；不足時寫入稽核 Log 並回傳 false（供回傳錯誤碼的服務方法使用）
    /// </summary>
    public bool TryDemandAccountManagement(string action, out User operatorUser)
        => TryDemand(CanManageAccounts, action, out operatorUser);

    /// <summary>
    /// 依登入者角色限制 TestRecord 查詢範圍；未登入回傳空集合。
    /// Service、Root 不看實驗 Data（使用者 2026-12-29 定案：維護角色只看系統層級、Log 等），一律回傳空集合。
    /// </summary>
    public IQueryable<TestRecord> ScopeTestRecords(IQueryable<TestRecord> query)
    {
        var user = _session.CurrentUser;
        if (user == null || IsMaintenanceRole) return query.Where(_ => false);
        if (IsAdmin) return query;
        var userId = user.Id;
        return query.Where(r => r.OperatorUserId == userId);
    }

    /// <summary>登入者是否可存取指定擁有者的 Data</summary>
    public bool CanAccessRecord(int? operatorUserId)
    {
        var user = _session.CurrentUser;
        if (user == null || IsMaintenanceRole) return false; // Service、Root 不看實驗 Data
        return IsAdmin || operatorUserId == user.Id;
    }

    /// <summary>要求可存取指定 Data，否則拋出例外</summary>
    public void DemandRecordAccess(int recordId, int? operatorUserId, string action)
    {
        if (!CanAccessRecord(operatorUserId))
            throw Deny(action, $"recordId={recordId}, owner={operatorUserId?.ToString() ?? "null"}");
    }

    private UnauthorizedAccessException Deny(string action, string detail)
    {
        var who = _session.CurrentUser?.Username ?? "(anonymous)";
        EventLogService.Instance?.LogWarning("Auth", nameof(AccessControlService),
            ErrorCodes.AccessDenied, $"Access denied: {action}", $"User={who}, {detail}");
        return new UnauthorizedAccessException($"Access denied: {action}");
    }
}
