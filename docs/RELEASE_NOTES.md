# Release notes

Net.Code.Qr follows semantic versioning: a minor or patch version does not break code that compiles against an earlier version with the same major number. Before 1.0, a minor version can.

## 0.1.0-preview.1

Released 2026-12-30.

The first version:

- QR codes of a text or bytes, in every version and error-correction level, as SVG, PNG or a data URI.
- A PNG logo in the middle of a code, as large as the error correction can carry.
- SEPA payment codes (EPC069-12), with every error of an invalid payment.
- The value types `Iban`, `Bic`, `CreditorReference` and `BelgianStructuredCommunication`.
- The `netqr` command, in the package Net.Code.Qr.Tool.
