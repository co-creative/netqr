# epc-payment Specification

## Purpose
TBD - created by archiving change first-version. Update Purpose after archive.

## Requirements

### Requirement: Make a payment code
`EpcPayment.ToQrCode()` SHALL give the code of a SEPA credit transfer as EPC069-12 describes it: at level M, at most version 13, and
at most 331 bytes.

#### Scenario: An invoice with a Belgian structured communication
- **WHEN** a payment to `Co-Creative BV`, IBAN `BE71 0961 2345 6769`, of 121.00 with reference `+++090/9337/55493+++` becomes a code
- **THEN** another decoder reads a payload that starts with `BCD`, `002`, `1`, `SCT`, and has the lines `BE71096123456769` and `EUR121.00`

### Requirement: Refuse an invalid payment
`Validate()` SHALL return every error of the payment, each with its field and a message that says what is wrong. `ToQrCode()` SHALL
throw an exception with the same errors, and SHALL NOT give a code.

#### Scenario: Two errors at once
- **WHEN** the IBAN is missing and the amount is 0
- **THEN** `Validate()` returns one error for `Iban` and one for `Amount`

#### Scenario: A value made without a check
- **WHEN** the IBAN is `new Iban("BE72096123456769")`, with wrong check digits
- **THEN** `Validate()` returns an error for `Iban`
