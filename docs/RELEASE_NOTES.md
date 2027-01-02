# Release notes

Net.Code.EpcQr follows semantic versioning: a minor or patch version does not break code that compiles against an earlier version with the same major number. Before 1.0, a minor version can.

## 0.1.0-preview.2

Released 2027-01-02.

The package is now Net.Code.EpcQr, and makes payment codes only. It replaces Net.Code.Qr, which was split into three:

- The QR code and its image are in Net.Code.Barcodes, with colours and other barcodes. `QrImageOptions` is now `BarcodeImageOptions`.
- `Iban`, `Bic`, `CreditorReference` and the Belgian communication are in Net.Code.Identifiers. They can't hold an invalid number any more, and a failed parse says why. `BelgianStructuredCommunication` is now `StructuredCommunication`, and its `ToString()` gives 12 digits: use `ToString("F")` for `+++090/9337/55493+++`.
- The command is now `netepc`, in the package Net.Code.EpcQr.Tool, and takes the options of a payment directly. The command for a text is gone.

## 0.1.0-preview.1

This version was Net.Code.Qr.

Released 2026-12-30.

The first version:

- QR codes of a text or bytes, in every version and error-correction level, as SVG, PNG or a data URI.
- A PNG logo in the middle of a code, as large as the error correction can carry.
- SEPA payment codes (EPC069-12), with every error of an invalid payment.
- The value types `Iban`, `Bic`, `CreditorReference` and `BelgianStructuredCommunication`.
- The `netqr` command, in the package Net.Code.Qr.Tool.
