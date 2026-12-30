# Net.Code.Qr

[![CI](https://github.com/co-creative/netqr/actions/workflows/ci.yml/badge.svg)](https://github.com/co-creative/netqr/actions/workflows/ci.yml)
[![Docs](https://github.com/co-creative/netqr/actions/workflows/pages.yml/badge.svg)](https://co-creative.github.io/netqr/)
[![NuGet](https://img.shields.io/nuget/v/Net.Code.Qr.svg)](https://www.nuget.org/packages/Net.Code.Qr)

QR codes for .NET, SEPA payment codes included, as SVG or PNG and without dependencies.

## Install

```sh
dotnet add package Net.Code.Qr
```

## Use

```csharp
using Net.Code.Qr;

File.WriteAllText("link.svg", QrCode.Encode("https://co-creative.be").ToSvg());

var payment = new EpcPayment
{
    Name = "Co-Creative BV",
    Iban = Iban.Parse("BE71 0961 2345 6769"),
    Amount = 121.00m,
    Remittance = BelgianStructuredCommunication.Parse("+++090/9337/55493+++"),
};
File.WriteAllBytes("payment.png", payment.ToQrCode().ToPng());
```

The `netqr` command (package Net.Code.Qr.Tool) makes the same codes from a terminal.

## Documentation

The guides, the reference and a playground are at [co-creative.github.io/netqr](https://co-creative.github.io/netqr/).

## Licence

MIT, see [LICENSE](https://github.com/co-creative/netqr/blob/master/LICENSE).
