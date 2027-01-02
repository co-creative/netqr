using System.Buffers.Binary;
using System.IO.Compression;
using System.IO.Hashing;

namespace Net.Code.EpcQr.Tests;

/// <summary>Writes PNG images of every form, for the tests of the reader.</summary>
internal static class TestPng
{
    /// <summary>An image of one colour, such as a dark logo.</summary>
    public static byte[] Solid(int width, int height, byte red, byte green, byte blue, byte alpha = 255) =>
        Draw(width, height, (_, _) => [red, green, blue, alpha]);

    /// <summary>An image of the red, green, blue and alpha that a function gives for each column and row.</summary>
    public static byte[] Draw(int width, int height, Func<int, int, byte[]> pixel)
    {
        var lines = new byte[height * (1 + width * 4)];
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                pixel(x, y).CopyTo(lines, y * (1 + width * 4) + 1 + x * 4);
            }
        }

        return Write(width, height, 8, 6, interlaced: false, lines);
    }

    /// <summary>
    /// An image of random bytes, with a random filter for each line. Any such bytes are a valid image, so nothing here has
    /// to know how a filter works.
    /// </summary>
    public static byte[] Random(int width, int height, int depth, int colourType, bool interlaced, bool transparency, int seed)
    {
        var random = new Random(seed);
        var bits = depth * colourType switch { 2 => 3, 4 => 2, 6 => 4, _ => 1 };
        using var lines = new MemoryStream();
        (int X, int Y, int StepX, int StepY)[] passes = interlaced
            ? [(0, 0, 8, 8), (4, 0, 8, 8), (0, 4, 4, 8), (2, 0, 4, 4), (0, 2, 2, 4), (1, 0, 2, 2), (0, 1, 1, 2)]
            : [(0, 0, 1, 1)];
        foreach (var (x, y, stepX, stepY) in passes)
        {
            var columns = Enumerable.Range(0, width).Count(c => c >= x && (c - x) % stepX == 0);
            var rows = Enumerable.Range(0, height).Count(r => r >= y && (r - y) % stepY == 0);
            for (var row = 0; columns > 0 && row < rows; row++)
            {
                var line = new byte[(columns * bits + 7) / 8];
                random.NextBytes(line);
                lines.WriteByte((byte)random.Next(5));
                lines.Write(line);
            }
        }

        byte[]? palette = null;
        if (colourType == 3)
        {
            palette = new byte[3 << depth];
            random.NextBytes(palette);
        }

        // For grey and colour this names one transparent colour; for a palette it holds the alpha of the first entries.
        byte[]? transparent = !transparency ? null : colourType switch { 0 => [0, 1], 2 => [0, 1, 0, 1, 0, 1], _ => [0, 128] };
        return Write(width, height, depth, colourType, interlaced, lines.ToArray(), palette, transparent);
    }

    private static byte[] Write(int width, int height, int depth, int colourType, bool interlaced, byte[] lines, byte[]? palette = null, byte[]? transparency = null)
    {
        using var png = new MemoryStream();
        png.Write([0x89, (byte)'P', (byte)'N', (byte)'G', 0x0D, 0x0A, 0x1A, 0x0A]);
        var header = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(header, width);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), height);
        (header[8], header[9], header[12]) = ((byte)depth, (byte)colourType, interlaced ? (byte)1 : (byte)0);
        Chunk(png, "IHDR"u8, header);
        if (palette is not null)
        {
            Chunk(png, "PLTE"u8, palette);
        }

        if (transparency is not null)
        {
            Chunk(png, "tRNS"u8, transparency);
        }

        using var compressed = new MemoryStream();
        using (var zlib = new ZLibStream(compressed, CompressionLevel.Fastest, leaveOpen: true))
        {
            zlib.Write(lines);
        }

        // In two chunks, as larger files have them.
        var data = compressed.ToArray();
        Chunk(png, "IDAT"u8, data.AsSpan(0, data.Length / 2));
        Chunk(png, "IDAT"u8, data.AsSpan(data.Length / 2));
        Chunk(png, "IEND"u8, []);
        return png.ToArray();
    }

    private static void Chunk(MemoryStream png, ReadOnlySpan<byte> type, ReadOnlySpan<byte> data)
    {
        var chunk = new byte[12 + data.Length];
        BinaryPrimitives.WriteInt32BigEndian(chunk, data.Length);
        type.CopyTo(chunk.AsSpan(4));
        data.CopyTo(chunk.AsSpan(8));
        BinaryPrimitives.WriteUInt32BigEndian(chunk.AsSpan(8 + data.Length), Crc32.HashToUInt32(chunk.AsSpan(4, 4 + data.Length)));
        png.Write(chunk);
    }
}
