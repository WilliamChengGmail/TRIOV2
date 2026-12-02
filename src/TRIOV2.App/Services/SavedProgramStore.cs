using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TRIO2026.Core.Entities;
using TRIO2026.Core.Interfaces;
using TRIO2026.Core.Models;
using TRIO2026.Data.Contexts;

namespace TRIO2026.App.Services;

/// <summary>
/// 已儲存 Custom program 的存取（main.db 的 SavedProgram 表）。
/// 每次存取建立獨立的 DbContext scope，避免長時間持有同一個 DbContext。
/// </summary>
public class SavedProgramStore : ISavedProgramStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = false };

    private readonly IServiceScopeFactory _scopeFactory;

    public SavedProgramStore(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    public async Task<IReadOnlyList<SavedProgramInfo>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppMainDbContext>();

        var rows = await db.SavedPrograms.AsNoTracking()
            .Where(p => p.Slot >= 1 && p.Slot <= SavedProgram.MaxSlots)
            .OrderBy(p => p.Slot)
            .ToListAsync(cancellationToken);

        return rows.Select(p => new SavedProgramInfo(
                p.Slot, p.Name, Deserialize(p.SettingsJson), p.UpdatedAt ?? p.CreatedAt))
            .ToList();
    }

    public async Task SaveAsync(int slot, string name, CustomProgramSettings settings, string userName,
        CancellationToken cancellationToken = default)
    {
        if (slot < 1 || slot > SavedProgram.MaxSlots)
            throw new ArgumentOutOfRangeException(nameof(slot), slot, $"Slot must be 1..{SavedProgram.MaxSlots}");

        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppMainDbContext>();

        var now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        var json = JsonSerializer.Serialize(settings, JsonOptions);
        var existing = await db.SavedPrograms.FirstOrDefaultAsync(p => p.Slot == slot, cancellationToken);

        if (existing is null)
        {
            db.SavedPrograms.Add(new SavedProgram
            {
                Slot = slot,
                Name = name,
                SettingsJson = json,
                CreatedAt = now,
                CreatedBy = userName,
            });
        }
        else
        {
            existing.Name = name;
            existing.SettingsJson = json;
            existing.UpdatedAt = now;
            existing.UpdatedBy = userName;
        }

        await db.SaveChangesAsync(cancellationToken);
        EventLogService.Instance?.LogInfo("Run", "SavedProgram", TRIO2026.Core.ErrorCodes.GeneralInfo,
            existing is null ? "Program Saved" : "Program Overwritten", $"Slot={slot}, Name={name}, By={userName}");
    }

    private static CustomProgramSettings Deserialize(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<CustomProgramSettings>(json, JsonOptions) ?? new CustomProgramSettings();
        }
        catch (JsonException)
        {
            // 內容損毀時以預設值帶入，使用者仍需在 19～21 逐頁確認
            return new CustomProgramSettings();
        }
    }
}
