using System.Buffers.Binary;
using System.IO.Compression;

namespace Net.Code.Qr;

internal static class PngWriter
{
    private static readonly uint[] CrcTable = MakeCrcTable();

    public static byte[] Write(QrCode code, QrImageOptions options)
    {
        var pixels = (code.Size + 2 * options.QuietZone) * options.ModuleSize;
        using var png = new MemoryStream();
        png.Write([0x89, (byte)'P', (byte)'N', (byte)'G', 0x0D, 0x0A, 0x1A, 0x0A]);

        Span<byte> header = stackalloc byte[13];
        header.Clear();
        BinaryPrimitives.WriteInt32BigEndian(header, pixels);
        BinaryPrimitives.WriteInt32BigEndian(header[4..], pixels);
        header[8] = 1; // one bit per pixel, greyscale: 0 is black and 1 is white
        WriteChunk(png, "IHDR"u8, header);
        WriteChunk(png, "IDAT"u8, Pixels(code, options, pixels));
        WriteChunk(png, "IEND"u8, []);
        return png.ToArray();
    }

    private static byte[] Pixels(QrCode code, QrImageOptions options, int pixels)
    {
        using var compressed = new MemoryStream();
        using (var zlib = new ZLibStream(compressed, CompressionLevel.SmallestSize, leaveOpen: true))
        {
            // Each line starts with its filter, 0 for none.
            var line = new byte[1 + (pixels + 7) / 8];
            for (var y = 0; y < pixels; y++)
            {
                if (y % options.ModuleSize == 0)
                {
                    FillLine(line, code, options, y / options.ModuleSize - options.QuietZone);
                }

                zlib.Write(line);
            }
        }

        return compressed.ToArray();
    }

    private static void FillLine(byte[] line, QrCode code, QrImageOptions options, int row)
    {
        line.AsSpan(1).Fill(0xFF);
        if (row < 0 || row >= code.Size)
        {
            return;
        }

        for (var column = 0; column < code.Size; column++)
        {
            if (code[row, column])
            {
                var x = (column + options.QuietZone) * options.ModuleSize;
                for (var end = x + options.ModuleSize; x < end; x++)
                {
                    line[1 + x / 8] &= (byte)~(0x80 >> x % 8);
                }
            }
        }
    }

    private static void WriteChunk(MemoryStream png, ReadOnlySpan<byte> type, ReadOnlySpan<byte> data)
    {
        Span<byte> number = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(number, data.Length);
        png.Write(number);
        png.Write(type);
        png.Write(data);
        BinaryPrimitives.WriteUInt32BigEndian(number, ~Crc(Crc(uint.MaxValue, type), data));
        png.Write(number);
    }

    private static uint Crc(uint crc, ReadOnlySpan<byte> data)
    {
        foreach (var value in data)
        {
            crc = CrcTable[(byte)(crc ^ value)] ^ crc >> 8;
        }

        return crc;
    }

    private static uint[] MakeCrcTable()
    {
        var table = new uint[256];
        for (var i = 0u; i < table.Length; i++)
        {
            var value = i;
            for (var bit = 0; bit < 8; bit++)
            {
                value = (value & 1) != 0 ? 0xEDB88320 ^ value >> 1 : value >> 1;
            }

            table[i] = value;
        }

        return table;
    }
}
