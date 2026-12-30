# Net.Code.Qr

QR codes for .NET, SEPA payment codes included, as SVG or PNG and without dependencies.

```csharp
using Net.Code.Qr;

var payment = new EpcPayment
{
    Name = "Co-Creative BV",
    Iban = Iban.Parse("BE71 0961 2345 6769"),
    Amount = 121.00m,
    Remittance = BelgianStructuredCommunication.Parse("+++090/9337/55493+++"),
};
File.WriteAllText("payment.svg", payment.ToQrCode().ToSvg());
```

- **[QR codes](QR_CODES.md)** of any text or bytes, in every size and error-correction level of the standard, with your logo if you want.
- **[Payment codes](EPC_PAYMENTS.md)** that a European banking app scans to fill in a transfer (EPC069-12).
- **[Payment types](PAYMENT_TYPES.md)**: an IBAN, a BIC, a creditor reference and a Belgian structured communication, each a value type that checks its input.
- **[The netqr command](CLI.md)** makes the same codes from a terminal or a script.

It doesn't read codes, and it has no barcodes or colours. Use [ZXing.Net](https://github.com/micjahn/ZXing.Net) for reading and for other barcodes.

[Install the package](INSTALL.md), then follow the [quickstart](QUICKSTART.md). Curious what is in all those squares? Read [how a QR code works](HOW_QR_CODES_WORK.md).
