using System.ComponentModel;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Net.Code.Qr;

/// <summary>A Belgian structured communication (OGM/VCS). Format "F" is +++090/9337/55493+++, "*" has asterisks, "U" no markers and "N" only the digits.</summary>
/// <param name="ReferenceNumber">The first ten digits, without the check digits. Use <see cref="Parse(string?)"/> to check a value: the constructor doesn't.</param>
[TypeConverter(typeof(BelgianStructuredCommunicationConverter))]
public readonly partial record struct BelgianStructuredCommunication(long ReferenceNumber) : IFormattable, IParsable<BelgianStructuredCommunication>
{
    internal sealed class BelgianStructuredCommunicationConverter : TypeConverter
    {
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType)
            => sourceType == typeof(string) || sourceType == typeof(long) || base.CanConvertFrom(context, sourceType);
        public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType)
            => destinationType == typeof(string) || destinationType == typeof(long) || base.CanConvertTo(context, destinationType);
        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
            => value switch
            {
                string v when TryParse(v, out var sc) => sc,
                long l when TryCreate(l, out var sc) => sc,
                _ => base.ConvertFrom(context, culture, value)
            };
        public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
            => destinationType switch
            {
                _ when destinationType == typeof(string) && value is BelgianStructuredCommunication sc => sc.ToString("F", CultureInfo.InvariantCulture),
                _ when destinationType == typeof(long) && value is BelgianStructuredCommunication sc => sc.ReferenceNumber,
                _ => base.ConvertTo(context, culture, value, destinationType)
            };
    }

    /// <summary>
    /// Single pattern to match all supported formats:
    /// [optional *** or +++][3 digits]/[4 digits]/[5 digits][optional *** or +++]
    /// Also accepts XXX/XXXX/XXXXX (no markers)
    /// </summary>
    [GeneratedRegex(@"^[\+\*]{0,3}([0-9]{3})\/([0-9]{4})\/([0-9]{5})[\+\*]{0,3}$")]
    private static partial Regex Pattern { get; }

    /// <summary>
    /// Maximum value for a 10-digit reference number
    /// </summary>
    private const long MaxReferenceNumber = 9999999999L;

    /// <summary>
    /// Gets the computed checksum for this reference number
    /// </summary>
    public int CheckDigits
    {
        get
        {
            var checksum = (int)(ReferenceNumber % 97);
            return checksum == 0 ? 97 : checksum;
        }
    }

    /// <summary>
    /// The communication as +++090/9337/55493+++
    /// </summary>
    public string Value => ToString("F");

    /// <summary>Reads a value as people write it, and says whether it is valid.</summary>
    public static bool TryParse(string? s, IFormatProvider? provider, out BelgianStructuredCommunication result) => TryParse(s, out result);

    /// <summary>Reads a value as people write it, and says whether it is valid.</summary>
    public static bool TryParse(string? s, out BelgianStructuredCommunication sc)
    {
        sc = default;
        if (string.IsNullOrWhiteSpace(s)) return false;

        var match = Pattern.Match(s.Trim());
        if (!match.Success) return false;

        // Extract the 12 digits
        var part1 = match.Groups[1].Value;
        var part2 = match.Groups[2].Value;
        var part3 = match.Groups[3].Value;

        var fullNumber = part1 + part2 + part3;
        if (!long.TryParse(fullNumber, NumberStyles.None, CultureInfo.InvariantCulture, out var fullValue)) return false;

        // Extract reference number (first 10 digits) and provided checksum
        var referenceNumber = fullValue / 100;
        var providedChecksum = (int)(fullValue % 100);

        // Validate reference number range
        if (referenceNumber > MaxReferenceNumber) return false;

        // Validate checksum
        var expectedChecksum = (int)(referenceNumber % 97);
        if (expectedChecksum == 0) expectedChecksum = 97;

        if (providedChecksum != expectedChecksum) return false;

        sc = new BelgianStructuredCommunication(referenceNumber);
        return true;
    }

    /// <summary>Makes the communication of a number of at most ten digits, and says whether that is possible.</summary>
    public static bool TryCreate(long referenceNumber, out BelgianStructuredCommunication sc)
    {
        sc = default;
        if (referenceNumber < 0 || referenceNumber > MaxReferenceNumber) return false;

        sc = new BelgianStructuredCommunication(referenceNumber);
        return true;
    }

    /// <summary>Reads a value as people write it.</summary>
    /// <exception cref="FormatException">The value is not valid.</exception>
    public static BelgianStructuredCommunication Parse(string s, IFormatProvider? provider) => Parse(s);

    /// <summary>Reads a value as people write it.</summary>
    /// <exception cref="FormatException">The value is not valid.</exception>
    public static BelgianStructuredCommunication Parse(string? s)
    {
        if (TryParse(s, out var sc))
        {
            return sc;
        }
        throw new FormatException("The supplied value is not a valid Belgian Structured Communication.");
    }

    /// <summary>Makes the communication of a number of at most ten digits, such as an invoice number.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The number is negative or has more than ten digits.</exception>
    public static BelgianStructuredCommunication Create(long referenceNumber)
    {
        if (TryCreate(referenceNumber, out var sc))
        {
            return sc;
        }
        throw new ArgumentOutOfRangeException(nameof(referenceNumber), "Reference number must be between 0 and 9999999999.");
    }

    /// <summary>Whether <see cref="TryParse(string?, out BelgianStructuredCommunication)"/> accepts the value.</summary>
    public static bool IsValid(string? value) => TryParse(value, out _);

    /// <summary>Whether this value is valid. The default value of the type is not an exception: it is the number 0.</summary>
    public bool IsValid() => ReferenceNumber >= 0 && ReferenceNumber <= MaxReferenceNumber;

    /// <summary>
    /// Gets the reference number as a string with leading zeros (10 digits)
    /// </summary>
    public string GetReferenceNumber() => ReferenceNumber.ToString("D10", CultureInfo.InvariantCulture);

    /// <summary>
    /// Gets the check digits as a string with leading zero if needed (2 digits)
    /// </summary>
    public string GetCheckDigits() => CheckDigits.ToString("D2", CultureInfo.InvariantCulture);

    /// <inheritdoc/>
    public override string ToString() => ToString("F", CultureInfo.InvariantCulture);

    /// <summary>The value in a format; see the type for the formats.</summary>
    public string ToString(string? format) => ToString(format, CultureInfo.CurrentCulture);

    /// <summary>The value in a format; see the type for the formats.</summary>
    public string ToString(string? format, IFormatProvider? formatProvider)
    {
        var refNumber = ReferenceNumber.ToString("D10", CultureInfo.InvariantCulture);
        var checkDigits = CheckDigits.ToString("D2", CultureInfo.InvariantCulture);

        return format?.ToUpperInvariant() switch
        {
            "F" or "+" or null => $"+++{refNumber[0..3]}/{refNumber[3..7]}/{refNumber[7..10]}{checkDigits}+++",
            "*" => $"***{refNumber[0..3]}/{refNumber[3..7]}/{refNumber[7..10]}{checkDigits}***",
            "U" => $"{refNumber[0..3]}/{refNumber[3..7]}/{refNumber[7..10]}{checkDigits}",
            "N" => refNumber + checkDigits,
            _ => $"+++{refNumber[0..3]}/{refNumber[3..7]}/{refNumber[7..10]}{checkDigits}+++"
        };
    }
}
