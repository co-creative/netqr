using System.ComponentModel;
using System.Globalization;
using System.Text;

namespace Net.Code.Qr;

/// <summary>An international creditor reference (ISO 11649, "RF..."), checked by its check digits. Format "F" has spaces, "N" none.</summary>
/// <param name="Value">The reference without spaces, in capitals. Use <see cref="Parse(string?)"/> to check a value: the constructor doesn't.</param>
[TypeConverter(typeof(CreditorReferenceConverter))]
public readonly record struct CreditorReference(string Value) : IFormattable, IParsable<CreditorReference>
{
    internal sealed class CreditorReferenceConverter : TypeConverter
    {
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType)
            => sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);
        public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType)
            => destinationType == typeof(string) || base.CanConvertTo(context, destinationType);
        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
            => value is string v && TryParse(v, out var cr) ? cr : base.ConvertFrom(context, culture, value);
        public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
            => destinationType == typeof(string) && value is CreditorReference cr
                ? cr.ToString("F", CultureInfo.InvariantCulture)
                : base.ConvertTo(context, culture, value, destinationType);
    }

    /// <summary>Reads a value as people write it, and says whether it is valid.</summary>
    public static bool TryParse(string? s, IFormatProvider? provider, out CreditorReference result) => TryParse(s, out result);

    /// <summary>Reads a value as people write it, and says whether it is valid.</summary>
    public static bool TryParse(string? s, out CreditorReference creditorReference)
    {
        creditorReference = default;
        if (string.IsNullOrEmpty(s)) return false;

        if (IsValidCreditorReference(s))
        {
            creditorReference = new CreditorReference(NormalizeCreditorReference(s));
            return true;
        }

        return false;
    }

    /// <summary>
    /// Normalizes the creditor reference by removing spaces and converting to uppercase
    /// </summary>
    static string NormalizeCreditorReference(ReadOnlySpan<char> input)
    {
        var sb = new StringBuilder(input.Length);
        foreach (var c in input)
        {
            switch (c)
            {
                case >= 'a' and <= 'z':
                    sb.Append((char)(c - 'a' + 'A'));
                    break;
                case >= 'A' and <= 'Z':
                case >= '0' and <= '9':
                    sb.Append(c);
                    break;
                    // Skip spaces and other characters
            }
        }
        return sb.ToString();
    }

    /// <summary>
    /// Validates the creditor reference according to ISO 11649
    /// </summary>
    static bool IsValidCreditorReference(string value)
    {
        var normalized = NormalizeCreditorReference(value);

        // Must start with "RF" and be 4-25 characters long
        if (normalized.Length < 4 || normalized.Length > 25 || !normalized.StartsWith("RF", StringComparison.Ordinal))
            return false;

        // Extract check digits (positions 2-3) and reference (from position 4)
        if (!int.TryParse(normalized[2..4], NumberStyles.None, CultureInfo.InvariantCulture, out var checkDigits) || checkDigits < 2 || checkDigits > 98)
            return false;

        var reference = normalized[4..];

        // Reference must be alphanumeric and not empty
        if (string.IsNullOrEmpty(reference))
            return false;

        foreach (var c in reference)
        {
            if (!char.IsLetterOrDigit(c))
                return false;
        }

        // Validate checksum using mod-97 calculation
        return CalculateCheckDigits(reference) == checkDigits;
    }

    /// <summary>
    /// Calculates the check digits for a given reference according to ISO 11649
    /// </summary>
    static int CalculateCheckDigits(string reference)
    {
        // Step 1: Move "RF00" to the end and replace with reference + "RF00"
        var rearranged = reference + "RF00";

        // Step 2: Replace letters with numbers (A=10, B=11, ..., Z=35)
        var sb = new StringBuilder();
        foreach (var c in rearranged)
        {
            if (char.IsDigit(c))
            {
                sb.Append(c);
            }
            else if (char.IsLetter(c))
            {
                // A=10, B=11, ..., Z=35
                sb.Append(c - 'A' + 10);
            }
        }

        // Step 3: Calculate mod 97
        var numericString = sb.ToString();
        var remainder = CalculateMod97(numericString);

        // Step 4: Check digits = 98 - remainder
        return 98 - remainder;
    }

    /// <summary>
    /// Calculates mod 97 for very large numbers represented as strings
    /// </summary>
    static int CalculateMod97(string number)
    {
        var remainder = 0;

        foreach (var digit in number)
        {
            remainder = (remainder * 10 + (digit - '0')) % 97;
        }

        return remainder;
    }

    /// <summary>Reads a value as people write it.</summary>
    /// <exception cref="FormatException">The value is not valid.</exception>
    public static CreditorReference Parse(string s, IFormatProvider? provider) => Parse(s);

    /// <summary>Reads a value as people write it.</summary>
    /// <exception cref="FormatException">The value is not valid.</exception>
    public static CreditorReference Parse(string? s)
    {
        if (TryParse(s, out var creditorReference))
        {
            return creditorReference;
        }
        throw new FormatException("The supplied value is not a valid ISO 11649 Creditor Reference.");
    }

    /// <summary>Whether <see cref="TryParse(string?, out CreditorReference)"/> accepts the value.</summary>
    public static bool IsValid(string? value) => TryParse(value, out _);

    /// <summary>Whether this value is valid. The default value of the type is not.</summary>
    public bool IsValid() => IsValid(Value);

    /// <summary>
    /// Gets the check digits (positions 2-3)
    /// </summary>
    public string GetCheckDigits()
    {
        return Value.Length >= 4 ? Value[2..4] : string.Empty;
    }

    /// <summary>
    /// Gets the reference part (from position 4 onwards)
    /// </summary>
    public string GetReference()
    {
        return Value.Length > 4 ? Value[4..] : string.Empty;
    }

    /// <inheritdoc/>
    public override string ToString() => ToString("N", CultureInfo.InvariantCulture);

    /// <summary>The value in a format; see the type for the formats.</summary>
    public string ToString(string? format) => ToString(format, CultureInfo.CurrentCulture);

    /// <summary>The value in a format; see the type for the formats.</summary>
    public string ToString(string? format, IFormatProvider? formatProvider)
    {
        if (Value is null)
        {
            return ""; // the default value of the type
        }

        return format?.ToUpperInvariant() switch
        {
            "F" => FormatForDisplay(), // Formatted for display with spaces
            "N" or null => Value, // Normalized (no spaces)
            _ => Value
        };
    }

    /// <summary>
    /// Formats the creditor reference for display with spaces for readability
    /// Example: RF18 5390 0754 7034
    /// </summary>
    private string FormatForDisplay()
    {
        if (Value.Length <= 4) return Value;

        var sb = new StringBuilder();
        sb.Append(Value[0..4]); // RF + check digits

        // Add spaces every 4 characters for the reference part
        var reference = Value[4..];
        for (var i = 0; i < reference.Length; i++)
        {
            if (i % 4 == 0)
                sb.Append(' ');
            sb.Append(reference[i]);
        }

        return sb.ToString();
    }
}
