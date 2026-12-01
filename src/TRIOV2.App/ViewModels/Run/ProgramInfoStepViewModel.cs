using TRIO2026.App.Services;
using TRIO2026.Core.Models;

namespace TRIO2026.App.ViewModels.Run;

/// <summary>
/// 11 程式資訊確認（IntelliPlex／Custom 共用）。
///
/// 線框圖 11：確認流程資訊。唯讀顯示
///   左：IntelliPrep Extraction（套組、萃取樣本體積、溶出體積）與 Quantification 用量
///   右：IntelliPlex Detection Kit 清單，以及本次樣本數與 PCR plate ID
/// 按 Check 進入 12 液位檢查設定。
/// </summary>
public sealed class ProgramInfoStepViewModel : RunStepViewModel
{
    /// <summary>每個樣本取用於定量的體積 µL（線框圖 11 為 2 µL，暫定固定值）</summary>
    public const int QuantificationVolumeUl = 2;

    private readonly LocalizationService _loc = LocalizationService.Instance;

    public ProgramInfoStepViewModel(RunSession session)
        : base(session, "11", "Run.Step.ProgramInfo")
    {
    }

    public override string NextTextKey => "Run.Check";

    // ═══════ 萃取 ═══════

    public string ExtractionKitText => Session.ExtractionKit?.Kit.DisplayName ?? "N/A";

    public string ExtractionLotText => FormatLot(Session.ExtractionKit?.LotNo);

    public string ExtractionSampleVolumeText =>
        Session.ExtractionKit?.Kit.ExtractionSampleVolume ?? "N/A";

    public string ElutionVolumeText =>
        Session.ExtractionKit?.Kit.ElutionVolumeUl is int v ? $"{v} µL" : "N/A";

    public string QuantificationText => $"{QuantificationVolumeUl} µL";

    // ═══════ 偵測與樣本 ═══════

    public IReadOnlyList<KitInfoRow> DetectionKits { get; private set; } = Array.Empty<KitInfoRow>();

    public bool HasNoDetectionKits => DetectionKits.Count == 0;

    public string SampleCountText =>
        string.Format(_loc["Run.Buffer.SampleCount"], Session.SelectedSampleCount);

    public string PcrPlateText => string.IsNullOrWhiteSpace(Session.PcrPlateId) ? "N/A" : Session.PcrPlateId!;

    public override void OnEntered()
    {
        // 前面步驟可能改過套組或樣本，每次進入重新整理
        DetectionKits = Session.DetectionKits
            .Select(k => new KitInfoRow(k.Kit.DisplayName, FormatLot(k.LotNo)))
            .ToList();

        OnPropertyChanged(string.Empty);
    }

    private string FormatLot(string? lot) =>
        string.IsNullOrWhiteSpace(lot) ? string.Empty : string.Format(_loc["Run.ScanKit.Lot"], lot);
}

/// <summary>11 偵測套組清單的一列（Lot 為空字串時不顯示）</summary>
public sealed record KitInfoRow(string Name, string LotText)
{
    public bool HasLot => LotText.Length > 0;
}
