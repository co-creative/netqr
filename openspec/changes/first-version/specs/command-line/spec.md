## ADDED Requirements

### Requirement: Make a code from the command line
`netqr text` and `netqr epc` SHALL write the code to an SVG or PNG file, draw it in a terminal, or write SVG when the output is redirected.

#### Scenario: A payment as an image
- **WHEN** `netqr epc --name "Co-Creative BV" --iban "BE71 0961 2345 6769" --amount 121.00 -o payment.png` runs
- **THEN** `payment.png` holds the code that `EpcPayment` gives, and the exit code is 0

#### Scenario: An amount with a comma
- **WHEN** the amount is `1,50`
- **THEN** the command writes one line on standard error that shows the right form, makes no code, and exits with 2
