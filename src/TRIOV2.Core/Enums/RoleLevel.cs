namespace TRIO2026.Core.Enums;

/// <summary>
/// 角色等級列舉
/// </summary>
public enum RoleLevel
{
    /// <summary>操作員 — 基本操作權限</summary>
    Operator = 1,
    /// <summary>Service 工程師 — 系統設定 + 進階維護</summary>
    Service = 2,
    /// <summary>管理員 — 全部權限（含帳號管理）</summary>
    Admin = 3,
    /// <summary>
    /// Root — 出廠前後最高級別維護用的獨立特殊帳號（username root），不等於 Admin Role。
    /// 登入後沿用 Service Mode，不出現在帳號列表，密碼固定於 DB、由另外的維護管道變更。
    /// </summary>
    Root = 4
}
