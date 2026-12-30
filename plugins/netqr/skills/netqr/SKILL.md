---
name: netqr
description: "Use when writing, reviewing or fixing C# code that uses Net.Code.Qr, or when a .NET program needs a QR code or a SEPA payment code (EPC069-12). Gives the call for each task, the rules to follow, and the fix for each error."
---

<!-- Generated from docs/FOR_AGENTS.md by: dotnet run --project Net.Code.Qr.Site -- docs --skill plugins/netqr/skills/netqr/SKILL.md. Do not edit. -->

# For agents

Net.Code.Qr makes QR codes and SEPA payment codes in .NET 10 and later. Everything is in the namespace `Net.Code.Qr`.

## The call for each task

| Task | Call |
|---|---|
| A code of a text | `QrCode.Encode(text)` |
| A code of bytes | `QrCode.Encode(bytes)` |
| More error correction | `QrCode.Encode(text, new QrOptions { ErrorCorrection = QrErrorCorrection.High })` |
| An SVG or a PNG | `code.ToSvg()`, `code.ToPng()` |
| An image in HTML or a template | `code.ToDataUri()` |
| Another size or border | `code.ToPng(new QrImageOptions { ModuleSize = 5, QuietZone = 4 })` |
| A logo in the middle | `QrCode.Encode(text, new QrOptions { ErrorCorrection = QrErrorCorrection.High, MinVersion = 6 }).ToPng(new QrImageOptions { Logo = QrLogo.FromPng(bytes) })` |
| A payment code with a logo | `payment.ToQrCode(minVersion: 10).ToPng(new QrImageOptions { Logo = logo })` |
| A SEPA payment code | `new EpcPayment { ... }.ToQrCode()` |
| The errors of a payment | `payment.Validate()` |
| Check an IBAN a person typed | `Iban.TryParse(text, out var iban)` |
| The structured communication of an invoice number | `BelgianStructuredCommunication.Create(number)` |
| A code without writing a program | `netqr text <text> -o code.svg`, `netqr epc --name <name> --iban <iban> -o code.png` |

```csharp
using Net.Code.Qr;

var payment = new EpcPayment
{
    Name = "Co-Creative BV",
    Iban = Iban.Parse("BE71 0961 2345 6769"),
    Amount = 121.00m,
    Remittance = BelgianStructuredCommunication.Create(909337554),
};
var errors = payment.Validate();
if (errors.Count == 0)
{
    File.WriteAllBytes("payment.png", payment.ToQrCode().ToPng());
}
```

## Run the netqr command

When `netqr` is not installed, run it from its package. This needs the .NET 10 SDK or later, and installs nothing:

```bash
dotnet dnx Net.Code.Qr.Tool@0.1.0-preview.1 --yes -- text https://co-creative.be -o code.svg
```

What follows `--` is what follows `netqr` in every command on this page.

## Rules

- Use `EpcPayment` for a payment. Don't write the `BCD` text yourself.
- Use `Parse` or `TryParse` for input. The constructors, such as `new Iban(text)`, check nothing.
- `Remittance` takes a `BelgianStructuredCommunication` or a `CreditorReference` directly, and free text as `EpcRemittance.Unstructured(text)`.
- Keep the quiet zone at 4 unless the page around the code is white.
- Never paste a logo over a finished code: use `QrImageOptions.Logo`, which keeps the code readable. It takes PNG only, and the library picks its size.
- The library doesn't read codes, and has no barcodes or colours.

## Errors and their fixes

| Error | Fix |
|---|---|
| `The supplied value is not a valid IBAN.` | The check digits are wrong: ask for the number again. Don't correct it yourself. |
| `The supplied value is not a valid Belgian Structured Communication.` | Write it as `+++090/9337/55493+++`, or make it with `Create(number)`. |
| `The content is too long for a QR code: ...` | Shorten the content, lower `ErrorCorrection`, or raise `MaxVersion`. |
| `There is no room for a logo in this code ...` | Use `ErrorCorrection = QrErrorCorrection.High` and `MinVersion = 6`, or a larger version; for a payment, `ToQrCode(minVersion: 10)`. |
| `The logo is not a PNG image. ...` | Convert the logo (SVG, JPEG) to PNG first. |
| `EpcValidationException` | Call `Validate()` first and show its messages to the user. |
| `Amount can have at most two decimals.` | Round the amount to cents. |
| `The payload is ... bytes, and EPC069-12 allows at most 331.` | Shorten the name, the message or the information. |

More: [QR codes](https://co-creative.github.io/netqr/QR_CODES.md), [payment codes](https://co-creative.github.io/netqr/EPC_PAYMENTS.md), [payment types](https://co-creative.github.io/netqr/PAYMENT_TYPES.md), [the netqr command](https://co-creative.github.io/netqr/CLI.md).
