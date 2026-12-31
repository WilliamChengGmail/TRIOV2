using TRIO2026.Core.Interfaces;
using TRIO2026.Core.Models;

namespace TRIO2026.App.Services;

/// <summary>
/// 實驗執行的服務層權限檢查（SRS FR-SVC-006、NFR-SEC-005）。
///
/// 包住實際的 <see cref="IRunExecutionService"/>（目前為模擬實作，之後換成硬體實作時只換內層），
/// 開始實驗前要求登入者為 Admin 或 User；Service、Root、未登入一律拒絕、寫入稽核 Log（WRN-9015）
/// 並拋出 <see cref="UnauthorizedAccessException"/>，內層不會被呼叫。
/// 暫停／繼續／停止不檢查：停止屬於安全動作，且實驗進行中鎖定畫面不允許換人登入。
/// </summary>
public sealed class AccessControlledRunExecutionService : IRunExecutionService
{
    private readonly IRunExecutionService _inner;
    private readonly AccessControlService _access;

    public AccessControlledRunExecutionService(IRunExecutionService inner, AccessControlService access)
    {
        _inner = inner;
        _access = access;
    }

    public RunProgress Current => _inner.Current;

    public event EventHandler<RunProgress>? ProgressChanged
    {
        add => _inner.ProgressChanged += value;
        remove => _inner.ProgressChanged -= value;
    }

    public Task StartAsync(RunSession session)
    {
        _access.DemandRunProgram($"Run.Start({session.ProgramType})");
        return _inner.StartAsync(session);
    }

    public Task PauseAsync() => _inner.PauseAsync();

    public Task ResumeAsync() => _inner.ResumeAsync();

    public Task StopAsync() => _inner.StopAsync();
}

/// <summary>
/// 已儲存 Custom program 的服務層權限檢查：儲存（新增／覆蓋）限 Admin、User；讀取清單不檢查。
/// </summary>
public sealed class AccessControlledSavedProgramStore : ISavedProgramStore
{
    private readonly ISavedProgramStore _inner;
    private readonly AccessControlService _access;

    public AccessControlledSavedProgramStore(ISavedProgramStore inner, AccessControlService access)
    {
        _inner = inner;
        _access = access;
    }

    public Task<IReadOnlyList<SavedProgramInfo>> GetAllAsync(CancellationToken cancellationToken = default)
        => _inner.GetAllAsync(cancellationToken);

    public Task SaveAsync(int slot, string name, CustomProgramSettings settings, string userName,
        CancellationToken cancellationToken = default)
    {
        _access.DemandRunProgram($"SavedProgram.Save(slot={slot})");
        return _inner.SaveAsync(slot, name, settings, userName, cancellationToken);
    }
}
