using System.Security.Cryptography;
using System.Text.Json;
using TRIO2026.Data.Extensions;

namespace TRIO2026.Data.Seeding;

/// <summary>
/// 種子密碼供應器 — 提供 admin／service／operator 種子帳號的初始密碼（root 另以雜湊寫在 UserSeed）
///
/// ⚠️ 資安設計（2026-12-29 修正：密碼不再印到 Console，也不寫入檔案）：
///   1. 只有 main.db 需要補入種子帳號時才會呼叫（DatabaseInitializer 延後載入），平常啟動不產生密碼。
///   2. 出廠可放置 Database/seed_credentials.json 指定密碼；讀取後由 DatabaseInitializer 覆寫並刪除。
///      檔案缺少的帳號以隨機密碼補上（不會用空字串建立密碼）。
///   3. 沒有檔案時，以隨機強密碼建立，只存在記憶體並雜湊後寫入 DB：
///      不顯示、不寫檔、不寫 log。取得密碼的正規流程：Root 產生 Service 初始密碼 →
///      Service 在帳號管理重設 Admin 的密碼。
///   4. Console 與 StartupLogger 只記錄來源與帳號名稱，永遠不輸出密碼。
///
/// seed_credentials.json 格式：
///   {
///     "admin": "YourPassword",
///     "service": "YourPassword",
///     "operator": "YourPassword"
///   }
///
/// 製作者: Office of William
/// </summary>
public static class SeedCredentialProvider
{
    public const string CredentialFileName = "seed_credentials.json";

    /// <summary>需要初始密碼的種子帳號與隨機密碼長度</summary>
    private static readonly (string Username, int Length)[] SeedAccounts =
    {
        ("admin", 16), ("service", 16), ("operator", 12)
    };

    /// <summary>此帳號是否使用種子密碼（admin、service、operator）</summary>
    public static bool UsesSeedPassword(string username)
        => SeedAccounts.Any(a => string.Equals(a.Username, username, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// 讀取 seed_credentials.json，沒有檔案（或缺少帳號）時以隨機密碼補上。結果只在記憶體中。
    /// </summary>
    /// <param name="databaseDir">Database 目錄路徑</param>
    /// <returns>帳號→密碼對應</returns>
    public static Dictionary<string, string> LoadOrGenerate(string databaseDir)
    {
        var filePath = Path.Combine(databaseDir, CredentialFileName);
        var creds = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        if (File.Exists(filePath))
        {
            try
            {
                var fromFile = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(filePath));
                foreach (var (user, pwd) in fromFile ?? new())
                    if (!string.IsNullOrWhiteSpace(pwd)) creds[user] = pwd;
            }
            catch (Exception ex)
            {
                Report("Warn", $"{CredentialFileName} 無法解析，改用隨機密碼", ex.GetType().Name);
            }
        }

        var fileAccounts = SeedAccounts.Where(a => creds.ContainsKey(a.Username)).Select(a => a.Username).ToList();
        var randomAccounts = new List<string>();
        foreach (var (user, length) in SeedAccounts)
        {
            if (creds.ContainsKey(user)) continue;
            creds[user] = GenerateSecurePassword(length);
            randomAccounts.Add(user);
        }

        // 只記錄來源與帳號名稱，不輸出密碼
        if (fileAccounts.Count > 0)
            Report("Info", $"種子帳號密碼取自 {CredentialFileName}", $"Accounts={string.Join(", ", fileAccounts)}");
        if (randomAccounts.Count > 0)
            Report("Info", "種子帳號以隨機密碼建立（不顯示、不保存）；請由 Root 產生 Service 初始密碼，再由 Service 重設 Admin 密碼",
                $"Accounts={string.Join(", ", randomAccounts)}");

        return creds;
    }

    /// <summary>
    /// 銷毀密碼檔（DbInitializer 完成後呼叫；不論這次是否用到都刪除，避免明碼殘留）
    /// </summary>
    public static void DeleteCredentialFile(string databaseDir)
    {
        var filePath = Path.Combine(databaseDir, CredentialFileName);
        if (File.Exists(filePath))
        {
            // 安全刪除：先覆寫再刪除
            var bytes = new byte[new FileInfo(filePath).Length];
            RandomNumberGenerator.Fill(bytes);
            File.WriteAllBytes(filePath, bytes);
            File.Delete(filePath);
            Report("Info", $"密碼檔已安全銷毀: {CredentialFileName}");
        }
    }

    private static void Report(string level, string message, string? detail = null)
    {
        Console.WriteLine($"[SeedCredential] {message}{(detail == null ? "" : $" ({detail})")}");
        var log = StartupLogger.Current;
        if (level == "Warn") log?.Warn("SeedCredential", message, detail);
        else log?.Info("SeedCredential", message, detail);
    }

    /// <summary>產生密碼學安全的隨機密碼（含大小寫、數字、符號）</summary>
    internal static string GenerateSecurePassword(int length)
    {
        const string upper = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        const string lower = "abcdefghijklmnopqrstuvwxyz";
        const string digits = "0123456789";
        const string special = "!@#$%&*";
        const string all = upper + lower + digits + special;

        var password = new char[length];
        password[0] = upper[RandomNumberGenerator.GetInt32(upper.Length)];
        password[1] = lower[RandomNumberGenerator.GetInt32(lower.Length)];
        password[2] = digits[RandomNumberGenerator.GetInt32(digits.Length)];
        password[3] = special[RandomNumberGenerator.GetInt32(special.Length)];
        for (var i = 4; i < length; i++)
            password[i] = all[RandomNumberGenerator.GetInt32(all.Length)];

        // Fisher-Yates 洗牌
        for (var i = length - 1; i > 0; i--)
        {
            var j = RandomNumberGenerator.GetInt32(i + 1);
            (password[i], password[j]) = (password[j], password[i]);
        }
        return new string(password);
    }
}
