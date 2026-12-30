namespace Net.Code.Qr;

/// <summary>How much of a code may be damaged or covered before it can't be read.</summary>
public enum QrErrorCorrection
{
    /// <summary>Level L: about 7% of the code.</summary>
    Low,

    /// <summary>Level M: about 15% of the code. The default.</summary>
    Medium,

    /// <summary>Level Q: about 25% of the code.</summary>
    Quartile,

    /// <summary>Level H: about 30% of the code.</summary>
    High,
}

/// <summary>How <see cref="QrCode"/> encodes its content.</summary>
public sealed record QrOptions
{
    internal static readonly QrOptions Default = new();

    /// <summary>The error-correction level. More correction makes a larger code.</summary>
    public QrErrorCorrection ErrorCorrection { get; init; } = QrErrorCorrection.Medium;

    /// <summary>The largest version (size) allowed, from 1 to 40. Content that needs a larger one is refused.</summary>
    public int MaxVersion { get; init; } = 40;
}

/// <summary>How a <see cref="QrCode"/> is drawn.</summary>
public sealed record QrImageOptions
{
    internal static readonly QrImageOptions Default = new();

    /// <summary>The width and height of a module (one square of the code) in pixels, from 1 to 100.</summary>
    public int ModuleSize { get; init; } = 10;

    /// <summary>
    /// The white border in modules, from 0 to 100. The standard asks for 4; use less only where the page around the code
    /// is white.
    /// </summary>
    public int QuietZone { get; init; } = 4;

    internal void Check()
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(ModuleSize, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(ModuleSize, 100);
        ArgumentOutOfRangeException.ThrowIfNegative(QuietZone);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(QuietZone, 100);
    }
}
