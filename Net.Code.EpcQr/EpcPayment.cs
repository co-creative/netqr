using System.Globalization;
using System.Text;
using Net.Code.Barcodes;
using Net.Code.Identifiers;
using Net.Code.Identifiers.Belgium;

namespace Net.Code.EpcQr;

/// <summary>The version of EPC069-12: 002 makes the BIC optional within the EEA, 001 requires it.</summary>
public enum EpcVersion
{
    /// <summary>Version 001, which requires a BIC.</summary>
    V001 = 1,

    /// <summary>Version 002. The default.</summary>
    V002 = 2,
}

/// <summary>The character sets of EPC069-12, with their number in the code. ISO 8859-10 (7) is missing: .NET does not have it.</summary>
public enum EpcCharacterSet
{
    /// <summary>UTF-8. The default.</summary>
    Utf8 = 1,

    /// <summary>ISO 8859-1, Western European.</summary>
    Iso8859_1 = 2,

    /// <summary>ISO 8859-2, Central European.</summary>
    Iso8859_2 = 3,

    /// <summary>ISO 8859-4, Baltic.</summary>
    Iso8859_4 = 4,

    /// <summary>ISO 8859-5, Cyrillic.</summary>
    Iso8859_5 = 5,

    /// <summary>ISO 8859-7, Greek.</summary>
    Iso8859_7 = 6,

    /// <summary>ISO 8859-15, Western European with the euro sign.</summary>
    Iso8859_15 = 8,
}

/// <summary>
/// A SEPA credit transfer that a banking app reads from a QR code (EPC069-12, "Scan2Pay"). It is immutable;
/// <see cref="Validate"/> tells what is wrong with it, and <see cref="ToQrCode()"/> makes the code.
/// </summary>
public sealed record EpcPayment
{
    private const int MaxPayloadBytes = 331;

    /// <summary>The name of the beneficiary, 1 to 70 characters.</summary>
    public required string Name { get; init; }

    /// <summary>The account of the beneficiary.</summary>
    public required Iban Iban { get; init; }

    /// <summary>The bank of the beneficiary. Optional in version 002, required in 001.</summary>
    public Bic? Bic { get; init; }

    /// <summary>The amount in euro, from 0.01 to 999999999.99 with at most two decimals. Null leaves it to the payer.</summary>
    public decimal? Amount { get; init; }

    /// <summary>The ISO 20022 purpose code, 1 to 4 letters or digits, such as "GDDS".</summary>
    public string? Purpose { get; init; }

    /// <summary>
    /// What the payment is for: a <see cref="CreditorReference"/>, a <see cref="StructuredCommunication"/> or
    /// <see cref="EpcRemittance.Unstructured(string)"/> text.
    /// </summary>
    public EpcRemittance? Remittance { get; init; }

    /// <summary>Information for the payer, 1 to 70 characters.</summary>
    public string? Information { get; init; }

    /// <summary>The version of the format.</summary>
    public EpcVersion Version { get; init; } = EpcVersion.V002;

    /// <summary>The character set of the payload.</summary>
    public EpcCharacterSet CharacterSet { get; init; } = EpcCharacterSet.Utf8;

    /// <summary>Every error of this payment. An empty list means that it is valid.</summary>
    public IReadOnlyList<EpcValidationError> Validate()
    {
        var errors = EpcValidator.Validate(this);
        if (errors.Count == 0)
        {
            var size = Encoding().GetByteCount(Build());
            if (size > MaxPayloadBytes)
            {
                errors.Add(new("Payload", EpcValidationErrorCode.PayloadTooLarge, $"The payload is {size} bytes, and EPC069-12 allows at most {MaxPayloadBytes}. Shorten the texts."));
            }
        }

        return errors;
    }

    /// <summary>Whether <see cref="Validate"/> returns no errors.</summary>
    public bool IsValid() => Validate().Count == 0;

    /// <summary>The text in the code: a line for each element, from "BCD" on, without the empty ones at the end.</summary>
    /// <exception cref="EpcValidationException">The payment is not valid.</exception>
    public string ToPayload()
    {
        var errors = Validate();
        return errors.Count == 0 ? Build() : throw new EpcValidationException(errors);
    }

    /// <summary>The code, with the error correction and the largest size that EPC069-12 prescribes.</summary>
    /// <exception cref="EpcValidationException">The payment is not valid.</exception>
    public QrCode ToQrCode() => ToQrCode(1);

    /// <summary>
    /// The code in at least the given version (size), such as 10 to make room for a logo. The error correction and the
    /// largest size are those that EPC069-12 prescribes.
    /// </summary>
    /// <param name="minVersion">The smallest version to use, from 1 to 13.</param>
    /// <exception cref="EpcValidationException">The payment is not valid.</exception>
    public QrCode ToQrCode(int minVersion) =>
        QrCode.Encode(Encoding().GetBytes(ToPayload()), new QrOptions { ErrorCorrection = QrErrorCorrection.Medium, MinVersion = minVersion, MaxVersion = 13 });

    private string Build()
    {
        string[] lines =
        [
            "BCD",
            ((int)Version).ToString("D3", CultureInfo.InvariantCulture),
            ((int)CharacterSet).ToString(CultureInfo.InvariantCulture),
            "SCT",
            Bic?.Value ?? "",
            Name.Trim(),
            Iban.Value,
            Amount is { } amount ? "EUR" + amount.ToString("0.00", CultureInfo.InvariantCulture) : "",
            Purpose ?? "",
            Remittance is { IsStructured: true } reference ? reference.Value : "",
            Remittance is { IsStructured: false } text ? text.Value.Trim() : "",
            Information?.Trim() ?? "",
        ];
        return string.Join('\n', lines).TrimEnd('\n');
    }

    private Encoding Encoding() => EpcValidator.GetEncoding(CharacterSet);
}
