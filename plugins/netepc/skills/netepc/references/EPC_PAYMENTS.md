<!-- Generated from docs/EPC_PAYMENTS.md by: dotnet run --project Net.Code.EpcQr.Site -- docs --skill plugins/netepc/skills/netepc/SKILL.md. Do not edit. -->

# Payment codes

A banking app that reads an EPC code fills in the whole transfer: the account, the amount and the reference. `EpcPayment` makes that code as the European Payments Council describes it (EPC069-12), for transfers in euro within SEPA.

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
var png = payment.ToQrCode().ToPng();
Console.WriteLine(payment.ToPayload());
// BCD
// 002
// 1
// SCT
//
// Co-Creative BV
// BE71096123456769
// EUR121.00
//
// +++090/9337/55493+++
```

## The reference

`Remittance` is a structured reference or a free text, never both:

| What you have | What you set |
|---|---|
| A Belgian structured communication | `StructuredCommunication.Parse("+++090/9337/55493+++")` |
| A creditor reference (ISO 11649) | `CreditorReference.Parse("RF18 5390 0754 7034")` |
| One of the two, as a person typed it | `EpcRemittance.TryParseStructured(text, out var remittance)`. A Belgian one needs its slashes here |
| A free text of at most 140 characters | `EpcRemittance.Unstructured("Invoice 2026-7")` |

The European standard doesn't mention the Belgian communication. It goes on the line for structured references. Scan a code with the apps of your customers before you print it on many invoices.

## Errors

`Validate()` returns every error, each with the field and a message. `ToQrCode()` throws an `EpcValidationException` with the same errors, so an invalid payment never becomes a code. An IBAN or a BIC is checked earlier, when you parse it: see [Net.Code.Identifiers](https://co-creative.github.io/netid/).

## Other fields

- `Bic` is optional within the European Economic Area, unless you set `Version` to `V001`.
- `Amount` is optional: without it, the payer fills it in.
- `Purpose` is an ISO 20022 code such as `GDDS`; `Information` is a text for the payer.
- `CharacterSet` is UTF-8. Change it only for an app that can't read that.

## The image

`ToQrCode()` gives a `QrCode` of Net.Code.Barcodes, with `ToSvg()`, `ToPng()` and `ToDataUri()`. Its page about [images and colours](https://co-creative.github.io/netbarcodes/IMAGES.html) has all options:

```csharp fragment
var svg = payment.ToQrCode().ToSvg(new BarcodeImageOptions { ModuleSize = 5, Dark = BarcodeColor.Parse("#3b1f8f") });
```

The standard sets the error correction of a payment at `Medium`, so there is less room for a [logo](https://co-creative.github.io/netbarcodes/QR_CODES.html#a-logo) than in other codes. Ask for a larger code, up to version 13:

```csharp fragment
var image = new BarcodeImageOptions { Logo = QrLogo.FromPng(File.ReadAllBytes("logo.png")) };
var png = payment.ToQrCode(minVersion: 10).ToPng(image);
```

## On an invoice made with netdocs

[Net.Code.Pdf.Templating](https://co-creative.github.io/netdocs/) takes an image as a data URI, so the code can be a field of the data:

```csharp fragment
template.Render(new { invoice.Number, QrImage = payment.ToQrCode().ToDataUri() });
```
