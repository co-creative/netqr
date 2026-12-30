<!-- Generated from docs/PAYMENT_TYPES.md by: dotnet run --project Net.Code.Qr.Site -- docs --skill plugins/netqr/skills/netqr/SKILL.md. Do not edit. -->

# Payment types

Four small value types (`readonly record struct`) hold what a payment needs. They read a value as people write it, with spaces and in small letters, and keep it in its shortest form. Two values that mean the same are equal.

| Type | Example | What is checked |
|---|---|---|
| `Iban` | `BE71 0961 2345 6769` | The check digits |
| `Bic` | `GKCC BE BB` | The form and the country, not whether a bank has it |
| `CreditorReference` | `RF18 5390 0754 7034` | The form and the check digits |
| `BelgianStructuredCommunication` | `+++090/9337/55493+++` | The form and the check digits |

```csharp
using Net.Code.Qr;

var iban = Iban.Parse("be71 0961 2345 6769");
Console.WriteLine(iban); // BE71096123456769
Console.WriteLine($"{iban:F}"); // BE71 0961 2345 6769
Console.WriteLine(Iban.TryParse("BE72 0961 2345 6769", out _)); // False

// The communication of an invoice number: the check digits are added.
Console.WriteLine(BelgianStructuredCommunication.Create(20260007)); // +++002/0260/00705+++
```

- `Parse` throws a `FormatException`; `TryParse` returns false. They implement `IParsable<T>`, so ASP.NET Core reads them from a route or a query, and have a type converter for configuration and forms.
- The constructor, as in `new Iban("...")`, checks nothing. Use it only for a value that was checked before, such as one from your own database.
- `default` is not a valid IBAN, BIC or creditor reference: `IsValid()` is false, and its text is empty.
