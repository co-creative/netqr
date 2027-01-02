using System.Globalization;
using Net.Code.Barcodes;

namespace Net.Code.EpcQr.Playground;

/// <summary>The payment form: the texts a person typed, and the code or every error in them.</summary>
internal sealed class PaymentInput
{
    public string Name { get; set; } = "Co-Creative BV";

    public string Iban { get; set; } = "BE71 0961 2345 6769";

    public string Bic { get; set; } = "";

    public string Amount { get; set; } = "121.00";

    public string Reference { get; set; } = "+++090/9337/55493+++";

    public (QrCode? Code, IReadOnlyList<string> Errors) Make(int minVersion = 1)
    {
        var errors = new List<string>();
        if (!Identifiers.Iban.TryParse(Iban, out var iban, out var ibanError))
        {
            errors.Add(ibanError.Message);
        }

        Identifiers.Bic? bic = null;
        if (!string.IsNullOrWhiteSpace(Bic))
        {
            if (Identifiers.Bic.TryParse(Bic, out var parsed, out var bicError))
            {
                bic = parsed;
            }
            else
            {
                errors.Add(bicError.Message);
            }
        }

        decimal? amount = null;
        if (!string.IsNullOrWhiteSpace(Amount))
        {
            // A comma is the decimal separator for many people who pay in euro; thousands separators are not accepted.
            if (decimal.TryParse(Amount.Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var parsed))
            {
                amount = parsed;
            }
            else
            {
                errors.Add("This is not an amount, such as 121.00.");
            }
        }

        if (errors.Count > 0)
        {
            return (null, errors);
        }

        var payment = new EpcPayment
        {
            Name = Name,
            Iban = iban,
            Bic = bic,
            Amount = amount,
            Remittance = string.IsNullOrWhiteSpace(Reference) ? null
                : EpcRemittance.TryParseStructured(Reference, out var structured) ? structured
                : EpcRemittance.Unstructured(Reference),
        };
        var invalid = payment.Validate();
        return invalid.Count == 0 ? (payment.ToQrCode(minVersion), []) : (null, [.. invalid.Select(e => e.Message)]);
    }
}
