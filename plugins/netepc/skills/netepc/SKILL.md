---
name: netepc
description: "Use when writing, reviewing or fixing C# code that uses Net.Code.EpcQr, or when a .NET program needs a SEPA payment code (EPC069-12). Gives the call for each task, the rules to follow, and the fix for each error."
---

<!-- Generated from docs/FOR_AGENTS.md by: dotnet run --project Net.Code.EpcQr.Site -- docs --skill plugins/netepc/skills/netepc/SKILL.md. Do not edit. -->

# For agents

Net.Code.EpcQr makes the QR code of a SEPA payment (EPC069-12) in .NET 10 and later. It comes with two packages: `Net.Code.Identifiers` has `Iban`, `Bic` and `CreditorReference`, `Net.Code.Identifiers.Belgium` has `StructuredCommunication`, and `Net.Code.Barcodes` has `QrCode` and the options of the image.

## The call for each task

| Task | Call |
|---|---|
| A SEPA payment code | `new EpcPayment { ... }.ToQrCode()` |
| An SVG or a PNG | `code.ToSvg()`, `code.ToPng()` |
| An image in HTML or a template | `code.ToDataUri()` |
| Another size, border or colour | `code.ToPng(new BarcodeImageOptions { ModuleSize = 5 })` |
| A logo | `payment.ToQrCode(minVersion: 10).ToPng(new BarcodeImageOptions { Logo = QrLogo.FromPng(bytes) })` |
| The errors of a payment | `payment.Validate()` |
| Check an IBAN a person typed | `Iban.TryParse(text, out var iban, out var error)` |
| The structured communication of an invoice number | `StructuredCommunication.Create(number)` |
| A structured reference a person typed | `EpcRemittance.TryParseStructured(text, out var remittance)` |
| A code without writing a program | `netepc --name <name> --iban <iban> --amount 121.00 -o code.png` |

```csharp
using Net.Code.EpcQr;
using Net.Code.Identifiers;
using Net.Code.Identifiers.Belgium;

var payment = new EpcPayment
{
    Name = "Co-Creative BV",
    Iban = Iban.Parse("BE71 0961 2345 6769"),
    Amount = 121.00m,
    Remittance = StructuredCommunication.Create(909337554),
};
var errors = payment.Validate();
if (errors.Count == 0)
{
    File.WriteAllBytes("payment.png", payment.ToQrCode().ToPng());
}
```

## Run the netepc command

When `netepc` is not installed, run it from its package. This needs the .NET 10 SDK or later, and installs nothing:

```bash
dotnet dnx Net.Code.EpcQr.Tool@0.1.0-preview.2 --yes -- --name "Co-Creative BV" --iban "BE71 0961 2345 6769" -o payment.svg
```

What follows `--` is what follows `netepc` in every command on this page.

## Rules

- Use `EpcPayment`. Don't write the `BCD` text yourself.
- `Remittance` takes a `StructuredCommunication` or a `CreditorReference` directly, and free text as `EpcRemittance.Unstructured(text)`.
- Don't change the error correction: the standard sets it, and `ToQrCode()` applies it.
- Never paste a logo over a finished code: use `BarcodeImageOptions.Logo`, which keeps the code readable.
- For a QR code of a link or a text, use `QrCode.Encode(text)` of Net.Code.Barcodes.
- The library doesn't read codes.

## Errors and their fixes

| Error | Fix |
|---|---|
| `The check digits are ..., but the rest of the number needs ...` | There is a typing error in the IBAN: ask for the number again. Don't correct it yourself. |
| `EpcValidationException` | Call `Validate()` first and show its messages to the user. |
| `Amount can have at most two decimals.` | Round the amount to cents. |
| `The payload is ... bytes, and EPC069-12 allows at most 331.` | Shorten the name, the message or the information. |
| `There is no room for a logo in this code ...` | Use `ToQrCode(minVersion: 10)` or more, at most 13. |

More: [payment codes](references/EPC_PAYMENTS.md), [the netepc command](references/CLI.md).
