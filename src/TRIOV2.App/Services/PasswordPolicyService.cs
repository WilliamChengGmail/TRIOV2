using TRIO2026.Core.Security;

namespace TRIO2026.App.Services;

/// <summary>
/// 密碼原則驗證服務（SRS FR-PWD-004：Root／Service／Admin／User 共用同一政策）。
///
/// 規則寫在 <see cref="SecurityPolicy"/>，不再由 DB 設定：
///   - 長度 8～32 碼
///   - 至少 1 個英文字母與 1 個數字（不分大小寫、不要求符號，符號可輸入）
///
/// 密碼原則僅在「設定/變更密碼」時驗證，不在「登入」時驗證。
/// roleLevel 參數保留以相容既有呼叫端，目前不影響規則。
///
/// 製作者: Office of William
/// </summary>
public class PasswordPolicyService
{
    public PasswordPolicyService()
    {
    }

    /// <summary>
    /// 驗證密碼是否符合原則
    /// </summary>
    /// <returns>null = 通過；string = 第一個不符合的原則錯誤訊息</returns>
    public string? Validate(string password, int roleLevel)
    {
        if (string.IsNullOrWhiteSpace(password))
            return GetLocalized("PasswordUI.PasswordEmpty");

        if (password.Length < SecurityPolicy.PasswordMinLength)
            return string.Format(GetLocalized("PasswordUI.RuleMinLength"), SecurityPolicy.PasswordMinLength);

        if (password.Length > SecurityPolicy.PasswordMaxLength)
            return string.Format(GetLocalized("PasswordUI.RuleMaxLength"), SecurityPolicy.PasswordMaxLength);

        // BCrypt 72 位元組硬限（多位元組字元可能在 32 字內超過）
        if (System.Text.Encoding.UTF8.GetByteCount(password) > SecurityPolicy.BCryptMaxBytes)
            return GetLocalized("PasswordUI.BCryptLimit");

        if (!SecurityPolicy.HasLetter(password))
            return GetLocalized("PasswordUI.RuleRequireLetter");

        if (!SecurityPolicy.HasDigit(password))
            return GetLocalized("PasswordUI.RuleRequireDigit");

        return null;
    }

    /// <summary>
    /// 取得所有驗證規則與目前是否通過（供 UI 即時顯示）
    /// </summary>
    public List<PolicyRule> GetPolicyRules(string? password, int roleLevel)
    {
        password ??= "";
        return new List<PolicyRule>
        {
            new(string.Format(GetLocalized("PasswordUI.RuleMinLength"), SecurityPolicy.PasswordMinLength),
                password.Length >= SecurityPolicy.PasswordMinLength),
            new(string.Format(GetLocalized("PasswordUI.RuleMaxLength"), SecurityPolicy.PasswordMaxLength),
                password.Length == 0 || password.Length <= SecurityPolicy.PasswordMaxLength),
            new(GetLocalized("PasswordUI.RuleRequireLetter"), SecurityPolicy.HasLetter(password)),
            new(GetLocalized("PasswordUI.RuleRequireDigit"), SecurityPolicy.HasDigit(password)),
        };
    }

    /// <summary>
    /// 取得密碼原則的文字提示（用於 UI 顯示）
    /// </summary>
    public string GetPolicyHint(int roleLevel)
        => string.Format(GetLocalized("PasswordUI.RuleMinLength"), SecurityPolicy.PasswordMinLength)
           + " ~ " + string.Format(GetLocalized("PasswordUI.RuleMaxLength"), SecurityPolicy.PasswordMaxLength)
           + ", " + GetLocalized("PasswordUI.RuleRequireLetter")
           + ", " + GetLocalized("PasswordUI.RuleRequireDigit");

    private static string GetLocalized(string key)
    {
        return LocalizationService.Instance?[key] ?? key;
    }

    // ═══════════════════════════════════════
    // 規則結果記錄
    // ═══════════════════════════════════════

    /// <summary>密碼原則規則結果</summary>
    public record PolicyRule(string Description, bool IsMet);
}
