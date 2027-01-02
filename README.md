# Net.Code.EpcQr

[![CI](https://github.com/co-creative/netepc/actions/workflows/ci.yml/badge.svg)](https://github.com/co-creative/netepc/actions/workflows/ci.yml)
[![Docs](https://github.com/co-creative/netepc/actions/workflows/pages.yml/badge.svg)](https://co-creative.github.io/netepc/)
[![NuGet](https://img.shields.io/nuget/v/Net.Code.EpcQr.svg)](https://www.nuget.org/packages/Net.Code.EpcQr)

SEPA payments as a QR code (EPC069-12) that a banking app scans, as SVG or PNG.

## Install

```sh
dotnet add package Net.Code.EpcQr
```

## Use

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
File.WriteAllBytes("payment.png", payment.ToQrCode().ToPng());
```

The `netepc` command (package Net.Code.EpcQr.Tool) makes the same codes from a terminal.

## Documentation

The guides, the reference and a playground are at [co-creative.github.io/netepc](https://co-creative.github.io/netepc/).

## Licence

MIT, see [LICENSE](https://github.com/co-creative/netepc/blob/master/LICENSE).
