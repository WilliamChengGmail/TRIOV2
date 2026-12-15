using TRIO2026.Core.Enums;
using TRIO2026.Core.Interfaces;
using TRIO2026.Core.Models;

namespace TRIO2026.App.ViewModels.Run;

/// <summary>步驟需要的硬體服務（由 AppShell 從 DI 取得後傳入）</summary>
public sealed record RunServices(
    IEnvironmentControlService Environment,
    IBarcodeScannerService Scanner,
    IDeckInspectionService Inspection,
    IRunExecutionService Execution,
    ISavedProgramStore SavedPrograms);

/// <summary>
/// 依流程類型建立步驟清單（對應 ref_doc 線框圖的畫面順序）。
///
/// 目前全部為 PlaceholderStepViewModel；之後逐一換成實際的步驟 ViewModel。
/// 線框圖中的子畫面（06.1、07.1、14.1、15.1 等）是對話框，不列為步驟。
/// </summary>
public static class RunStepCatalog
{
    public static List<RunStepViewModel> Build(RunSession session, RunServices services)
    {
        return session.ProgramType == RunProgramType.Custom
            ? BuildCustom(session, services)
            : BuildIntelliPlex(session, services);
    }

    private static List<RunStepViewModel> BuildIntelliPlex(RunSession s, RunServices sv) => new()
    {
        new ScanKitStepViewModel(s, sv.Environment, sv.Scanner),
        new SampleEntryStepViewModel(s, sv.Scanner),
        new SampleConfirmStepViewModel(s),
        new BufferVolumeStepViewModel(s, sv.Environment),
        new PlacementHintStepViewModel(s),
        new ProgramInfoStepViewModel(s),
        new DeepTubeStepViewModel(s),
        new AutoCheckStepViewModel(s, sv.Inspection),
        new InspectionStepViewModel(s, sv.Inspection),
        new RunningStepViewModel(s, sv.Execution, sv.Environment),
    };

    private static List<RunStepViewModel> BuildCustom(RunSession s, RunServices sv) => new()
    {
        new SavedProgramsStepViewModel(s, sv.SavedPrograms),
        new PcrPlateSetupStepViewModel(s),
        new CustomAssayStepViewModel(s, sv.Environment, sv.Scanner),
        new SampleEntryStepViewModel(s, sv.Scanner),
        new SampleConfirmStepViewModel(s),
        new PlateLayoutStepViewModel(s),
        new CustomBufferVolumeStepViewModel(s, sv.Environment),
        new PlacementHintStepViewModel(s),
        new ProgramInfoStepViewModel(s),
        new DeepTubeStepViewModel(s),
        new AutoCheckStepViewModel(s, sv.Inspection),
        new InspectionStepViewModel(s, sv.Inspection),
        new RunningStepViewModel(s, sv.Execution, sv.Environment),
    };

    private static PlaceholderStepViewModel P(RunSession s, string code, string titleKey,
        string? nextTextKey = null, bool canGoBack = true, bool canGoHome = true)
        => new(s, code, titleKey, nextTextKey, canGoBack, canGoHome);
}
