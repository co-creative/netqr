# qr-code Specification

## Purpose
Encoding text and bytes as a QR code, and drawing the code as SVG or PNG.

## Requirements

### Requirement: Draw a logo
A code SHALL be drawn with a PNG logo in its middle, in SVG and in PNG, when the image options have one. The logo MUST touch at most half of
the codewords that each block can repair, and MUST NOT cover a finder, timing or format pattern.

#### Scenario: A web address with a logo
- **WHEN** a code at level H is written as PNG with a logo
- **THEN** another decoder finds the code in the image and reads the same content

#### Scenario: No room for a logo
- **WHEN** the largest safe logo would be less than 5 modules
- **THEN** writing the image throws an exception that says to use more error correction or a larger smallest version

#### Scenario: Not a PNG
- **WHEN** `QrLogo.FromPng` gets something else, or a damaged file
- **THEN** it throws an exception that says so

### Requirement: Choose a smallest version
`QrOptions.MinVersion` SHALL make the code at least that version, also when the content fits in a smaller one.

#### Scenario: A short text in a larger code
- **WHEN** `A` is encoded with `MinVersion` 5
- **THEN** the code has version 5, and another decoder reads `A`
