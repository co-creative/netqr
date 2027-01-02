## Context

The payment part and the value types come from existing co-creative code, with its tests. The encoder is new.

## Decisions

- **D1. An encoder of our own.** It is a small, stable standard (ISO/IEC 18004) and saves every user a dependency. It is written from
  the standard, not ported. Rejected: QRCoder as a dependency, because then the package adds little to it.
- **D2. Decoded by someone else's code.** A test encodes at every version and level and reads the modules with ZXing.Net. Our
  own reader would repeat our own mistakes.
- **D3. PNG as 1-bit grayscale**, written with the `ZLibStream` of .NET. Small, no imaging library, and netdocs accepts it.
- **D4. The SVG is one path**, without fonts, scripts or outside references, with the size in modules in `viewBox`.
- **D5. A quiet zone of 4 modules by default**, as the standard requires. A caller can change it, for a page that has its own margin.
- **D6. The value types are copied from existing code and public,** with their names and behaviour (the owner's decision). They are now
  `readonly`, implement `IParsable<T>`, and `Bic` knows the countries from a fixed list: the cultures of .NET are missing in the browser.
  They belong to no format, because others need them too, such as the Swiss QR-bill.
- **D7. No list of known BICs.** Public lists are incomplete and go out of date. A BIC is checked for its form and country. It is optional
  in version 002 of the code, the default.
- **D8. One `Remittance` property** of the existing type `EpcRemittance`: a structured reference or a text, so both at once is impossible.
  Both reference types convert to it.
- **D9. Limits of the standard for payments:** level M, at most version 13, 331 bytes, UTF-8 by default.

- **D10. `QrCode` knows no format.** A format is a type of its own with a `ToQrCode()`, and a subcommand of `netqr`. There is no common
  interface yet: with one format it would be a guess, and adding it later breaks nobody.
- **D11. No ISO 8859-10.** EPC069-12 allows it, but .NET doesn't have it.
- **D12. One mode for the whole text**, and no ECI marker for UTF-8: readers recognize it, and some don't know the marker.

## Risks / Trade-offs

- **A code that decodes may still not be paid by a bank's app**, above all with a Belgian structured communication, which the European
  standard doesn't mention. → Before 1.0.0, a person scans the sample payments with real Belgian banking apps. It is on the structured line now; the result decides whether that stays.
- **More code to own than with QRCoder** → the tests of D2 cover every version and level.

## Open Questions

- Which banking apps are the ones to test with?
