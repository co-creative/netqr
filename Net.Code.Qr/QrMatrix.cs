namespace Net.Code.Qr;

/// <summary>Places the fixed patterns and the codewords in the square, and picks the mask that reads best.</summary>
internal sealed class QrMatrix
{
    private readonly int _version;
    private readonly int _size;
    private readonly bool[] _dark;
    private readonly bool[] _fixed;

    private QrMatrix(int version)
    {
        _version = version;
        _size = QrTables.Size(version);
        _dark = new bool[_size * _size];
        _fixed = new bool[_size * _size];
    }

    /// <summary>The modules, row by row.</summary>
    public static bool[] Create(int version, QrErrorCorrection level, byte[] codewords)
    {
        var matrix = new QrMatrix(version);
        matrix.PlacePatterns();
        matrix.PlaceCodewords(codewords);

        var best = 0;
        var lowest = int.MaxValue;
        for (var mask = 0; mask < 8; mask++)
        {
            matrix.ApplyMask(mask);
            matrix.PlaceFormat(level, mask);
            var penalty = matrix.Penalty();
            if (penalty < lowest)
            {
                (best, lowest) = (mask, penalty);
            }

            matrix.ApplyMask(mask); // a second time takes it away
        }

        matrix.ApplyMask(best);
        matrix.PlaceFormat(level, best);
        return matrix._dark;
    }

    /// <summary>The penalty points of a code with a given mask, for the documentation.</summary>
    internal static int PenaltyWith(int mask, int version, QrErrorCorrection level, byte[] codewords)
    {
        var matrix = new QrMatrix(version);
        matrix.PlacePatterns();
        matrix.PlaceCodewords(codewords);
        matrix.ApplyMask(mask);
        matrix.PlaceFormat(level, mask);
        return matrix.Penalty();
    }

    /// <summary>
    /// The codeword that each module holds a bit of, row by row; -1 for a fixed pattern and for the few modules left over.
    /// </summary>
    public static int[] CodewordMap(int version)
    {
        var size = QrTables.Size(version);
        var map = new int[size * size];
        Array.Fill(map, -1);
        var bit = 0;
        foreach (var index in ContentModules(version))
        {
            map[index] = bit++ / 8;
        }

        return map;
    }

    /// <summary>The place of every bit of the codewords, in their order: the row times the size, plus the column.</summary>
    internal static int[] ContentModules(int version)
    {
        var matrix = new QrMatrix(version);
        matrix.PlacePatterns();
        return [.. matrix.FreeModules().Take(QrTables.TotalCodewords(version) * 8)];
    }

    private void Set(int row, int column, bool dark)
    {
        _dark[row * _size + column] = dark;
        _fixed[row * _size + column] = true;
    }

    private void PlacePatterns()
    {
        for (var i = 0; i < _size; i++)
        {
            Set(6, i, i % 2 == 0);
            Set(i, 6, i % 2 == 0);
        }

        PlaceFinder(3, 3);
        PlaceFinder(3, _size - 4);
        PlaceFinder(_size - 4, 3);

        var centres = QrTables.AlignmentCentres(_version);
        var last = centres.Length - 1;
        for (var i = 0; i <= last; i++)
        {
            for (var j = 0; j <= last; j++)
            {
                // Three corners have a finder pattern instead.
                if ((i, j) != (0, 0) && (i, j) != (0, last) && (i, j) != (last, 0))
                {
                    PlaceSquares(centres[i], centres[j], 2);
                }
            }
        }

        PlaceFormat(QrErrorCorrection.Low, 0); // reserves the modules; the real one follows with the mask
        PlaceVersion();
    }

    /// <summary>A finder pattern with its light border, as far as that is inside the code.</summary>
    private void PlaceFinder(int row, int column) => PlaceSquares(row, column, 4);

    /// <summary>Squares around a centre: dark in the middle, at distance 1 only in a finder, and light at 2 or 4.</summary>
    private void PlaceSquares(int row, int column, int radius)
    {
        for (var y = -radius; y <= radius; y++)
        {
            for (var x = -radius; x <= radius; x++)
            {
                if (row + y >= 0 && row + y < _size && column + x >= 0 && column + x < _size)
                {
                    var distance = Math.Max(Math.Abs(x), Math.Abs(y));
                    Set(row + y, column + x, radius == 4 ? distance is not (2 or 4) : distance != 1);
                }
            }
        }
    }

    /// <summary>The level and the mask, twice, with a (15, 5) BCH code.</summary>
    private void PlaceFormat(QrErrorCorrection level, int mask)
    {
        var levelBits = level switch
        {
            QrErrorCorrection.Low => 1,
            QrErrorCorrection.Medium => 0,
            QrErrorCorrection.Quartile => 3,
            _ => 2,
        };
        var bits = WithCheck(levelBits << 3 | mask, 10, 0x537) ^ 0x5412;
        for (var i = 0; i < 15; i++)
        {
            var dark = (bits >> i & 1) != 0;

            // Around the finder at the top left, stepping over the timing patterns.
            var (row, column) = i switch
            {
                < 6 => (i, 8),
                6 => (7, 8),
                7 => (8, 8),
                8 => (8, 7),
                _ => (8, 14 - i),
            };
            Set(row, column, dark);

            // Divided over the other two finders.
            (row, column) = i < 8 ? (8, _size - 1 - i) : (_size - 15 + i, 8);
            Set(row, column, dark);
        }

        Set(_size - 8, 8, true);
    }

    /// <summary>The version, twice, with an (18, 6) BCH code; only larger codes have it.</summary>
    private void PlaceVersion()
    {
        if (_version < 7)
        {
            return;
        }

        var bits = WithCheck(_version, 12, 0x1F25);
        for (var i = 0; i < 18; i++)
        {
            var dark = (bits >> i & 1) != 0;
            Set(i / 3, _size - 11 + i % 3, dark);
            Set(_size - 11 + i % 3, i / 3, dark);
        }
    }

    private static int WithCheck(int value, int checkBits, int generator)
    {
        var remainder = value;
        for (var i = 0; i < checkBits; i++)
        {
            remainder = remainder << 1 ^ (remainder >> checkBits - 1) * generator;
        }

        return value << checkBits | remainder;
    }

    private void PlaceCodewords(byte[] codewords)
    {
        var bit = 0;
        foreach (var index in FreeModules().Take(codewords.Length * 8))
        {
            _dark[index] = (codewords[bit / 8] >> 7 - bit % 8 & 1) != 0;
            bit++;
        }
    }

    /// <summary>
    /// The modules for the content, in their order: two columns at a time from the right, up and down in turn, over the
    /// column of the timing pattern.
    /// </summary>
    private IEnumerable<int> FreeModules()
    {
        var up = true;
        for (var right = _size - 1; right > 0; right -= 2)
        {
            if (right == 6)
            {
                right--;
            }

            for (var step = 0; step < _size; step++)
            {
                var row = up ? _size - 1 - step : step;
                for (var column = right; column > right - 2; column--)
                {
                    var index = row * _size + column;
                    if (!_fixed[index])
                    {
                        yield return index;
                    }
                }
            }

            up = !up;
        }
    }

    private void ApplyMask(int mask)
    {
        for (var row = 0; row < _size; row++)
        {
            for (var column = 0; column < _size; column++)
            {
                _dark[row * _size + column] ^= Inverts(mask, row, column) && !_fixed[row * _size + column];
            }
        }
    }

    /// <summary>Whether a mask swaps dark and light in a module.</summary>
    internal static bool Inverts(int mask, int row, int column) => mask switch
    {
        0 => (row + column) % 2 == 0,
        1 => row % 2 == 0,
        2 => column % 3 == 0,
        3 => (row + column) % 3 == 0,
        4 => (row / 2 + column / 3) % 2 == 0,
        5 => row * column % 2 + row * column % 3 == 0,
        6 => (row * column % 2 + row * column % 3) % 2 == 0,
        _ => ((row + column) % 2 + row * column % 3) % 2 == 0,
    };

    /// <summary>How hard the code is to read, by the four rules of the standard.</summary>
    private int Penalty()
    {
        var penalty = 0;
        for (var line = 0; line < _size; line++)
        {
            penalty += LinePenalty(line * _size, 1) + LinePenalty(line, _size);
        }

        var dark = 0;
        for (var row = 0; row < _size; row++)
        {
            for (var column = 0; column < _size; column++)
            {
                var index = row * _size + column;
                var value = _dark[index];
                dark += value ? 1 : 0;
                if (row > 0 && column > 0 && value == _dark[index - 1] && value == _dark[index - _size] && value == _dark[index - _size - 1])
                {
                    penalty += 3;
                }
            }
        }

        // 10 for every full 5% away from half dark.
        var total = _size * _size;
        return penalty + Math.Abs(dark * 20 - total * 10) / total * 10;
    }

    private int LinePenalty(int start, int step)
    {
        const int Window = 0b111_1111_1111;
        const int FinderThenLight = 0b101_1101_0000;
        const int LightThenFinder = 0b000_0101_1101;

        var penalty = 0;
        var run = 0;
        var previous = false;
        var recent = 0;
        for (var i = 0; i < _size; i++)
        {
            var value = _dark[start + i * step];
            run = i > 0 && value == previous ? run + 1 : 1;
            previous = value;
            penalty += run switch { 5 => 3, > 5 => 1, _ => 0 };

            recent = (recent << 1 | (value ? 1 : 0)) & Window;
            if (i >= 10 && recent is FinderThenLight or LightThenFinder)
            {
                penalty += 40;
            }
        }

        return penalty;
    }
}
