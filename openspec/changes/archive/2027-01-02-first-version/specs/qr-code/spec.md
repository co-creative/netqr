## ADDED Requirements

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
