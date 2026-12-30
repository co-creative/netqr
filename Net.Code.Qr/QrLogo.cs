namespace Net.Code.Qr;

/// <summary>
/// An image for the middle of a code (<see cref="QrImageOptions.Logo"/>). It is immutable, and safe to share between
/// threads and codes.
/// </summary>
public sealed class QrLogo
{
    private readonly byte[] _png;
    private readonly byte[] _pixels;

    private QrLogo(byte[] png, int width, int height, byte[] pixels)
    {
        _png = png;
        _pixels = pixels;
        Width = width;
        Height = height;
    }

    /// <summary>The width of the image in pixels.</summary>
    public int Width { get; }

    /// <summary>The height of the image in pixels.</summary>
    public int Height { get; }

    /// <summary>
    /// Reads a logo from the bytes of a PNG file, of at most 4096 by 4096 pixels. Transparent parts become white. An SVG
    /// holds the file as it is, so use a small one.
    /// </summary>
    /// <exception cref="ArgumentException">The bytes are not a PNG image, or the image is damaged or too large.</exception>
    public static QrLogo FromPng(ReadOnlySpan<byte> png)
    {
        var (width, height, pixels) = PngReader.Read(png);
        return new QrLogo(png.ToArray(), width, height, pixels);
    }

    /// <summary>Red, green, blue and alpha of every pixel, row by row.</summary>
    internal ReadOnlySpan<byte> Pixels => _pixels;

    internal string ToDataUri() => "data:image/png;base64," + Convert.ToBase64String(_png);

    /// <summary>
    /// The logo on white, in red, green and blue, as large as fits in a box and in the middle of it. A pixel is the average
    /// of the part of the logo that it covers.
    /// </summary>
    internal byte[] Draw(int boxWidth, int boxHeight)
    {
        var scale = Math.Min((double)boxWidth / Width, (double)boxHeight / Height);
        var width = Math.Clamp((int)Math.Round(Width * scale), 1, boxWidth);
        var height = Math.Clamp((int)Math.Round(Height * scale), 1, boxHeight);
        var left = (boxWidth - width) / 2;
        var top = (boxHeight - height) / 2;

        var result = new byte[boxWidth * boxHeight * 3];
        result.AsSpan().Fill(0xFF);
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                Average(
                    (double)x * Width / width,
                    (double)(x + 1) * Width / width,
                    (double)y * Height / height,
                    (double)(y + 1) * Height / height,
                    result.AsSpan(((top + y) * boxWidth + left + x) * 3, 3));
            }
        }

        return result;
    }

    private void Average(double left, double right, double top, double bottom, Span<byte> target)
    {
        double red = 0, green = 0, blue = 0, area = 0;
        for (var y = (int)top; y < Height && y < bottom; y++)
        {
            var high = Math.Min(bottom, y + 1) - Math.Max(top, y);
            for (var x = (int)left; x < Width && x < right; x++)
            {
                var part = high * (Math.Min(right, x + 1) - Math.Max(left, x));
                var pixel = _pixels.AsSpan((y * Width + x) * 4, 4);
                var alpha = pixel[3] / 255.0;
                red += part * (255 + (pixel[0] - 255) * alpha);
                green += part * (255 + (pixel[1] - 255) * alpha);
                blue += part * (255 + (pixel[2] - 255) * alpha);
                area += part;
            }
        }

        target[0] = (byte)Math.Round(red / area);
        target[1] = (byte)Math.Round(green / area);
        target[2] = (byte)Math.Round(blue / area);
    }
}
