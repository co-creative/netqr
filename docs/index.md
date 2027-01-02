# Net.Code.EpcQr

The QR code of a SEPA payment. A banking app scans it and fills in the whole transfer: the account, the amount and the reference. Put it on an invoice, and nobody types a number wrong.

```csharp
using Net.Code.EpcQr;
using Net.Code.Identifiers;
using Net.Code.Identifiers.Belgium;

var payment = new EpcPayment
{
    Name = "Co-Creative BV",
    Iban = Iban.Parse("BE71 0961 2345 6769"),
    Amount = 121.00m,
    Remittance = StructuredCommunication.Parse("+++090/9337/55493+++"),
};
File.WriteAllText("payment.svg", payment.ToQrCode().ToSvg());
```

- **[Payment codes](EPC_PAYMENTS.md)** follow the rules of the European Payments Council (EPC069-12). A payment with an error never becomes a code.
- **[The netepc command](CLI.md)** makes the same codes from a terminal or a script.

It is built on two other packages of ours, which come along: [Net.Code.Barcodes](https://co-creative.github.io/netbarcodes/) draws the code, and [Net.Code.Identifiers](https://co-creative.github.io/netid/) has the types for an IBAN, a BIC and a structured reference. For a QR code of a link or a text, use Net.Code.Barcodes alone.

It doesn't read codes, and makes no payments of other systems, such as the Swiss QR-bill.

[Install the package](INSTALL.md), then follow the [quickstart](QUICKSTART.md).
