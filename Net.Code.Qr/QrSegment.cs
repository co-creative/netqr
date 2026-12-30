namespace Net.Code.Qr;

/// <summary>The content of a code in the most compact mode that can hold all of it.</summary>
internal sealed class QrSegment
{
    private const string Alphanumeric = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ $%*+-./:";

    private enum Mode
    {
        Numeric = 1,
        Alphanumeric = 2,
        Bytes = 4,
    }

    private readonly Mode _mode;
    private readonly byte[] _values;

    private QrSegment(Mode mode, byte[] values)
    {
        _mode = mode;
        _values = values;
    }

    public int Count => _values.Length;

    public string Unit => _mode switch
    {
        Mode.Numeric => "digits",
        Mode.Alphanumeric => "characters",
        _ => "bytes",
    };

    public static QrSegment FromBytes(ReadOnlySpan<byte> data) => new(Mode.Bytes, data.ToArray());

    /// <summary>The text as digits or as capitals and digits; null when it has other characters.</summary>
    public static QrSegment? FromText(string text)
    {
        if (text.Length == 0)
        {
            return null;
        }

        var values = new byte[text.Length];
        var digits = true;
        for (var i = 0; i < text.Length; i++)
        {
            var value = Alphanumeric.IndexOf(text[i], StringComparison.Ordinal);
            if (value < 0)
            {
                return null;
            }

            digits &= value < 10;
            values[i] = (byte)value;
        }

        return new(digits ? Mode.Numeric : Mode.Alphanumeric, values);
    }

    public int BitLength(int version) => 4 + CountBits(version) + ContentBits(Count);

    /// <summary>How many digits, characters or bytes fit.</summary>
    public int Capacity(int version, QrErrorCorrection level)
    {
        var bits = QrTables.DataCodewords(version, level) * 8 - 4 - CountBits(version);
        return _mode switch
        {
            Mode.Numeric => bits / 10 * 3 + (bits % 10) switch { >= 7 => 2, >= 4 => 1, _ => 0 },
            Mode.Alphanumeric => bits / 11 * 2 + (bits % 11 >= 6 ? 1 : 0),
            _ => bits / 8,
        };
    }

    public void Write(BitBuffer buffer, int version)
    {
        buffer.Append((int)_mode, 4);
        buffer.Append(Count, CountBits(version));
        var group = _mode switch { Mode.Numeric => 3, Mode.Alphanumeric => 2, _ => 1 };
        var radix = _mode == Mode.Numeric ? 10 : 45;
        for (var i = 0; i < Count; i += group)
        {
            var length = Math.Min(group, Count - i);
            var value = 0;
            for (var j = 0; j < length; j++)
            {
                value = value * radix + _values[i + j];
            }

            buffer.Append(value, ContentBits(length));
        }
    }

    private int ContentBits(int count) => _mode switch
    {
        Mode.Numeric => count / 3 * 10 + (count % 3) switch { 2 => 7, 1 => 4, _ => 0 },
        Mode.Alphanumeric => count / 2 * 11 + count % 2 * 6,
        _ => count * 8,
    };

    private int CountBits(int version)
    {
        var range = version switch { < 10 => 0, < 27 => 1, _ => 2 };
        return _mode switch
        {
            Mode.Numeric => 10 + 2 * range,
            Mode.Alphanumeric => 9 + 2 * range,
            _ => range == 0 ? 8 : 16,
        };
    }
}

/// <summary>Bits written one after the other into bytes, the highest first.</summary>
internal sealed class BitBuffer(int bytes)
{
    private readonly byte[] _bytes = new byte[bytes];

    public int Length { get; private set; }

    public byte[] Bytes => _bytes;

    public void Append(int value, int count)
    {
        for (var bit = count - 1; bit >= 0; bit--, Length++)
        {
            if ((value >> bit & 1) != 0)
            {
                _bytes[Length / 8] |= (byte)(0x80 >> Length % 8);
            }
        }
    }
}
