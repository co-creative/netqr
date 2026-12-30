using System.Text;

namespace Net.Code.Qr;

/// <summary>Why a field of an <see cref="EpcPayment"/> is invalid.</summary>
public enum EpcValidationErrorCode
{
    /// <summary>The field is missing.</summary>
    Required,
    /// <summary>The text is too long.</summary>
    TooLong,
    /// <summary>The value does not have the right form.</summary>
    InvalidFormat,
    /// <summary>The number is too small or too large.</summary>
    OutOfRange,
    /// <summary>The character set does not have a character of the text.</summary>
    UnsupportedCharacters,
    /// <summary>The version or the character set does not exist.</summary>
    UnsupportedValue,
    /// <summary>All texts together are too long.</summary>
    PayloadTooLarge,
}

/// <summary>What is wrong with a field of an <see cref="EpcPayment"/>.</summary>
/// <param name="Field">The name of the property, or "Payload" for all of it.</param>
/// <param name="Code">The kind of error.</param>
/// <param name="Message">What is wrong, in English.</param>
public sealed record EpcValidationError(string Field, EpcValidationErrorCode Code, string Message);

/// <summary>Thrown when an invalid <see cref="EpcPayment"/> is made into a code.</summary>
public sealed class EpcValidationException(IReadOnlyList<EpcValidationError> errors)
    : Exception("Invalid EPC payment: " + string.Join("; ", errors.Select(e => $"{e.Field}: {e.Message}")))
{
    /// <summary>Every error, at least one.</summary>
    public IReadOnlyList<EpcValidationError> Errors { get; } = errors;
}

internal static class EpcValidator
{
    public const decimal MinAmount = 0.01m;
    public const decimal MaxAmount = 999_999_999.99m;

    public static List<EpcValidationError> Validate(EpcPayment request)
    {
        var errors = new List<EpcValidationError>();
        void Add(string field, EpcValidationErrorCode code, string message) => errors.Add(new(field, code, message));

        if (!Enum.IsDefined(request.Version))
            Add(nameof(request.Version), EpcValidationErrorCode.UnsupportedValue, "Version must be 001 or 002.");
        if (!Enum.IsDefined(request.CharacterSet))
            Add(nameof(request.CharacterSet), EpcValidationErrorCode.UnsupportedValue, "The character set must be 1 to 6, or 8.");

        Text(nameof(request.Name), request.Name, 70, required: true);

        if (string.IsNullOrEmpty(request.Iban.Value))
            Add(nameof(request.Iban), EpcValidationErrorCode.Required, "IBAN is required.");
        else if (!request.Iban.IsValid() || request.Iban.Value.Length > 34)
            Add(nameof(request.Iban), EpcValidationErrorCode.InvalidFormat, "Not a valid IBAN.");

        if (request.Bic is null)
        {
            if (request.Version == EpcVersion.V001)
                Add(nameof(request.Bic), EpcValidationErrorCode.Required, "BIC is required for version 001.");
        }
        else if (!request.Bic.Value.IsValid())
        {
            Add(nameof(request.Bic), EpcValidationErrorCode.InvalidFormat, "Not a valid BIC (8 or 11 characters).");
        }

        if (request.Amount is { } amount)
        {
            if (amount < MinAmount || amount > MaxAmount)
                Add(nameof(request.Amount), EpcValidationErrorCode.OutOfRange, "Amount must be from 0.01 to 999999999.99.");
            else if (decimal.Round(amount, 2) != amount)
                Add(nameof(request.Amount), EpcValidationErrorCode.InvalidFormat, "Amount can have at most two decimals.");
        }

        if (request.Purpose is not null)
        {
            if (request.Purpose.Length is 0 or > 4 || !request.Purpose.All(char.IsAsciiLetterOrDigit))
                Add(nameof(request.Purpose), EpcValidationErrorCode.InvalidFormat, "Purpose must be 1 to 4 letters or digits.");
        }

        if (request.Remittance is { } remittance)
        {
            if (remittance.IsStructured)
                Text(nameof(request.Remittance), remittance.Value, 35, required: true);
            else
                Text(nameof(request.Remittance), remittance.Value, 140, required: true);
        }

        Text(nameof(request.Information), request.Information, 70, required: false);

        return errors;

        void Text(string field, string? value, int maxLength, bool required)
        {
            if (value is null || (value.Length == 0 && !required)) return;
            if (string.IsNullOrWhiteSpace(value))
            {
                Add(field, EpcValidationErrorCode.Required, $"{field} is required.");
                return;
            }

            if (value.Length > maxLength)
                Add(field, EpcValidationErrorCode.TooLong, $"{field} can have at most {maxLength} characters.");
            if (value.Any(char.IsControl) || !CanEncode(request.CharacterSet, value))
                Add(field, EpcValidationErrorCode.UnsupportedCharacters, $"{field} contains characters that the chosen character set cannot encode.");
        }
    }

    private static bool CanEncode(EpcCharacterSet characterSet, string value)
    {
        if (!Enum.IsDefined(characterSet)) return true; // reported separately
        try
        {
            GetEncoding(characterSet).GetByteCount(value);
            return true;
        }
        catch (EncoderFallbackException)
        {
            return false;
        }
    }

    internal static Encoding GetEncoding(EpcCharacterSet characterSet)
    {
        var codePage = characterSet switch
        {
            EpcCharacterSet.Utf8 => 65001,
            EpcCharacterSet.Iso8859_1 => 28591,
            EpcCharacterSet.Iso8859_2 => 28592,
            EpcCharacterSet.Iso8859_4 => 28594,
            EpcCharacterSet.Iso8859_5 => 28595,
            EpcCharacterSet.Iso8859_7 => 28597,
            EpcCharacterSet.Iso8859_15 => 28605,
            _ => throw new ArgumentOutOfRangeException(nameof(characterSet)),
        };

        if (codePage == 65001) return new UTF8Encoding(false, throwOnInvalidBytes: true);
        var source = codePage == 28591
            ? Encoding.Latin1
            : CodePagesEncodingProvider.Instance.GetEncoding(codePage) ?? Encoding.GetEncoding(codePage);
        var encoding = (Encoding)source.Clone();
        encoding.EncoderFallback = EncoderFallback.ExceptionFallback;
        encoding.DecoderFallback = DecoderFallback.ExceptionFallback;
        return encoding;
    }
}
