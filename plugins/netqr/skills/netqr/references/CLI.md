<!-- Generated from docs/CLI.md by: dotnet run --project Net.Code.Qr.Site -- docs --skill plugins/netqr/skills/netqr/SKILL.md. Do not edit. -->

# The netqr command

`netqr` makes QR codes from a terminal or a script. Install it as a .NET tool:

```bash
dotnet tool install -g Net.Code.Qr.Tool --prerelease
```

## A text

```bash
netqr text https://co-creative.be
netqr text https://co-creative.be -o link.svg
netqr text https://co-creative.be -o link.png --level H --module-size 20
```

Without `-o`, a terminal shows the code, ready to scan. When the output is redirected, it is SVG.

## A SEPA payment

```bash
netqr epc --name "Co-Creative BV" --iban "BE71 0961 2345 6769" --amount 121.00 --reference "+++090/9337/55493+++" -o payment.png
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

## For every code

| Option | Value |
|---|---|
| `-o`, `--output` | The file to write, `.svg` or `.png`. An existing file is replaced. |
| `--module-size` | The size of a module in pixels, 1 to 100; 10 by default |
| `--quiet-zone` | The white border in modules, 0 to 100; 4 by default |
| `--logo` | A PNG file to draw in the middle of the code |
| `--min-version` | The smallest version (size) of the code: 1 to 40 for a text, 1 to 13 for a payment |

```bash
netqr text https://co-creative.be --logo logo.png -o link.png
```

A [logo](QR_CODES.md#a-logo) needs room. With `--logo`, a text gets level H and at least version 6, and a payment at least version 10, unless you give `--level` or `--min-version` yourself. A terminal can't show a logo: use `-o`.

The exit code is 0 when the code was made, and 2 when it wasn't. The reason is then on standard error, and nothing is written.
