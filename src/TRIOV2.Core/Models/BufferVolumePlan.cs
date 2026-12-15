namespace TRIO2026.Core.Models;

/// <summary>定量方式（線框圖 08／22：Board Range＝Broad Range、High Sensitive）</summary>
public enum QuantificationMode
{
    /// <summary>Broad Range（BR）</summary>
    BroadRange,

    /// <summary>High Sensitivity（HS）</summary>
    HighSensitivity
}

/// <summary>需準備的一項緩衝液與用量（µL；null 表示本次不需要，顯示 N/A）</summary>
public sealed record BufferRequirement(string Name, int? VolumeUl);

/// <summary>
/// 08 緩衝液用量提醒的內容（IntelliPlex）。
/// </summary>
public sealed record BufferVolumePlan(
    QuantificationMode Mode,
    IReadOnlyList<BufferRequirement> QuantificationBuffers);

/// <summary>
/// 依實驗設定計算緩衝液用量。
///
/// ⚠️ 暫定資料：正式計算公式尚未提供，目前回傳線框圖 08 上的數值
///   （定量 Broad Range；STD1 N/A、STD2 25 µL、Working Solution 2900 µL、Assay dye N/A），
///   與樣本數無關。拿到公式後只需修改本類別，畫面不需變動。
/// </summary>
public static class BufferVolumeCalculator
{
    public static BufferVolumePlan ForIntelliPlex(RunSession session)
        => new(QuantificationMode.BroadRange, QuantificationBuffers(QuantificationMode.BroadRange));

    /// <summary>定量用緩衝液（暫定：線框圖 08／22 上的數值，與定量方式及樣本數無關）</summary>
    private static List<BufferRequirement> QuantificationBuffers(QuantificationMode mode) => new()
    {
        new("STD1", null),
        new("STD2", 25),
        new("Working Solution", 2900),
        new("Assay dye", null),
    };

    // ── 22 Custom ──

    /// <summary>NanoDrop blank 用量 µL（暫定：線框圖 22 數值）</summary>
    public const int NanoDropBlankUl = 2900;

    /// <summary>每支管子的死體積 µL（暫定）</summary>
    public const int VialDeadVolumeUl = 20;

    /// <summary>Mastermix 多備的比例（暫定 10%）</summary>
    public const double MastermixOverage = 0.10;

    public const string Vial05ml = "0.5 ml Self-standing Vial";
    public const string Vial2ml = "2 ml Self-standing Vial";
    public const string Tube5ml = "5 ml Tube";

    /// <summary>
    /// 22 Custom 緩衝液用量提醒（22 便利貼：顯示定量 BR／HS、NanoDrop、PCR 試劑、elution 體積、cooling 資訊）。
    ///
    /// ⚠️ 暫定公式，待正式規格：
    ///   • Mastermix（每種一管）＝ ceil(Mastermix 體積 × 反應數 × 1.1) ＋ 死體積 20；反應數 ＝ Sample ＋ PC ＋ NC
    ///   • 每個 PC／NC 一管 ＝ PCR 樣本體積 × Mastermix 數 ＋ 死體積 20（預設 5 × 1 ＋ 20 ＝ 25，與線框圖相同）
    ///   • Diluent 用量未定，顯示 N/A
    ///   • 容器依用量：≤ 500 µL 用 0.5 ml、≤ 2000 µL 用 2 ml、其餘 5 ml（Mastermix 與 Diluent 至少 2 ml，同線框圖）
    ///   • 每個溶出樣本需要的體積 ＝ <see cref="ElutionVolumeCheck.RequiredUl"/>
    /// </summary>
    public static CustomBufferVolumePlan ForCustom(RunSession session)
    {
        var assay = session.CustomSettings.Assay;
        var pcr = session.CustomSettings.PcrSetup;

        var reagents = new List<PcrReagentRequirement>();
        if (pcr.CustomPcrEnabled)
        {
            var reactions = pcr.Samples + pcr.PositiveControls + pcr.NegativeControls;
            var mastermixUl = (int)Math.Ceiling(assay.MastermixVolumeUl * reactions * (1 + MastermixOverage)) + VialDeadVolumeUl;
            for (var m = 1; m <= pcr.MastermixesPerSample; m++)
                reagents.Add(new($"Mastermix {m}", ContainerFor(mastermixUl, Vial2ml), mastermixUl, PcrReagentKind.Mastermix, m));

            var controlUl = assay.PcrSampleVolumeUl * pcr.MastermixesPerSample + VialDeadVolumeUl;
            for (var i = 1; i <= pcr.PositiveControls; i++)
                reagents.Add(new($"PC {i}", ContainerFor(controlUl, Vial05ml), controlUl, PcrReagentKind.PositiveControl, i));
            for (var i = 1; i <= pcr.NegativeControls; i++)
                reagents.Add(new($"NC {i}", ContainerFor(controlUl, Vial05ml), controlUl, PcrReagentKind.NegativeControl, i));

            reagents.Add(new("Diluent", Vial2ml, null, PcrReagentKind.Diluent, 0));
        }

        return new CustomBufferVolumePlan(
            assay.QuantificationMode,
            QuantificationBuffers(assay.QuantificationMode),
            assay.NanoDropEnabled,
            assay.NanoDropEnabled ? NanoDropBlankUl : null,
            pcr.CustomPcrEnabled,
            reagents,
            ElutionVolumeCheck.RequiredUl(assay, pcr));
    }

    /// <summary>依用量選容器，不小於 <paramref name="minimum"/></summary>
    private static string ContainerFor(int volumeUl, string minimum)
    {
        var byVolume = volumeUl <= 500 ? Vial05ml : volumeUl <= 2000 ? Vial2ml : Tube5ml;
        string[] order = { Vial05ml, Vial2ml, Tube5ml };
        return Array.IndexOf(order, byVolume) >= Array.IndexOf(order, minimum) ? byVolume : minimum;
    }
}

/// <summary>22 PCR 試劑種類</summary>
public enum PcrReagentKind { Mastermix, PositiveControl, NegativeControl, Diluent }

/// <summary>22 PCR 試劑表的一列（VolumeUl 為 null 顯示 N/A；Number 為 Mastermix／Control 編號）</summary>
public sealed record PcrReagentRequirement(string Name, string Container, int? VolumeUl, PcrReagentKind Kind, int Number);

/// <summary>22 Custom 緩衝液用量提醒的內容</summary>
public sealed record CustomBufferVolumePlan(
    QuantificationMode Mode,
    IReadOnlyList<BufferRequirement> QuantificationBuffers,
    bool NanoDropEnabled,
    int? NanoDropBlankUl,
    bool CustomPcrEnabled,
    IReadOnlyList<PcrReagentRequirement> PcrReagents,
    int EluteSampleUl);
