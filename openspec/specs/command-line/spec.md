# command-line Specification

## Purpose
Making codes from a terminal or a script with the netqr command.

## Requirements

### Requirement: Add a logo from the command line
`netqr text` and `netqr epc` SHALL draw the PNG file of `--logo` in the code. `netqr text` MUST then use level H and at least version 6, unless `--level` and `--min-version` say otherwise, and `netqr epc` at least version 10.

#### Scenario: A link with a logo
- **WHEN** `netqr text https://co-creative.be --logo logo.png -o link.png` runs
- **THEN** `link.png` holds a readable code at level H with the logo, and the exit code is 0

#### Scenario: A logo in a terminal
- **WHEN** `--logo` is used without `--output` and a terminal shows the code
- **THEN** the command writes one line on standard error that asks for `--output`, and exits with 2
