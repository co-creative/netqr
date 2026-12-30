## 1. QR codes

- [x] 1.1 Segments, version choice, error correction (`QrCodeTests`)
- [x] 1.2 Placement and masks; every version and level read back with ZXing.Net (`QrCodeTests`)
- [x] 1.3 SVG, PNG and data URIs (`QrCodeTests`)

## 2. Payments

- [x] 2.1 The value types, with their tests
- [x] 2.2 `EpcPayment`, its validation and its payload (`EpcPaymentTests`)

## 3. Around it

- [x] 3.1 Playground: a text or a payment, with the code and its downloads
- [x] 3.2 Every page in `docs/` written, the agent skill, `README.md`, `RELEASE_NOTES.md`
- [x] 3.3 A netdocs invoice with a payment code, as an example in the guide
- [x] 3.4 The `netqr` command (`CommandLineTests`), checked as an installed tool and as native AOT (`tools/check-tool.ps1`)

## 4. Release

- [ ] 4.1 Build, tests and `kit check`; release 0.1.0-preview.1 with the owner's approval
- [ ] 4.2 The owner scans the sample payments with Belgian banking apps; record which, and the result, in the design
