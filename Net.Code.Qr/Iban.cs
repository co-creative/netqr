using System.ComponentModel;
using System.Globalization;
using System.Text;

namespace Net.Code.Qr;

/// <summary>An International Bank Account Number (ISO 13616), checked by its check digits. Format "F" has a space after every four characters, "N" none.</summary>
/// <param name="Value">The number without spaces, in capitals. Use <see cref="Parse(string?)"/> to check a value: the constructor doesn't.</param>
[TypeConverter(typeof(IbanConverter))]
public readonly record struct Iban(string Value) : IFormattable, IParsable<Iban>
{
    internal sealed class IbanConverter : TypeConverter
    {
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType)
            => sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);
        public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType)
            => destinationType == typeof(string) || base.CanConvertTo(context, destinationType);
        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
            => value is string v && TryParse(v, out var iban) ? iban : base.ConvertFrom(context, culture, value);
        public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
            => destinationType == typeof(string) && value is Iban iban
                ? iban.ToString("F", CultureInfo.InvariantCulture)
                : base.ConvertTo(context, culture, value, destinationType);
    }

    /// <summary>Reads a value as people write it, and says whether it is valid.</summary>
    public static bool TryParse(string? s, IFormatProvider? provider, out Iban result) => TryParse(s, out result);

    /// <summary>Reads a value as people write it, and says whether it is valid.</summary>
    public static bool TryParse(string? s, out Iban iban)
    {
        iban = default;
        if (string.IsNullOrEmpty(s)) return false;
        if (IsValidIban(s))
        {
            iban = new Iban(NormalizeIban(s));
            return true;
        }

        iban = default;
        return false;
    }
    static string NormalizeIban(ReadOnlySpan<char> input)
    {
        var sb = new StringBuilder(input.Length);
        foreach (var c in input)
        {
            sb = c switch
            {
                >= 'a' and <= 'z' => sb.Append((char)(c - 'a' + 'A')),
                >= 'A' and <= 'Z' => sb.Append(c),
                >= '0' and <= '9' => sb.Append(c),
                _ => sb
            };
        }
        return sb.ToString();
    }
    /// <summary>Reads a value as people write it.</summary>
    /// <exception cref="FormatException">The value is not valid.</exception>
    public static Iban Parse(string s, IFormatProvider? provider) => Parse(s);

    /// <summary>Reads a value as people write it.</summary>
    /// <exception cref="FormatException">The value is not valid.</exception>
    public static Iban Parse(string? s)
    {
        if (TryParse(s, out var iban))
        {
            return iban;
        }
        throw new FormatException("The supplied value is not a valid IBAN.");
    }

    /// <summary>Whether <see cref="TryParse(string?, out Iban)"/> accepts the value.</summary>
    public static bool IsValid(string value) => TryParse(value, out _);

    /// <summary>Whether this value is valid. The default value of the type is not.</summary>
    public bool IsValid() => IsValid(Value);

    /// <inheritdoc/>
    public override string ToString() => ToString("N", CultureInfo.InvariantCulture);
    /// <summary>The value in a format; see the type for the formats.</summary>
    public string ToString(string format) => ToString(format, CultureInfo.CurrentCulture);

    /// <summary>The value in a format; see the type for the formats.</summary>
    public string ToString(string? format, IFormatProvider? formatProvider)
    {
        if (Value is null)
        {
            return ""; // the default value of the type
        }

        switch (format)
        {
            case "F":
                {
                    // add spaces every 4 characters
                    var sb = new StringBuilder();
                    for (var i = 0; i < Value.Length; i++)
                    {
                        if (i > 0 && i % 4 == 0)
                        {
                            sb.Append(' ');
                        }
                        sb.Append(Value[i]);
                    }

                    return sb.ToString();
                }
            default:
                return Value;
        }
    }
    static bool IsValidIban(ReadOnlySpan<char> iban)
    {
        if (iban.Length < 4 || iban[0] == ' ' || iban[1] == ' ' || iban[2] == ' ' || iban[3] == ' ') return false;
        var checksum = 0;
        var shift = 4;
        var ibanLength = iban.Length;
        for (var i = 0; i + shift - 4 < ibanLength; i++)
        {
            var charindex = (i + shift) % ibanLength;
            while (iban[charindex] == ' ')
            {
                shift++;
                charindex = (i + shift) % ibanLength;
            }

            int value;
            var c = iban[charindex];
            if (c >= '0' && c <= '9')
            {
                value = c - '0';
            }
            else if (c >= 'A' && c <= 'Z')
            {
                value = c - 'A';
                checksum = (checksum * 10 + value / 10 + 1) % 97;
                value %= 10;
            }
            else if (c >= 'a' && c <= 'z')
            {
                value = c - 'a';
                checksum = (checksum * 10 + value / 10 + 1) % 97;
                value %= 10;
            }
            else
            {
                return false;
            }

            checksum = (checksum * 10 + value) % 97;
        }
        return checksum == 1;
    }

}
