using Microsoft.EntityFrameworkCore;
using TRIO2026.Core.Entities;

namespace TRIO2026.Data.Extensions;

/// <summary>User 查詢擴充方法</summary>
public static class UserQueryExtensions
{
    /// <summary>
    /// 依帳號名稱篩選，忽略大小寫（SRS FR-ROOT-002、FR-SVC-002；
    /// 與 SecurityPolicy.UsernameComparer 一致）。
    /// 帳號名稱限英數字與底線，SQLite NOCASE（僅處理 ASCII）即足夠。
    /// 舊 DB 若有僅大小寫不同的帳號，完全相符者排在最前。
    /// </summary>
    public static IQueryable<User> WhereUsername(this IQueryable<User> query, string username)
        => query
            .Where(u => EF.Functions.Collate(u.Username, "NOCASE") == username)
            .OrderBy(u => u.Username == username ? 0 : 1)
            .ThenBy(u => u.Id);
}
