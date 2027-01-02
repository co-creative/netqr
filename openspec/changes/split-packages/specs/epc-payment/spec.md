## REMOVED Requirements

### Requirement: Refuse an invalid payment
**Reason**: See the requirement that replaces it below.
**Migration**: None.

## ADDED Requirements

### Requirement: Report every error of a payment
`Validate()` SHALL return every error of the payment, each with its field and a message that says what is wrong. `ToQrCode()` SHALL
throw an exception with the same errors, and SHALL NOT give a code.

#### Scenario: Two errors at once
- **WHEN** the IBAN is missing and the amount is 0
- **THEN** `Validate()` returns one error for `Iban` and one for `Amount`

#### Scenario: An empty BIC
- **WHEN** the BIC is `default(Bic)`
- **THEN** `Validate()` returns an error for `Bic`

### Requirement: Recognise a structured reference
`EpcRemittance.TryParseStructured` SHALL read a creditor reference, and a Belgian structured communication with its slashes. It SHALL NOT
take twelve digits without slashes for a communication.

#### Scenario: An invoice number of twelve digits
- **WHEN** the text is `090933755493`
- **THEN** it is not a structured reference
