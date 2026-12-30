# QR codes

`QrCode.Encode` takes a text or bytes and picks the smallest size that holds them. The result is immutable.

## Images

| Call | Gives |
|---|---|
| `ToSvg()` | An SVG document, sharp at every size |
| `ToPng()` | The bytes of a PNG image |
| `ToDataUri()` | The PNG as an address for `<img src="...">`, for HTML, e-mail and document templates |

All three take a `QrImageOptions`:

```csharp
using Net.Code.Qr;

var image = new QrImageOptions { ModuleSize = 5, QuietZone = 2 };
var svg = QrCode.Encode("https://co-creative.be").ToSvg(image);
Console.WriteLine(svg[..80]); // <svg xmlns="http://www.w3.org/2000/svg" width="145" height="145" viewBox="0 0 29 
```

- `ModuleSize` is the size of one square in pixels, 10 by default.
- `QuietZone` is the white border in modules. The standard asks for 4, the default; use less only on a white page.

For another kind of drawing, read the modules: `code[row, column]` is true for a dark one, and `code.Size` is the number of rows and columns.

## Error correction

A code can still be read when a part of it is damaged. More correction makes a larger code:

| `QrErrorCorrection` | May be damaged |
|---|---|
| `Low` | about 7% |
| `Medium`, the default | about 15% |
| `Quartile` | about 25% |
| `High` | about 30% |

```csharp
using Net.Code.Qr;

var code = QrCode.Encode("https://co-creative.be", new QrOptions { ErrorCorrection = QrErrorCorrection.High });
Console.WriteLine(code.Version); // 3
```

## How much fits

At `Medium`, the largest code (version 40) holds 5,596 digits, 3,391 characters when they are only capitals, digits and `$%*+-./:` or a space, or 2,331 bytes of other text in UTF-8. Such a code is hard to scan: keep the content short, or set `MaxVersion` to refuse a code that is too large. Content that doesn't fit throws an `ArgumentException` that says how much there is and how much fits.
