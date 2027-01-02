## REMOVED Requirements

### Requirement: Add a logo from the command line
**Reason**: See the requirement that replaces it below.
**Migration**: None.

### Requirement: Make a code from the command line
**Reason**: See the requirement that replaces it below.
**Migration**: None.

## ADDED Requirements

### Requirement: Draw a logo with netepc
`netepc` SHALL draw the PNG file of `--logo` in the code, which MUST then have at least version 10, unless `--min-version` says otherwise.

#### Scenario: A payment with a logo
- **WHEN** `netepc` runs with `--logo logo.png -o payment.png`
- **THEN** `payment.png` holds a readable code with the logo, and the exit code is 0

#### Scenario: A logo in a terminal
- **WHEN** `--logo` is used without `--output` and a terminal shows the code
- **THEN** the command writes one line on standard error that asks for `--output`, and exits with 2

### Requirement: Make a payment code with netepc
`netepc` SHALL write the code of a payment to an SVG or PNG file, draw it in a terminal, or write SVG when the output is redirected.

#### Scenario: A payment as an image
- **WHEN** `netepc --name "Co-Creative BV" --iban "BE71 0961 2345 6769" --amount 121.00 -o payment.png` runs
- **THEN** `payment.png` holds the code that `EpcPayment` gives, and the exit code is 0

#### Scenario: An amount with a comma
- **WHEN** the amount is `1,50`
- **THEN** the command writes one line on standard error that shows the right form, makes no code, and exits with 2
