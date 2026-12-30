namespace Net.Code.Qr;

/// <summary>The bytes of a code: the content, the filling and the Reed-Solomon error correction, interleaved by block.</summary>
internal static class QrCodewords
{
    public static byte[] Create(QrSegment segment, int version, QrErrorCorrection level)
    {
        var data = Data(segment, QrTables.DataCodewords(version, level), version);
        var blocks = QrTables.Blocks(version, level);
        var correction = QrTables.BlockCorrection(version, level);
        var generator = Generator(correction);

        // The last blocks have one data codeword more when the data doesn't divide evenly.
        var shortLength = data.Length / blocks;
        var shortBlocks = blocks - data.Length % blocks;

        var result = new byte[QrTables.TotalCodewords(version)];
        var start = 0;
        for (var block = 0; block < blocks; block++)
        {
            var length = shortLength + (block < shortBlocks ? 0 : 1);
            var content = data.AsSpan(start, length);
            start += length;

            for (var i = 0; i < length; i++)
            {
                // The extra codewords of the long blocks come after a full round of all blocks.
                result[i * blocks + block - (i == shortLength ? shortBlocks : 0)] = content[i];
            }

            var remainder = Remainder(content, generator);
            for (var i = 0; i < correction; i++)
            {
                result[data.Length + i * blocks + block] = remainder[i];
            }
        }

        return result;
    }

    /// <summary>The block that a codeword belongs to, by its place in the result of <see cref="Create"/>.</summary>
    public static int Block(int codeword, int version, QrErrorCorrection level)
    {
        var blocks = QrTables.Blocks(version, level);
        var data = QrTables.DataCodewords(version, level);
        var inFullRounds = data / blocks * blocks;
        return codeword < inFullRounds ? codeword % blocks
            : codeword < data ? blocks - data % blocks + codeword - inFullRounds
            : (codeword - data) % blocks;
    }

    private static byte[] Data(QrSegment segment, int capacity, int version)
    {
        var buffer = new BitBuffer(capacity);
        segment.Write(buffer, version);

        // The terminator is four zero bits, or as many as fit; zero bits then complete the byte.
        var used = (Math.Min(buffer.Length + 4, capacity * 8) + 7) / 8;
        for (var i = used; i < capacity; i++)
        {
            buffer.Bytes[i] = (i - used) % 2 == 0 ? (byte)0xEC : (byte)0x11;
        }

        return buffer.Bytes;
    }

    /// <summary>The generator polynomial of a degree, highest power first, without its leading 1.</summary>
    private static byte[] Generator(int degree)
    {
        var result = new byte[degree];
        result[^1] = 1;
        byte root = 1;
        for (var i = 0; i < degree; i++)
        {
            for (var j = 0; j < degree; j++)
            {
                result[j] = Multiply(result[j], root);
                if (j + 1 < degree)
                {
                    result[j] ^= result[j + 1];
                }
            }

            root = Multiply(root, 2);
        }

        return result;
    }

    private static byte[] Remainder(ReadOnlySpan<byte> data, byte[] generator)
    {
        var result = new byte[generator.Length];
        foreach (var value in data)
        {
            var factor = (byte)(value ^ result[0]);
            Array.Copy(result, 1, result, 0, result.Length - 1);
            result[^1] = 0;
            for (var i = 0; i < result.Length; i++)
            {
                result[i] ^= Multiply(generator[i], factor);
            }
        }

        return result;
    }

    /// <summary>Multiplies in the field of 256 elements that the standard uses (x^8 + x^4 + x^3 + x^2 + 1).</summary>
    private static byte Multiply(byte x, byte y)
    {
        var product = 0;
        for (var bit = 7; bit >= 0; bit--)
        {
            product <<= 1;
            if ((product & 0x100) != 0)
            {
                product ^= 0x11D;
            }

            if ((y >> bit & 1) != 0)
            {
                product ^= x;
            }
        }

        return (byte)product;
    }
}
