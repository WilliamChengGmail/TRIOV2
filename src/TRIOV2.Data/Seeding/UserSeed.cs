using TRIO2026.Core.Entities;

namespace TRIO2026.Data.Seeding;

/// <summary>
/// 正式 User 表種子資料（main.db）
/// 
/// ⚠️ 資安設計：
///   密碼不寫在程式碼中：出廠可由外部設定檔 Database/seed_credentials.json 指定，
///   DbInitializer 執行後會自動刪除該檔案，避免密碼殘留。
///   若檔案不存在，以隨機密碼建立且不顯示、不保存（見 SeedCredentialProvider）；
///   取得密碼的流程為 Root 產生 Service 初始密碼 → Service 重設 Admin 密碼。
/// 
///   seed_credentials.json 格式：
///   {
///     "admin": "YourAdminPassword",
///     "service": "YourServicePassword",
///     "operator": "YourOperatorPassword"
///   }
/// 
/// 製作者: Office of William
/// </summary>
public static class UserSeed
{
    /// <summary>Root 帳號 Id（保留區段，與 guest 99、local_operator 100 相鄰）</summary>
    public const int RootUserId = 98;

    /// <summary>Root 帳號名稱</summary>
    public const string RootUsername = "root";

    /// <summary>
    /// Root 種子密碼的 BCrypt 雜湊（work factor 12），直接寫入 DB；原始碼不保存明碼。
    /// 使用者 2026-12-28 定案：Root 密碼固定在 DB 中，日後由另外的維護管道變更；不經 seed_credentials.json。
    ///
    /// 更換方式：執行 src/Tools/AccountTool →「[5] 產生密碼雜湊」，把輸出的字串貼到這裡。
    /// 注意：只影響之後新建的 DB；既有機台的 Root 密碼不會被種子改變（種子只補入缺少的帳號）。
    /// </summary>
    public const string RootSeedPasswordHash = "$2a$12$lJkcwNLS8Ov2AAO7AlJ1xOnllA4LEIc.xfHcQKpjS9X5DBhFmLtdG";

    /// <summary>
    /// 取得種子資料。密碼由外部提供（不寫在程式碼中）。
    /// </summary>
    /// <param name="credentials">帳號→密碼的對應（從外部檔案讀取）</param>
    /// <param name="passwordHasher">BCrypt 雜湊函數（必填：不再有把明碼放進 PasswordHash 的備援）</param>
    public static List<User> GetSeedData(
        Dictionary<string, string> credentials,
        Func<string, string> passwordHasher)
    {
        var now = DateTime.UtcNow.ToString("o");
        var hash = passwordHasher ?? throw new ArgumentNullException(nameof(passwordHasher));

        return new List<User>
        {
            new()
            {
                Id = 1,
                Username = "admin",
                PasswordHash = hash(credentials.GetValueOrDefault("admin", "")),
                RoleLevel = 3,
                IsActive = 1,
                CreatedAt = now,
                CreatedBy = "SYSTEM",
                DisplayName = "Administrator",
                ForcePasswordChange = 1, // 強制首次登入變更密碼
                IsInstallationAdmin = 1, // 安裝初始階段產生的 Admin（使用者 2026-12-29 定案）
            },
            new()
            {
                Id = 2,
                Username = "service",
                PasswordHash = hash(credentials.GetValueOrDefault("service", "")),
                RoleLevel = 2,
                IsActive = 1,
                CreatedAt = now,
                CreatedBy = "SYSTEM",
                DisplayName = "Service Engineer",
                ForcePasswordChange = 1,
            },
            new()
            {
                Id = 3,
                Username = "operator",
                PasswordHash = hash(credentials.GetValueOrDefault("operator", "")),
                RoleLevel = 1,
                IsActive = 1,
                CreatedAt = now,
                CreatedBy = "SYSTEM",
                DisplayName = "Operator",
                ForcePasswordChange = 1,
            },

            // ── Root：出廠前後最高級別維護用的獨立特殊帳號（不等於 Admin Role，不出現在帳號列表） ──
            new()
            {
                Id = RootUserId,
                Username = RootUsername,
                PasswordHash = RootSeedPasswordHash, // 已是雜湊，不再經 passwordHasher
                RoleLevel = 4,                  // Root
                IsActive = 1,
                CreatedAt = now,
                CreatedBy = "SYSTEM",
                DisplayName = "plexbio_root",
                ForcePasswordChange = 0,        // 密碼由維護管道管理，不強制變更
                Notes = "Root 特殊帳號。出廠前後最高級別維護用；登入後沿用 Service Mode。",
            },

            // ── 舊版免登入模式的特殊帳號（沒有密碼，無法登入；保留在 DB，使用者 2026-12-29 定案） ──
            new()
            {
                Id = 100,
                Username = "local_operator",
                PasswordHash = "",              // 沒有密碼：AuthService 一律拒絕登入
                RoleLevel = 1,                  // Operator（固定）
                IsActive = 1,
                CreatedAt = now,
                CreatedBy = "SYSTEM",
                DisplayName = "Local Operator",
                ForcePasswordChange = 0,
                Notes = "舊版免登入模式的特殊帳號。沒有密碼，無法登入；保留在 DB。",
            },

            // ── Guest 特殊帳號（舊版免密碼登入已移除；沒有密碼，無法登入；保留在 DB，使用者 2026-12-29 定案） ──
            new()
            {
                Id = 99,
                Username = "guest",
                PasswordHash = "",              // 沒有密碼：AuthService 一律拒絕登入
                RoleLevel = 1,                  // Operator（固定）
                IsActive = 1,
                CreatedAt = now,
                CreatedBy = "SYSTEM",
                DisplayName = "Anonymous",
                ForcePasswordChange = 0,
                Notes = "Guest 特殊帳號。舊版免密碼登入已移除，沒有密碼，無法登入；保留在 DB。",
            },
        };
    }
}
