# payment-types Specification

## Purpose
TBD - created by archiving change first-version. Update Purpose after archive.

## Requirements

### Requirement: Check payment values
`Iban`, `Bic`, `CreditorReference` and `BelgianStructuredCommunication` SHALL be immutable value types that read a value as people write
it, refuse one with wrong check digits or a wrong form, and compare by their meaning.

#### Scenario: The same IBAN in two forms
- **WHEN** `be71 0961 2345 6769` and `BE71096123456769` are parsed
- **THEN** the two values are equal, and `ToString("F")` gives `BE71 0961 2345 6769`

#### Scenario: Wrong check digits
- **WHEN** `BE72 0961 2345 6769` is parsed
- **THEN** `TryParse` returns false and `Parse` throws a `FormatException`

#### Scenario: A BIC of an unknown bank
- **WHEN** a BIC has a valid form and country
- **THEN** it is accepted
