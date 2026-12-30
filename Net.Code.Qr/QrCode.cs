using System.Text;

namespace Net.Code.Qr;

/// <summary>
/// A QR code (ISO/IEC 18004, model 2): a square of dark and light modules. It is immutable, and safe to share between
/// threads.
/// </summary>
public sealed class QrCode
{
    private static readonly UTF8Encoding Utf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    private readonly bool[] _modules;

    private QrCode(int version, QrErrorCorrection errorCorrection, bool[] modules)
    {
        Version = version;
        ErrorCorrection = errorCorrection;
        Size = QrTables.Size(version);
        _modules = modules;
    }

    /// <summary>The version, from 1 to 40, which sets the size.</summary>
    public int Version { get; }

    /// <summary>The number of modules in a row and in a column, without the quiet zone.</summary>
    public int Size { get; }

    /// <summary>The error-correction level.</summary>
    public QrErrorCorrection ErrorCorrection { get; }

    /// <summary>Whether a module is dark.</summary>
    /// <param name="row">The row, from 0 at the top.</param>
    /// <param name="column">The column, from 0 at the left.</param>
    public bool this[int row, int column]
    {
        get
        {
            ArgumentOutOfRangeException.ThrowIfNegative(row);
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(row, Size);
            ArgumentOutOfRangeException.ThrowIfNegative(column);
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(column, Size);
            return _modules[row * Size + column];
        }
    }

    /// <inheritdoc cref="Encode(string, QrOptions)"/>
    public static QrCode Encode(string text) => Encode(text, QrOptions.Default);

    /// <summary>
    /// Encodes a text in the smallest version that holds it: as digits or as capitals and digits when it has nothing
    /// else, and otherwise as UTF-8.
    /// </summary>
    /// <exception cref="ArgumentException">The text is too long, or is not valid Unicode.</exception>
    public static QrCode Encode(string text, QrOptions options)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(options);
        return Encode(QrSegment.FromText(text) ?? QrSegment.FromBytes(Utf8.GetBytes(text)), options);
    }

    /// <inheritdoc cref="Encode(ReadOnlySpan{byte}, QrOptions)"/>
    public static QrCode Encode(ReadOnlySpan<byte> data) => Encode(data, QrOptions.Default);

    /// <summary>Encodes bytes as they are, in the smallest version that holds them.</summary>
    /// <exception cref="ArgumentException">There are too many bytes.</exception>
    public static QrCode Encode(ReadOnlySpan<byte> data, QrOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return Encode(QrSegment.FromBytes(data), options);
    }

    /// <summary>
    /// The code as an SVG document: black modules on white, without fonts, scripts or references. A logo is inside the document.
    /// </summary>
    public string ToSvg() => ToSvg(QrImageOptions.Default);

    /// <inheritdoc cref="ToSvg()"/>
    public string ToSvg(QrImageOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        options.Check();
        return SvgWriter.Write(this, options);
    }

    /// <summary>The code as a PNG image: black modules on white, one bit per pixel, or in colour when there is a logo.</summary>
    public byte[] ToPng() => ToPng(QrImageOptions.Default);

    /// <inheritdoc cref="ToPng()"/>
    public byte[] ToPng(QrImageOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        options.Check();
        return PngWriter.Write(this, options);
    }

    /// <summary>The PNG image as a <c>data:</c> address, for the <c>src</c> of an image in HTML.</summary>
    public string ToDataUri() => ToDataUri(QrImageOptions.Default);

    /// <inheritdoc cref="ToDataUri()"/>
    public string ToDataUri(QrImageOptions options) => "data:image/png;base64," + Convert.ToBase64String(ToPng(options));

    private static QrCode Encode(QrSegment segment, QrOptions options)
    {
        var level = options.ErrorCorrection;
        if (!Enum.IsDefined(level))
        {
            throw new ArgumentOutOfRangeException(nameof(options), level, "Unknown error-correction level.");
        }

        ArgumentOutOfRangeException.ThrowIfLessThan(options.MaxVersion, 1, nameof(options));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(options.MaxVersion, 40, nameof(options));

        ArgumentOutOfRangeException.ThrowIfLessThan(options.MinVersion, 1, nameof(options));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(options.MinVersion, options.MaxVersion, nameof(options));

        for (var version = options.MinVersion; version <= options.MaxVersion; version++)
        {
            if (segment.BitLength(version) <= QrTables.DataCodewords(version, level) * 8)
            {
                var codewords = QrCodewords.Create(segment, version, level);
                return new QrCode(version, level, QrMatrix.Create(version, level, codewords));
            }
        }

        throw new ArgumentException(
            $"The content is too long for a QR code: {segment.Count} {segment.Unit}, and at most {segment.Capacity(options.MaxVersion, level)} fit in version {options.MaxVersion} with error correction {level}.");
    }
}
