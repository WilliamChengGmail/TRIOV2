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

    /// <summary>
    /// 可完整管理帳號（建立、刪除、停用／啟用、解鎖、登出後轉移 Admin）的角色：Admin。
    /// Service 的帳號權限另見 CanOpenAccountManagement／CanServiceResetPassword。
    /// </summary>
    public bool CanManageAccounts => IsAdmin;

    /// <summary>
    /// 可進入帳號管理頁、檢視帳號清單的角色：Admin、Service（使用者 2026-12-28 定案）。
    /// Service 在頁面中只能重設密碼與立即指定 Admin。
    /// </summary>
    public bool CanOpenAccountManagement => IsAdmin || IsService;

    /// <summary>要求可進入帳號管理（Admin 或 Service），否則拋出例外</summary>
    public User DemandAccountManagementView(string action)
    {
        var user = DemandAuthenticated(action);
        if (!CanOpenAccountManagement) throw Deny(action, $"role={user.RoleLevel}");
        return user;
    }

    /// <summary>檢查登入者是否為 Service；不足時寫入稽核 Log 並回傳 false</summary>
    public bool TryDemandService(string action, out User operatorUser)
    {
        var user = _session.CurrentUser;
        if (user != null && IsService)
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
    {
        var user = _session.CurrentUser;
        if (user != null && CanManageAccounts)
        {
            operatorUser = user;
            return true;
        }
        _ = Deny(action, user == null ? "not authenticated" : $"role={user.RoleLevel}");
        operatorUser = null!;
        return false;
    }

    /// <summary>依登入者角色限制 TestRecord 查詢範圍；未登入回傳空集合</summary>
    public IQueryable<TestRecord> ScopeTestRecords(IQueryable<TestRecord> query)
    {
        var user = _session.CurrentUser;
        if (user == null) return query.Where(_ => false);
        if (IsAdmin) return query;
        var userId = user.Id;
        return query.Where(r => r.OperatorUserId == userId);
    }

    /// <summary>登入者是否可存取指定擁有者的 Data</summary>
    public bool CanAccessRecord(int? operatorUserId)
    {
        var user = _session.CurrentUser;
        if (user == null) return false;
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
