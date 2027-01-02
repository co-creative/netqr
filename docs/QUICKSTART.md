# Quickstart

[Install the package](INSTALL.md), and make the code of an invoice:

```csharp
using Net.Code.EpcQr;
using Net.Code.Identifiers;
using Net.Code.Identifiers.Belgium;

var payment = new EpcPayment
{
    Name = "Co-Creative BV",
    Iban = Iban.Parse("BE71 0961 2345 6769"),
    Amount = 121.00m,
    Remittance = StructuredCommunication.Create(20260007),
};
File.WriteAllBytes("payment.png", payment.ToQrCode().ToPng());
```

A payment is checked before it becomes a code:

```csharp
using Net.Code.EpcQr;
using Net.Code.Identifiers;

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

Next: [payment codes](EPC_PAYMENTS.md), or the same [from the command line](CLI.md).
