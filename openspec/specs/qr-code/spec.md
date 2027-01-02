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

### Requirement: Encode text and bytes
`QrCode.Encode` SHALL encode a string or bytes at a chosen error-correction level (default M) in the smallest version that holds
them in one mode (digits, capitals and digits, or bytes). A standard reader MUST get the same content back.

#### Scenario: A web address
- **WHEN** `QrCode.Encode("https://co-creative.be")` is read by another decoder
- **THEN** the decoder returns `https://co-creative.be`

#### Scenario: Text outside ASCII
- **WHEN** `QrCode.Encode("Café € 5")` is read by another decoder
- **THEN** the decoder returns `Café € 5`

#### Scenario: Too much content
- **WHEN** the content doesn't fit in version 40 at the chosen level
- **THEN** `Encode` throws an exception that gives the size of the content and the most that fits

### Requirement: Write SVG and PNG
A code SHALL be available as an SVG document, a PNG image and a data URI, with a quiet zone of 4 modules unless the caller
chooses another. The same input MUST give the same picture on every platform.

#### Scenario: A PNG at 10 pixels per module
- **WHEN** a version 1 code (21 modules) is written with 10 pixels per module
- **THEN** the image is 290 by 290 pixels, and another decoder reads the content from its pixels
