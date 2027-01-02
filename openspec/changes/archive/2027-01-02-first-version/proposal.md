## Why

A Belgian or European invoice should carry a QR code that a banking app can pay. This change makes both parts, the code and the payment
in it, one public package without dependencies.

## What Changes

The first version of Net.Code.Qr.

```csharp
using Net.Code.Qr;

var link = QrCode.Encode("https://co-creative.be");
File.WriteAllText("link.svg", link.ToSvg());
File.WriteAllBytes("link.png", link.ToPng());

var payment = new EpcPayment
{
    Name = "Co-Creative BV",
    Iban = Iban.Parse("BE71 0961 2345 6769"),
    Amount = 121.00m,
    Remittance = BelgianStructuredCommunication.Parse("+++090/9337/55493+++"),
};
var code = payment.ToQrCode();
```

- **`QrCode`**: encodes text or bytes, in every size (versions 1 to 40) and error-correction level, in the smallest size that
  fits. It gives the modules, an SVG, a PNG, or a data URI for HTML and netdocs templates.
- **`EpcPayment`**: a SEPA credit transfer code (EPC069-12). `Validate()` returns every error, with the field; `ToQrCode()` throws
  with the same errors, so an invalid payment never becomes a code.
- **`Iban`, `Bic`, `CreditorReference`, `BelgianStructuredCommunication`**: the value types for a payment, which check their input.
- **`netqr`**: the command (package Net.Code.Qr.Tool), with a subcommand for each format: `netqr text` and `netqr epc`.
- The documentation pages, the agent skill, and a playground that makes both kinds of code in the browser.

Non-goals: barcodes; reading codes; logos, colours and rounded modules; Micro QR; Kanji mode (such text is encoded as UTF-8);
other formats (Wi-Fi, contacts, the Swiss QR-bill); an MCP server. EPC is the first format of several: each can be a later change.

## Capabilities

### New Capabilities
- `qr-code`: encoding text and bytes, and writing the code as SVG and PNG.
- `epc-payment`: validating a SEPA credit transfer and making its code.
- `payment-types`: the value types for accounts, banks and references.
- `command-line`: the netqr command.

### Modified Capabilities

## Impact

- **Version:** 0.1.0-preview.1, then 1.0.0 once codes have been paid with real banking apps. Nothing exists to break.
- **Dependencies:** none. Target `net10.0`, safe for trimming and native AOT. ZXing.Net and StbImageSharp are used in the tests only, and System.CommandLine in the command only.
