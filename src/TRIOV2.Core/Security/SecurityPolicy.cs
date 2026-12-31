namespace TRIO2026.Core.Security;

/// <summary>
/// 帳號、登入與密碼的固定規則（依 2026.09.22 SRS「帳號分級與資料存取控制需求」）。
///
/// 這些值原本存在 system_config.db（LoginUI／PasswordPolicy／Auth／AccountMgmt），
/// 因 SRS 已定案，改寫在程式碼中，不再由 DB 調整。
/// 決策紀錄見 docs/SRS-設定落實程式碼-執行計劃.md。
/// </summary>
public static class SecurityPolicy
{
    // ── 登入失敗鎖定（TBD-011） ──

    /// <summary>連續登入失敗幾次後鎖定帳號</summary>
    public const int MaxFailedAttempts = 5;

    /// <summary>帳號鎖定分鐘數（到期自動解除，Admin 可立即解鎖）</summary>
    public const int LockoutMinutes = 15;

    // ── 閒置鎖定（TBD-012） ──

    /// <summary>閒置幾分鐘後鎖定畫面（只鎖定，不登出）</summary>
    public const int IdleLockMinutes = 15;

    /// <summary>鎖定前幾秒顯示提醒</summary>
    public const int IdleWarningSeconds = 60;

    /// <summary>鎖定前提醒是否顯示倒數</summary>
    public const bool IdleCountdownVisible = false;

    // ── 密碼政策（FR-PWD-004：全角色共用） ──

    public const int PasswordMinLength = 8;
    public const int PasswordMaxLength = 32;

    /// <summary>BCrypt 只取前 72 位元組</summary>
    public const int BCryptMaxBytes = 72;

    /// <summary>暫時密碼（初始化密碼）有效分鐘數（FR-PWD-003）</summary>
    public const int TemporaryPasswordValidMinutes = 5;

    /// <summary>
    /// 密碼至少需包含 1 個英文字母與 1 個數字；不分大小寫，不要求符號（符號可輸入）。
    /// </summary>
    public static bool HasLetter(string s) => s.Any(c => c is >= 'a' and <= 'z' or >= 'A' and <= 'Z');
    public static bool HasDigit(string s) => s.Any(char.IsAsciiDigit);

    // ── 帳號（FR-USR-001、FR-ADM-001、FR-ROOT-002、FR-SVC-002） ──

    /// <summary>
    /// User 帳號上限（不含已刪除帳號，含停用中）。Admin 計入 User；Service、Root 不計入（使用者 2026-12-31 定案）。
    /// </summary>
    public const int MaxActiveUsers = 100;

    /// <summary>同一時間 Active Admin 帳號上限</summary>
    public const int MaxActiveAdmins = 1;

    /// <summary>帳號名稱比對方式：忽略大小寫</summary>
    public static readonly StringComparer UsernameComparer = StringComparer.OrdinalIgnoreCase;

    // ── 資料保存（FR-DATA-001、§13） ──

    /// <summary>實驗 Data 保存天數；資料產生日期 + (RetentionDays + 1) 天為刪除日</summary>
    public const int DataRetentionDays = 90;
}
