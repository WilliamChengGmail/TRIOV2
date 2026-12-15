namespace TRIO2026.Core.Models;

/// <summary>96 孔盤上一孔的內容</summary>
public enum PlateWellKind { Empty, Sample, NegativeControl, PositiveControl, Diluent }

/// <summary>
/// 96 孔盤的一孔。
/// </summary>
/// <param name="Row">橫排 0～7（A～H）</param>
/// <param name="Column">直排 0～11（1～12）</param>
/// <param name="Kind">內容</param>
/// <param name="Number">Sample／Control 編號（從 1 起）；Empty、Diluent 為 0</param>
/// <param name="Mastermix">Mastermix 編號（從 1 起）；Empty、Diluent 為 0</param>
public sealed record PlateWell(int Row, int Column, PlateWellKind Kind, int Number, int Mastermix)
{
    public string Name => $"{(char)('A' + Row)}{Column + 1}";

    /// <summary>孔內顯示文字：S1、N1、P1、D</summary>
    public string Label => Kind switch
    {
        PlateWellKind.Sample => $"S{Number}",
        PlateWellKind.NegativeControl => $"N{Number}",
        PlateWellKind.PositiveControl => $"P{Number}",
        PlateWellKind.Diluent => "D",
        _ => string.Empty,
    };
}

/// <summary>
/// 21 Auto-fill：依 19 的數量與排列方向產生 96 孔盤配置。
///
/// 線框圖 21 便利貼：
///   1. 先選 Sample 排列方向（橫向與縱向擇一），進入畫面預設 Vertical
///   2. 根據排列方向，由 Sample1 開始排列，排完後下一孔直接接 Sample2
///   3. 各 Mastermix 的配樣數必須相同
///   4. Control 預留位置為 H12、H11、H10 接續開始
///   5. Dilute 預留位置為離 Sample 最遠的二行或三列（24 格）＝兩個橫排（12 × 2）或三個直排（8 × 3）
///
/// ⚠️ 第 4、5 點在 H10～H12 會重疊，暫定做法（待確認）：
///   - Diluent 佔離 A1 最遠的 24 格：Vertical 為 10～12 三個直排，Horizontal 為 G、H 兩個橫排；
///     其餘 72 格為可用區（與 19 的容量計算一致）
///   - Control 從可用區最後一個橫排的最右邊往左排（Vertical：H9、H8、H7…；
///     Horizontal：F12、F11、F10…），即 H12→H11→H10 的規則移到 Diluent 旁邊
///   - Control 先排 NC 再排 PC；同一個 Control 的各 Mastermix 相鄰
///   - Sample 從 A1 依方向排，跳過 Control 已佔用的孔；同一個 Sample 的各 Mastermix 相鄰
/// </summary>
public static class PcrPlateLayout
{
    public const int Rows = 8;
    public const int Columns = 12;

    public static IReadOnlyList<PlateWell> AutoFill(PcrPlateSetup setup)
    {
        var grid = new PlateWell[Rows, Columns];
        var vertical = setup.Orientation == PlateOrientation.Vertical;

        // Diluent 區與可用區
        bool IsDiluent(int r, int c) => vertical ? c >= Columns - 3 : r >= Rows - 2;
        var usableRows = vertical ? Rows : Rows - 2;
        var usableCols = vertical ? Columns - 3 : Columns;

        for (var r = 0; r < Rows; r++)
            for (var c = 0; c < Columns; c++)
                grid[r, c] = IsDiluent(r, c)
                    ? new PlateWell(r, c, PlateWellKind.Diluent, 0, 0)
                    : new PlateWell(r, c, PlateWellKind.Empty, 0, 0);

        if (!setup.CustomPcrEnabled) return Flatten(grid);

        var mastermixes = Math.Max(1, setup.MastermixesPerSample);

        // Control：從可用區最後一個橫排最右邊往左，再往上一排
        var controlWells = new List<(int R, int C)>();
        for (var r = usableRows - 1; r >= 0; r--)
            for (var c = usableCols - 1; c >= 0; c--)
                controlWells.Add((r, c));

        var ci = 0;
        void PlaceControls(PlateWellKind kind, int count)
        {
            for (var n = 1; n <= count; n++)
                for (var m = 1; m <= mastermixes && ci < controlWells.Count; m++, ci++)
                {
                    var (r, c) = controlWells[ci];
                    grid[r, c] = new PlateWell(r, c, kind, n, m);
                }
        }
        PlaceControls(PlateWellKind.NegativeControl, setup.NegativeControls);
        PlaceControls(PlateWellKind.PositiveControl, setup.PositiveControls);

        // Sample：從 A1 依方向排，跳過已佔用的孔
        var sampleWells = new List<(int R, int C)>();
        if (vertical)
        {
            for (var c = 0; c < usableCols; c++)
                for (var r = 0; r < usableRows; r++)
                    sampleWells.Add((r, c));
        }
        else
        {
            for (var r = 0; r < usableRows; r++)
                for (var c = 0; c < usableCols; c++)
                    sampleWells.Add((r, c));
        }

        var si = 0;
        for (var n = 1; n <= setup.Samples; n++)
            for (var m = 1; m <= mastermixes; m++)
            {
                while (si < sampleWells.Count && grid[sampleWells[si].R, sampleWells[si].C].Kind != PlateWellKind.Empty)
                    si++;
                if (si >= sampleWells.Count) return Flatten(grid); // 超過容量（19 已擋，保險起見）
                var (r, c) = sampleWells[si++];
                grid[r, c] = new PlateWell(r, c, PlateWellKind.Sample, n, m);
            }

        return Flatten(grid);
    }

    private static IReadOnlyList<PlateWell> Flatten(PlateWell[,] grid)
    {
        var list = new List<PlateWell>(Rows * Columns);
        for (var r = 0; r < Rows; r++)
            for (var c = 0; c < Columns; c++)
                list.Add(grid[r, c]);
        return list;
    }
}
