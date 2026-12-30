# Quickstart

[Install the package](INSTALL.md), and make a code of a web address:

```csharp
using Net.Code.Qr;

var code = QrCode.Encode("https://co-creative.be");
File.WriteAllText("link.svg", code.ToSvg());
File.WriteAllBytes("link.png", code.ToPng());
Console.WriteLine($"{code.Size} by {code.Size} modules"); // 25 by 25 modules
```

A payment is checked before it becomes a code:

```csharp
using Net.Code.Qr;

var payment = new EpcPayment
{
    Name = "Co-Creative BV",
    Iban = Iban.Parse("BE71 0961 2345 6769"),
    Amount = 0,
};
foreach (var error in payment.Validate())
{
    Console.WriteLine($"{error.Field}: {error.Message}");
}
// Amount: Amount must be from 0.01 to 999999999.99.
```

Next: [QR codes](QR_CODES.md), [payment codes](EPC_PAYMENTS.md), or the same [from the command line](CLI.md).
