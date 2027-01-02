## Why

Net.Code.Qr was three things: a QR encoder, number types, and the payment code. Other programs need the first two without the third, and
had copies. They are now Net.Code.Barcodes and Net.Code.Identifiers, so this repository keeps the payment code only.

## What Changes

- **BREAKING:** the package and the namespace are `Net.Code.EpcQr`, the command is `netepc`, and the repository is netepc.
- **BREAKING:** `QrCode` and its options come from Net.Code.Barcodes; `QrImageOptions` is `BarcodeImageOptions`.
- **BREAKING:** the number types come from Net.Code.Identifiers. `BelgianStructuredCommunication` is `StructuredCommunication`.
- **BREAKING:** `netqr text` is gone. `netepc` takes the options of a payment directly.
- The codes themselves don't change.

Non-goals: reading a payment code; other payment standards; a command for other barcodes, which belongs to Net.Code.Barcodes.

## Capabilities

### New Capabilities

### Modified Capabilities
- `epc-payment`: an invalid number can't be in a payment any more; only an empty one.
- `command-line`: payments only.
- `qr-code`: moves to Net.Code.Barcodes.
- `payment-types`: moves to Net.Code.Identifiers.

## Impact

- **Dependencies:** Net.Code.Barcodes and Net.Code.Identifiers, both without dependencies of their own.
- **Packages:** Net.Code.Qr and Net.Code.Qr.Tool get no new versions. They are unlisted when the `payqr` app uses this package.
