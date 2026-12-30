namespace Net.Code.Qr;

/// <summary>The modules in the middle of a code that make room for a logo: the logo and one light module around it.</summary>
internal readonly record struct LogoArea(int Row, int Column, int Rows, int Columns)
{
    /// <summary>A logo of fewer modules can't be recognized.</summary>
    private const int SmallestLogo = 5;

    // The finder patterns with their border, and the format next to them, take 9 modules on each side.
    private const int Edge = 9;

    public bool Covers(int row, int column) =>
        row >= Row && row < Row + Rows && column >= Column && column < Column + Columns;

    /// <summary>
    /// The largest area for a logo of these proportions that hits at most half of the codewords that each block can
    /// repair. The other half stays for dirt and bad light.
    /// </summary>
    /// <exception cref="ArgumentException">There is no room for a logo.</exception>
    public static LogoArea Find(QrCode code, QrLogo logo)
    {
        var codewords = QrMatrix.CodewordMap(code.Version);
        var allowed = QrTables.BlockCorrection(code.Version, code.ErrorCorrection) / 2 / 2;
        for (var length = code.Size - 2 * Edge - 2; length >= SmallestLogo; length -= 2)
        {
            var area = Centre(code.Size, length, logo);
            if (area.MostHits(code, codewords) <= allowed)
            {
                return area;
            }
        }

        throw new ArgumentException(
            $"There is no room for a logo in this code (version {code.Version}, error correction {code.ErrorCorrection}): it would be too small or make the code hard to read. Use a higher ErrorCorrection or a larger MinVersion, such as High and 6; for a payment, ToQrCode(minVersion: 10).");
    }

    /// <summary>The number of codewords that the area touches, in the block where that is the most.</summary>
    internal int MostHits(QrCode code, int[] codewords)
    {
        var hits = new HashSet<int>();
        for (var row = Row; row < Row + Rows; row++)
        {
            for (var column = Column; column < Column + Columns; column++)
            {
                hits.Add(codewords[row * code.Size + column]);
            }
        }

        hits.Remove(-1);
        var perBlock = new int[QrTables.Blocks(code.Version, code.ErrorCorrection)];
        foreach (var codeword in hits)
        {
            perBlock[QrCodewords.Block(codeword, code.Version, code.ErrorCorrection)]++;
        }

        return perBlock.Max();
    }

    private static LogoArea Centre(int size, int length, QrLogo logo)
    {
        // An odd number of modules, as the code has, so the area is exactly in the middle.
        var (shortSide, longSide) = (Math.Min(logo.Width, logo.Height), Math.Max(logo.Width, logo.Height));
        var other = (length * shortSide + longSide - 1) / longSide | 1;
        var (rows, columns) = logo.Width >= logo.Height ? (other + 2, length + 2) : (length + 2, other + 2);
        return new LogoArea((size - rows) / 2, (size - columns) / 2, rows, columns);
    }
}
