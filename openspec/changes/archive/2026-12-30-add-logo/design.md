## Context

A logo destroys the modules under it. A reader repairs them with the error correction, block by block: a block with `n` correction
codewords can repair `n / 2` wrong ones. So the covered area is not what counts, but the number of codewords hit in the worst block.

## Decisions

- **D1. The library picks the size.** It takes the largest logo that hits at most half of what each block can repair. The other half stays
  for dirt and bad light. A size option would let a caller make a code that can't be read.
- **D2. Every codeword that the logo touches counts as wrong**, also when a module happens to have the right colour.
- **D3. No room is an error**, not a tiny logo or a code without one: under 5 modules the logo can't be recognized. The message says what to
  do: more correction or a larger `MinVersion`.
- **D4. The fixed patterns stay free**, apart from the alignment patterns in the middle of a large code, which readers can do without.
- **D5. One light module around the logo**, and white behind its transparent parts, so its edge doesn't look like modules.
- **D6. PNG only.** An SVG can't be drawn in a PNG without a renderer, and JPEG needs a decoder many times larger.
- **D7. The logo is an image option.** The code and its modules don't change; `code[row, column]` and the terminal drawing are without it.
- **D8. The level isn't raised silently in the library.** The command and the playground do take H and version 6 for a text with a logo, unless the person chose otherwise. A
  payment stays at M, as EPC069-12 requires, so `ToQrCode(minVersion)` makes room there; the command and the playground take version 10.
- **D9. The figures on the site come from the library** and a test compares them, so they can't show something the library doesn't do.

## Risks / Trade-offs

- **Real cameras differ from a decoder in a test** → half of the correction is kept, and the tests also find the code in the image instead of
  only decoding its modules. ZXing.Net doesn't find about 5% of all codes in an image, its own included; a logo didn't make that worse in about 8,600 comparisons. The owner's scan of the first version should include a code with a logo.
