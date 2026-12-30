## Why

Companies want their logo in the code on an invoice or a poster. Pasting it over a finished code by hand often makes the code unreadable,
because nothing shows how much may be covered.

## What Changes

```csharp
using Net.Code.Qr;

var code = QrCode.Encode("https://co-creative.be", new QrOptions { ErrorCorrection = QrErrorCorrection.High });
var image = new QrImageOptions { Logo = QrLogo.FromPng(File.ReadAllBytes("logo.png")) };
File.WriteAllBytes("link.png", code.ToPng(image));
```

- **`QrLogo`**: a PNG image, read and checked by the library.
- **`QrImageOptions.Logo`**: draws it in the middle, in SVG, PNG and data URIs, as large as the code can carry safely.
- **`QrOptions.MinVersion`**: a larger code than the content needs, for a finer grid and more room for a logo.
- **`EpcPayment.ToQrCode(int minVersion)`**: the same for a payment, whose error correction is fixed.
- **`netqr`**: `--logo` and `--min-version` for every kind of code.
- The playground takes a logo. It stays in the browser.
- A page that explains how a QR code works, with figures made from the library's own codes.

Non-goals: logos in SVG or JPEG; a size or place chosen by the caller; colours and rounded modules.

## Capabilities

### New Capabilities

### Modified Capabilities
- `qr-code`: a logo, and a smallest version.
- `command-line`: `--logo` and `--min-version`.

## Impact

- **API:** additions only. Without a logo, every image stays the same byte for byte.
- **Dependencies:** none. The PNG reader is our own, on `ZLibStream`; safe for trimming, native AOT and the browser.
- **Docs site:** a new page, How a QR code works; QR codes, the command, the playground and For agents change.
