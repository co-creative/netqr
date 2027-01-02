<!-- Generated from docs/CLI.md by: dotnet run --project Net.Code.EpcQr.Site -- docs --skill plugins/netepc/skills/netepc/SKILL.md. Do not edit. -->

# The netepc command

`netepc` makes the QR code of a SEPA payment from a terminal or a script. Install it as a .NET tool:

```bash
dotnet tool install -g Net.Code.EpcQr.Tool --prerelease
```

## Use

```bash
netepc --name "Co-Creative BV" --iban "BE71 0961 2345 6769" --amount 121.00 --reference "+++090/9337/55493+++" -o payment.png
```

| Option | Value |
|---|---|
| `--name` | The name of the beneficiary, required |
| `--iban` | The account of the beneficiary, required |
| `--bic` | The bank of the beneficiary |
| `--amount` | The amount in euro, with a point: `121.00` |
| `--reference` | A Belgian structured communication or a creditor reference (`RF...`) |
| `--message` | A free text instead of a reference |
| `--purpose` | An ISO 20022 purpose code, such as `GDDS` |

See [Payment codes](EPC_PAYMENTS.md) for what the fields mean.

Without `-o`, a terminal shows the code, ready to scan. When the output is redirected, it is SVG.

## The image

| Option | Value |
|---|---|
| `-o`, `--output` | The file to write, `.svg` or `.png`. An existing file is replaced. |
| `--module-size` | The size of a module in pixels, 1 to 100; 10 by default |
| `--quiet-zone` | The white border in modules, 0 to 100; 4 by default |
| `--logo` | A PNG file to draw in the middle of the code |
| `--min-version` | The smallest version (size) of the code, 1 to 13 |

```bash
netepc --name "Co-Creative BV" --iban "BE71 0961 2345 6769" --logo logo.png -o payment.png
```

A [logo](https://co-creative.github.io/netbarcodes/QR_CODES.html#a-logo) needs room. With `--logo`, the code gets at least version 10, unless you give `--min-version` yourself. A terminal can't show a logo: use `-o`.

The exit code is 0 when the code was made, and 2 when it wasn't. The reason is then on standard error, and nothing is written.
