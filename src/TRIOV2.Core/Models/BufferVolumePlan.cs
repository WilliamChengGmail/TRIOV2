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
/// 08 緩衝液用量提醒的內容。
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
    {
        return new BufferVolumePlan(
            QuantificationMode.BroadRange,
            new List<BufferRequirement>
            {
                new("STD1", null),
                new("STD2", 25),
                new("Working Solution", 2900),
                new("Assay dye", null),
            });
    }
}
