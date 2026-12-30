namespace Net.Code.Qr;

/// <summary>The capacities of ISO/IEC 18004, by version (1 to 40) and level.</summary>
internal static class QrTables
{
    // Error-correction codewords in each block, and the number of blocks: a row per level, a column per version.
    private static readonly byte[][] CorrectionPerBlock =
    [
        [7, 10, 15, 20, 26, 18, 20, 24, 30, 18, 20, 24, 26, 30, 22, 24, 28, 30, 28, 28, 28, 28, 30, 30, 26, 28, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30],
        [10, 16, 26, 18, 24, 16, 18, 22, 22, 26, 30, 22, 22, 24, 24, 28, 28, 26, 26, 26, 26, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28],
        [13, 22, 18, 26, 18, 24, 18, 22, 20, 24, 28, 26, 24, 20, 30, 24, 28, 28, 26, 30, 28, 30, 30, 30, 30, 28, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30],
        [17, 28, 22, 16, 22, 28, 26, 26, 24, 28, 24, 28, 22, 24, 24, 30, 28, 28, 26, 28, 30, 24, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30],
    ];

    private static readonly byte[][] BlockCount =
    [
        [1, 1, 1, 1, 1, 2, 2, 2, 2, 4, 4, 4, 4, 4, 6, 6, 6, 6, 7, 8, 8, 9, 9, 10, 12, 12, 12, 13, 14, 15, 16, 17, 18, 19, 19, 20, 21, 22, 24, 25],
        [1, 1, 1, 2, 2, 4, 4, 4, 5, 5, 5, 8, 9, 9, 10, 10, 11, 13, 14, 16, 17, 17, 18, 20, 21, 23, 25, 26, 28, 29, 31, 33, 35, 37, 38, 40, 43, 45, 47, 49],
        [1, 1, 2, 2, 4, 4, 6, 6, 8, 8, 8, 10, 12, 16, 12, 17, 16, 18, 21, 20, 23, 23, 25, 27, 29, 34, 34, 35, 38, 40, 43, 45, 48, 51, 53, 56, 59, 62, 65, 68],
        [1, 1, 2, 4, 4, 4, 5, 6, 8, 8, 11, 11, 16, 16, 18, 16, 19, 21, 25, 25, 25, 34, 30, 32, 35, 37, 40, 42, 45, 48, 51, 54, 57, 60, 63, 66, 70, 74, 77, 81],
    ];

    public static int Size(int version) => 17 + 4 * version;

    public static int Blocks(int version, QrErrorCorrection level) => BlockCount[(int)level][version - 1];

    public static int BlockCorrection(int version, QrErrorCorrection level) => CorrectionPerBlock[(int)level][version - 1];

    public static int DataCodewords(int version, QrErrorCorrection level) =>
        TotalCodewords(version) - Blocks(version, level) * BlockCorrection(version, level);

    /// <summary>Data and error correction together: the modules that no fixed pattern takes, in bytes.</summary>
    public static int TotalCodewords(int version)
    {
        var size = Size(version);
        var finders = 3 * 8 * 8;
        var timing = 2 * (size - 16);
        var format = 31;
        var free = size * size - finders - timing - format;
        if (version >= 2)
        {
            // Every alignment pattern has 25 modules; those on a timing pattern share 5 with it.
            var side = AlignmentCentres(version).Length;
            free -= (side * side - 3) * 25 - (side - 2) * 2 * 5;
        }

        if (version >= 7)
        {
            free -= 2 * 18;
        }

        return free / 8;
    }

    /// <summary>The rows, and also the columns, where the centres of the alignment patterns are.</summary>
    public static int[] AlignmentCentres(int version)
    {
        if (version == 1)
        {
            return [];
        }

        // The first is at 6 and the last at size - 7; the others are an even distance apart, counted from the last.
        var count = version / 7 + 2;
        var step = (version * 8 + count * 3 + 5) / (count * 4 - 4) * 2;
        var centres = new int[count];
        centres[0] = 6;
        for (var i = 1; i < count; i++)
        {
            centres[i] = Size(version) - 7 - (count - 1 - i) * step;
        }

        return centres;
    }
}
