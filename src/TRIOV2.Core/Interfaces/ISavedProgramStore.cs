using TRIO2026.Core.Models;

namespace TRIO2026.Core.Interfaces;

/// <summary>
/// 已儲存 Custom program 的存取（18 讀取清單；14.3／14.4 儲存或覆蓋）。
/// </summary>
public interface ISavedProgramStore
{
    /// <summary>依槽位排序的已儲存程式（只含有內容的槽位）</summary>
    Task<IReadOnlyList<SavedProgramInfo>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>儲存到指定槽位；槽位已有程式時覆蓋</summary>
    Task SaveAsync(int slot, string name, CustomProgramSettings settings, string userName,
        CancellationToken cancellationToken = default);
}

/// <summary>已儲存程式（含解析後的設定）</summary>
/// <param name="Slot">槽位 1～SavedProgram.MaxSlots</param>
/// <param name="Name">顯示名稱</param>
/// <param name="Settings">設定內容</param>
/// <param name="SavedAt">最後儲存時間（本地時間字串，可能為空）</param>
public sealed record SavedProgramInfo(int Slot, string Name, CustomProgramSettings Settings, string SavedAt);
