using System.ComponentModel;
using System.Globalization;
using System.Text;

namespace Net.Code.Qr;

/// <summary>A Business Identifier Code (ISO 9362) of 8 or 11 characters, checked for its form and country; whether a bank has it is not checked.</summary>
/// <param name="Value">The code without spaces, in capitals. Use <see cref="Parse(string?)"/> to check a value: the constructor doesn't.</param>
[TypeConverter(typeof(BicConverter))]
public readonly record struct Bic(string Value) : IFormattable, IParsable<Bic>
{
    internal sealed class BicConverter : TypeConverter
    {
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType)
            => sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);
        public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType)
            => destinationType == typeof(string) || base.CanConvertTo(context, destinationType);
        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
            => value is string v && TryParse(v, out var bic) ? bic : base.ConvertFrom(context, culture, value);
        public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
            => destinationType == typeof(string) && value is Bic bic
                ? bic.ToString("N", CultureInfo.InvariantCulture)
                : base.ConvertTo(context, culture, value, destinationType);
    }

    /// <summary>Reads a value as people write it, and says whether it is valid.</summary>
    public static bool TryParse(string? s, IFormatProvider? provider, out Bic result) => TryParse(s, out result);

    /// <summary>Reads a value as people write it, and says whether it is valid.</summary>
    public static bool TryParse(string? s, out Bic bic)
    {
        bic = default;
        if (string.IsNullOrEmpty(s)) return false;

        var normalizedBic = NormalizeBic(s);

        if (IsValidBic(s))
        {
            bic = new Bic(normalizedBic);
            return true;
        }

        return false;
    }

    /// <summary>
    /// Normalizes the BIC by removing spaces and converting to uppercase
    /// </summary>
    static string NormalizeBic(ReadOnlySpan<char> input)
    {
        var sb = new StringBuilder(input.Length);
        foreach (var c in input)
        {
            switch (c)
            {
                case >= 'a' and <= 'z':
                    sb.Append((char)(c - 'a' + 'A'));
                    break;
                case ' ':
                case '-':
                    // Skip spaces and hyphens (valid separators)
                    break;
                case >= 'A' and <= 'Z':
                case >= '0' and <= '9':
                default: // other characters are invalid. They are still kept here for validation to catch errors.
                    sb.Append(c);
                    break;
            }
        }
        return sb.ToString();
    }

    /// <summary>
    /// Validates the BIC according to SWIFT/ISO 9362 standards
    /// </summary>
    static bool IsValidBic(string value)
    {
        var normalized = NormalizeBic(value);

        // Must be 8 or 11 characters long 
        if (normalized.Length != 8 && normalized.Length != 11)
            return false;

        // Extract components
        var bankCode = normalized[0..4];        // AAAA - Bank code (4 letters)
        var countryCode = normalized[4..6];     // BB - Country code (2 letters)
        var locationCode = normalized[6..8];    // CC - Location code (2 alphanumeric)
        var branchCode = normalized.Length == 11 ? normalized[8..11] : null; // DDD - Optional branch code (3 alphanumeric)

        // Validate bank code: must be 4 letters (A-Z only)
        if (!IsAllLetters(bankCode))
            return false;

        // Validate country code: must be 2 letters and a valid ISO 3166-1 alpha-2 country code
        if (!IsAllLetters(countryCode) || !IsValidCountryCode(countryCode))
            return false;

        // Validate location code: 2 alphanumeric characters (A-Z or 0-9)
        // Cannot be "01" simultaneously (reserved for testing)
        if (!IsAlphanumeric(locationCode) || locationCode == "01")
            return false;

        // Validate branch code if present: 3 alphanumeric characters
        if (branchCode != null && !IsAlphanumeric(branchCode))
            return false;

        return true;
    }

    /// <summary>
    /// Checks if all characters in the string are letters (A-Z)
    /// </summary>
    static bool IsAllLetters(string value)
    {
        foreach (var c in value)
        {
            if (c < 'A' || c > 'Z')
                return false;
        }
        return true;
    }

    /// <summary>
    /// Checks if all characters in the string are alphanumeric (A-Z or 0-9)
    /// </summary>
    static bool IsAlphanumeric(string value)
    {
        foreach (var c in value)
        {
            if (!((c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9')))
                return false;
        }
        return true;
    }

    // A fixed list: the cultures of .NET, which know the countries too, are missing with invariant globalization, as in
    // the browser. ISO 3166-1, and XK (Kosovo), which banks use.
    private static readonly HashSet<string> Countries =
    [
        .. (
            "AD AE AF AG AI AL AM AO AQ AR AS AT AU AW AX AZ BA BB BD BE BF BG BH BI BJ " +
            "BL BM BN BO BQ BR BS BT BV BW BY BZ CA CC CD CF CG CH CI CK CL CM CN CO CR " +
            "CU CV CW CX CY CZ DE DJ DK DM DO DZ EC EE EG EH ER ES ET FI FJ FK FM FO FR " +
            "GA GB GD GE GF GG GH GI GL GM GN GP GQ GR GS GT GU GW GY HK HM HN HR HT HU " +
            "ID IE IL IM IN IO IQ IR IS IT JE JM JO JP KE KG KH KI KM KN KP KR KW KY KZ " +
            "LA LB LC LI LK LR LS LT LU LV LY MA MC MD ME MF MG MH MK ML MM MN MO MP MQ " +
            "MR MS MT MU MV MW MX MY MZ NA NC NE NF NG NI NL NO NP NR NU NZ OM PA PE PF " +
            "PG PH PK PL PM PN PR PS PT PW PY QA RE RO RS RU RW SA SB SC SD SE SG SH SI " +
            "SJ SK SL SM SN SO SR SS ST SV SX SY SZ TC TD TF TG TH TJ TK TL TM TN TO TR " +
            "TT TV TW TZ UA UG UM US UY UZ VA VC VE VG VI VN VU WF WS XK YE YT ZA ZM ZW ").Split(' ', StringSplitOptions.RemoveEmptyEntries),
    ];

    static bool IsValidCountryCode(string countryCode) => Countries.Contains(countryCode);

    /// <summary>Reads a value as people write it.</summary>
    /// <exception cref="FormatException">The value is not valid.</exception>
    public static Bic Parse(string s, IFormatProvider? provider) => Parse(s);

    /// <summary>Reads a value as people write it.</summary>
    /// <exception cref="FormatException">The value is not valid.</exception>
    public static Bic Parse(string? s)
    {
        if (TryParse(s, out var bic))
        {
            return bic;
        }
        throw new FormatException("The supplied value is not a valid BIC/SWIFT code.");
    }

    /// <summary>Whether <see cref="TryParse(string?, out Bic)"/> accepts the value.</summary>
    public static bool IsValid(string? value) => TryParse(value, out _);

    /// <summary>Whether this value is valid. The default value of the type is not.</summary>
    public bool IsValid() => IsValid(Value);

    /// <summary>
    /// Gets the bank code (first 4 characters)
    /// </summary>
    public string GetBankCode()
    {
        return Value.Length >= 4 ? Value[0..4] : string.Empty;
    }

    /// <summary>
    /// Gets the country code (characters 5-6)
    /// </summary>
    public string GetCountryCode()
    {
        return Value.Length >= 6 ? Value[4..6] : string.Empty;
    }

    /// <summary>
    /// Gets the location code (characters 7-8)
    /// </summary>
    public string GetLocationCode()
    {
        return Value.Length >= 8 ? Value[6..8] : string.Empty;
    }

    /// <summary>
    /// Gets the branch code (characters 9-11) if present
    /// </summary>
    public string? GetBranchCode()
    {
        return Value.Length == 11 ? Value[8..11] : null;
    }

    /// <summary>
    /// Checks if this is a test BIC (location code ends with 0)
    /// </summary>
    public bool IsTestBic()
    {
        var locationCode = GetLocationCode();
        return locationCode.Length == 2 && locationCode[0] == '0';
    }

    /// <summary>
    /// Checks if this is a passive participant BIC (location code ends with 1)
    /// </summary>
    public bool IsPassiveParticipant()
    {
        var locationCode = GetLocationCode();
        return locationCode.Length == 2 && locationCode[0] == '1';
    }

    /// <summary>
    /// Checks if this is a reverse billing BIC (location code ends with 2)
    /// </summary>
    public bool IsReverseBilling()
    {
        var locationCode = GetLocationCode();
        return locationCode.Length == 2 && locationCode[0] == '2';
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
    /// Formats the BIC for display with spaces for readability
    /// Example: DEUT DE FF or DEUT DE FF 500
    /// </summary>
    private string FormatForDisplay()
    {
        if (Value.Length < 4) return Value;

        var sb = new StringBuilder();
        sb.Append(Value[0..4]); // Bank code

        if (Value.Length >= 6)
        {
            sb.Append(' ');
            sb.Append(Value[4..6]); // Country code
        }

        if (Value.Length >= 8)
        {
            sb.Append(' ');
            sb.Append(Value[6..8]); // Location code
        }

        if (Value.Length == 11)
        {
            sb.Append(' ');
            sb.Append(Value[8..11]); // Branch code
        }

        return sb.ToString();
    }
}
