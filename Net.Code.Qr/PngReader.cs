using System.Buffers.Binary;
using System.IO.Compression;

namespace Net.Code.Qr;

/// <summary>Reads a PNG image (ISO/IEC 15948): every colour type and bit depth, interlaced or not.</summary>
internal static class PngReader
{
    private const int LargestSide = 4096;

    // The seven passes of an interlaced image: the first column and row, and the steps to the next.
    private static readonly (int X, int Y, int StepX, int StepY)[] Passes =
        [(0, 0, 8, 8), (4, 0, 8, 8), (0, 4, 4, 8), (2, 0, 4, 4), (0, 2, 2, 4), (1, 0, 2, 2), (0, 1, 1, 2)];

    /// <summary>The size, and red, green, blue and alpha of every pixel.</summary>
    public static (int Width, int Height, byte[] Pixels) Read(ReadOnlySpan<byte> png)
    {
        if (!png.StartsWith((ReadOnlySpan<byte>)[0x89, (byte)'P', (byte)'N', (byte)'G', 0x0D, 0x0A, 0x1A, 0x0A]))
        {
            throw new ArgumentException("The logo is not a PNG image. Convert it to PNG first.");
        }

        Header? header = null;
        ReadOnlySpan<byte> palette = default;
        ReadOnlySpan<byte> transparency = default;
        using var compressed = new MemoryStream();
        for (var rest = png[8..]; ;)
        {
            if (rest.Length < 12 || BinaryPrimitives.ReadUInt32BigEndian(rest) > rest.Length - 12)
            {
                throw Damaged();
            }

            var length = BinaryPrimitives.ReadInt32BigEndian(rest);
            var type = rest.Slice(4, 4);
            var data = rest.Slice(8, length);
            rest = rest[(12 + length)..];
            if (type.SequenceEqual("IEND"u8))
            {
                break;
            }

            if (type.SequenceEqual("IHDR"u8))
            {
                header = Header.Read(data);
            }
            else if (type.SequenceEqual("PLTE"u8))
            {
                palette = data;
            }
            else if (type.SequenceEqual("tRNS"u8))
            {
                transparency = data;
            }
            else if (type.SequenceEqual("IDAT"u8))
            {
                compressed.Write(data);
            }
        }

        if (header is not { } h || h.ColourType == 3 && (palette.IsEmpty || palette.Length % 3 != 0))
        {
            throw Damaged();
        }

        compressed.Position = 0;
        var pixels = new byte[h.Width * h.Height * 4];
        try
        {
            using var lines = new ZLibStream(compressed, CompressionMode.Decompress);
            foreach (var pass in h.Interlaced ? Passes : [(0, 0, 1, 1)])
            {
                ReadPass(lines, h, pass, palette, transparency, pixels);
            }
        }
        catch (Exception e) when (e is InvalidDataException or EndOfStreamException)
        {
            throw Damaged(e);
        }

        return (h.Width, h.Height, pixels);
    }

    private static void ReadPass(
        ZLibStream lines, Header header, (int X, int Y, int StepX, int StepY) pass, ReadOnlySpan<byte> palette, ReadOnlySpan<byte> transparency, byte[] pixels)
    {
        var width = (header.Width - pass.X + pass.StepX - 1) / pass.StepX;
        var height = (header.Height - pass.Y + pass.StepY - 1) / pass.StepY;
        if (width <= 0 || height <= 0)
        {
            return;
        }

        var bitsPerPixel = header.Channels * header.Depth;
        var previous = new byte[(width * bitsPerPixel + 7) / 8];
        var line = new byte[previous.Length];
        for (var row = 0; row < height; row++)
        {
            var filter = lines.ReadByte();
            lines.ReadExactly(line);
            Unfilter(filter, line, previous, (bitsPerPixel + 7) / 8);
            for (var column = 0; column < width; column++)
            {
                var index = (pass.Y + row * pass.StepY) * header.Width + pass.X + column * pass.StepX;
                ReadPixel(line, column, header, palette, transparency, pixels.AsSpan(index * 4, 4));
            }

            (line, previous) = (previous, line);
        }
    }

    /// <summary>Each byte is stored as the difference with a guess from its neighbours: left, above, or left of above.</summary>
    private static void Unfilter(int filter, byte[] line, byte[] previous, int pixelBytes)
    {
        for (var i = 0; i < line.Length; i++)
        {
            int left = i < pixelBytes ? 0 : line[i - pixelBytes];
            int above = previous[i];
            int corner = i < pixelBytes ? 0 : previous[i - pixelBytes];
            line[i] += (byte)(filter switch
            {
                0 => 0,
                1 => left,
                2 => above,
                3 => (left + above) / 2,
                4 => Paeth(left, above, corner),
                _ => throw Damaged(),
            });
        }
    }

    private static int Paeth(int left, int above, int corner)
    {
        var toLeft = Math.Abs(above - corner);
        var toAbove = Math.Abs(left - corner);
        var toCorner = Math.Abs(left + above - 2 * corner);
        return toLeft <= toAbove && toLeft <= toCorner ? left : toAbove <= toCorner ? above : corner;
    }

    private static void ReadPixel(
        byte[] line, int column, Header header, ReadOnlySpan<byte> palette, ReadOnlySpan<byte> transparency, Span<byte> target)
    {
        Span<int> samples = stackalloc int[4];
        for (var channel = 0; channel < header.Channels; channel++)
        {
            samples[channel] = Sample(line, column * header.Channels + channel, header.Depth);
        }

        if (header.ColourType == 3)
        {
            var entry = samples[0];
            if (entry * 3 >= palette.Length)
            {
                throw Damaged();
            }

            palette.Slice(entry * 3, 3).CopyTo(target);
            target[3] = entry < transparency.Length ? transparency[entry] : (byte)0xFF;
            return;
        }

        var colours = header.Channels >= 3 ? 3 : 1;
        for (var i = 0; i < 3; i++)
        {
            target[i] = ToByte(samples[colours == 3 ? i : 0], header.Depth);
        }

        target[3] = header.Channels > colours ? ToByte(samples[colours], header.Depth)
            : IsTransparent(samples[..colours], transparency) ? (byte)0
            : (byte)0xFF;
    }

    /// <summary>An image without an alpha channel can name one colour that is transparent.</summary>
    private static bool IsTransparent(ReadOnlySpan<int> samples, ReadOnlySpan<byte> transparency)
    {
        if (transparency.Length < samples.Length * 2)
        {
            return false;
        }

        for (var i = 0; i < samples.Length; i++)
        {
            if (samples[i] != BinaryPrimitives.ReadUInt16BigEndian(transparency[(i * 2)..]))
            {
                return false;
            }
        }

        return true;
    }

    private static int Sample(byte[] line, int index, int depth) => depth switch
    {
        16 => line[index * 2] << 8 | line[index * 2 + 1],
        8 => line[index],
        _ => line[index * depth / 8] >> 8 - depth - index * depth % 8 & (1 << depth) - 1,
    };

    private static byte ToByte(int sample, int depth) => (byte)(depth == 16 ? sample >> 8 : sample * 255 / ((1 << depth) - 1));

    private static ArgumentException Damaged(Exception? inner = null) => new("The logo is a damaged PNG image.", inner);

    private readonly record struct Header(int Width, int Height, int Depth, int ColourType, bool Interlaced)
    {
        public int Channels => ColourType switch { 2 => 3, 4 => 2, 6 => 4, _ => 1 };

        public static Header Read(ReadOnlySpan<byte> data)
        {
            if (data.Length != 13)
            {
                throw Damaged();
            }

            var width = BinaryPrimitives.ReadInt32BigEndian(data);
            var height = BinaryPrimitives.ReadInt32BigEndian(data[4..]);
            var (depth, colourType) = (data[8], data[9]);
            var known = colourType switch
            {
                0 => depth is 1 or 2 or 4 or 8 or 16,
                2 or 4 or 6 => depth is 8 or 16,
                3 => depth is 1 or 2 or 4 or 8,
                _ => false,
            };
            if (width <= 0 || height <= 0 || !known || data[10] != 0 || data[11] != 0 || data[12] > 1)
            {
                throw Damaged();
            }

            if (width > LargestSide || height > LargestSide)
            {
                throw new ArgumentException($"The logo is {width} by {height} pixels, and at most {LargestSide} by {LargestSide} is allowed.");
            }

            return new Header(width, height, depth, colourType, data[12] == 1);
        }
    }
}
